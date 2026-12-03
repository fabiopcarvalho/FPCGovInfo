using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;

using FPCGovInfo.Api;
using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed partial class ProposicoesViewModel : ObservableObject, IDisposable
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private readonly IProposicoesCache _cache;
    private readonly ICamaraApiClient? _camara;
    private readonly IProposicoesSenadoApi? _senado;
    private readonly int _anoCivil;
    private ParlamentarProposicoes[] _cadastro = [];
    private ParlamentarProposicoes[] _parlamentares = [];
    private ParlamentarProposicoes? _selecionado;
    private ObservableCollection<ProposicaoAssinada> _materias = [];
    private ProposicaoAssinada? _materia;
    private string _busca = string.Empty;
    private bool _somentePl;
    private RecorteAssinaturas _recorteAssinaturas;
    private bool _ativo;
    private int _ano;
    private bool _cacheLido;
    private bool _ocupado;
    private bool _cargaGeral;
    private string _mensagem = string.Empty;
    private CancellationTokenSource? _consulta;
    private ProposicoesImportadas<ILookup<int, ProposicaoAssinada>>? _importacaoCamara;
    private int _materiasSemCorrespondencia;
    private Dictionary<int, ProposicoesImportadas<ProposicaoAssinada[]>> _importacoesSenado = [];

    public ProposicoesViewModel(IProposicoesCache cache, ICamaraApiClient? camara, IProposicoesSenadoApi? senado,
        int anoCivil, Action<Uri> abrirFicha)
    {
        _cache = cache;
        _camara = camara;
        _senado = senado;
        _anoCivil = anoCivil;
        AtualizarCommand = new RelayCommand(() => Consultar(atualizar: true), () => PodeConsultar && !Ocupado);
        CancelarCommand = new RelayCommand(CancelarPeloUsuario, () => Ocupado);
        CarregarTemasCommand = new RelayCommand(() => Consultar(), () => Senado && PodeConsultar && !Ocupado && HaDetalhesPendentes);
        CarregarTodosSenadoresCommand = new RelayCommand(CarregarTodosSenadores, () =>
            Senado && _ativo && _ano <= _anoCivil && _cadastro.Length > 0 && !Ocupado);
        AbrirFichaCommand = new RelayCommand<ProposicaoAssinada>(item => abrirFicha(item.Proposicao.Ficha));
        MostrarAssinadasCommand = new RelayCommand<ParlamentarProposicoes>(pessoa =>
            SelecionarParlamentar(pessoa, RecorteAssinaturas.Todas));
        MostrarPrimeiraAssinaturaCommand = new RelayCommand<ParlamentarProposicoes>(pessoa =>
            SelecionarParlamentar(pessoa, RecorteAssinaturas.Primeira));
        MostrarOutrasAssinaturasCommand = new RelayCommand<ParlamentarProposicoes>(pessoa =>
            SelecionarParlamentar(pessoa, RecorteAssinaturas.Outras));
    }

    public bool Senado => _senado is not null;
    public AtuacaoLegislativaViewModel? Atuacao { get; private set; }
    public string TituloCadastro => Senado ? "Senadores do ano-base" : "Deputados federais";
    public string RotuloAtualizar => Senado ? "Atualizar selecionado" : "Atualizar Câmara";
    public string AjudaAtualizar => Senado ? "Reconsulta as proposições do senador selecionado."
        : "Importa os arquivos anuais de proposições, autores e temas da Câmara.";
    private bool PodeConsultar => _ativo && _ano <= _anoCivil && (!Senado || Selecionado is not null);
    private bool HaDetalhesPendentes => MateriasParaConsultar().Any(item => !item.DetalheConsultado);

    public string Fonte => Senado
        ? "API oficial do Senado · Ano da matéria · — Dado indisponível · * Contagem parcial"
        : "Arquivos anuais da Câmara · Ano de apresentação · Contagem no cadastro exibido" +
          (_materiasSemCorrespondencia == 0 ? string.Empty : string.Create(Brasil,
              $" · Cobertura parcial ({_materiasSemCorrespondencia:N0} IDs ausentes no CSV de proposições)"));

    public string Referencia => (Senado
            ? Selecionado is { } pessoa ? _importacoesSenado.GetValueOrDefault(pessoa.Id)?.AtualizadoEm : null
            : _importacaoCamara?.AtualizadoEm) is { } data
        ? string.Create(Brasil, $"Atualizado em {data.ToLocalTime():g}")
        : string.Empty;

    public bool Ocupado
    {
        get => _ocupado;
        private set
        {
            if (SetProperty(ref _ocupado, value))
            {
                AtualizarCommand.NotifyCanExecuteChanged();
                CancelarCommand.NotifyCanExecuteChanged();
                CarregarTemasCommand.NotifyCanExecuteChanged();
                CarregarTodosSenadoresCommand.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(EstadoMaterias));
            }
        }
    }

    public string Mensagem
    {
        get => _mensagem;
        private set => SetProperty(ref _mensagem, value);
    }

    public string Busca
    {
        get => _busca;
        set
        {
            if (SetProperty(ref _busca, value))
            {
                FiltrarCadastro();
            }
        }
    }

    public bool SomentePl
    {
        get => _somentePl;
        set
        {
            if (SetProperty(ref _somentePl, value))
            {
                AtualizarContagens();
                MostrarMaterias();
                if (Senado && PodeConsultar && !_cargaGeral)
                {
                    Consultar();
                }
            }
        }
    }

    public IReadOnlyList<ParlamentarProposicoes> Parlamentares => _parlamentares;
    public IReadOnlyList<ProposicaoAssinada> Materias => _materias;

    public ParlamentarProposicoes? Selecionado
    {
        get => _selecionado;
        set
        {
            if (!ReferenceEquals(_selecionado, value))
            {
                SelecionarParlamentar(value, RecorteAssinaturas.Todas);
            }
        }
    }

    private void SelecionarParlamentar(ParlamentarProposicoes? pessoa, RecorteAssinaturas recorte)
    {
        var mudouRecorte = _recorteAssinaturas != recorte;
        _recorteAssinaturas = recorte;
        if (!SetProperty(ref _selecionado, pessoa, nameof(Selecionado)) && !mudouRecorte)
        {
            return;
        }

        MostrarMaterias();
        AtualizarCommand.NotifyCanExecuteChanged();
        if (Senado && _ativo && !_cargaGeral)
        {
            Consultar();
        }
    }

    public ProposicaoAssinada? Materia
    {
        get => _materia;
        set
        {
            if (SetProperty(ref _materia, value))
            {
                OnPropertyChanged(nameof(AvisoDetalhe));
            }
        }
    }

    public string AvisoDetalhe => Materia?.AutoriaParcial == true ? "A lista estruturada de autores está incompleta." : string.Empty;

    public string TituloMaterias => _recorteAssinaturas switch
    {
        RecorteAssinaturas.Primeira => "PLs em primeira assinatura",
        RecorteAssinaturas.Outras => "PLs em outras assinaturas",
        _ => "Proposições com assinatura"
    };

    public string ResumoMaterias => Selecionado is not { } pessoa ? "Selecione um parlamentar"
        : _recorteAssinaturas == RecorteAssinaturas.Todas ? pessoa.Nome
        : string.Create(Brasil, $"{pessoa.Nome} · {_materias.Count:N0} {(_materias.Count == 1 ? "PL" : "PLs")}") +
          (pessoa.PlsSemOrdem > 0 ? $" · {pessoa.AvisoOrdemPl}" : string.Empty);

    public string EstadoMaterias => (Ocupado, Selecionado, _materias.Count) switch
    {
        (true, _, _) or (_, _, > 0) => string.Empty,
        (_, null, _) => "Selecione um parlamentar para ver as proposições.",
        (_, { Assinadas: null }, _) => "Consulta ainda indisponível para este parlamentar.",
        (_, { PlsSemOrdem: > 0 }, _) when _recorteAssinaturas != RecorteAssinaturas.Todas =>
            "Nenhum PL com essa ordem confirmada. Há assinaturas com ordem indisponível.",
        _ => "Nenhuma proposição no recorte selecionado."
    };

    public RelayCommand AtualizarCommand { get; }
    public RelayCommand CancelarCommand { get; }
    public RelayCommand CarregarTemasCommand { get; }
    public RelayCommand CarregarTodosSenadoresCommand { get; }
    public RelayCommand<ProposicaoAssinada> AbrirFichaCommand { get; }
    public RelayCommand<ParlamentarProposicoes> MostrarAssinadasCommand { get; }
    public RelayCommand<ParlamentarProposicoes> MostrarPrimeiraAssinaturaCommand { get; }
    public RelayCommand<ParlamentarProposicoes> MostrarOutrasAssinaturasCommand { get; }
    internal Task ConsultaAtual { get; private set; } = Task.CompletedTask;

    internal void AlterarContexto(int ano, bool ativo)
    {
        if (_ano == ano && _ativo == ativo)
        {
            return;
        }

        Cancelar();
        _ativo = false;
        if (_ano != ano)
        {
            _ano = ano;
            _cacheLido = false;
            _importacaoCamara = null;
            _materiasSemCorrespondencia = 0;
            _importacoesSenado.Clear();
            DefinirCadastro([]);
            OnPropertyChanged(nameof(Fonte));
        }

        _ativo = ativo;
        Atuacao?.AlterarContexto(ano, ativo);
        AtualizarCommand.NotifyCanExecuteChanged();
        CarregarTemasCommand.NotifyCanExecuteChanged();
        CarregarTodosSenadoresCommand.NotifyCanExecuteChanged();
        if (_ativo)
        {
            Consultar();
        }
    }

    internal void DefinirCadastro(ParlamentarProposicoes[] pessoas)
    {
        if (_cadastro.Select(DadosCadastrais).SequenceEqual(pessoas.Select(DadosCadastrais)))
        {
            return;
        }

        _cadastro = pessoas;
        Atuacao?.DefinirCadastro(pessoas);
        CarregarTodosSenadoresCommand.NotifyCanExecuteChanged();
        AtualizarContagens();
        FiltrarCadastro();
    }

    private static (int, string, string, string) DadosCadastrais(ParlamentarProposicoes pessoa) =>
        (pessoa.Id, pessoa.Nome, pessoa.Partido, pessoa.Uf);

    private void FiltrarCadastro()
    {
        var id = Selecionado?.Id;
        var recorte = _recorteAssinaturas;
        var busca = Busca.Trim();
        _parlamentares = _cadastro.Where(pessoa => new[] { pessoa.Nome, pessoa.Partido, pessoa.Uf }
            .Any(campo => Brasil.CompareInfo.IndexOf(campo, busca, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0))
            .ToArray();
        OnPropertyChanged(nameof(Parlamentares));
        var selecionado = _parlamentares.FirstOrDefault(pessoa => pessoa.Id == id);
        SelecionarParlamentar(selecionado, selecionado is null ? RecorteAssinaturas.Todas : recorte);
    }

    private IEnumerable<ProposicaoAssinada>? ProposicoesDe(int id) => Senado
        ? _importacoesSenado.GetValueOrDefault(id)?.Dados
        : _importacaoCamara?.Dados[id];

    private IEnumerable<ProposicaoAssinada> FiltrarTipo(IEnumerable<ProposicaoAssinada> materias) => SomentePl
        ? materias.Where(item => item.Proposicao.Tipo == "PL") : materias;

    private IEnumerable<ProposicaoAssinada> MateriasParaConsultar()
    {
        if (Selecionado is not { } pessoa || ProposicoesDe(pessoa.Id) is not { } dados)
        {
            return [];
        }

        return _recorteAssinaturas == RecorteAssinaturas.Todas ? FiltrarTipo(dados)
            : dados.Where(item => item.Proposicao.Tipo == "PL");
    }

    private void AtualizarContagens()
    {
        foreach (var pessoa in _cadastro)
        {
            pessoa.AtualizarContagens(ProposicoesDe(pessoa.Id), SomentePl);
        }
    }

    private void MostrarMaterias()
    {
        var id = Materia?.Proposicao.Id;
        var dados = MateriasParaConsultar();
        var recorte = _recorteAssinaturas switch
        {
            RecorteAssinaturas.Primeira => dados.Where(item => item.Ordem == 1),
            RecorteAssinaturas.Outras => dados.Where(item => item.Ordem > 1),
            _ => dados
        };
        _materias = new ObservableCollection<ProposicaoAssinada>(recorte.OrderByDescending(item => item.Proposicao.Apresentacao)
            .ThenBy(item => item.Proposicao.Identificacao, StringComparer.CurrentCulture));
        OnPropertyChanged(nameof(Materias));
        OnPropertyChanged(nameof(TituloMaterias));
        OnPropertyChanged(nameof(ResumoMaterias));
        OnPropertyChanged(nameof(EstadoMaterias));
        OnPropertyChanged(nameof(Referencia));
        CarregarTemasCommand.NotifyCanExecuteChanged();
        Materia = _materias.FirstOrDefault(item => item.Proposicao.Id == id);
    }

    private void Cancelar()
    {
        _consulta?.Cancel();
        _consulta = null;
        _cargaGeral = false;
        Ocupado = false;
        Mensagem = string.Empty;
    }

    internal void ConfigurarAtuacao(AtuacaoLegislativaViewModel atuacao)
    {
        Atuacao = atuacao;
        OnPropertyChanged(nameof(Atuacao));
    }

    public void Dispose()
    {
        Cancelar();
        Atuacao?.Dispose();
    }

    private static bool FalhaDeDados(Exception erro) =>
        erro is IOException or InvalidDataException or HttpRequestException or JsonException or UnauthorizedAccessException or OperationCanceledException;

    private enum RecorteAssinaturas
    {
        Todas,
        Primeira,
        Outras
    }
}

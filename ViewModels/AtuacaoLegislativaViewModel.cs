using System.Collections.ObjectModel;
using System.Globalization;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed partial class AtuacaoLegislativaViewModel : ObservableObject, IDisposable
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private readonly bool _senado;
    private readonly int _anoCivil;
    private readonly IAtuacaoCache _cache;
    private readonly ConsultaAtuacaoLegislativa _consulta;
    private readonly Func<int, int[], Action<string>, CancellationToken, Task<int[]?>> _prepararAssinaturas;
    private ParlamentarProposicoes[] _cadastro = [];
    private Dictionary<int, ProposicoesImportadas<DadosAtuacao>> _dados = [];
    private ILookup<int, RegistroAtuacao>? _registrosAnuais;
    private HashSet<int>? _cadastroCoberto;
    private IndicadorLegislativo _indicador;
    private RecorteLegislativo _recorte = TodosOsRegistros[0];
    private LinhaAtuacao? _selecionado;
    private string _busca = string.Empty;
    private string _mensagem = string.Empty;
    private int _ano;
    private int _geracao;
    private int _geracaoCarga;
    private bool _ativo;
    private bool _aberto;
    private bool _lido;
    private bool _carregando;
    private bool _carregandoTodos;

    internal AtuacaoLegislativaViewModel(bool senado, int anoCivil, IAtuacaoCache cache,
        ConsultaAtuacaoLegislativa consulta, Action<Uri> abrirEndereco,
        Func<int, int[], Action<string>, CancellationToken, Task<int[]?>> prepararAssinaturas)
    {
        _senado = senado;
        _anoCivil = anoCivil;
        _cache = cache;
        _consulta = consulta;
        _prepararAssinaturas = prepararAssinaturas;
        Indicadores = CriarIndicadores(senado);
        _indicador = Indicadores[0];
        AtualizarCommand = new(token => AtualizarAsync(false, token), () =>
            PodeAtualizar && (!Indicador.Individual || Selecionado is not null));
        CompletarCadastroCommand = new(token => AtualizarAsync(true, token), () => PodeAtualizar && Indicador.Individual);
        CarregarTodosIndicadoresCommand = new(CarregarTodosIndicadoresAsync, () => PodeAtualizar);
        CancelarCommand = new(Cancelar, () => Carregando);
        AbrirRegistroCommand = new(registro => abrirEndereco(registro.Fonte!), registro => registro.Fonte is not null);
        AbrirGuiaCommand = new(() => abrirEndereco(GuiaAssiduidadeSenado));
        SelecionarCommand = new(linha => Selecionado = linha);
    }

    public IReadOnlyList<IndicadorLegislativo> Indicadores { get; }
    public ObservableCollection<LinhaAtuacao> Linhas { get; } = [];
    public AsyncRelayCommand AtualizarCommand { get; }
    public AsyncRelayCommand CompletarCadastroCommand { get; }
    public AsyncRelayCommand CarregarTodosIndicadoresCommand { get; }
    public RelayCommand CancelarCommand { get; }
    public RelayCommand<RegistroAtuacao> AbrirRegistroCommand { get; }
    public RelayCommand<LinhaAtuacao> SelecionarCommand { get; }
    public RelayCommand AbrirGuiaCommand { get; }
    internal Task LeituraAtual { get; private set; } = Task.CompletedTask;

    public bool Aberto
    {
        get => _aberto;
        set
        {
            if (SetProperty(ref _aberto, value))
            {
                TrocarContexto();
            }
        }
    }

    public IndicadorLegislativo Indicador
    {
        get => _indicador;
        set
        {
            if (value is not null && SetProperty(ref _indicador, value))
            {
                _recorte = Recortes[0];
                TrocarContexto(conservarCarga: _carregandoTodos);
            }
        }
    }

    public IReadOnlyList<RecorteLegislativo> Recortes => Indicador.Id switch
    {
        IndicadorAtuacao.Comissoes => PapeisComissao,
        IndicadorAtuacao.Presenca => _senado ? ComparecimentoEmVotacoes : Frequencias,
        _ => TodosOsRegistros
    };

    public RecorteLegislativo Recorte
    {
        get => _recorte;
        set
        {
            if (value is not null && SetProperty(ref _recorte, value))
            {
                MostrarLinhas();
            }
        }
    }

    public LinhaAtuacao? Selecionado
    {
        get => _selecionado;
        set
        {
            if (SetProperty(ref _selecionado, value))
            {
                MostrarDetalhe();
                AtualizarCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string Busca
    {
        get => _busca;
        set
        {
            if (SetProperty(ref _busca, value))
            {
                MostrarLinhas();
            }
        }
    }

    public string Mensagem { get => _mensagem; private set => SetProperty(ref _mensagem, value); }
    public bool Carregando { get => _carregando; private set => SetProperty(ref _carregando, value); }
    public bool MostrarRecortes => Recortes.Count > 1;
    public bool MostrarFaltasDeputados => !_senado && Indicador.Id == IndicadorAtuacao.Presenca;
    public bool MostrarComparecimentoSenado => _senado && Indicador.Id == IndicadorAtuacao.Presenca;
    public bool MostrarGuia => _senado && Indicador.Id == IndicadorAtuacao.Presenca;
    public bool CargaIndividual => Indicador.Individual;
    public string RotuloAtualizar => Indicador.Individual ? "Atualizar selecionado" : "Atualizar indicador";
    public string TituloDetalhe => Selecionado switch
    {
        { Total: { } total } linha => string.Create(Brasil, $"{linha.Nome} · {total:N0} {Indicador.Unidade}"),
        { } linha => linha.Nome,
        _ => "Selecione um parlamentar"
    };
    public string AvisoDetalhe => Selecionado?.Aviso ?? string.Empty;
    public string Cobertura
    {
        get
        {
            var consultados = _cadastro.Count(pessoa => ConsultaDe(pessoa.Id)?.Dados.Disponivel == true);
            var parciais = _cadastro.Count(pessoa => ConsultaDe(pessoa.Id)?.Dados is { Disponivel: true, Aviso.Length: > 0 });
            return $"{consultados:N0}/{_cadastro.Length:N0} com dados consultados" +
                (parciais > 0 ? $" · {parciais:N0} com cobertura parcial" : string.Empty);
        }
    }

    public IReadOnlyList<RegistroAtuacao> Registros { get; private set; } = [];

    private bool PodeAtualizar => _ativo && Aberto && _lido && !Carregando &&
        _ano <= _anoCivil && _cadastro.Length > 0;

    internal void AlterarContexto(int ano, bool ativo)
    {
        if (_ano == ano && _ativo == ativo)
        {
            return;
        }

        _ano = ano;
        _ativo = ativo;
        TrocarContexto();
    }

    internal void DefinirCadastro(ParlamentarProposicoes[] cadastro)
    {
        _cadastro = cadastro;
        MostrarLinhas();
        NotificarComandos();
    }

    private void TrocarContexto(bool conservarCarga = false)
    {
        if (!conservarCarga)
        {
            _geracaoCarga++;
            Cancelar();
            _carregandoTodos = false;
            Carregando = false;
            Mensagem = _ano > _anoCivil ? "Indicadores indisponíveis para este ano-base." : string.Empty;
        }

        var geracao = ++_geracao;
        _dados = [];
        _registrosAnuais = null;
        _cadastroCoberto = null;
        _lido = false;
        OnPropertyChanged(nameof(Recortes));
        OnPropertyChanged(nameof(Recorte));
        OnPropertyChanged(nameof(MostrarRecortes));
        OnPropertyChanged(nameof(MostrarFaltasDeputados));
        OnPropertyChanged(nameof(MostrarComparecimentoSenado));
        OnPropertyChanged(nameof(MostrarGuia));
        OnPropertyChanged(nameof(CargaIndividual));
        OnPropertyChanged(nameof(RotuloAtualizar));
        MostrarLinhas();
        NotificarComandos();
        if (_ativo && Aberto && _ano <= _anoCivil)
        {
            LeituraAtual = LerCacheAsync(_ano, Indicador.Id, geracao);
        }
    }

    private void AplicarConsulta(int id, ProposicoesImportadas<DadosAtuacao> dados)
    {
        if (dados.Dados.Disponivel || !_dados.ContainsKey(id))
        {
            _dados[id] = dados;
            if (id == 0)
            {
                AtualizarIndice();
                MostrarLinhas();
            }
            else
            {
                var visivel = Linhas.FirstOrDefault(linha => linha.Id == id);
                if (visivel is not null)
                {
                    var selecionado = Selecionado?.Id == id;
                    var nova = CriarLinha(id, visivel.Nome, visivel.Partido, visivel.Uf);
                    Linhas[Linhas.IndexOf(visivel)] = nova;
                    if (selecionado)
                    {
                        Selecionado = nova;
                    }
                }

                OnPropertyChanged(nameof(Cobertura));
            }
        }
    }

    private void AtualizarIndice()
    {
        var geral = _dados.GetValueOrDefault(0)?.Dados;
        _registrosAnuais = geral?.Registros.ToLookup(item => item.Parlamentar);
        _cadastroCoberto = geral?.CadastroCoberto?.ToHashSet();
    }

    private void MostrarLinhas()
    {
        var id = Selecionado?.Id;
        var busca = Busca.Trim();
        Linhas.Clear();
        if (Aberto && _ativo)
        {
            foreach (var pessoa in _cadastro.Where(pessoa => new[] { pessoa.Nome, pessoa.Partido, pessoa.Uf }
                .Any(campo => Brasil.CompareInfo.IndexOf(campo, busca, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)))
            {
                Linhas.Add(CriarLinha(pessoa.Id, pessoa.Nome, pessoa.Partido, pessoa.Uf));
            }
        }

        Selecionado = Linhas.FirstOrDefault(linha => linha.Id == id);
        MostrarDetalhe();
        OnPropertyChanged(nameof(Cobertura));
    }

    private ProposicoesImportadas<DadosAtuacao>? ConsultaDe(int id) => Indicador.Individual ? _dados.GetValueOrDefault(id)
        : _cadastroCoberto?.Contains(id) == false ? null : _dados.GetValueOrDefault(0);

    private LinhaAtuacao CriarLinha(int id, string nome, string partido, string uf)
    {
        var dados = ConsultaDe(id);
        var registros = (Indicador.Individual ? dados?.Dados.Registros : _registrosAnuais?[id]) ?? [];
        var disponivel = dados?.Dados.Disponivel == true;
        var total = disponivel ? ContarRegistros(Filtrar(registros)) : (int?)null;
        var aviso = dados?.Dados.Aviso ?? (_cadastroCoberto?.Contains(id) == false
            ? "Sem consulta de assinaturas no recorte" : "Aguardando consulta");
        return new(id, nome, partido, uf, total, aviso, dados?.AtualizadoEm.ToLocalTime(),
            Faltas: disponivel && MostrarFaltasDeputados
                ? ContarRegistros(registros.Where(item => item.Papel is Ausencia or AusenciaJustificada or AusenciaNaoJustificada)) : null,
            PresenteSemVoto: disponivel && MostrarComparecimentoSenado
                ? ContarRegistros(registros.Where(item => item.Papel == PresenteSemVoto)) : null,
            NaoCompareceu: disponivel && MostrarComparecimentoSenado
                ? ContarRegistros(registros.Where(item => item.Papel == NaoCompareceu)) : null);
    }

    private IEnumerable<RegistroAtuacao> Filtrar(IEnumerable<RegistroAtuacao>? itens) =>
        (itens ?? []).Where(item => Recorte.Papel is null || item.Papel == Recorte.Papel ||
            (MostrarFaltasDeputados && Recorte.Papel == AusenciaNaoJustificada &&
             item.Papel == Ausencia && string.IsNullOrWhiteSpace(item.Descricao)));

    private static int ContarRegistros(IEnumerable<RegistroAtuacao> itens) =>
        itens.Select(item => item.Chave).Distinct().Count();

    private void MostrarDetalhe()
    {
        Registros = Selecionado is { Id: var id, Total: not null }
            ? Filtrar(Indicador.Individual ? _dados[id].Dados.Registros : _registrosAnuais?[id])
                .OrderByDescending(item => item.Data).ThenBy(item => item.Referencia).ToArray()
            : [];
        OnPropertyChanged(nameof(Registros));
        OnPropertyChanged(nameof(TituloDetalhe));
        OnPropertyChanged(nameof(AvisoDetalhe));
    }

    private void NotificarComandos()
    {
        AtualizarCommand.NotifyCanExecuteChanged();
        CompletarCadastroCommand.NotifyCanExecuteChanged();
        CarregarTodosIndicadoresCommand.NotifyCanExecuteChanged();
        CancelarCommand.NotifyCanExecuteChanged();
    }

    private void Cancelar()
    {
        AtualizarCommand.Cancel();
        CompletarCadastroCommand.Cancel();
        CarregarTodosIndicadoresCommand.Cancel();
    }

    public void Dispose()
    {
        _geracao++;
        _geracaoCarga++;
        AtualizarCommand.Dispose();
        CompletarCadastroCommand.Dispose();
        CarregarTodosIndicadoresCommand.Dispose();
    }
}

public sealed record LinhaAtuacao(int Id, string Nome, string Partido, string Uf, int? Total, string Aviso,
    DateTimeOffset? AtualizadoEm, int? Faltas, int? PresenteSemVoto, int? NaoCompareceu);

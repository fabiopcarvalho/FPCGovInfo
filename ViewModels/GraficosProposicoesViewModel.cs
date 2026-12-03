using System.Globalization;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed class GraficosProposicoesViewModel : ObservableObject
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private readonly AnaliseProposicoes _analise;
    private readonly CartaoTemaProposicao[] _cartoes;
    private CartaoTemaProposicao? _grupo;
    private TemaDoGrafico[] _temas = [];
    private TemaDoGrafico? _tema;
    private ResultadoParticipacao _resultado = new([], 0, 0, 0);
    private TotalParticipacaoParlamentar? _participante;
    private int _formato;
    private bool _somentePl;

    public GraficosProposicoesViewModel(AnaliseProposicoes analise, Action<Uri> abrirFicha, bool somentePl = false)
    {
        _analise = analise;
        _somentePl = somentePl;
        _cartoes = analise.Grupos.Select(grupo => new CartaoTemaProposicao(grupo)).ToArray();
        SelecionarGrupoCommand = new RelayCommand<CartaoTemaProposicao>(SelecionarGrupo, grupo => grupo.Temas.Count > 0);
        TodosOsTemasCommand = new RelayCommand(() => SelecionarGrupo(null));
        AbrirParticipanteCommand = new RelayCommand<TotalParticipacaoParlamentar>(AbrirParticipante);
        VoltarCommand = new RelayCommand(() => MostrarParticipante(null), () => MostraDetalhe);
        AbrirFichaCommand = new RelayCommand<ProposicaoAssinada>(item => abrirFicha(item.Proposicao.Ficha));
        SelecionarGrupo(null);
    }

    public string Titulo => _analise.Senado ? "Proposições dos senadores" : "Proposições dos deputados";
    public string Subtitulo => string.Create(Brasil, $"Ano-base {_analise.Ano} · Participações por tema");
    public IReadOnlyList<CartaoTemaProposicao> TemasNoTopo => [_cartoes[0], _cartoes[1], _cartoes[2]];
    public IReadOnlyList<CartaoTemaProposicao> TemasAEsquerda => [_cartoes[3], _cartoes[4], _cartoes[6]];
    public IReadOnlyList<CartaoTemaProposicao> TemasADireita => [_cartoes[5], _cartoes[7], _cartoes[8]];
    public IReadOnlyList<TemaDoGrafico> Temas => _temas;
    public string TituloRecorte => TemaAtual?.NomeOficial ?? _grupo?.Nome ?? "Todos os temas";
    public ResultadoParticipacao Resultado => _resultado;
    public IEnumerable<TotalParticipacaoParlamentar> Barras => _resultado.Linhas.Take(10);
    private int PassoBarras => _resultado.Linhas.Count == 0 ? 1
        : (int)Math.Ceiling(_resultado.Linhas[0].Participacoes / 5d);
    public int TetoBarras => 5 * PassoBarras;
    public IEnumerable<int> MarcasBarras => Enumerable.Range(1, 5).Select(posicao => posicao * PassoBarras);
    public TotalParticipacaoParlamentar? Participante => _participante;
    public bool MostraDetalhe => Participante is not null;
    public bool MostraResumo => !MostraDetalhe;
    public IReadOnlyList<ProposicaoAssinada> MateriasDoParticipante { get; private set; } = [];
    public string ResumoDetalhe => $"{TituloRecorte} · {Quantidade(MateriasDoParticipante.Count, "proposição", "proposições")}";
    public bool TemParticipantes => _resultado.Total > 0;
    public bool MostraPizza => _formato == 0 && TemParticipantes;
    public bool MostraBarras => _formato == 1 && TemParticipantes;
    public bool MostraTabela => _formato == 2 && TemParticipantes;

    public string Resumo => $"{Quantidade(_resultado.Linhas.Count, "participante", "participantes")} · " +
        Quantidade(_resultado.Total, "participação", "participações");
    public string Cobertura => string.Create(Brasil,
        $"{_analise.ParlamentaresComConsulta:N0}/{_analise.ParlamentaresCadastrados:N0} com consulta no cadastro · ") +
        Quantidade(_resultado.MateriasSemTema, "matéria", "matérias") + " sem tema publicado" +
        (_analise.Senado
            ? $" · {Quantidade(_resultado.MateriasPendentes, "matéria", "matérias")} com tema pendente"
            : _analise.MateriasSemCorrespondencia > 0
                ? string.Create(Brasil, $" · {_analise.MateriasSemCorrespondencia:N0} IDs ausentes do CSV") : string.Empty);

    public string Situacao => TemParticipantes ? string.Empty : _analise.ParlamentaresComConsulta > 0
        ? "Nenhuma participação encontrada neste recorte."
        : "Carregue as proposições desta Casa na janela principal e reabra os gráficos.";

    public string NotaFormato => _formato switch
    {
        0 => "Clique em um nome da legenda. A fatia Demais reúne os outros participantes.",
        1 => "Clique em um nome ou barra. A tabela mostra a lista completa.",
        _ => "Clique no nome de um parlamentar para ver as matérias."
    };

    public RelayCommand<CartaoTemaProposicao> SelecionarGrupoCommand { get; }
    public RelayCommand TodosOsTemasCommand { get; }
    public RelayCommand<TotalParticipacaoParlamentar> AbrirParticipanteCommand { get; }
    public RelayCommand VoltarCommand { get; }
    public RelayCommand<ProposicaoAssinada> AbrirFichaCommand { get; }

    public TemaDoGrafico? TemaAtual
    {
        get => _tema;
        set
        {
            if (MostraResumo && value is not null && SetProperty(ref _tema, value))
            {
                Recalcular();
            }
        }
    }

    public bool SomentePl
    {
        get => _somentePl;
        set
        {
            if (MostraResumo && SetProperty(ref _somentePl, value))
            {
                Recalcular();
            }
        }
    }

    public int Formato
    {
        get => _formato;
        set
        {
            if (MostraResumo && value is >= 0 and <= 2 && SetProperty(ref _formato, value))
            {
                NotificarFormato();
            }
        }
    }

    private void SelecionarGrupo(CartaoTemaProposicao? grupo)
    {
        if (MostraDetalhe)
        {
            return;
        }

        _grupo = grupo;
        foreach (var cartao in _cartoes)
        {
            cartao.Selecionado = cartao == grupo;
        }

        var nome = grupo is null ? "Todos os temas" : "Todos deste grupo";
        var temas = grupo?.Temas ?? _analise.TemasOficiais;
        _temas = [new TemaDoGrafico(nome, null), .. temas.Select(tema => new TemaDoGrafico(tema, tema))];
        _tema = _temas[0];
        OnPropertyChanged(nameof(Temas));
        OnPropertyChanged(nameof(TemaAtual));
        Recalcular();
    }

    private void Recalcular()
    {
        _resultado = _analise.Consultar(_grupo?.Id, TemaAtual?.NomeOficial, SomentePl);
        OnPropertyChanged(nameof(Resultado));
        OnPropertyChanged(nameof(Barras));
        OnPropertyChanged(nameof(TetoBarras));
        OnPropertyChanged(nameof(MarcasBarras));
        OnPropertyChanged(nameof(TituloRecorte));
        OnPropertyChanged(nameof(Resumo));
        OnPropertyChanged(nameof(Cobertura));
        OnPropertyChanged(nameof(Situacao));
        NotificarFormato();
    }

    private void AbrirParticipante(TotalParticipacaoParlamentar participante)
    {
        if (MostraResumo && _resultado.Linhas.Contains(participante))
        {
            MostrarParticipante(participante);
        }
    }

    private void MostrarParticipante(TotalParticipacaoParlamentar? participante)
    {
        MateriasDoParticipante = participante?.Materias.OrderByDescending(item => item.Proposicao.Apresentacao)
            .ThenBy(item => item.Proposicao.Identificacao, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Proposicao.Id).ToArray() ?? [];
        _participante = participante;
        OnPropertyChanged(nameof(Participante));
        OnPropertyChanged(nameof(MateriasDoParticipante));
        OnPropertyChanged(nameof(ResumoDetalhe));
        OnPropertyChanged(nameof(MostraDetalhe));
        OnPropertyChanged(nameof(MostraResumo));
        VoltarCommand.NotifyCanExecuteChanged();
    }

    private void NotificarFormato()
    {
        OnPropertyChanged(nameof(MostraPizza));
        OnPropertyChanged(nameof(MostraBarras));
        OnPropertyChanged(nameof(MostraTabela));
        OnPropertyChanged(nameof(NotaFormato));
    }

    private static string Quantidade(int numero, string singular, string plural) =>
        string.Create(Brasil, $"{numero:N0} {(numero == 1 ? singular : plural)}");
}

public sealed record TemaDoGrafico(string Nome, string? NomeOficial);

public sealed class CartaoTemaProposicao(GrupoTematico grupo) : ObservableObject
{
    private bool _selecionado;
    public int Id => grupo.Id;
    public string Nome => grupo.Nome;
    public IReadOnlyList<string> Temas => grupo.Temas;
    public bool Selecionado
    {
        get => _selecionado;
        internal set => SetProperty(ref _selecionado, value);
    }
}

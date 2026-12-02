using System.Globalization;

using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed class ChartsWindowViewModel : ObservableObject
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private readonly AnaliseDespesas _analise;
    private TipoGraficoDespesas _tipo;
    private int _ano;
    private int _mes;
    private string _partido = string.Empty;
    private CategoriaGraficoDespesas _categoria = CategoriaGraficoDespesas.Todas;
    private AgrupamentoGraficoDespesas _agrupamento;
    private bool _menoresPrimeiro;
    private bool _mediaPorDeputado = true;
    private bool _fatiasPorCategoria;
    private string? _limiteManual;
    private bool _limiteInvalido;
    private MetricaMapaDespesas _metricaMapa;
    private EscalaMapaDespesas _escalaMapa;
    private int _topMapa = 10;
    private string? _areaSelecionada;
    private ResultadoGraficoDespesas _resultado;

    public ChartsWindowViewModel(AnaliseDespesas analise, Action<DetalhamentoDespesas>? abrirDetalhes = null, int? anoBase = null)
        : this(analise, anoBase, "Despesas carregadas · Partido conforme o cadastro atual", string.Empty,
            abrirDetalhes is null ? null : (linha, recorte) => abrirDetalhes(analise.Detalhar(linha.Nome, recorte)))
    {
    }

    public ChartsWindowViewModel(AnaliseDespesasSenado analise, Action<DetalhamentoDespesasSenado> abrirDetalhes)
        : this(analise.Graficos, analise.Ano, analise.Fonte, analise.Cobertura,
            (linha, recorte) => abrirDetalhes(analise.Detalhar(linha.Nome, recorte)))
    {
    }

    private ChartsWindowViewModel(AnaliseDespesas analise, int? anoBase, string fonte, string cobertura,
        Action<LinhaGraficoDespesas, RecorteDetalhamentoDespesas>? abrirDetalhes)
    {
        _analise = analise ?? throw new ArgumentNullException(nameof(analise));
        Fonte = fonte;
        Cobertura = cobertura;
        var anos = anoBase is { } exercicio ? [exercicio] : analise.Anos;
        Anos = anos.Count > 0
            ? anos.Select(ano => new Opcao<int>(ano.ToString(Brasil), ano)).ToArray()
            : [new Opcao<int>("Sem dados", 0)];
        Partidos = [new("Todos os partidos", string.Empty), .. analise.Partidos.Select(nome => new Opcao<string>(nome, nome))];
        Categorias = analise.Senado
            ? [CategoriaGraficoDespesas.Todas, .. analise.Categorias]
            : [CategoriaGraficoDespesas.Todas, CategoriaGraficoDespesas.GrupoViagens, .. analise.Categorias];
        Agrupamentos = [new("Partido", AgrupamentoGraficoDespesas.Partido), new(analise.Parlamentar, AgrupamentoGraficoDespesas.Deputado)];
        _ano = Anos[0].Valor;
        LimparFiltrosCommand = new RelayCommand(LimparFiltros);
        LimparAreaMapaCommand = new RelayCommand(() => AreaSelecionada = null);
        VerDespesasCommand = new RelayCommand<LinhaGraficoDespesas>(linha =>
        {
            if (abrirDetalhes is not null && linha.Recorte is { } recorte)
            {
                abrirDetalhes(linha, recorte);
            }
        }, linha => abrirDetalhes is not null && linha.Recorte is not null);
        UsarSugestaoCommand = new RelayCommand(UsarSugestao, () => _limiteManual is not null);
        PaginaAnteriorCommand = new RelayCommand(() => Atualizar(Resultado.PaginaGrafico - 1), () => Resultado.PaginaGrafico > 0);
        ProximaPaginaCommand = new RelayCommand(() => Atualizar(Resultado.PaginaGrafico + 1),
            () => Resultado.PaginaGrafico + 1 < Resultado.TotalPaginasGrafico);
        _resultado = GerarResultado(0);
    }

    public IReadOnlyList<Opcao<TipoGraficoDespesas>> Graficos { get; } =
    [
        new("Ranking", TipoGraficoDespesas.Ranking),
        new("Composição em pizza", TipoGraficoDespesas.Composicao),
        new("Evolução mensal", TipoGraficoDespesas.Mensal),
        new("Limite mensal", TipoGraficoDespesas.AcimaDoLimite),
        new("Mapa do Brasil", TipoGraficoDespesas.Mapa)
    ];

    public IReadOnlyList<Opcao<MetricaMapaDespesas>> MetricasMapa { get; } =
    [new("Total no período", MetricaMapaDespesas.Total), new("Média mensal", MetricaMapaDespesas.MediaMensal), new("Top gastos", MetricaMapaDespesas.Top)];

    public IReadOnlyList<Opcao<EscalaMapaDespesas>> EscalasMapa { get; } =
    [new("Estado (UF)", EscalaMapaDespesas.Uf), new("Região", EscalaMapaDespesas.Regiao)];

    public IReadOnlyList<Opcao<AgrupamentoGraficoDespesas>> Agrupamentos { get; }

    public string Titulo => _analise.Senado ? "Análise de despesas · Senadores" : "Análise de despesas";
    public string Fonte { get; }
    public string Cobertura { get; }
    public bool MostraCobertura => Cobertura.Length > 0;
    public string RotuloMedia => _analise.RotuloMedia;
    public string AjudaMedia => _analise.Senado
        ? "Divide o total do recorte pelo tamanho da bancada no cadastro do ano-base."
        : "Divide o total do recorte pelo tamanho da bancada no cadastro atual.";

    public IReadOnlyList<Opcao<int>> Anos { get; }

    public IReadOnlyList<Opcao<int>> Meses { get; } =
    [
        new("Todos os meses", 0),
        .. Enumerable.Range(1, 12).Select(mes => new Opcao<int>(
            Brasil.TextInfo.ToTitleCase(Brasil.DateTimeFormat.GetMonthName(mes)), mes))
    ];

    public IReadOnlyList<Opcao<string>> Partidos { get; }

    public IReadOnlyList<CategoriaGraficoDespesas> Categorias { get; }

    public RelayCommand LimparFiltrosCommand { get; }
    public RelayCommand LimparAreaMapaCommand { get; }
    public RelayCommand<LinhaGraficoDespesas> VerDespesasCommand { get; }
    public RelayCommand UsarSugestaoCommand { get; }
    public RelayCommand PaginaAnteriorCommand { get; }
    public RelayCommand ProximaPaginaCommand { get; }

    public TipoGraficoDespesas Tipo
    {
        get => _tipo;
        set
        {
            var eraLimiteMensal = MostraLimiteMensal;
            if (SetProperty(ref _tipo, value))
            {
                if (eraLimiteMensal != MostraLimiteMensal)
                {
                    _limiteManual = null;
                }

                NotificarControlesDaVisao();
                Atualizar();
            }
        }
    }

    public AgrupamentoGraficoDespesas Agrupamento
    {
        get => _agrupamento;
        set
        {
            if (SetProperty(ref _agrupamento, value))
            {
                _limiteManual = null;
                NotificarControlesDaVisao();
                Atualizar();
            }
        }
    }

    public int Ano { get => _ano; set => AtualizarFiltro(ref _ano, value); }

    public int Mes { get => _mes; set => AtualizarFiltro(ref _mes, value); }

    public string Partido { get => _partido; set => AtualizarFiltro(ref _partido, value ?? string.Empty); }

    public CategoriaGraficoDespesas Categoria
    {
        get => _categoria;
        set
        {
            if (SetProperty(ref _categoria, value ?? CategoriaGraficoDespesas.Todas))
            {
                OnPropertyChanged(nameof(AjudaCategoria));
                Atualizar();
            }
        }
    }

    public string AjudaCategoria => _analise.Senado && Categoria.Rubrica is { } rubrica &&
        rubrica.StartsWith("LOCOMOÇÃO, HOSPEDAGEM", StringComparison.Ordinal)
        ? $"{Categoria.Nome}. A rubrica oficial soma todos esses tipos de despesa."
        : Categoria.Nome;

    public bool MenoresPrimeiro { get => _menoresPrimeiro; set => AtualizarFiltro(ref _menoresPrimeiro, value); }

    public bool MediaPorDeputado { get => _mediaPorDeputado; set => AtualizarFiltro(ref _mediaPorDeputado, value); }

    public bool FatiasPorCategoria { get => _fatiasPorCategoria; set => AtualizarFiltro(ref _fatiasPorCategoria, value); }

    public string Limite
    {
        get => _limiteManual ?? (Resultado.CorteSugerido is > 0 and var sugestao ? sugestao.ToString("N2", Brasil) : string.Empty);
        set
        {
            var texto = value ?? string.Empty;
            if (!string.Equals(texto, Limite, StringComparison.Ordinal))
            {
                _limiteManual = texto;
                Atualizar();
            }
        }
    }

    public bool MostraOrdem => Tipo == TipoGraficoDespesas.Ranking;
    public bool MostraMedia => MostraOrdem && Agrupamento == AgrupamentoGraficoDespesas.Partido;
    public bool MostraFatiasPorCategoria => Tipo == TipoGraficoDespesas.Composicao;
    private bool MostraLimiteMensal => Tipo == TipoGraficoDespesas.AcimaDoLimite;
    public bool MapaAtivo => Tipo == TipoGraficoDespesas.Mapa;
    public bool MostraFiltrosGrafico => !MapaAtivo;
    public bool MostraTopMapa => MapaAtivo && MetricaMapa == MetricaMapaDespesas.Top;
    public bool MostraEscalaMapa => MapaAtivo && !MostraTopMapa;

    public MetricaMapaDespesas MetricaMapa
    {
        get => _metricaMapa;
        set
        {
            if (SetProperty(ref _metricaMapa, value))
            {
                NotificarControlesMapa();
                Atualizar();
            }
        }
    }

    public EscalaMapaDespesas EscalaMapa { get => _escalaMapa; set => AtualizarFiltro(ref _escalaMapa, value); }

    public int TopMapa
    {
        get => _topMapa;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            AtualizarFiltro(ref _topMapa, value);
        }
    }

    public string? AreaSelecionada
    {
        get => _areaSelecionada;
        set
        {
            if (SetProperty(ref _areaSelecionada, value))
            {
                NotificarSelecaoMapa();
            }
        }
    }

    public AreaMapaDespesas? AreaEmFoco => Resultado.Mapa?.Areas.FirstOrDefault(area => area.Chave == AreaSelecionada);
    public bool TemAreaEmFoco => AreaEmFoco is not null;
    public IReadOnlyList<LinhaGraficoDespesas> LinhasVisiveis => AreaSelecionada is null
        ? Resultado.Linhas : Resultado.Linhas.Where(linha => linha.AreaMapa == AreaSelecionada).ToArray();

    public string RotuloLimite => MostraLimiteMensal
        ? (_limiteManual is null ? "Corte sugerido por mês (R$)" : "Valor a superar no mês (R$)")
        : (_limiteManual is null && MostraOrdem && MenoresPrimeiro ? "Máximo sugerido no período (R$)" : "Valor mínimo no período (R$)");

    public string ResumoCorte
    {
        get
        {
            if (_limiteInvalido)
            {
                return "Informe um valor em reais, como 1.000,00. Digite 0 para mostrar todos.";
            }

            var modo = _limiteManual is null ? "Sugerido" : "Manual";
            var grupos = Agrupamento == AgrupamentoGraficoDespesas.Deputado ? _analise.Parlamentares.ToLowerInvariant() : "partidos";
            var resumo = string.Create(Brasil, $"{modo} · {Resultado.GruposSelecionados:N0} de {Resultado.TotalGrupos:N0} {grupos} com registros");
            if (Resultado.CorteSugerido is <= 0 and var corte)
            {
                resumo += string.Create(Brasil, $" · Corte de {corte:C2}");
            }

            if (Resultado.EmpateNoCorte)
            {
                resumo += " · Empate no corte, com até 10 grupos no automático";
            }

            return resumo + " · Digite 0 para mostrar todos";
        }
    }

    public bool MostraPaginacao => Resultado.TotalPaginasGrafico > 1;

    public string ResumoPagina => string.Create(Brasil, $"Página {Resultado.PaginaGrafico + 1:N0} de {Resultado.TotalPaginasGrafico:N0}");

    public ResultadoGraficoDespesas Resultado
    {
        get => _resultado;
        private set => SetProperty(ref _resultado, value);
    }

    private void AtualizarFiltro<T>(ref T campo, T valor, [System.Runtime.CompilerServices.CallerMemberName] string? propriedade = null)
    {
        if (SetProperty(ref campo, valor, propriedade))
        {
            Atualizar();
        }
    }

    private void Atualizar(int pagina = 0)
    {
        Resultado = GerarResultado(pagina);
        SetProperty(ref _areaSelecionada, null, nameof(AreaSelecionada));
        NotificarSelecaoMapa();
        OnPropertyChanged(nameof(Limite));
        OnPropertyChanged(nameof(RotuloLimite));
        OnPropertyChanged(nameof(ResumoCorte));
        OnPropertyChanged(nameof(MostraPaginacao));
        OnPropertyChanged(nameof(ResumoPagina));
        UsarSugestaoCommand.NotifyCanExecuteChanged();
        PaginaAnteriorCommand.NotifyCanExecuteChanged();
        ProximaPaginaCommand.NotifyCanExecuteChanged();
    }

    private ResultadoGraficoDespesas GerarResultado(int pagina)
    {
        if (MapaAtivo)
        {
            return _analise.Executar(new ConsultaGraficoDespesas(Tipo, Ano, Mes, Partido, Categoria,
                Mapa: new OpcoesMapaDespesas(MetricaMapa, EscalaMapa, TopMapa)));
        }

        decimal? limite = null;
        _limiteInvalido = false;
        if (_limiteManual is not null)
        {
            if (!decimal.TryParse(_limiteManual, NumberStyles.Number, Brasil, out var valor) || valor < 0)
            {
                _limiteInvalido = true;
                return new ResultadoGraficoDespesas(Tipo, [], [], string.Empty, string.Empty);
            }

            limite = valor;
        }

        return _analise.Executar(new ConsultaGraficoDespesas(
            Tipo, Ano, Mes, Partido, Categoria, Agrupamento, MenoresPrimeiro, FatiasPorCategoria, limite, MediaPorDeputado, pagina));
    }

    private void NotificarControlesDaVisao()
    {
        OnPropertyChanged(nameof(MostraOrdem));
        OnPropertyChanged(nameof(MostraMedia));
        OnPropertyChanged(nameof(MostraFatiasPorCategoria));
        NotificarControlesMapa();
    }

    private void NotificarControlesMapa()
    {
        OnPropertyChanged(nameof(MapaAtivo));
        OnPropertyChanged(nameof(MostraFiltrosGrafico));
        OnPropertyChanged(nameof(MostraTopMapa));
        OnPropertyChanged(nameof(MostraEscalaMapa));
    }

    private void NotificarSelecaoMapa()
    {
        OnPropertyChanged(nameof(AreaEmFoco));
        OnPropertyChanged(nameof(TemAreaEmFoco));
        OnPropertyChanged(nameof(LinhasVisiveis));
    }

    private void UsarSugestao()
    {
        _limiteManual = null;
        Atualizar();
    }

    private void LimparFiltros()
    {
        SetProperty(ref _ano, Anos[0].Valor, nameof(Ano));
        SetProperty(ref _mes, 0, nameof(Mes));
        SetProperty(ref _partido, string.Empty, nameof(Partido));
        SetProperty(ref _categoria, CategoriaGraficoDespesas.Todas, nameof(Categoria));
        OnPropertyChanged(nameof(AjudaCategoria));
        SetProperty(ref _agrupamento, AgrupamentoGraficoDespesas.Partido, nameof(Agrupamento));
        SetProperty(ref _menoresPrimeiro, false, nameof(MenoresPrimeiro));
        SetProperty(ref _mediaPorDeputado, true, nameof(MediaPorDeputado));
        SetProperty(ref _fatiasPorCategoria, false, nameof(FatiasPorCategoria));
        SetProperty(ref _metricaMapa, MetricaMapaDespesas.Total, nameof(MetricaMapa));
        SetProperty(ref _escalaMapa, EscalaMapaDespesas.Uf, nameof(EscalaMapa));
        SetProperty(ref _topMapa, 10, nameof(TopMapa));
        NotificarControlesDaVisao();
        UsarSugestao();
    }

    public sealed record Opcao<T>(string Nome, T Valor);
}

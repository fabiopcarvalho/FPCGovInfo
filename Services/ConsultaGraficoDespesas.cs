namespace FPCGovInfo.Services;

public enum TipoGraficoDespesas
{
    Ranking,
    Composicao,
    Mensal,
    AcimaDoLimite,
    Mapa
}

public enum AgrupamentoGraficoDespesas
{
    Partido,
    Deputado
}

public sealed record CategoriaGraficoDespesas(string Nome, string? Rubrica = null, bool Viagens = false)
{
    public static CategoriaGraficoDespesas Todas { get; } = new("Todas as categorias");
    public static CategoriaGraficoDespesas GrupoViagens { get; } = new("Viagens · passagens e hospedagem", Viagens: true);

    public bool Aceita(string rubrica)
    {
        return Viagens
            ? rubrica.StartsWith("PASSAG", StringComparison.Ordinal) || rubrica.StartsWith("HOSPEDAGEM", StringComparison.Ordinal)
            : Rubrica is null || string.Equals(rubrica, Rubrica, StringComparison.Ordinal);
    }
}

public sealed record ConsultaGraficoDespesas(
    TipoGraficoDespesas Tipo,
    int Ano,
    int Mes,
    string Partido,
    CategoriaGraficoDespesas Categoria,
    AgrupamentoGraficoDespesas Agrupamento = AgrupamentoGraficoDespesas.Partido,
    bool MenoresPrimeiro = false,
    bool FatiasPorCategoria = false,
    decimal? Limite = null,
    bool MediaPorDeputado = true,
    int PaginaGrafico = 0,
    OpcoesMapaDespesas? Mapa = null);

public sealed record LinhaGraficoDespesas(
    string Nome, string Detalhe, int Registros, decimal Total, decimal? MediaPorDeputado = null)
{
    public decimal ValorExibido => MediaMensalMapa ?? MediaPorDeputado ?? Total;

    public RecorteDetalhamentoDespesas? Recorte { get; init; }
    public string? AreaMapa { get; init; }
    public decimal? MediaMensalMapa { get; init; }
}

public sealed record PontoGraficoDespesas(string Nome, decimal Valor, string? Serie = null);

public sealed record ResultadoGraficoDespesas(
    TipoGraficoDespesas Tipo,
    IReadOnlyList<LinhaGraficoDespesas> Linhas,
    IReadOnlyList<PontoGraficoDespesas> Pontos,
    string Legenda,
    string MensagemVazia = "Nenhum registro para os filtros selecionados.",
    string RotuloValor = "Total líquido")
{
    public IReadOnlyList<string>? MesesEixo { get; init; }

    public string? RotuloSerie { get; init; }

    public int TotalGrupos { get; init; }

    public int GruposSelecionados { get; init; }

    public decimal? CorteSugerido { get; init; }

    public bool EmpateNoCorte { get; init; }

    public int PaginaGrafico { get; init; }

    public int TotalPaginasGrafico { get; init; }
    public ResultadoMapaDespesas? Mapa { get; init; }
}

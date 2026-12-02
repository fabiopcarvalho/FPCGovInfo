namespace FPCGovInfo.Models;

public static class CotaBaseCeap
{
    public static DateOnly Vigencia { get; } = new(2026, 2, 20);

    public const decimal LimiteMensalCombustiveis = 9_392.00m;

    public static IReadOnlyList<CotaCeapUf> Valores { get; } = Array.AsReadOnly<CotaCeapUf>(
    [
        new("AC", 57_359.87m),
        new("AL", 53_164.36m),
        new("AM", 56_151.46m),
        new("AP", 55_929.26m),
        new("BA", 50_965.29m),
        new("CE", 54_879.34m),
        new("DF", 41_612.55m),
        new("ES", 49_160.15m),
        new("GO", 46_979.73m),
        new("MA", 54_537.99m),
        new("MG", 47_645.91m),
        new("MS", 52_707.93m),
        new("MT", 51_439.83m),
        new("PA", 54_624.17m),
        new("PB", 54_402.48m),
        new("PE", 53_997.81m),
        new("PI", 53_195.84m),
        new("PR", 50_807.19m),
        new("RJ", 47_267.41m),
        new("RN", 55_198.09m),
        new("RO", 56_267.90m),
        new("RR", 58_474.70m),
        new("RS", 53_086.78m),
        new("SC", 51_951.42m),
        new("SE", 52_248.86m),
        new("SP", 48_727.46m),
        new("TO", 51_525.80m)
    ]);

    private static readonly Dictionary<string, decimal> PorUf =
        Valores.ToDictionary(cota => cota.Uf, cota => cota.Valor, StringComparer.OrdinalIgnoreCase);

    public static decimal? ObterValor(string? uf) =>
        uf is not null && PorUf.TryGetValue(uf.Trim(), out var valor) ? valor : null;
}

public sealed record CotaCeapUf(string Uf, decimal Valor);

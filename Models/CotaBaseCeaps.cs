namespace FPCGovInfo.Models;

public static class CotaBaseCeaps
{
    public static DateOnly Vigencia { get; } = new(2025, 3, 1);

    private static readonly Dictionary<string, decimal> PorUf = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AC"] = 50_426.26m,
        ["AL"] = 46_737.90m,
        ["AM"] = 52_798.82m,
        ["AP"] = 51_103.82m,
        ["BA"] = 44_804.65m,
        ["CE"] = 48_245.57m,
        ["DF"] = 36_582.46m,
        ["ES"] = 43_217.71m,
        ["GO"] = 41_300.86m,
        ["MA"] = 47_945.49m,
        ["MG"] = 41_886.51m,
        ["MS"] = 46_336.64m,
        ["MT"] = 45_221.83m,
        ["PA"] = 48_207.30m,
        ["PB"] = 47_826.36m,
        ["PE"] = 47_470.60m,
        ["PI"] = 46_765.57m,
        ["PR"] = 44_665.66m,
        ["RJ"] = 41_553.77m,
        ["RN"] = 48_525.79m,
        ["RO"] = 49_466.29m,
        ["RR"] = 51_406.33m,
        ["RS"] = 46_669.70m,
        ["SC"] = 45_671.58m,
        ["SE"] = 49_898.53m,
        ["SP"] = 42_837.33m,
        ["TO"] = 45_297.41m
    };

    public static decimal? ObterValor(string? uf) =>
        uf is not null && PorUf.TryGetValue(uf.Trim(), out var valor) ? valor : null;
}

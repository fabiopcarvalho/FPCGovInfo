namespace FPCGovInfo.Models;

public sealed record UnidadeFederativa(string CodigoIbge, string Sigla, string Nome, string Regiao);

public static class GeografiaBrasil
{
    public static IReadOnlyList<UnidadeFederativa> Unidades { get; } = Array.AsReadOnly<UnidadeFederativa>([
        new("11", "RO", "Rondônia", "Norte"), new("12", "AC", "Acre", "Norte"), new("13", "AM", "Amazonas", "Norte"),
        new("14", "RR", "Roraima", "Norte"), new("15", "PA", "Pará", "Norte"), new("16", "AP", "Amapá", "Norte"),
        new("17", "TO", "Tocantins", "Norte"), new("21", "MA", "Maranhão", "Nordeste"), new("22", "PI", "Piauí", "Nordeste"),
        new("23", "CE", "Ceará", "Nordeste"), new("24", "RN", "Rio Grande do Norte", "Nordeste"), new("25", "PB", "Paraíba", "Nordeste"),
        new("26", "PE", "Pernambuco", "Nordeste"), new("27", "AL", "Alagoas", "Nordeste"), new("28", "SE", "Sergipe", "Nordeste"),
        new("29", "BA", "Bahia", "Nordeste"), new("31", "MG", "Minas Gerais", "Sudeste"), new("32", "ES", "Espírito Santo", "Sudeste"),
        new("33", "RJ", "Rio de Janeiro", "Sudeste"), new("35", "SP", "São Paulo", "Sudeste"), new("41", "PR", "Paraná", "Sul"),
        new("42", "SC", "Santa Catarina", "Sul"), new("43", "RS", "Rio Grande do Sul", "Sul"), new("50", "MS", "Mato Grosso do Sul", "Centro-Oeste"),
        new("51", "MT", "Mato Grosso", "Centro-Oeste"), new("52", "GO", "Goiás", "Centro-Oeste"), new("53", "DF", "Distrito Federal", "Centro-Oeste")
    ]);

    private static readonly Dictionary<string, UnidadeFederativa> PorSigla = Unidades.ToDictionary(uf => uf.Sigla, StringComparer.OrdinalIgnoreCase);

    public static UnidadeFederativa? Buscar(string? sigla) => PorSigla.GetValueOrDefault(sigla?.Trim() ?? string.Empty);
}

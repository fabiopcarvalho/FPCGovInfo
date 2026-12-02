namespace FPCGovInfo.Services;

public enum MetricaMapaDespesas { Total, MediaMensal, Top }

public enum EscalaMapaDespesas { Uf, Regiao }

public sealed record OpcoesMapaDespesas(
    MetricaMapaDespesas Metrica = MetricaMapaDespesas.Total,
    EscalaMapaDespesas Escala = EscalaMapaDespesas.Uf,
    int Top = 10);

public sealed record AreaMapaDespesas(string Chave, string Nome, decimal Valor, int Parlamentares, int Registros, int Meses);

public sealed record ResultadoMapaDespesas(
    MetricaMapaDespesas Metrica, EscalaMapaDespesas Escala, IReadOnlyList<AreaMapaDespesas> Areas, string Resumo)
{
    public bool MostraMarcadores => Metrica == MetricaMapaDespesas.Top;
    public bool TemEscala => !MostraMarcadores;
    public decimal MaximoPositivo => Areas.Select(area => area.Valor).DefaultIfEmpty().Max();
    public bool TemPositivos => TemEscala && MaximoPositivo > 0;
}

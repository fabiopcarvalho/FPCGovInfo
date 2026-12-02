using System.Text.Json.Serialization;

namespace FPCGovInfo.Models;

public sealed class Despesa
{
    public int Ano { get; set; }
    public int Mes { get; set; }
    public string TipoDespesa { get; set; } = string.Empty;
    [JsonConverter(typeof(StringOrNumberJsonConverter))]
    public string CodDocumento { get; set; } = string.Empty;
    public string TipoDocumento { get; set; } = string.Empty;
    public int CodTipoDocumento { get; set; }
    public string DataDocumento { get; set; } = string.Empty;
    public string NumDocumento { get; set; } = string.Empty;
    public decimal ValorDocumento { get; set; }
    public string UrlDocumento { get; set; } = string.Empty;
    public string NomeFornecedor { get; set; } = string.Empty;
    public string CnpjCpfFornecedor { get; set; } = string.Empty;
    public decimal ValorLiquido { get; set; }
    [JsonIgnore]
    public bool TemValorLiquidoNegativo => ValorLiquido < 0;
    public decimal ValorGlosa { get; set; }
    public string NumRessarcimento { get; set; } = string.Empty;
    public int CodLote { get; set; }
    public int Parcela { get; set; }
    public decimal? ValorRestituicao { get; set; }
    public string DataPagamentoRestituicao { get; set; } = string.Empty;
}

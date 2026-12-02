using System.ComponentModel;
using System.Text.Json.Serialization;

namespace FPCGovInfo.Models;

public sealed class Deputado : INotifyPropertyChanged
{
    private List<Despesa> _despesas = [];
    private DespesaConsultaStatus _situacaoDespesas;

    public event PropertyChangedEventHandler? PropertyChanged;

    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("uri")]
    public string Uri { get; set; } = string.Empty;

    [JsonPropertyName("nome")]
    public string Nome { get; set; } = string.Empty;

    [JsonPropertyName("siglaPartido")]
    public string SiglaPartido { get; set; } = string.Empty;

    [JsonPropertyName("uriPartido")]
    public string UriPartido { get; set; } = string.Empty;

    [JsonPropertyName("siglaUf")]
    public string SiglaUF { get; set; } = string.Empty;

    [JsonIgnore]
    public decimal? CotaBaseMensal => CotaBaseCeap.ObterValor(SiglaUF);

    [JsonPropertyName("idLegislatura")]
    public int IdLegislatura { get; set; }

    [JsonPropertyName("urlFoto")]
    public string UrlFoto { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("despesas")]
    public List<Despesa> Despesas
    {
        get => _despesas;
        set
        {
            var anterior = SituacaoDespesas;
            _despesas = value ?? [];
            NotificarDespesasAlteradas(anterior);
        }
    }

    [JsonIgnore]
    public DespesaConsultaStatus SituacaoDespesas
    {
        get => _despesas.Count > 0 ? DespesaConsultaStatus.ComDados : _situacaoDespesas;
        set
        {
            var anterior = SituacaoDespesas;
            _situacaoDespesas = value;
            NotificarSituacaoDespesas(anterior);
        }
    }

    [JsonIgnore]
    public bool PrecisaConsultarDespesas =>
        SituacaoDespesas is DespesaConsultaStatus.Pendente or DespesaConsultaStatus.Falha;

    public void RegistrarConsultaDeDespesas(IReadOnlyList<Despesa> despesas)
    {
        ArgumentNullException.ThrowIfNull(despesas);
        var anterior = SituacaoDespesas;
        _despesas = despesas.ToList();
        _situacaoDespesas = despesas.Count == 0 ? DespesaConsultaStatus.SemRegistros : DespesaConsultaStatus.ComDados;
        NotificarDespesasAlteradas(anterior);
    }

    public void RegistrarFalhaDeDespesas()
    {
        if (PrecisaConsultarDespesas)
        {
            SituacaoDespesas = DespesaConsultaStatus.Falha;
        }
    }

    private void NotificarDespesasAlteradas(DespesaConsultaStatus anterior)
    {
        NotificarSituacaoDespesas(anterior);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Despesas)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MediaMensalDespesasLiquidas)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalDespesasNegativas)));
    }

    private void NotificarSituacaoDespesas(DespesaConsultaStatus anterior)
    {
        if (SituacaoDespesas != anterior)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SituacaoDespesas)));
        }
    }

    [JsonIgnore]
    public decimal TotalDespesasLiquido => Despesas.Sum(despesa => despesa.ValorLiquido);

    [JsonIgnore]
    public decimal TotalDespesasNegativas => Despesas
        .Where(despesa => despesa.TemValorLiquidoNegativo)
        .Sum(despesa => despesa.ValorLiquido);

    [JsonIgnore]
    public decimal TotalDespesasGlosa => Despesas.Sum(despesa => despesa.ValorGlosa);

    [JsonIgnore]
    public decimal? MediaMensalDespesasLiquidas
    {
        get
        {
            var meses = new HashSet<(int Ano, int Mes)>();
            var total = 0m;
            foreach (var despesa in _despesas)
            {
                if (despesa.Ano > 0 && despesa.Mes is >= 1 and <= 12)
                {
                    meses.Add((despesa.Ano, despesa.Mes));
                    total += despesa.ValorLiquido;
                }
            }

            return meses.Count == 0 ? null : total / meses.Count;
        }
    }
}

using System.Globalization;
using System.Text.Json.Serialization;

namespace FPCGovInfo.Models;

public sealed record ProposicaoLegislativa(
    int Id, string Identificacao, string Tipo, string Ementa, DateOnly? Apresentacao,
    string Situacao, string Temas, Uri Ficha);

public sealed record AssinaturaLegislativa(int ParlamentarId, int ProposicaoId, int? Ordem);

public sealed record ProposicoesCamara(
    ProposicaoLegislativa[] Proposicoes, AssinaturaLegislativa[] Assinaturas, int MateriasSemCorrespondencia);

public sealed record ProposicaoAssinada(ProposicaoLegislativa Proposicao, int? Ordem, bool AutoriaParcial = false)
{
    public bool DetalheConsultado { get; init; }

    [JsonIgnore]
    public string TemasExibidos => !string.IsNullOrWhiteSpace(Proposicao.Temas) ? Proposicao.Temas
        : DetalheConsultado ? "Sem classificação publicada" : "—";

    public string Papel => Ordem switch
    {
        1 => "Primeira assinatura",
        > 1 => string.Create(CultureInfo.GetCultureInfo("pt-BR"), $"Outra assinatura ({Ordem}ª)"),
        _ => "Assinatura registrada"
    };
}

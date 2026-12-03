using FPCGovInfo.Models;

namespace FPCGovInfo.ViewModels;

public sealed record IndicadorLegislativo(IndicadorAtuacao Id, string Nome, string Unidade, string Explicacao, bool Individual = false);

public sealed record RecorteLegislativo(string Nome, string? Papel = null);

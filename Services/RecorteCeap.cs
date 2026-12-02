using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public sealed record RecorteCeap(
    IReadOnlyList<Deputado> Deputados,
    IReadOnlyList<int> AnosImportados,
    CeapImportacao? Importacao,
    decimal? TotalLiquido);

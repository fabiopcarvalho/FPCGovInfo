namespace FPCGovInfo.Services;

public sealed record CeapImportacao(
    int Ano,
    Uri Fonte,
    DateTimeOffset ImportadoEm,
    int Registros,
    int SemId);

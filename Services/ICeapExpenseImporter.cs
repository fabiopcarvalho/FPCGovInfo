namespace FPCGovInfo.Services;

public interface ICeapExpenseImporter
{
    RecorteCeap LoadYear(int ano);

    Task<CeapImportacao> ImportAsync(
        int ano,
        IProgress<string>? progress,
        CancellationToken cancellationToken);
}

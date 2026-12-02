using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public interface IDeputadoExpenseLoader
{
    Task<ExpenseLoadResult> LoadAsync(
        IReadOnlyCollection<Deputado> deputados,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default);
}

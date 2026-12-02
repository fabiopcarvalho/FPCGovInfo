namespace FPCGovInfo.Services;

public sealed record ExpenseLoadResult(
    int Total,
    int Completed,
    int Failed,
    bool WasCancelled,
    bool WasRateLimited = false);

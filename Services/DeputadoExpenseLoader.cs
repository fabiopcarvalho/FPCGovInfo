using System.Net;
using System.Net.Http;

using FPCGovInfo.Api;
using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public sealed class DeputadoExpenseLoader(
    ICamaraApiClient apiClient,
    int maximumConcurrency = 2) : IDeputadoExpenseLoader
{
    private readonly ICamaraApiClient _apiClient = apiClient
        ?? throw new ArgumentNullException(nameof(apiClient));
    private readonly int _maximumConcurrency = maximumConcurrency > 0
        ? maximumConcurrency
        : throw new ArgumentOutOfRangeException(
            nameof(maximumConcurrency),
            "A concorrência máxima deve ser positiva.");

    public async Task<ExpenseLoadResult> LoadAsync(
        IReadOnlyCollection<Deputado> deputados,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(deputados);

        if (deputados.Count == 0)
        {
            progress?.Report(100);
            return new ExpenseLoadResult(0, 0, 0, false);
        }

        var failures = 0;
        var completed = 0;
        var rateLimited = 0;
        using var loadCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var loadToken = loadCancellation.Token;
        using var semaphore = new SemaphoreSlim(_maximumConcurrency);

        var tasks = deputados.Select(async deputado =>
        {
            var entered = false;
            try
            {
                await semaphore.WaitAsync(loadToken);
                entered = true;
                loadToken.ThrowIfCancellationRequested();

                if (deputado.PrecisaConsultarDespesas)
                {
                    var despesas = await _apiClient.GetDespesasAsync(deputado.Id, loadToken);
                    loadToken.ThrowIfCancellationRequested();
                    deputado.RegistrarConsultaDeDespesas(despesas);
                }
            }
            catch (OperationCanceledException) when (loadToken.IsCancellationRequested)
            {
                // Cancelamento esperado; resultados já obtidos são preservados.
                return;
            }
            catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.TooManyRequests)
            {
                if (Interlocked.Exchange(ref rateLimited, 1) == 0)
                {
                    await loadCancellation.CancelAsync();
                }

                return;
            }
            catch (Exception)
            {
                deputado.RegistrarFalhaDeDespesas();
                Interlocked.Increment(ref failures);
            }
            finally
            {
                if (entered)
                {
                    semaphore.Release();
                }
            }

            var done = Interlocked.Increment(ref completed);
            progress?.Report(done * 100 / deputados.Count);
        });

        await Task.WhenAll(tasks);

        return new ExpenseLoadResult(
            deputados.Count,
            completed,
            failures,
            cancellationToken.IsCancellationRequested,
            rateLimited != 0);
    }
}

using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

public sealed partial class CamaraApiClient : IAtuacaoCamaraApi
{
    private const int MaximumPagesPerRequest = 1_000;
    private static readonly TimeSpan DefaultRetryDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MaximumAutomaticWait = TimeSpan.FromSeconds(10);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly Lock _rateLimitLock = new();
    private DateTimeOffset _retryAllowedAt;

    public CamaraApiClient(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);

        if (httpClient.BaseAddress is null)
        {
            throw new ArgumentException("O HttpClient precisa de um BaseAddress.", nameof(httpClient));
        }

        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<Deputado>> GetDeputadosAsync(
        CancellationToken cancellationToken = default)
    {
        return await GetAllPagesAsync<ApiResponseDeputado, Deputado>(
            "deputados?itens=100&pagina=1&ordem=ASC&ordenarPor=nome",
            cancellationToken);
    }

    public async Task<IReadOnlyList<Despesa>> GetDespesasAsync(
        int deputadoId,
        CancellationToken cancellationToken = default)
    {
        if (deputadoId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deputadoId),
                "O identificador do deputado deve ser positivo.");
        }

        return await GetAllPagesAsync<ApiResponseDespesas, Despesa>(
            $"deputados/{deputadoId}/despesas?itens=100&pagina=1&ordem=DESC&ordenarPor=ano",
            cancellationToken);
    }

    private async Task<IReadOnlyList<TItem>> GetAllPagesAsync<TResponse, TItem>(
        string initialRelativeUri,
        CancellationToken cancellationToken)
        where TResponse : class, IPagedApiResponse<TItem>
    {
        var results = new List<TItem>();
        var visitedPages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var nextPage = ResolveApiUri(initialRelativeUri);

        for (var page = 1; nextPage is not null; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (page > MaximumPagesPerRequest)
            {
                throw new JsonException(
                    $"A API excedeu o limite defensivo de {MaximumPagesPerRequest} páginas.");
            }

            if (!visitedPages.Add(nextPage.AbsoluteUri))
            {
                throw new JsonException($"A API repetiu o link de paginação: {nextPage}.");
            }

            var response = await GetPageAsync<TResponse>(nextPage, cancellationToken)
                ?? throw new JsonException($"A API retornou uma página vazia em {nextPage}.");

            results.AddRange(response.Dados);

            var nextLink = response.Links.FirstOrDefault(link =>
                string.Equals(link.Rel, "next", StringComparison.OrdinalIgnoreCase));
            nextPage = string.IsNullOrWhiteSpace(nextLink?.Href)
                ? null
                : ResolveApiUri(nextLink.Href);
        }

        return results;
    }

    private async Task<TResponse?> GetPageAsync<TResponse>(Uri page, CancellationToken cancellationToken)
    {
        for (var retried = false; ; retried = true)
        {
            await WaitForRateLimitAsync(cancellationToken);
            using var response = await _httpClient.GetAsync(page, cancellationToken);
            if (response.StatusCode != HttpStatusCode.TooManyRequests)
            {
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
            }

            var retryAfter = response.Headers.RetryAfter;
            var retryAt = retryAfter?.Date ?? DateTimeOffset.UtcNow + (retryAfter?.Delta ?? DefaultRetryDelay);
            lock (_rateLimitLock)
            {
                if (retryAt > _retryAllowedAt)
                {
                    _retryAllowedAt = retryAt;
                }
            }

            if (retried)
            {
                throw RateLimitExceeded();
            }
        }
    }

    private async Task WaitForRateLimitAsync(CancellationToken cancellationToken)
    {
        var waitUntil = DateTimeOffset.UtcNow + MaximumAutomaticWait;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            TimeSpan remaining;
            lock (_rateLimitLock)
            {
                remaining = _retryAllowedAt - DateTimeOffset.UtcNow;
                if (_retryAllowedAt > waitUntil)
                {
                    throw RateLimitExceeded();
                }
            }

            if (remaining <= TimeSpan.Zero)
            {
                return;
            }

            await Task.Delay(remaining, cancellationToken);
        }
    }

    private static HttpRequestException RateLimitExceeded() => new(
        "A Câmara limitou temporariamente as consultas (HTTP 429). Aguarde e tente novamente mais tarde.",
        null,
        HttpStatusCode.TooManyRequests);

    private Uri ResolveApiUri(string uri)
    {
        var resolved = Uri.TryCreate(uri, UriKind.Absolute, out var absolute)
            ? absolute
            : new Uri(_httpClient.BaseAddress!, uri);

        var baseAddress = _httpClient.BaseAddress!;
        if (!string.Equals(resolved.Scheme, baseAddress.Scheme, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(resolved.Host, baseAddress.Host, StringComparison.OrdinalIgnoreCase) ||
            resolved.Port != baseAddress.Port)
        {
            throw new JsonException(
                $"A API retornou um link de paginação fora da origem permitida: {resolved}.");
        }

        return resolved;
    }
}

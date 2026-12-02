using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

using FPCGovInfo.Api;

namespace FPCGovInfo.Tests.API;

[TestClass]
public sealed class CamaraApiClientTests
{
    [TestMethod]
    public async Task GetDeputadosDesserializaContratoDaCamara()
    {
        using var httpClient = CreateHttpClient(
            HttpStatusCode.OK,
            """
            {
              "dados": [
                {
                  "id": 7,
                  "nome": "Pessoa Teste",
                  "siglaPartido": "ABC",
                  "siglaUf": "DF"
                }
              ],
              "links": []
            }
            """);
        var client = new CamaraApiClient(httpClient);

        var deputados = await client.GetDeputadosAsync();

        Assert.HasCount(1, deputados);
        Assert.AreEqual(7, deputados[0].Id);
        Assert.AreEqual("Pessoa Teste", deputados[0].Nome);
        Assert.AreEqual("DF", deputados[0].SiglaUF);
    }

    [TestMethod]
    public async Task GetDespesasUsaRotaDoDeputado()
    {
        Uri? requestedUri = null;
        using var httpClient = new HttpClient(new StubHttpMessageHandler(request =>
        {
            requestedUri = request.RequestUri;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"dados\":[],\"links\":[]}")
            };
        }))
        {
            BaseAddress = new Uri("https://example.test/api/v2/")
        };
        var client = new CamaraApiClient(httpClient);

        await client.GetDespesasAsync(123);

        Assert.AreEqual(
            "https://example.test/api/v2/deputados/123/despesas?itens=100&pagina=1&ordem=DESC&ordenarPor=ano",
            requestedUri?.AbsoluteUri);
    }

    [TestMethod]
    public async Task GetDespesasSegueTodasAsPaginas()
    {
        var requestedUris = new List<string>();
        using var httpClient = new HttpClient(new StubHttpMessageHandler(request =>
        {
            requestedUris.Add(request.RequestUri!.AbsoluteUri);

            var isSecondPage = request.RequestUri.Query.Contains("pagina=2", StringComparison.Ordinal);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(isSecondPage
                    ? """
                      { "dados": [{ "codDocumento": "pagina-2" }], "links": [] }
                      """
                    : """
                      {
                        "dados": [{ "codDocumento": "pagina-1" }],
                        "links": [{
                          "rel": "next",
                          "href": "https://example.test/api/v2/deputados/123/despesas?itens=100&pagina=2"
                        }]
                      }
                      """)
            };
        }))
        {
            BaseAddress = new Uri("https://example.test/api/v2/")
        };
        var client = new CamaraApiClient(httpClient);

        var despesas = await client.GetDespesasAsync(123);

        Assert.HasCount(2, despesas);
        Assert.AreEqual("pagina-1", despesas[0].CodDocumento);
        Assert.AreEqual("pagina-2", despesas[1].CodDocumento);
        Assert.HasCount(2, requestedUris);
    }

    [TestMethod]
    public async Task PaginacaoRejeitaLinkDeOutraOrigem()
    {
        using var httpClient = CreateHttpClient(
            HttpStatusCode.OK,
            """
            {
              "dados": [],
              "links": [{ "rel": "next", "href": "https://host-invalido.test/dados" }]
            }
            """);
        var client = new CamaraApiClient(httpClient);

        await Assert.ThrowsExactlyAsync<JsonException>(
            () => client.GetDeputadosAsync());
    }

    [TestMethod]
    public async Task GetDespesasAceitaCodDocumentoTextualENumerico()
    {
        using var httpClient = CreateHttpClient(
            HttpStatusCode.OK,
            """
            {
              "dados": [
                { "codDocumento": "EE4F9012-47CD-495E-B53C-9D13639F449C" },
                { "codDocumento": 1778842 }
              ],
              "links": []
            }
            """);
        var client = new CamaraApiClient(httpClient);

        var despesas = await client.GetDespesasAsync(123);

        Assert.HasCount(2, despesas);
        Assert.AreEqual("EE4F9012-47CD-495E-B53C-9D13639F449C", despesas[0].CodDocumento);
        Assert.AreEqual("1778842", despesas[1].CodDocumento);
    }

    [TestMethod]
    public async Task GetDespesasRejeitaIdentificadorInvalido()
    {
        using var httpClient = CreateHttpClient(HttpStatusCode.OK, "{}");
        var client = new CamaraApiClient(httpClient);

        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(
            () => client.GetDespesasAsync(0));
    }

    [TestMethod]
    public async Task ErroHttpEhPropagadoParaACamadaDeInterface()
    {
        using var httpClient = CreateHttpClient(HttpStatusCode.ServiceUnavailable, "indisponível");
        var client = new CamaraApiClient(httpClient);

        await Assert.ThrowsExactlyAsync<HttpRequestException>(
            () => client.GetDeputadosAsync());
    }

    [TestMethod]
    public async Task LimiteTemporarioRepeteAMesmaPaginaUmaVez()
    {
        var requests = new List<Uri>();
        using var httpClient = new HttpClient(new StubHttpMessageHandler(request =>
        {
            requests.Add(request.RequestUri!);
            return requests.Count == 1
                ? CreateRateLimitedResponse(new RetryConditionHeaderValue(TimeSpan.Zero))
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""{"dados":[{"id":42}],"links":[]}""")
                };
        }))
        {
            BaseAddress = new Uri("https://example.test/api/v2/")
        };
        var client = new CamaraApiClient(httpClient);

        Assert.AreEqual(42, (await client.GetDeputadosAsync()).Single().Id);
        Assert.HasCount(2, requests);
        Assert.AreEqual(requests[0], requests[1]);
    }

    [TestMethod]
    public async Task LimitePersistenteEncerraDepoisDeUmaRepeticao()
    {
        var requestCount = 0;
        using var httpClient = new HttpClient(new StubHttpMessageHandler(_ =>
        {
            requestCount++;
            return CreateRateLimitedResponse(new RetryConditionHeaderValue(TimeSpan.Zero));
        }))
        {
            BaseAddress = new Uri("https://example.test/api/v2/")
        };
        var client = new CamaraApiClient(httpClient);

        var error = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => client.GetDeputadosAsync());

        Assert.AreEqual(HttpStatusCode.TooManyRequests, error.StatusCode);
        Assert.AreEqual(2, requestCount);
    }

    [TestMethod]
    public async Task RetryAfterLongoSuspendeTambemConsultasDeDespesas()
    {
        var requestCount = 0;
        using var httpClient = new HttpClient(new StubHttpMessageHandler(_ =>
        {
            requestCount++;
            return CreateRateLimitedResponse(new RetryConditionHeaderValue(DateTimeOffset.UtcNow.AddMinutes(1)));
        }))
        {
            BaseAddress = new Uri("https://example.test/api/v2/")
        };
        var client = new CamaraApiClient(httpClient);

        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => client.GetDeputadosAsync());
        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => client.GetDespesasAsync(42));

        Assert.AreEqual(1, requestCount);
    }

    [TestMethod]
    public async Task EsperaDoLimitePodeSerCancelada()
    {
        var requestCount = 0;
        using var httpClient = new HttpClient(new StubHttpMessageHandler(_ =>
        {
            requestCount++;
            return new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        }))
        {
            BaseAddress = new Uri("https://example.test/api/v2/")
        };
        using var cancellation = new CancellationTokenSource();
        var client = new CamaraApiClient(httpClient);

        var request = client.GetDeputadosAsync(cancellation.Token);
        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => request);
        Assert.AreEqual(1, requestCount);
    }

    private static HttpResponseMessage CreateRateLimitedResponse(RetryConditionHeaderValue retryAfter)
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = retryAfter;
        return response;
    }

    private static HttpClient CreateHttpClient(HttpStatusCode statusCode, string content)
    {
        return new HttpClient(new StubHttpMessageHandler(_ =>
            new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(content)
            }))
        {
            BaseAddress = new Uri("https://example.test/api/v2/")
        };
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(responseFactory(request));
        }
    }
}

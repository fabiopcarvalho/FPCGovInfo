using System.Net;
using System.Net.Http;
using System.Text;

using FPCGovInfo.Api;
using FPCGovInfo.Models;

namespace FPCGovInfo.Tests.Api;

[TestClass]
public sealed class SenadoApiClientTests
{
    [TestMethod]
    public async Task LeCadastroEDespesasEmContratosIndependentes()
    {
        using var http = new HttpClient(new Responder(request =>
        {
            Assert.AreEqual("application/json", request.Headers.Accept.Single().MediaType);
            return request.RequestUri!.AbsolutePath.EndsWith("/lista/atual", StringComparison.Ordinal)
                ? """
                  {"ListaParlamentarEmExercicio":{"Parlamentares":{"Parlamentar":[{"IdentificacaoParlamentar":{
                    "CodigoParlamentar":"6010","NomeParlamentar":"Ivete da Silveira",
                    "SiglaPartidoParlamentar":"MDB","UfParlamentar":"SC","EmailParlamentar":"sen@example.test"
                  }}]}}}
                  """
                : """
                  [{"id":2283800,"ano":2026,"mes":3,"codSenador":6010,"tipoDespesa":null,
                    "data":"2026-03-23","fornecedor":"Posto","cpfCnpj":"32216743000190",
                    "documento":"15726","detalhamento":null,"valorReembolsado":-193.50}]
                  """;
        }));
        var api = new SenadoApiClient(http, new RelogioDeTeste(2026, 11));
        var senador = (await api.GetSenadoresAsync(2026, TestContext.CancellationToken)).Single();
        var despesa = (await api.GetDespesasAsync(2026, TestContext.CancellationToken)).Single();

        Assert.AreEqual(6010, senador.Codigo);
        Assert.AreEqual("SC", senador.Uf);
        Assert.AreEqual("https://legis.senado.leg.br/senadores/fotos-oficiais/6010", senador.Foto);
        Assert.AreEqual(senador.Codigo, despesa.CodigoSenador);
        Assert.AreEqual(new DateOnly(2026, 3, 23), despesa.Emissao);
        Assert.AreEqual(-193.50m, despesa.ValorReembolsado);
        Assert.AreEqual(string.Empty, despesa.Categoria);
    }

    [TestMethod]
    [DataRow(2026, 11)]
    [DataRow(2027, 1)]
    public async Task AntesDaPosseAListaDe2027FicaVazia(int ano, int mes)
    {
        using var http = new HttpClient(new Responder(_ => throw new AssertFailedException("Ano indisponível consultou a rede.")));
        var api = new SenadoApiClient(http, new RelogioDeTeste(ano, mes));
        Assert.IsEmpty(await api.GetSenadoresAsync(2027, TestContext.CancellationToken));
    }

    [TestMethod]
    [DataRow("57", 0)]
    [DataRow("58", 1)]
    public async Task Em2027AListaAtualPrecisaRefletirLegislatura58(string numero, int esperado)
    {
        using var http = new HttpClient(new Responder(request =>
        {
            Assert.AreEqual("/dadosabertos/senador/lista/atual", request.RequestUri!.AbsolutePath);
            return $$$$"""
                {"ListaParlamentarEmExercicio":{"Parlamentares":{"Parlamentar":[
                    {"IdentificacaoParlamentar":{"CodigoParlamentar":"100","NomeParlamentar":"Titular"},
                    "Mandato":{"PrimeiraLegislaturaDoMandato":{"NumeroLegislatura":"{{{{numero}}}}"}}}
                ]}}}
                """;
        }));
        var api = new SenadoApiClient(http, new RelogioDeTeste(2027, 2));
        Assert.HasCount(esperado, await api.GetSenadoresAsync(2027, TestContext.CancellationToken));
    }

    [TestMethod]
    public async Task ParaAnoEncerradoUsaExercicioNoFimDoAnoDaLegislatura()
    {
        using var http = new HttpClient(new Responder(request =>
        {
            Assert.AreEqual("/dadosabertos/senador/lista/legislatura/57", request.RequestUri!.AbsolutePath);
            return """
                {"ListaParlamentarLegislatura":{"Parlamentares":{"Parlamentar":[
                    {"IdentificacaoParlamentar":{"CodigoParlamentar":"100","NomeParlamentar":"Em exercício"},
                    "Mandatos":{"Mandato":[{"Exercicios":{"Exercicio":[{"DataInicio":"2025-01-01","DataFim":"2027-01-31"}]}}]}},
                    {"IdentificacaoParlamentar":{"CodigoParlamentar":"101","NomeParlamentar":"Licenciado"},
                    "Mandatos":{"Mandato":[{"Exercicios":{"Exercicio":[{"DataInicio":"2025-01-01","DataFim":"2026-11-01"}]}}]}},
                    {"IdentificacaoParlamentar":{"CodigoParlamentar":"102","NomeParlamentar":"Suplente sem exercício"}}
                ]}}}
                """;
        }));
        var api = new SenadoApiClient(http, new RelogioDeTeste(2027, 2));
        var senador = (await api.GetSenadoresAsync(2026, TestContext.CancellationToken)).Single();
        Assert.AreEqual(100, senador.Codigo);
    }

    [TestMethod]
    [DataRow("15726", true)]
    [DataRow("outra nota", false)]
    public async Task ConfirmaLinhaENumeroFiscalAntesDeAbrirComprovante(string numero, bool deveAbrir)
    {
        using var http = new HttpClient(new Responder(request =>
        {
            StringAssert.StartsWith(request.RequestUri!.AbsolutePath, "/transparencia/sen/6010/ceaps/3/detalhe/");
            return request.RequestUri.AbsolutePath.EndsWith("283800", StringComparison.Ordinal)
                ? $"<title>Detalhes de Documento Fiscal\n n. {numero} - Transparência e Prestação de Contas</title>"
                : LinhaPortal;
        }));
        var link = await new SenadoApiClient(http).LocalizarComprovanteAsync(Despesa, TestContext.CancellationToken);

        Assert.AreEqual(deveAbrir ? "https://www6g.senado.leg.br/transparencia/sen/download/ceaps/documento/283800" : null,
            link?.AbsoluteUri);
    }

    [TestMethod]
    public async Task LinhasIndistinguiveisNaoAbremDocumentoPorEngano()
    {
        using var http = new HttpClient(new Responder(_ => LinhaPortal + LinhaPortal));
        Assert.IsNull(await new SenadoApiClient(http).LocalizarComprovanteAsync(Despesa, TestContext.CancellationToken));
    }

    [TestMethod]
    [DataRow("Passagens aéreas, aquáticas e terrestres nacionais", 8)]
    [DataRow("Serviços de segurança privada", 9)]
    public async Task ConsultaORelatorioMensalDaCategoriaOficial(string categoria, int codigo)
    {
        using var http = new HttpClient(new Responder(request =>
        {
            Assert.AreEqual($"/transparencia/sen/6010/ceaps/{codigo}/detalhe/", request.RequestUri!.AbsolutePath);
            return "<table></table>";
        }));
        Assert.IsNull(await new SenadoApiClient(http).LocalizarComprovanteAsync(
            Despesa with { Categoria = categoria }, TestContext.CancellationToken));
    }

    public TestContext TestContext { get; set; } = null!;

    private static readonly DespesaSenado Despesa = new(2283800, 6010, 2026, 3, "Locomoção, hospedagem, alimentação",
        new DateOnly(2026, 3, 23), "Posto & Companhia", "32216743000190", "15726", string.Empty, 193.50m);

    private const string LinhaPortal = """
        <tr><td class="no-wrap">32.216.743/0001-90</td><td>Posto &amp; Companhia</td><td>-</td><td>23/03/2026</td>
        <td><a href="/transparencia/sen/download/ceaps/documento/283800"><i></i></a></td><td>R$ 193,50</td></tr>
        """;

    private sealed class Responder(Func<HttpRequestMessage, string> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responder(request), Encoding.UTF8)
            });
    }

    private sealed class RelogioDeTeste(int ano, int mes) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(ano, mes, 15, 12, 0, 0, TimeSpan.Zero);
    }
}

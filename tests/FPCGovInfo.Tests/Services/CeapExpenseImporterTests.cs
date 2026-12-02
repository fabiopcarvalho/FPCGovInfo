using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

using Microsoft.Data.Sqlite;

namespace FPCGovInfo.Tests.Services;

[TestClass]
public sealed class CeapExpenseImporterTests
{
    private const string Header = "ideCadastro;txNomeParlamentar;sgUF;sgPartido;codLegislatura;"
        + "numAno;numMes;txtDescricao;ideDocumento;indTipoDocumento;datEmissao;txtNumero;"
        + "vlrDocumento;urlDocumento;txtFornecedor;txtCNPJCPF;vlrLiquido;vlrGlosa;"
        + "numRessarcimento;numLote;numParcela;vlrRestituicao;datPagamentoRestituicao";

    [TestMethod]
    public async Task ImportaAnoPreservandoDemaisAnosEReimportaSemDuplicar()
    {
        using var test = new TestDatabase();
        var cache = test.CreateCache();
        cache.Save([
            new Deputado
            {
                Id = 42,
                Nome = "Nome da API",
                Despesas = [new() { Ano = 2025 }, new() { Ano = 2026, CodDocumento = "legado" }]
            },
            new Deputado { Id = 43, Nome = "Sem despesas neste arquivo" }
        ]);
        using var http = new HttpClient(new ZipHandler(CreateZip(
            ExpenseRow("42", "2026", "-19.75"),
            ExpenseRow("42", "2026", "20.00", glosa: ""),
            ExpenseRow("99", "2026", "5.00"),
            ExpenseRow("", "2026", "1.00"))));
        var importer = new CeapExpenseImporter(http, cache);
        var token = TestContext.CancellationToken;

        var report = await importer.ImportAsync(2026, null, token);
        await importer.ImportAsync(2026, null, token);
        var active = cache.Load();
        cache.Save(active);
        var despesas = active[0].Despesas;

        Assert.AreEqual(3, report.Registros);
        Assert.AreEqual(1, report.SemId);
        Assert.AreEqual("https://www.camara.leg.br/cotas/Ano-2026.csv.zip", report.Fonte.AbsoluteUri);
        Assert.AreEqual(2026, cache.LoadLatestCeapImport()?.Ano);
        Assert.HasCount(2, active);
        Assert.AreEqual("Nome da API", active[0].Nome);
        Assert.AreEqual(DespesaConsultaStatus.SemRegistros, active[1].SituacaoDespesas);
        Assert.HasCount(2, despesas);
        Assert.AreEqual("mesmo-documento", despesas[0].CodDocumento);
        Assert.AreEqual("Fornecedor; Teste", despesas[0].NomeFornecedor);
        Assert.AreEqual(-19.75m, despesas[0].ValorLiquido);
        Assert.AreEqual(0.25m, despesas[0].ValorGlosa);
        Assert.AreEqual(0m, despesas[1].ValorGlosa);
        Assert.AreEqual(2.10m, despesas[0].ValorRestituicao);
        Assert.AreEqual("2026-11-22", despesas[0].DataPagamentoRestituicao);
        Assert.AreEqual(5.25m, importer.LoadYear(2026).TotalLiquido);
        Assert.AreEqual(3L, test.CountExpenses(2026));
        Assert.AreEqual(1L, test.CountExpenses(2025));
    }

    [TestMethod]
    public async Task LinhaInvalidaPreservaAnoAnteriormenteImportado()
    {
        using var test = new TestDatabase();
        var cache = test.CreateCache();
        var token = TestContext.CancellationToken;
        using var valid = new HttpClient(new ZipHandler(CreateZip(ExpenseRow("42", "2026", "15.00"))));
        var initial = await new CeapExpenseImporter(valid, cache).ImportAsync(2026, null, token);
        using var invalid = new HttpClient(new ZipHandler(CreateZip(
            ExpenseRow("42", "2026", "20.00"), ExpenseRow("43", "2025", "30.00"))));

        await Assert.ThrowsExactlyAsync<InvalidDataException>(
            () => new CeapExpenseImporter(invalid, cache).ImportAsync(2026, null, token));

        Assert.AreEqual(initial, cache.LoadLatestCeapImport());
        Assert.AreEqual(15m, cache.LoadCeapYear(2026).TotalLiquido);
        Assert.AreEqual(1L, test.CountExpenses(2026));
    }

    [TestMethod]
    public async Task RecortePorAnoPreservaCadastroEAcessaOExercicioEscolhido()
    {
        using var test = new TestDatabase();
        var cache = test.CreateCache();
        cache.Save([new Deputado { Id = 42, Nome = "Ana" }, new Deputado { Id = 43, Nome = "Bia" }]);
        var token = TestContext.CancellationToken;
        using var http2026 = new HttpClient(new ZipHandler(CreateZip(ExpenseRow("42", "2026", "-15.00"))));
        var importer2026 = new CeapExpenseImporter(http2026, cache);
        await importer2026.ImportAsync(2026, null, token);

        var vazio = importer2026.LoadYear(2027);
        Assert.IsNull(vazio.Importacao);
        Assert.IsNull(vazio.TotalLiquido);
        Assert.HasCount(2, vazio.Deputados);
        Assert.IsTrue(vazio.Deputados.All(item => item.Despesas.Count == 0 && item.SituacaoDespesas == DespesaConsultaStatus.SemRegistros));
        Assert.AreEqual(2026, vazio.AnosImportados.Single());

        using var http2027 = new HttpClient(new ZipHandler(CreateZipDoAno(2027, ExpenseRow("42", "2027", "30.00"))));
        var importer2027 = new CeapExpenseImporter(http2027, cache);
        await importer2027.ImportAsync(2027, null, token);
        var ano2026 = importer2027.LoadYear(2026);
        var ano2027 = importer2027.LoadYear(2027);

        Assert.HasCount(2, ano2026.AnosImportados);
        Assert.AreEqual(2026, ano2026.Importacao?.Ano);
        Assert.AreEqual(2027, ano2027.Importacao?.Ano);
        Assert.AreEqual(-15m, ano2026.TotalLiquido);
        Assert.AreEqual(30m, ano2027.TotalLiquido);
        Assert.AreEqual(-15m, ano2026.Deputados.Single(item => item.Id == 42).Despesas.Single().ValorLiquido);
        Assert.AreEqual(30m, ano2027.Deputados.Single(item => item.Id == 42).Despesas.Single().ValorLiquido);
        Assert.AreEqual(1L, test.CountExpenses(2026));
        Assert.AreEqual(1L, test.CountExpenses(2027));
    }

    public TestContext TestContext { get; set; } = null!;

    private static string ExpenseRow(string id, string year, string value, string glosa = "0.25") =>
        $"""{id};Arquivo;SP;XYZ;57;{year};11;Transporte;mesmo-documento;4;;NF-1;21.00;;"Fornecedor; Teste";00123456000100;{value};{glosa};;7;0;2.10;2026-11-22""";

    private static byte[] CreateZip(params string[] rows) => CreateZipDoAno(2026, rows);

    private static byte[] CreateZipDoAno(int ano, params string[] rows)
    {
        using var bytes = new MemoryStream();
        using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true))
        using (var csv = new StreamWriter(zip.CreateEntry($"Ano-{ano}.csv").Open()))
        {
            csv.WriteLine(Header);
            foreach (var row in rows)
            {
                csv.WriteLine(row);
            }
        }

        return bytes.ToArray();
    }

    private sealed class ZipHandler(byte[] bytes) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(bytes)
            });
        }
    }

    private sealed class TestDatabase : IDisposable
    {
        private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("FPCGovInfo-CEAP-");
        private string DatabasePath => Path.Combine(_directory.FullName, "ceap.db");

        public SqliteDeputadoCache CreateCache() =>
            new(DatabasePath, Path.Combine(_directory.FullName, "legacy.json"));

        public long CountExpenses(int ano)
        {
            using var connection = new SqliteConnection($"Data Source={DatabasePath};Pooling=false");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM despesas WHERE ano = $ano;";
            command.Parameters.AddWithValue("$ano", ano);
            return (long)command.ExecuteScalar()!;
        }

        public void Dispose()
        {
            SqliteConnection.ClearAllPools();
            _directory.Delete(recursive: true);
        }
    }
}

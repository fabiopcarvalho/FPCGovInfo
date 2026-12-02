using System.IO;
using System.Net;
using System.Net.Http;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.Tests.ViewModels;

public sealed partial class MainWindowViewModelTests
{
    [TestMethod]
    public async Task BotaoImportaCeapEConsultaDeputadoSemChamarApiDeDespesas()
    {
        var api = new FakeApiClient { Deputados = [new Deputado { Id = 42, Nome = "Ana" }] };
        var importer = new FakeCeapImporter();
        using var viewModel = CreateViewModel(api, importer: importer);
        await viewModel.InitializeAsync();

        await viewModel.LoadAllExpensesCommand.ExecuteAsync();
        viewModel.SelectedDeputado = viewModel.Deputados.Single();
        await viewModel.CurrentSelectionLoad;

        Assert.AreEqual(DateTime.Today.Year, importer.UltimoAnoSolicitado);
        Assert.Contains("CSV oficial da CEAP", viewModel.FonteDespesas);
        Assert.AreEqual(100, viewModel.ProgressPercent);
        Assert.AreEqual("CEAP", viewModel.Despesas.Single().CodDocumento);
        Assert.Contains("125,00", viewModel.TotalLiquidoCeapAnoFormatado);
        Assert.IsEmpty(api.RequestedDeputadoIds);
    }

    [TestMethod]
    public async Task TrocaDeAnoMantemDeputadoEAtualizaDespesasETotaisSemAcessarApi()
    {
        var ano = DateTime.Today.Year;
        var api = new FakeApiClient();
        using var viewModel = CreateViewModel(api, importer: new FakeCeapImporter(ano));
        await viewModel.InitializeAsync();
        viewModel.SelectedDeputado = viewModel.Deputados.Single();
        await viewModel.CurrentSelectionLoad;
        Assert.AreEqual(-125m, viewModel.TotalLiquidoDespesasSelecionadas);
        Assert.AreEqual(ano, viewModel.AnoBase);
        Assert.Contains(ano + 1, viewModel.AnosBase);

        viewModel.AnoBase = ano + 1;
        await viewModel.CurrentYearLoad;
        Assert.Contains($"CEAP {ano + 1} ainda não importada", viewModel.FonteDespesas);
        Assert.AreEqual(ano + 1, viewModel.PeriodoDespesas.Ano);
        Assert.AreEqual(42, viewModel.SelectedDeputado?.Id);
        Assert.AreEqual(DespesaConsultaStatus.SemRegistros, viewModel.SelectedDeputado?.SituacaoDespesas);
        Assert.IsNull(viewModel.SelectedDeputado?.MediaMensalDespesasLiquidas);
        Assert.AreEqual(0m, viewModel.SelectedDeputado?.TotalDespesasNegativas);
        Assert.AreEqual("0/1", viewModel.DespesasContadorFormatado);
        Assert.IsEmpty(viewModel.Despesas);

        viewModel.AnoBase = ano;
        await viewModel.CurrentYearLoad;
        Assert.AreEqual(42, viewModel.SelectedDeputado?.Id);
        Assert.AreEqual(ano, viewModel.Despesas.Single().Ano);
        Assert.AreEqual(-125m, viewModel.TotalLiquidoDespesasSelecionadas);
        Assert.Contains("CSV oficial da CEAP", viewModel.FonteDespesas);
        Assert.IsEmpty(api.RequestedDeputadoIds);
    }

    [TestMethod]
    public async Task ImportarAnoSelecionadoPreservaAnoAnteriorMesmoComArquivoIndisponivel()
    {
        var ano = DateTime.Today.Year;
        var api = new FakeApiClient();
        var importer = new FakeCeapImporter(ano) { ArquivoIndisponivel = true };
        using var viewModel = CreateViewModel(api, importer: importer);
        await viewModel.InitializeAsync();
        viewModel.AnoBase = ano + 1;
        await viewModel.CurrentYearLoad;

        await viewModel.LoadAllExpensesCommand.ExecuteAsync();
        Assert.AreEqual(ano + 1, importer.UltimoAnoSolicitado);
        Assert.AreEqual("Arquivo indisponível", viewModel.ProgressText);
        Assert.IsEmpty(viewModel.Deputados.Single().Despesas);

        importer.ArquivoIndisponivel = false;
        await viewModel.LoadAllExpensesCommand.ExecuteAsync();
        Assert.AreEqual(ano + 1, viewModel.Deputados.Single().Despesas.Single().Ano);
        Assert.Contains($"{ano + 1}", viewModel.FonteDespesas);
        Assert.Contains("125,00", viewModel.TotalLiquidoCeapAnoFormatado);
        viewModel.AnoBase = ano;
        await viewModel.CurrentYearLoad;
        Assert.AreEqual(ano, viewModel.Deputados.Single().Despesas.Single().Ano);
    }

    [TestMethod]
    public async Task FalhaAoLerOutroAnoRestauraRecorteAnterior()
    {
        var ano = DateTime.Today.Year;
        var importer = new FakeCeapImporter(ano) { AnoComFalhaDeLeitura = ano + 1 };
        using var viewModel = CreateViewModel(new FakeApiClient(), importer: importer);
        await viewModel.InitializeAsync();
        viewModel.SelectedDeputado = viewModel.Deputados.Single();

        viewModel.AnoBase = ano + 1;
        await viewModel.CurrentYearLoad;

        Assert.AreEqual(ano, viewModel.AnoBase);
        Assert.AreEqual(42, viewModel.SelectedDeputado?.Id);
        Assert.AreEqual(ano, viewModel.Despesas.Single().Ano);
        Assert.IsTrue(viewModel.PodeSelecionarAno);
        Assert.Contains("125,00", viewModel.TotalLiquidoCeapAnoFormatado);
    }

    private sealed class FakeCeapImporter(params int[] anos) : ICeapExpenseImporter
    {
        private readonly HashSet<int> _anos = [.. anos];

        public int? UltimoAnoSolicitado { get; private set; }
        public int? AnoComFalhaDeLeitura { get; init; }
        public bool ArquivoIndisponivel { get; set; }

        public RecorteCeap LoadYear(int ano)
        {
            if (AnoComFalhaDeLeitura == ano)
            {
                throw new IOException("Leitura interrompida.");
            }

            var dados = _anos.Contains(ano);
            var deputado = new Deputado { Id = 42, Nome = "Ana" };
            deputado.RegistrarConsultaDeDespesas(dados ? [new Despesa { Ano = ano, Mes = 1, CodDocumento = "CEAP", ValorLiquido = -125m }] : []);
            return new RecorteCeap([deputado], _anos.Order().ToArray(), dados ? CriarImportacao(ano) : null,
                dados ? -125m : null);
        }

        public Task<CeapImportacao> ImportAsync(int ano, IProgress<string>? progress, CancellationToken cancellationToken)
        {
            UltimoAnoSolicitado = ano;
            if (ArquivoIndisponivel)
            {
                return Task.FromException<CeapImportacao>(new HttpRequestException("Arquivo indisponível.", null, HttpStatusCode.NotFound));
            }

            _anos.Add(ano);
            return Task.FromResult(CriarImportacao(ano));
        }

        private static CeapImportacao CriarImportacao(int ano) =>
            new(ano, new Uri("https://example.test/ceap.zip"), DateTimeOffset.UtcNow, 1, 0);
    }
}

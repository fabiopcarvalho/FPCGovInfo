using System.Net;
using System.Net.Http;

using FPCGovInfo.Api;
using FPCGovInfo.Models;
using FPCGovInfo.Presentation;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.ViewModels;

[TestClass]
public sealed partial class MainWindowViewModelTests
{
    [TestMethod]
    public async Task InitializeMesclaApiComDespesasDoCache()
    {
        var cached = new Deputado
        {
            Id = 1,
            Nome = "Nome antigo",
            Despesas = [new Despesa { CodDocumento = "cache" }]
        };
        var cache = new FakeCache([cached]);
        var api = new FakeApiClient
        {
            Deputados =
            [
                new Deputado { Id = 1, Nome = "Nome atualizado" },
                new Deputado { Id = 2, Nome = "Segundo deputado" }
            ]
        };
        using var viewModel = CreateViewModel(api, cache);

        await viewModel.InitializeAsync();

        Assert.HasCount(2, viewModel.Deputados);
        var updated = viewModel.Deputados.Single(item => item.Id == 1);
        Assert.AreEqual("Nome atualizado", updated.Nome);
        Assert.HasCount(1, updated.Despesas);
        Assert.AreEqual("cache", updated.Despesas[0].CodDocumento);
    }

    [TestMethod]
    public async Task ListaDoCacheContinuaDisponivelQuandoApiLimitaAtualizacao()
    {
        var cache = new FakeCache([new Deputado { Id = 42, Nome = "Em cache" }]);
        var api = new FakeApiClient { RateLimitDeputados = true };
        using var viewModel = CreateViewModel(api, cache);

        await viewModel.InitializeAsync();

        Assert.AreEqual(42, viewModel.Deputados.Single().Id);
        Assert.IsTrue(viewModel.LoadAllExpensesCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task PesquisaFiltraSemDiferenciarMaiusculas()
    {
        var api = new FakeApiClient
        {
            Deputados =
            [
                new Deputado { Id = 1, Nome = "Ana", SiglaUF = "SP" },
                new Deputado { Id = 2, Nome = "Bruno", SiglaUF = "RJ" }
            ]
        };
        using var viewModel = CreateViewModel(api);
        await viewModel.InitializeAsync();

        viewModel.SearchText = "sp";

        Assert.HasCount(1, viewModel.Deputados);
        Assert.AreEqual("Ana", viewModel.Deputados[0].Nome);

        viewModel.ClearSearchCommand.Execute(null);
        Assert.HasCount(2, viewModel.Deputados);
    }

    [TestMethod]
    public async Task SelecaoCarregaEOrdenaTodasAsDespesas()
    {
        var deputado = new Deputado { Id = 42, Nome = "Teste" };
        var api = new FakeApiClient
        {
            Deputados = [deputado],
            ExpensesByDeputado =
            {
                [42] =
                [
                    new Despesa { Ano = 2025, Mes = 12, CodDocumento = "antiga", ValorLiquido = 25.15m },
                    new Despesa { Ano = 2026, Mes = 2, CodDocumento = "nova", ValorLiquido = 50.20m },
                    new Despesa { Ano = 2026, Mes = 1, CodDocumento = "intermediaria", ValorLiquido = -5.35m }
                ]
            }
        };
        using var viewModel = CreateViewModel(api);
        await viewModel.InitializeAsync();

        viewModel.SelectedDeputado = viewModel.Deputados[0];
        await viewModel.CurrentSelectionLoad;

        Assert.HasCount(3, viewModel.Despesas);
        Assert.AreEqual("nova", viewModel.Despesas[0].CodDocumento);
        Assert.AreEqual("intermediaria", viewModel.Despesas[1].CodDocumento);
        Assert.AreEqual("antiga", viewModel.Despesas[2].CodDocumento);
        Assert.AreEqual(3, viewModel.NumeroDeDespesasDeputados);
        Assert.AreEqual(70m, viewModel.TotalLiquidoDespesasSelecionadas);

        viewModel.SelectedDeputado = null;

        Assert.AreEqual(0m, viewModel.TotalLiquidoDespesasSelecionadas);
    }

    [TestMethod]
    public async Task CargaEmMassaPersisteResultadosEAtualizaProgresso()
    {
        var cache = new FakeCache([]);
        var api = new FakeApiClient
        {
            Deputados =
            [
                new Deputado { Id = 1, Nome = "Ana" },
                new Deputado { Id = 2, Nome = "Bruno" }
            ],
            ExpensesByDeputado =
            {
                [1] = [new Despesa { CodDocumento = "um" }],
                [2] = [new Despesa { CodDocumento = "dois" }]
            }
        };
        using var viewModel = CreateViewModel(api, cache);
        await viewModel.InitializeAsync();

        await viewModel.LoadAllExpensesCommand.ExecuteAsync();

        Assert.AreEqual(100, viewModel.ProgressPercent);
        Assert.AreEqual("Concluído ✓", viewModel.ProgressText);
        Assert.AreEqual("2/2", viewModel.DespesasContadorFormatado);
        Assert.HasCount(2, cache.SavedDeputados);
        Assert.IsTrue(cache.SavedDeputados.All(item => item.Despesas.Count == 1));
    }

    [TestMethod]
    public async Task CargaEmMassaPausaAoAtingirLimiteEPreservaResultados()
    {
        var cache = new FakeCache([]);
        var api = new FakeApiClient
        {
            Deputados =
            [
                new Deputado { Id = 1, Nome = "Ana" },
                new Deputado { Id = 2, Nome = "Bruno" },
                new Deputado { Id = 3, Nome = "Carla" }
            ],
            RateLimitedDeputadoId = 2,
            ExpensesByDeputado = { [1] = [new Despesa { CodDocumento = "salva" }] }
        };
        using var viewModel = CreateViewModel(api, cache);
        await viewModel.InitializeAsync();

        await viewModel.LoadAllExpensesCommand.ExecuteAsync();

        Assert.HasCount(2, api.RequestedDeputadoIds);
        Assert.AreEqual(1, api.RequestedDeputadoIds[0]);
        Assert.AreEqual(2, api.RequestedDeputadoIds[1]);
        Assert.AreEqual(33, viewModel.ProgressPercent);
        Assert.AreEqual("Pausado em 33% (limite da Câmara)", viewModel.ProgressText);
        Assert.AreEqual("salva", cache.SavedDeputados[0].Despesas.Single().CodDocumento);
        Assert.AreEqual(DespesaConsultaStatus.Pendente, cache.SavedDeputados[1].SituacaoDespesas);
        Assert.AreEqual(DespesaConsultaStatus.Pendente, cache.SavedDeputados[2].SituacaoDespesas);
    }

    [TestMethod]
    public async Task FiltroNegativoProcuraLancamentosMesmoQuandoOTotalEhPositivo()
    {
        var falha = new Deputado { Id = 4, Nome = "Dora" };
        falha.RegistrarFalhaDeDespesas();
        var cache = new FakeCache([
            new Deputado { Id = 1, Nome = "Ana", Despesas = [new Despesa { ValorLiquido = -10 }, new Despesa { ValorLiquido = 50 }] },
            new Deputado { Id = 2, Nome = "Bruno", Despesas = [new Despesa { ValorLiquido = 40 }] },
            new Deputado { Id = 3, Nome = "Caio", Despesas = [new Despesa { ValorLiquido = 0 }] },
            falha
        ]);
        using var viewModel = CreateViewModel(new FakeApiClient(), cache);
        await viewModel.InitializeAsync();
        viewModel.SomenteFalhasDespesas = true;
        Assert.AreEqual(4, viewModel.Deputados.Single().Id);

        viewModel.SomenteDespesasNegativas = true;
        Assert.IsFalse(viewModel.SomenteFalhasDespesas);
        Assert.AreEqual(1, viewModel.Deputados.Single().Id);
        Assert.AreEqual(40m, viewModel.Deputados.Single().TotalDespesasLiquido);

        viewModel.SearchText = "Bruno";
        Assert.IsEmpty(viewModel.Deputados);
    }

    [TestMethod]
    public async Task FiltroNegativoEhReaplicadoDepoisDaCargaEmMassa()
    {
        var api = new FakeApiClient
        {
            Deputados = [new Deputado { Id = 42, Nome = "Ana" }],
            ExpensesByDeputado = { [42] = [new Despesa { ValorLiquido = -50m }] }
        };
        using var viewModel = CreateViewModel(api);
        await viewModel.InitializeAsync();
        viewModel.SomenteDespesasNegativas = true;
        Assert.IsEmpty(viewModel.Deputados);

        await viewModel.LoadAllExpensesCommand.ExecuteAsync();

        Assert.AreEqual(42, viewModel.Deputados.Single().Id);
    }

    [TestMethod]
    public async Task FiltroMostraFalhaEAtualizaDepoisDeConsultaBemSucedida()
    {
        var falha = new Deputado { Id = 1, Nome = "Ana" };
        var vazia = new Deputado { Id = 2, Nome = "Bruno" };
        var cache = new FakeCache([falha, vazia]);
        var api = new FakeApiClient
        {
            Deputados = [new Deputado { Id = 1, Nome = "Ana" }, new Deputado { Id = 2, Nome = "Bruno" }],
            FailedDeputadoId = 1
        };
        using var viewModel = CreateViewModel(api, cache);
        await viewModel.InitializeAsync();
        viewModel.SomenteFalhasDespesas = true;
        Assert.IsEmpty(viewModel.Deputados);

        await viewModel.LoadAllExpensesCommand.ExecuteAsync();

        Assert.AreEqual(1, viewModel.Deputados.Single().Id);
        Assert.AreEqual(DespesaConsultaStatus.Falha, cache.SavedDeputados[0].SituacaoDespesas);
        Assert.AreEqual(DespesaConsultaStatus.SemRegistros, cache.SavedDeputados[1].SituacaoDespesas);

        api.FailedDeputadoId = null;
        api.RequestedDeputadoIds.Clear();
        await viewModel.LoadAllExpensesCommand.ExecuteAsync();

        Assert.AreEqual(1, api.RequestedDeputadoIds.Single());
        Assert.IsEmpty(viewModel.Deputados);
        Assert.AreEqual(DespesaConsultaStatus.SemRegistros, cache.SavedDeputados[0].SituacaoDespesas);
    }

    [TestMethod]
    public async Task AtualizacaoDaListaMantemFalhasGravadasESelecaoPodeRepetirConsulta()
    {
        var cached = new Deputado { Id = 42, Nome = "Nome antigo" };
        cached.RegistrarFalhaDeDespesas();
        var api = new FakeApiClient
        {
            Deputados = [new Deputado { Id = 42, Nome = "Nome novo" }],
            ExpensesByDeputado = { [42] = [new Despesa { CodDocumento = "ok" }] }
        };
        using var viewModel = CreateViewModel(api, new FakeCache([cached]));
        await viewModel.InitializeAsync();
        viewModel.SomenteFalhasDespesas = true;

        var deputado = viewModel.Deputados.Single();
        Assert.AreEqual("Nome novo", deputado.Nome);
        viewModel.SelectedDeputado = deputado;
        await viewModel.CurrentSelectionLoad;

        Assert.AreEqual(DespesaConsultaStatus.ComDados, deputado.SituacaoDespesas);
        Assert.IsEmpty(viewModel.Deputados);
    }

    private static MainWindowViewModel CreateViewModel(
        FakeApiClient api,
        FakeCache? cache = null,
        ICeapExpenseImporter? importer = null)
    {
        return new MainWindowViewModel(
            api,
            cache ?? new FakeCache([]),
            new DeputadoExpenseLoader(api),
            new FakeNotifications(),
            new FakeWindows(),
            importer);
    }

    private sealed class FakeApiClient : ICamaraApiClient
    {
        public Task<ProposicoesCamara> BaixarProposicoesAsync(int ano, CancellationToken cancellationToken) =>
            Task.FromResult(new ProposicoesCamara([], [], 0));

        public IReadOnlyList<Deputado> Deputados { get; init; } = [];

        public bool RateLimitDeputados { get; init; }

        public Dictionary<int, IReadOnlyList<Despesa>> ExpensesByDeputado { get; } = [];

        public int? RateLimitedDeputadoId { get; init; }

        public int? FailedDeputadoId { get; set; }

        public List<int> RequestedDeputadoIds { get; } = [];

        public Task<IReadOnlyList<Deputado>> GetDeputadosAsync(
            CancellationToken cancellationToken = default)
        {
            return RateLimitDeputados
                ? Task.FromException<IReadOnlyList<Deputado>>(
                    new HttpRequestException("Limite atingido.", null, HttpStatusCode.TooManyRequests))
                : Task.FromResult(Deputados);
        }

        public Task<IReadOnlyList<Despesa>> GetDespesasAsync(
            int deputadoId,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RequestedDeputadoIds.Add(deputadoId);
            if (deputadoId == RateLimitedDeputadoId)
            {
                throw new HttpRequestException("Limite atingido.", null, HttpStatusCode.TooManyRequests);
            }

            if (deputadoId == FailedDeputadoId)
            {
                throw new HttpRequestException("Falha simulada.", null, HttpStatusCode.ServiceUnavailable);
            }

            ExpensesByDeputado.TryGetValue(deputadoId, out var despesas);
            return Task.FromResult(despesas ?? (IReadOnlyList<Despesa>)[]);
        }
    }

    private sealed class FakeCache(IReadOnlyList<Deputado> deputados) : IDeputadoCache
    {
        public List<Deputado> SavedDeputados { get; private set; } = [];

        public IReadOnlyList<Deputado> Load() => deputados;

        public void Save(IReadOnlyCollection<Deputado> items)
        {
            SavedDeputados = items.ToList();
        }
    }

    private sealed class FakeNotifications : IUserNotificationService
    {
        public void ShowWarning(string title, string message)
        {
        }
    }

    private sealed class FakeWindows : IWindowService
    {
        public void ShowLinks(Deputado deputado)
        {
        }

        public void ShowCharts(IReadOnlyList<Deputado> deputados, int? anoBase = null)
        {
        }

        public void ShowExpenseReceipt(Uri documento)
        {
        }

        public void ShowPropositionCharts(AnaliseProposicoes analise, bool somentePl)
        {
        }

        public void ShowHelp(int anoCeap)
        {
        }
    }
}

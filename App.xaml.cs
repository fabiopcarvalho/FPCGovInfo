using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Windows;

using FPCGovInfo.Api;
using FPCGovInfo.Presentation;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo;

[SuppressMessage(
    "Design",
    "CA1001:Types that own disposable fields should be disposable",
    Justification = "O ciclo de vida WPF libera o HttpClient explicitamente em OnExit.")]
public partial class App : Application
{
    private readonly HttpClient _httpClient = new()
    {
        BaseAddress = new Uri("https://dadosabertos.camara.leg.br/api/v2/"),
        Timeout = TimeSpan.FromSeconds(30)
    };

    private readonly HttpClient _ceapHttpClient = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromMinutes(2),
        MaxResponseContentBufferSize = 64 * 1024 * 1024
    };

    private MainWindowViewModel? _mainWindowViewModel;
    private SenadoresViewModel? _senadores;

    protected override async void OnStartup(StartupEventArgs e)
    {
        WindowsTaskbar.IdentificarProcesso();
        base.OnStartup(e);

        var apiClient = new CamaraApiClient(_httpClient);
        var cache = new SqliteDeputadoCache();
        var janelas = new WpfWindowService();
        var apiSenado = new SenadoApiClient(_ceapHttpClient);
        _senadores = new SenadoresViewModel(apiSenado, cache,
            WpfWindowService.ShowSenateExpenseReceipt, WpfWindowService.ShowSenateCharts);
        _mainWindowViewModel = new MainWindowViewModel(
            apiClient,
            cache,
            new DeputadoExpenseLoader(apiClient),
            new WpfUserNotificationService(),
            janelas,
            new CeapExpenseImporter(_ceapHttpClient, cache), _senadores);
        _mainWindowViewModel.ConfigurarProposicoes(cache, apiSenado, WpfWindowService.AbrirFonteOficial);

        MainWindow = new MainWindow(_mainWindowViewModel);
        WindowsTaskbar.ConfigurarJanela(MainWindow, Environment.ProcessPath);
        MainWindow.Show();

        await Task.WhenAll(_mainWindowViewModel.InitializeAsync(), _senadores.InitializeAsync(_mainWindowViewModel.AnoBase));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _mainWindowViewModel?.Dispose();
        _senadores?.Dispose();
        _httpClient.Dispose();
        _ceapHttpClient.Dispose();
        base.OnExit(e);
    }
}

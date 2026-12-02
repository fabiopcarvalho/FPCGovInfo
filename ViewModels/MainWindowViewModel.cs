using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;

using FPCGovInfo.Api;
using FPCGovInfo.Models;
using FPCGovInfo.Presentation;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private readonly ICamaraApiClient _apiClient;
    private readonly IDeputadoCache _cache;
    private readonly IDeputadoExpenseLoader _expenseLoader;
    private readonly IUserNotificationService _notifications;
    private readonly IWindowService _windows;
    private readonly List<Deputado> _allDeputados = [];

    private CancellationTokenSource? _selectionCancellation;
    private Deputado? _selectedDeputado;
    private string _progressText = string.Empty;
    private int _progressPercent;
    private bool _isLoadingDeputados;
    private bool _isLoadingSelectedExpenses;
    private bool _isLoadingAllExpenses;
    private bool _initialized;
    private bool _disposed;

    public MainWindowViewModel(
        ICamaraApiClient apiClient,
        IDeputadoCache cache,
        IDeputadoExpenseLoader expenseLoader,
        IUserNotificationService notifications,
        IWindowService windows,
        ICeapExpenseImporter? ceapImporter = null,
        SenadoresViewModel? senado = null)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _expenseLoader = expenseLoader ?? throw new ArgumentNullException(nameof(expenseLoader));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _windows = windows ?? throw new ArgumentNullException(nameof(windows));
        _ceapImporter = ceapImporter;
        Senado = senado;
        _anoCivil = _anoBase = DateTime.Today.Year;
        _anosBase = [_anoCivil, _anoCivil + 1];

        ClearSearchCommand = new RelayCommand(ClearSearch, () => !string.IsNullOrEmpty(SearchText));
        OpenLinksCommand = new RelayCommand<Deputado>(_windows.ShowLinks);
        AbrirComprovanteCommand = ComprovanteViewModel.CriarComandoAbrir(_windows.ShowExpenseReceipt);
        AbrirAjudaCommand = new RelayCommand(() => _windows.ShowHelp(AnoBase));
        OpenChartsCommand = new RelayCommand(
            () => _windows.ShowCharts(_allDeputados, _ceapImporter is null ? null : AnoBase),
            () => _allDeputados.Count > 0);
        LoadAllExpensesCommand = new AsyncRelayCommand(
            LoadAllExpensesAsync,
            () => _allDeputados.Count > 0 && !IsLoadingDeputados && !IsLoadingAllExpenses && !IsLoadingAnoBase);
        CancelLoadAllExpensesCommand = new RelayCommand(
            LoadAllExpensesCommand.Cancel,
            () => IsLoadingAllExpenses);
    }

    public ObservableCollection<Deputado> Deputados { get; } = [];

    public ObservableCollection<Despesa> Despesas { get; } = [];

    public RelayCommand ClearSearchCommand { get; }

    public RelayCommand<Deputado> OpenLinksCommand { get; }
    public RelayCommand<string> AbrirComprovanteCommand { get; }
    public RelayCommand AbrirAjudaCommand { get; }

    public RelayCommand OpenChartsCommand { get; }

    public AsyncRelayCommand LoadAllExpensesCommand { get; }

    public RelayCommand CancelLoadAllExpensesCommand { get; }

    public Task CurrentSelectionLoad { get; private set; } = Task.CompletedTask;

    public Deputado? SelectedDeputado
    {
        get => _selectedDeputado;
        set
        {
            if (!SetProperty(ref _selectedDeputado, value))
            {
                return;
            }

            _selectionCancellation?.Cancel();
            _selectionCancellation?.Dispose();
            _selectionCancellation = null;
            IsLoadingSelectedExpenses = false;

            Despesas.Clear();
            NotifyExpenseCounts();

            if (value is not null)
            {
                var cancellation = new CancellationTokenSource();
                _selectionCancellation = cancellation;
                CurrentSelectionLoad = LoadSelectedExpensesAsync(value, cancellation);
            }
        }
    }

    public int NumeroDeDeputados => Deputados.Count;

    public string DespesasContadorFormatado
    {
        get
        {
            var loaded = _allDeputados.Count(deputado => deputado.Despesas.Count > 0);
            return string.Create(CultureInfo.InvariantCulture, $"{loaded}/{_allDeputados.Count}");
        }
    }

    public int ProgressPercent
    {
        get => _progressPercent;
        private set => SetProperty(ref _progressPercent, value);
    }

    public string ProgressText
    {
        get => _progressText;
        private set => SetProperty(ref _progressText, value);
    }

    public bool IsLoadingDeputados
    {
        get => _isLoadingDeputados;
        private set
        {
            if (SetProperty(ref _isLoadingDeputados, value))
            {
                OnPropertyChanged(nameof(PodeSelecionarAno));
            }
        }
    }

    public bool IsLoadingSelectedExpenses
    {
        get => _isLoadingSelectedExpenses;
        private set => SetProperty(ref _isLoadingSelectedExpenses, value);
    }

    public bool IsLoadingAllExpenses
    {
        get => _isLoadingAllExpenses;
        private set
        {
            if (SetProperty(ref _isLoadingAllExpenses, value))
            {
                LoadAllExpensesCommand.NotifyCanExecuteChanged();
                CancelLoadAllExpensesCommand.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(PodeSelecionarAno));
            }
        }
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        IsLoadingDeputados = true;

        try
        {
            LoadCache();

            var freshDeputados = await _apiClient.GetDeputadosAsync(cancellationToken);
            if (freshDeputados.Count > 0)
            {
                ReplaceAllDeputados(DeputadoCollectionMerger.MergeFreshWithCachedExpenses(
                    freshDeputados,
                    _allDeputados));
                SaveCache();
                if (_ceapImporter is not null)
                {
                    LoadCache();
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Encerramento normal da inicialização.
        }
        catch (HttpRequestException exception)
        {
            _notifications.ShowWarning(
                "Falha de comunicação",
                $"Não foi possível atualizar a lista de deputados. O cache local continuará disponível.\n\n{exception.Message}");
        }
        catch (JsonException exception)
        {
            _notifications.ShowWarning(
                "Formato de dados incompatível",
                $"A API retornou dados em um formato inesperado. O cache local continuará disponível.\n\n{exception.Message}");
        }
        finally
        {
            IsLoadingDeputados = false;
            NotifyDeputadoState();
        }
    }

    private void LoadCache()
    {
        try
        {
            if (_ceapImporter is { } importer)
            {
                AplicarRecorte(importer.LoadYear(AnoBase), SelectedDeputado?.Id);
            }
            else
            {
                ReplaceAllDeputados(_cache.Load());
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            _notifications.ShowWarning(
                "Cache local inválido",
                $"O cache local não pôde ser carregado e será ignorado.\n\n{exception.Message}");
        }
    }

    private async Task LoadSelectedExpensesAsync(
        Deputado deputado,
        CancellationTokenSource cancellation)
    {
        var cancellationToken = cancellation.Token;
        IsLoadingSelectedExpenses = true;

        try
        {
            if (PodeConsultarApiLegada && deputado.PrecisaConsultarDespesas)
            {
                var despesas = await _apiClient.GetDespesasAsync(deputado.Id, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                deputado.RegistrarConsultaDeDespesas(_ceapImporter is null
                    ? despesas
                    : despesas.Where(despesa => despesa.Ano == AnoBase).ToArray());
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (ReferenceEquals(SelectedDeputado, deputado))
            {
                ReplaceSelectedExpenses(deputado.Despesas);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Uma nova seleção substituiu esta carga.
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            if (exception is not HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests })
            {
                deputado.RegistrarFalhaDeDespesas();
            }

            _notifications.ShowWarning(
                "Falha de comunicação",
                $"Não foi possível carregar as despesas.\n\n{exception.Message}");
        }
        catch (JsonException exception)
        {
            deputado.RegistrarFalhaDeDespesas();
            _notifications.ShowWarning(
                "Formato de dados incompatível",
                $"A API retornou despesas em um formato inesperado.\n\n{exception.Message}");
        }
        finally
        {
            if (ReferenceEquals(_selectionCancellation, cancellation))
            {
                IsLoadingSelectedExpenses = false;
                if (SomenteFalhasDespesas && deputado.SituacaoDespesas != DespesaConsultaStatus.Falha)
                {
                    ApplyFilter();
                }
            }
        }
    }

    private async Task LoadAllExpensesAsync(CancellationToken cancellationToken)
    {
        if (_ceapImporter is not null)
        {
            await ImportCeapAsync(_ceapImporter, cancellationToken);
            return;
        }

        var deputados = _allDeputados.ToList();
        if (deputados.Count == 0)
        {
            return;
        }

        IsLoadingAllExpenses = true;
        ProgressPercent = 0;
        ProgressText = "0%";

        var progress = new Progress<int>(value =>
        {
            if (!IsLoadingAllExpenses)
            {
                return;
            }

            ProgressPercent = value;
            ProgressText = $"{value}%";
        });
        var result = await _expenseLoader.LoadAsync(deputados, progress, cancellationToken);
        SaveCache();
        if (SomenteFalhasDespesas || SomenteDespesasNegativas)
        {
            ApplyFilter();
        }

        ProgressPercent = result.Total == 0 ? 100 : result.Completed * 100 / result.Total;
        IsLoadingAllExpenses = false;

        if (result.WasRateLimited || result.WasCancelled)
        {
            ProgressText = result.WasRateLimited
                ? $"Pausado em {ProgressPercent}% (limite da Câmara)"
                : $"Cancelado em {ProgressPercent}%";
        }
        else if (result.Failed > 0)
        {
            ProgressText = $"Concluído com {result.Failed} falha(s)";
            _notifications.ShowWarning(
                "Carga incompleta",
                $"{result.Failed} consulta(s) de despesas falharam. Use “Só falhas de despesas” para encontrá-las.");
        }
        else
        {
            ProgressText = "Concluído ✓";
        }

        ReplaceSelectedExpenses(SelectedDeputado?.Despesas ?? []);
    }

    private void SaveCache()
    {
        try
        {
            _cache.Save(_allDeputados);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            _notifications.ShowWarning(
                "Falha ao salvar cache",
                $"As despesas foram carregadas, mas o cache local não pôde ser salvo.\n\n{exception.Message}");
        }
    }

    private void NotifyDeputadoState()
    {
        OnPropertyChanged(nameof(NumeroDeDeputados));
        OnPropertyChanged(nameof(DespesasContadorFormatado));
        OpenChartsCommand.NotifyCanExecuteChanged();
        LoadAllExpensesCommand.NotifyCanExecuteChanged();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _selectionCancellation?.Cancel();
        _selectionCancellation?.Dispose();
        _selectionCancellation = null;
        LoadAllExpensesCommand.Dispose();
        EncerrarProposicoes();
    }
}

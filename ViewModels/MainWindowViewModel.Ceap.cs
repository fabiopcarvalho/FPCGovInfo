using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed partial class MainWindowViewModel
{
    private readonly ICeapExpenseImporter? _ceapImporter;
    private readonly int _anoCivil;
    private IReadOnlyList<int> _anosBase;
    private int _anoBase;
    private CeapImportacao? _ceapImportacao;
    private decimal? _totalLiquidoCeapAno;
    private bool _haImportacoes;
    private bool _isLoadingAnoBase;

    public SenadoresViewModel? Senado { get; }
    public bool TemSenado => Senado is not null;

    public IReadOnlyList<int> AnosBase
    {
        get => _anosBase;
        private set => SetProperty(ref _anosBase, value);
    }

    public int AnoBase
    {
        get => _anoBase;
        set
        {
            if (_ceapImporter is { } importer && PodeSelecionarAno && value != _anoBase && AnosBase.Contains(value))
            {
                CurrentYearLoad = CarregarAnoBaseAsync(importer, value);
            }
        }
    }

    public bool PodeSelecionarAno => _ceapImporter is not null &&
        !IsLoadingDeputados && !IsLoadingAllExpenses && !IsLoadingAnoBase;

    public Task CurrentYearLoad { get; private set; } = Task.CompletedTask;

    public bool IsLoadingAnoBase
    {
        get => _isLoadingAnoBase;
        private set
        {
            if (SetProperty(ref _isLoadingAnoBase, value))
            {
                OnPropertyChanged(nameof(PodeSelecionarAno));
                OnPropertyChanged(nameof(FonteDespesas));
                OnPropertyChanged(nameof(TotalLiquidoCeapAnoFormatado));
                LoadAllExpensesCommand.NotifyCanExecuteChanged();
            }
        }
    }

    private bool PodeConsultarApiLegada =>
        _ceapImporter is null || (!IsLoadingAnoBase && !_haImportacoes && AnoBase == _anoCivil);

    public string TotalLiquidoCeapAnoFormatado => IsLoadingAnoBase
        ? "Carregando…"
        : _totalLiquidoCeapAno?.ToString("C2", CultureInfo.GetCultureInfo("pt-BR")) ?? "Sem importação";

    public string FonteDespesas
    {
        get
        {
            if (IsLoadingAnoBase)
            {
                return $"Lendo despesas de {AnoBase} no cache…";
            }

            if (_ceapImportacao is not { } importacao)
            {
                if (_ceapImporter is null)
                {
                    return string.Empty;
                }

                var fonteApi = _allDeputados.Any(deputado => deputado.Despesas.Count > 0)
                    ? " · despesas da API em cache"
                    : string.Empty;
                return $"CEAP {AnoBase} ainda não importada{fonteApi}.";
            }

            return string.Create(CultureInfo.GetCultureInfo("pt-BR"),
                $"Fonte: CSV oficial da CEAP · {importacao.Ano} · Importado em {importacao.ImportadoEm.ToLocalTime():dd/MM/yyyy HH:mm} · {importacao.Registros:N0} registros");
        }
    }

    public PeriodoDeclaracaoDespesas PeriodoDespesas =>
        PeriodoDeclaracaoDespesas.ParaAno(AnoBase, DateOnly.FromDateTime(DateTime.Today));

    private void AplicarRecorte(RecorteCeap recorte, int? idSelecionado)
    {
        _ceapImportacao = recorte.Importacao;
        _totalLiquidoCeapAno = recorte.TotalLiquido;
        _haImportacoes = recorte.AnosImportados.Count > 0;
        var anos = recorte.AnosImportados.Append(_anoCivil).Append(_anoCivil + 1).Distinct().Order().ToArray();
        if (!AnosBase.SequenceEqual(anos))
        {
            AnosBase = anos;
            OnPropertyChanged(nameof(AnoBase));
        }

        ReplaceAllDeputados(recorte.Deputados);
        SelectedDeputado = Deputados.FirstOrDefault(deputado => deputado.Id == idSelecionado);
        OnPropertyChanged(nameof(FonteDespesas));
        OnPropertyChanged(nameof(TotalLiquidoCeapAnoFormatado));
    }

    private async Task CarregarAnoBaseAsync(ICeapExpenseImporter importer, int ano)
    {
        var anoAnterior = AnoBase;
        var deputadosAnteriores = _allDeputados.ToArray();
        var idSelecionado = SelectedDeputado?.Id;
        IsLoadingAnoBase = true;
        SetProperty(ref _anoBase, ano, nameof(AnoBase));
        OnPropertyChanged(nameof(PeriodoDespesas));
        OnPropertyChanged(nameof(FonteDespesas));
        ProgressText = string.Empty;
        ProgressPercent = 0;
        SelectedDeputado = null;
        ReplaceAllDeputados([]);
        AtualizarContextoLegislativo();

        try
        {
            var recorte = await Task.Run(() => importer.LoadYear(ano));
            if (!_disposed)
            {
                AplicarRecorte(recorte, idSelecionado);
                if (Senado is { } senado)
                {
                    await senado.CarregarAnoAsync(ano);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (!_disposed)
            {
                SetProperty(ref _anoBase, anoAnterior, nameof(AnoBase));
                AtualizarContextoLegislativo();
                OnPropertyChanged(nameof(PeriodoDespesas));
                ReplaceAllDeputados(deputadosAnteriores);
                SelectedDeputado = Deputados.FirstOrDefault(deputado => deputado.Id == idSelecionado);
                _notifications.ShowWarning("Falha ao carregar o ano-base", exception.Message);
            }
        }
        finally
        {
            IsLoadingAnoBase = false;
        }
    }

    private async Task ImportCeapAsync(ICeapExpenseImporter importer, CancellationToken cancellationToken)
    {
        var ano = AnoBase;
        IsLoadingAllExpenses = true;
        ProgressPercent = 0;
        ProgressText = $"Baixando CEAP {ano}…";
        var progress = new Progress<string>(message =>
        {
            if (IsLoadingAllExpenses)
            {
                ProgressText = message;
            }
        });

        try
        {
            var importacao = await importer.ImportAsync(ano, progress, cancellationToken);
            var selectedId = SelectedDeputado?.Id;
            var recorte = await Task.Run(() => importer.LoadYear(ano));
            AplicarRecorte(recorte, selectedId);
            ProgressPercent = 100;
            ProgressText = importacao.SemId == 0
                ? "Importação concluída"
                : $"Concluída · {importacao.SemId:N0} sem ID";
            NotifyExpenseCounts();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            ProgressText = "Importação cancelada";
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            ProgressText = "Arquivo indisponível";
            _notifications.ShowWarning("Arquivo anual indisponível",
                $"A Câmara não retornou o CSV de {ano}. O cache local foi preservado.");
        }
        catch (Exception error) when (error is IOException or InvalidDataException or HttpRequestException
            or UnauthorizedAccessException or OperationCanceledException or OverflowException)
        {
            ProgressText = "Falha na importação";
            _notifications.ShowWarning("Importação da CEAP incompleta", error.Message);
        }
        finally
        {
            IsLoadingAllExpenses = false;
        }
    }
}

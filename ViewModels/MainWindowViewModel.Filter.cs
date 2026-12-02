using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed partial class MainWindowViewModel
{
    private string _searchText = string.Empty;
    private bool _somenteFalhasDespesas;
    private bool _somenteDespesasNegativas;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
            {
                ApplyFilter();
                ClearSearchCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool SomenteFalhasDespesas
    {
        get => _somenteFalhasDespesas;
        set
        {
            if (SetProperty(ref _somenteFalhasDespesas, value))
            {
                if (value)
                {
                    SetProperty(ref _somenteDespesasNegativas, false, nameof(SomenteDespesasNegativas));
                }

                ApplyFilter();
            }
        }
    }

    public bool SomenteDespesasNegativas
    {
        get => _somenteDespesasNegativas;
        set
        {
            if (SetProperty(ref _somenteDespesasNegativas, value))
            {
                if (value)
                {
                    SetProperty(ref _somenteFalhasDespesas, false, nameof(SomenteFalhasDespesas));
                }

                ApplyFilter();
            }
        }
    }

    private void ReplaceAllDeputados(IEnumerable<Deputado> deputados)
    {
        _allDeputados.Clear();
        _allDeputados.AddRange(deputados.OrderBy(deputado => deputado.Nome));
        AtualizarDeputadosLegislativos();
        ApplyFilter();
        NotifyDeputadoState();
    }

    private void ApplyFilter()
    {
        Deputados.Clear();
        foreach (var deputado in _allDeputados)
        {
            if ((!SomenteFalhasDespesas || deputado.SituacaoDespesas == DespesaConsultaStatus.Falha) &&
                (!SomenteDespesasNegativas || deputado.Despesas.Any(despesa => despesa.TemValorLiquidoNegativo)) &&
                (string.IsNullOrWhiteSpace(SearchText) || DeputadoSearch.Matches(deputado, SearchText)))
            {
                Deputados.Add(deputado);
            }
        }

        OnPropertyChanged(nameof(NumeroDeDeputados));
    }

    private void ClearSearch() => SearchText = string.Empty;
}

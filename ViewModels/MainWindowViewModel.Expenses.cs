using FPCGovInfo.Models;

namespace FPCGovInfo.ViewModels;

public sealed partial class MainWindowViewModel
{
    private bool _somenteLancamentosNegativos;

    public bool SomenteLancamentosNegativos
    {
        get => _somenteLancamentosNegativos;
        set
        {
            if (SetProperty(ref _somenteLancamentosNegativos, value))
            {
                ReplaceSelectedExpenses(SelectedDeputado?.Despesas ?? []);
            }
        }
    }

    public int NumeroDeDespesasDeputados => Despesas.Count;

    public decimal TotalLiquidoDespesasSelecionadas => Despesas.Sum(despesa => despesa.ValorLiquido);

    private void ReplaceSelectedExpenses(IEnumerable<Despesa> despesas)
    {
        Despesas.Clear();
        foreach (var despesa in despesas
                     .Where(item => !SomenteLancamentosNegativos || item.TemValorLiquidoNegativo)
                     .OrderByDescending(item => item.Ano)
                     .ThenByDescending(item => item.Mes))
        {
            Despesas.Add(despesa);
        }

        NotifyExpenseCounts();
    }

    private void NotifyExpenseCounts()
    {
        OnPropertyChanged(nameof(NumeroDeDespesasDeputados));
        OnPropertyChanged(nameof(TotalLiquidoDespesasSelecionadas));
        OnPropertyChanged(nameof(DespesasContadorFormatado));
    }
}

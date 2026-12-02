using System.Windows;

using FPCGovInfo.Models;
using FPCGovInfo.Presentation;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo;

public partial class DetalhamentoDespesasWindow : Window
{
    public DetalhamentoDespesasWindow(DetalhamentoDespesas detalhes, Action<Uri>? abrirComprovante = null)
    {
        InitializeComponent();
        DataContext = new DetalhamentoDespesasViewModel(detalhes,
            abrirComprovante ?? (documento => WpfWindowService.ShowExpenseReceipt(this, documento)));
    }

    public DetalhamentoDespesasWindow(DetalhamentoDespesasSenado detalhes,
        Func<DetalhamentoDespesasWindow, DespesaSenado, Task> abrirComprovante)
    {
        InitializeComponent();
        DataContext = new DetalhamentoDespesasViewModel(detalhes, despesa => abrirComprovante(this, despesa));
    }
}

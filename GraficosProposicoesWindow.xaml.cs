using System.Windows;

using FPCGovInfo.ViewModels;

namespace FPCGovInfo;

public partial class GraficosProposicoesWindow : Window
{
    public GraficosProposicoesWindow(GraficosProposicoesViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}

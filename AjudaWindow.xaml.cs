using System.Windows;

using FPCGovInfo.ViewModels;

namespace FPCGovInfo;

public partial class AjudaWindow : Window
{
    public AjudaWindow(AjudaViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}

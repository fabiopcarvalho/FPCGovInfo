using System.Windows;

using FPCGovInfo.ViewModels;

namespace FPCGovInfo;

public partial class ComprovanteWindow : Window
{
    public ComprovanteWindow(ComprovanteViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}

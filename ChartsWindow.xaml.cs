using System.Windows;

using FPCGovInfo.Models;
using FPCGovInfo.Presentation;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo;

public partial class ChartsWindow : Window
{
    public ChartsWindow(IReadOnlyList<Deputado> deputados, Action<DetalhamentoDespesas>? abrirDetalhes = null, int? anoBase = null)
    {
        InitializeComponent();
        DataContext = new ChartsWindowViewModel(new AnaliseDespesas(deputados),
            abrirDetalhes ?? (detalhes => WpfWindowService.ShowExpenseDetails(this, detalhes)), anoBase);
    }

    public ChartsWindow(AnaliseDespesasSenado analise, Action<ChartsWindow, DetalhamentoDespesasSenado> abrirDetalhes)
    {
        InitializeComponent();
        DataContext = new ChartsWindowViewModel(analise, detalhes => abrirDetalhes(this, detalhes));
    }
}

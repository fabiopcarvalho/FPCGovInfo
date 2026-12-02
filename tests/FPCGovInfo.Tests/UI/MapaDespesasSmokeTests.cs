using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using FPCGovInfo.Models;
using FPCGovInfo.Presentation;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.UI;

public sealed partial class MainWindowSmokeTests
{
    [TestMethod]
    public void MapaRenderizaMalhaEFiltraApenasAsLinhasDaUfSelecionada() => ExecutarEmSta(() =>
    {
        var janela = new ChartsWindow([
            new Deputado { Id = 1, Nome = "Uma pessoa", SiglaUF = "DF", Despesas = [new() { Ano = 2026, Mes = 1, ValorLiquido = 12 }] },
            new Deputado { Id = 2, Nome = "Outra pessoa", SiglaUF = "AM", Despesas = [new() { Ano = 2026, Mes = 1, ValorLiquido = 30 }] }
        ], anoBase: 2026)
        {
            ShowInTaskbar = false,
            ShowActivated = false,
            Opacity = 0
        };
        janela.Show();
        try
        {
            var menu = (ListBox)janela.FindName("MenuGraficos");
            menu.SelectedValue = TipoGraficoDespesas.Mapa;
            janela.UpdateLayout();
            var superficie = DescendentesVisuais(janela).OfType<MapaBrasilSurface>().Single();
            var tabela = (DataGrid)janela.FindName("TabelaResultados");
            var vm = (ChartsWindowViewModel)janela.DataContext;
            Assert.IsTrue(superficie.IsVisible && superficie.ActualHeight > 100);
            Assert.HasCount(2, tabela.Items);
            var bitmap = new RenderTargetBitmap((int)superficie.ActualWidth, (int)superficie.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(superficie);

            var seletor = (ComboBox)janela.FindName("MetricaMapa");
            seletor.SelectedValue = MetricaMapaDespesas.Top;
            janela.UpdateLayout();
            Assert.IsTrue(((TextBox)janela.FindName("QuantidadeTopMapa")).IsVisible);
            Assert.AreEqual(10, vm.TopMapa);
            superficie.SetCurrentValue(MapaBrasilSurface.ChaveSelecionadaProperty, "DF");
            Assert.AreEqual("DF", vm.AreaSelecionada);
            Assert.AreEqual("DF", ((LinhaGraficoDespesas)tabela.Items[0]).AreaMapa);
            Assert.HasCount(1, tabela.Items);
            vm.LimparAreaMapaCommand.Execute(null);
            Assert.HasCount(2, tabela.Items);
            vm.TopMapa = 1;
            Assert.AreEqual("AM", ((LinhaGraficoDespesas)tabela.Items[0]).AreaMapa);
        }
        finally
        {
            janela.Close();
        }
    });
}

using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

using FPCGovInfo.Models;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.UI;

public sealed partial class MainWindowSmokeTests
{
    [TestMethod]
    public void MenuLateralReuneAnoBaseEGraficosComAsOpcoesFuturasDesabilitadas() => ExecutarEmSta(() =>
    {
        var anoAtual = DateTime.Today.Year;
        var api = new EmptyApiClient();
        var janelas = new SilentWindows();
        using var viewModel = new MainWindowViewModel(api, new EmptyCache(), new DeputadoExpenseLoader(api),
            new SilentNotifications(), janelas, new ImportadorDeTeste(anoAtual));
        var window = new MainWindow(viewModel) { ShowInTaskbar = false, ShowActivated = false, Opacity = 0, Width = 960 };
        window.Show();
        viewModel.InitializeAsync().GetAwaiter().GetResult();
        window.UpdateLayout();
        var menu = (Border)window.FindName("MenuLateral");
        var alternador = (ToggleButton)window.FindName("AlternarMenuLateral");
        var fecharAoClicarFora = (ToggleButton)window.FindName("FecharMenuAoClicarFora");
        var controleMenu = (IToggleProvider)new ToggleButtonAutomationPeer(alternador).GetPattern(PatternInterface.Toggle)!;
        var graficos = (Button)window.FindName("AbrirGraficosDeputados");
        var seletor = (ComboBox)window.FindName("SeletorAnoBase");
        var tabela = (DataGrid)window.FindName("TabelaDeputados");
        var despesas = (DataGrid)window.FindName("TabelaDespesas");
        var total = (TextBlock)window.FindName("TotalCeapAnoBase");

        Assert.AreEqual(Visibility.Collapsed, menu.Visibility);
        Assert.AreEqual(Visibility.Collapsed, fecharAoClicarFora.Visibility);
        var larguraTabela = tabela.ActualWidth;
        controleMenu.Toggle();
        window.UpdateLayout();
        Assert.IsTrue(menu.IsVisible);
        Assert.IsTrue(fecharAoClicarFora.IsVisible);
        Assert.AreEqual(larguraTabela, tabela.ActualWidth);
        Assert.IsTrue(graficos.IsEnabled);
        Assert.IsFalse(((Button)window.FindName("InvestigacaoDeputados")).IsEnabled);
        Assert.IsFalse(((Button)window.FindName("AbrirGraficosSenadores")).IsEnabled);
        Assert.IsFalse(((Button)window.FindName("InvestigacaoSenadores")).IsEnabled);
        Assert.AreEqual(anoAtual, seletor.SelectedItem);
        Assert.IsTrue(seletor.IsEnabled);
        tabela.SelectedIndex = 0;
        Assert.HasCount(1, despesas.Items);
        Assert.Contains("100,00", total.Text);
        viewModel.SearchText = "outro nome";
        Assert.IsEmpty(tabela.Items);
        Assert.Contains("100,00", total.Text);
        viewModel.SearchText = string.Empty;

        var frame = new DispatcherFrame();
        var troca = window.Dispatcher.InvokeAsync(async () =>
        {
            seletor.SetCurrentValue(ComboBox.SelectedItemProperty, anoAtual + 1);
            await viewModel.CurrentYearLoad;
        }).Task.Unwrap().WaitAsync(TimeSpan.FromSeconds(5));
        _ = troca.ContinueWith(_ => frame.Continue = false, TaskScheduler.Default);
        Dispatcher.PushFrame(frame);
        troca.GetAwaiter().GetResult();
        window.UpdateLayout();

        Assert.AreEqual(anoAtual + 1, viewModel.AnoBase);
        Assert.AreEqual(anoAtual + 1, seletor.SelectedItem);
        Assert.IsTrue(seletor.IsEnabled);
        Assert.HasCount(1, tabela.Items);
        Assert.IsEmpty(despesas.Items);
        Assert.AreEqual("Sem importação", total.Text);
        var abrirGrafico = (IInvokeProvider)new ButtonAutomationPeer(graficos).GetPattern(PatternInterface.Invoke)!;
        abrirGrafico.Invoke();
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
        viewModel.AbrirAjudaCommand.Execute(null);
        Assert.AreEqual(anoAtual + 1, janelas.AnoGraficoAberto);
        Assert.AreEqual(0, janelas.RegistrosDoGrafico);
        Assert.AreEqual(anoAtual + 1, janelas.AnoAjudaAberta);

        var pontoFora = new Point(window.ActualWidth - 100, menu.TranslatePoint(new Point(0, 30), window).Y);
        var pontoDentro = seletor.TranslatePoint(new Point(10, 10), window);
        var alvoFora = (DependencyObject)window.InputHitTest(pontoFora);
        var alvoDentro = (DependencyObject)window.InputHitTest(pontoDentro);
        Assert.IsTrue(ReferenceEquals(fecharAoClicarFora, alvoFora) || fecharAoClicarFora.IsAncestorOf(alvoFora),
            $"O clique fora em {pontoFora} atingiu {alvoFora}. Área de fechamento de {fecharAoClicarFora.RenderSize}.");
        Assert.IsTrue(ReferenceEquals(menu, alvoDentro) || menu.IsAncestorOf(alvoDentro),
            $"O clique no seletor atingiu {alvoDentro}.");
        var cliqueFora = (IToggleProvider)new ToggleButtonAutomationPeer(fecharAoClicarFora).GetPattern(PatternInterface.Toggle)!;
        cliqueFora.Toggle();
        window.UpdateLayout();
        Assert.AreEqual(Visibility.Collapsed, fecharAoClicarFora.Visibility);
        Assert.AreEqual(Visibility.Collapsed, menu.Visibility);
        Assert.IsFalse(alternador.IsChecked == true);
        Assert.AreEqual(anoAtual + 1, seletor.SelectedItem);
        controleMenu.Toggle();
        Assert.IsTrue(menu.IsVisible);
        controleMenu.Toggle();
        Assert.AreEqual(Visibility.Collapsed, menu.Visibility);
        window.Close();
    });

    private sealed class ImportadorDeTeste(int anoImportado) : ICeapExpenseImporter
    {
        public RecorteCeap LoadYear(int ano)
        {
            var deputado = new Deputado { Id = 42, Nome = "Ana" };
            var disponivel = ano == anoImportado;
            deputado.RegistrarConsultaDeDespesas(disponivel ? [new Despesa { Ano = ano, Mes = 1, ValorLiquido = 100m }] : []);
            var importacao = disponivel
                ? new CeapImportacao(ano, CeapExpenseImporter.FonteCsv(ano), DateTimeOffset.UtcNow, 1, 0)
                : null;
            return new RecorteCeap([deputado], [anoImportado], importacao, disponivel ? 100m : null);
        }

        public Task<CeapImportacao> ImportAsync(int ano, IProgress<string>? progress, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}

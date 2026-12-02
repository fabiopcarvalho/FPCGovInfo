using System.IO;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using FPCGovInfo.Api;
using FPCGovInfo.Models;
using FPCGovInfo.Presentation;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.WPF;

namespace FPCGovInfo.Tests.UI;

[TestClass]
public sealed partial class MainWindowSmokeTests
{
    [TestMethod]
    public void MainWindowPodeSerExibidaComBindingsValidos() => ExecutarEmSta(() =>
    {
        using var viewModel = new MainWindowViewModel(
            new EmptyApiClient(),
            new EmptyCache(),
            new DeputadoExpenseLoader(new EmptyApiClient()),
            new SilentNotifications(),
            new SilentWindows());
        var window = new MainWindow(viewModel)
        {
            ShowInTaskbar = false,
            WindowState = System.Windows.WindowState.Minimized
        };

        window.Show();
        window.UpdateLayout();
        Assert.AreSame(window.FindResource("CanvasBrush"), window.Background);
        var marcaDagua = (Image)window.FindName("MarcaDaguaBrasil");
        Assert.IsInstanceOfType<BitmapSource>(marcaDagua.Source);
        Assert.IsTrue(((BitmapSource)marcaDagua.Source).PixelWidth > marcaDagua.Width);
        Assert.IsFalse(marcaDagua.IsHitTestVisible);
        Assert.AreSame(window.Content, marcaDagua.Parent);
        var icone = window.Icon as BitmapFrame;
        Assert.IsNotNull(icone);
        Assert.IsTrue(icone.Decoder.Frames.Any(frame => frame.PixelWidth == 16 && frame.PixelHeight == 16));
        Assert.IsTrue(icone.Decoder.Frames.Any(frame => frame.PixelWidth == 32 && frame.PixelHeight == 32));
        Assert.IsTrue(File.Exists(Path.Combine(AppContext.BaseDirectory, "Images", "FPCGovInfo.ico")));
        var deputados = (DataGrid)window.FindName("TabelaDeputados");
        var despesas = (DataGrid)window.FindName("TabelaDespesas");
        Assert.AreSame(viewModel.Deputados, deputados.ItemsSource);
        Assert.AreSame(viewModel.Despesas, despesas.ItemsSource);
        Assert.IsTrue(deputados.EnableRowVirtualization);
        Assert.IsTrue(despesas.EnableRowVirtualization);
        Assert.IsTrue(deputados.Columns.Any(column => Equals(column.Header, "Meses declarados")));
        var colunaTotalNegativo = (DataGridTextColumn)deputados.Columns.Single(column => Equals(column.Header, "Total negativo"));
        Assert.AreEqual(nameof(Deputado.TotalDespesasNegativas), ((Binding)colunaTotalNegativo.Binding).Path.Path);

        var deputado = new Deputado
        {
            Despesas = [new Despesa { ValorLiquido = 30m }, new Despesa { ValorLiquido = -10m }, new Despesa()]
        };
        var deputadoSemNegativas = new Deputado { Despesas = [new Despesa { ValorLiquido = 40m }] };
        viewModel.Deputados.Add(deputado);
        viewModel.Deputados.Add(deputadoSemNegativas);
        deputados.SelectedItem = deputado;
        var filtroLancamentos = (CheckBox)window.FindName("FiltroLancamentosNegativos");
        Assert.IsFalse(filtroLancamentos.IsChecked == true);
        Assert.HasCount(3, despesas.Items);
        Assert.AreEqual(20m, viewModel.TotalLiquidoDespesasSelecionadas);

        filtroLancamentos.SetCurrentValue(CheckBox.IsCheckedProperty, true);
        Assert.IsTrue(viewModel.SomenteLancamentosNegativos);
        Assert.IsFalse(viewModel.SomenteDespesasNegativas);
        Assert.HasCount(2, deputados.Items);
        Assert.HasCount(1, despesas.Items);
        Assert.AreEqual(-10m, viewModel.TotalLiquidoDespesasSelecionadas);
        Assert.HasCount(3, deputado.Despesas);

        deputados.SelectedItem = deputadoSemNegativas;
        Assert.IsEmpty(despesas.Items);
        deputados.SelectedItem = deputado;
        Assert.HasCount(1, despesas.Items);

        filtroLancamentos.SetCurrentValue(CheckBox.IsCheckedProperty, false);
        Assert.HasCount(3, despesas.Items);
        Assert.AreEqual(20m, viewModel.TotalLiquidoDespesasSelecionadas);

        var filtroNegativas = (CheckBox)window.FindName("FiltroDespesasNegativas");
        Assert.IsFalse(filtroNegativas.IsChecked == true);
        filtroNegativas.SetCurrentValue(CheckBox.IsCheckedProperty, true);
        Assert.IsTrue(viewModel.SomenteDespesasNegativas);
        var colunaLiquido = (DataGridTextColumn)despesas.Columns.Single(column => Equals(column.Header, "Valor líquido"));
        var textoLiquido = new TextBlock
        {
            DataContext = new Despesa { ValorLiquido = -10m },
            Style = colunaLiquido.ElementStyle
        };
        Assert.IsInstanceOfType<ToolTip>(textoLiquido.ToolTip);
        textoLiquido.DataContext = new Despesa { ValorLiquido = 10m };
        Assert.IsNull(textoLiquido.ToolTip);
        window.Close();
    });

    [TestMethod]
    public void ChartsWindowTrocaGraficoETabelaQuandoOMenuMuda() => ExecutarEmSta(() =>
    {
        var window = new ChartsWindow([
            new Deputado
            {
                Id = 1, Nome = "Teste", SiglaPartido = "ABC",
                Despesas = [new Despesa { Ano = 2026, Mes = 1, TipoDespesa = "Combustíveis", ValorLiquido = 1200 }]
            },
            new Deputado { Id = 2, Nome = "Sem despesas", SiglaPartido = "ABC" }
        ])
        {
            ShowInTaskbar = false,
            WindowState = System.Windows.WindowState.Minimized
        };
        window.Show();
        window.UpdateLayout();
        var menu = (ListBox)window.FindName("MenuGraficos");
        var media = (CheckBox)window.FindName("MediaPorDeputadoPartido");
        var grafico = (ContentControl)window.FindName("GraficoSelecionado");
        var tabela = (DataGrid)window.FindName("TabelaResultados");
        var viewModel = (ChartsWindowViewModel)window.DataContext;

        Assert.HasCount(5, menu.Items);
        Assert.IsInstanceOfType<GraficoCartesianoDespesas>(grafico.Content);
        Assert.IsTrue(media.IsChecked == true);
        Assert.AreEqual(600m, viewModel.Resultado.Linhas.Single().ValorExibido);
        media.SetCurrentValue(CheckBox.IsCheckedProperty, false);
        window.UpdateLayout();

        Assert.IsFalse(viewModel.MediaPorDeputado);
        Assert.AreEqual(1200m, viewModel.Resultado.Linhas.Single().ValorExibido);
        menu.SelectedIndex = 1;
        window.UpdateLayout();

        Assert.AreEqual(TipoGraficoDespesas.Composicao, viewModel.Tipo);
        Assert.IsInstanceOfType<GraficoPizzaDespesas>(grafico.Content);
        Assert.AreSame(viewModel.Resultado.Linhas, tabela.ItemsSource);
        window.Close();
    });

    [TestMethod]
    public void EvolucaoMensalAlternaAgrupamentoEAtualizaComCorteManual() => ExecutarEmSta(() =>
    {
        var window = new ChartsWindow([
            new Deputado
            {
                Id = 1, Nome = "Nome parlamentar longo para testar o rótulo", SiglaPartido = "ABC", Despesas =
                [
                    new() { Ano = 2026, Mes = 1, ValorLiquido = 130 },
                    new() { Ano = 2026, Mes = 2, ValorLiquido = 200 }
                ]
            },
            new Deputado { Id = 2, Nome = "Pessoa DEF", SiglaPartido = "DEF", Despesas = [new() { Ano = 2026, Mes = 2, ValorLiquido = -20 }] },
            new Deputado { Id = 3, Nome = "Pessoa ABC", SiglaPartido = "ABC", Despesas = [new() { Ano = 2026, Mes = 2, ValorLiquido = 40 }] }
        ])
        {
            ShowInTaskbar = false,
            ShowActivated = false,
            Opacity = 0
        };
        window.Show();
        var menu = (ListBox)window.FindName("MenuGraficos");
        var agrupamento = (ListBox)window.FindName("SeletorAgrupamento");
        var corte = (TextBox)window.FindName("CorteDespesas");
        var grafico = (ContentControl)window.FindName("GraficoSelecionado");
        var viewModel = (ChartsWindowViewModel)window.DataContext;
        Assert.AreEqual(AgrupamentoGraficoDespesas.Partido, agrupamento.SelectedValue);

        menu.SelectedValue = TipoGraficoDespesas.Mensal;
        window.UpdateLayout();
        var agrupado = (GraficoCartesianoDespesas)grafico.Content;
        string[] partidosEsperados = ["ABC", "DEF"];
        string[] mesesEsperados = ["jan", "fev"];
        CollectionAssert.AreEqual(partidosEsperados, agrupado.LegendaSeries.Select(item => item.Nome).ToArray());
        CollectionAssert.AreEqual(mesesEsperados, agrupado.XAxes.Single().Labels!.ToArray());
        var valoresDef = ((ColumnSeries<ObservableValue>)agrupado.Series.Single(serie => serie.Name == "DEF"))
            .Values!.Select(valor => valor.Value).ToArray();
        CollectionAssert.AreEqual(new double?[] { null, -20 }, valoresDef);
        Assert.HasCount(3, viewModel.Resultado.Linhas);

        var rolagem = DescendentesVisuais(grafico).OfType<ScrollViewer>().Single(item => item.Name == "RolagemGrafico");
        var legenda = DescendentesVisuais(grafico).OfType<ItemsControl>().Single(item => item.Name == "LegendaGrupos");
        var cartesianChart = (CartesianChart)rolagem.Content;
        Assert.AreEqual(ScrollBarVisibility.Auto, rolagem.HorizontalScrollBarVisibility);
        Assert.AreEqual(System.Windows.Visibility.Visible, legenda.Visibility);
        Assert.HasCount(2, legenda.Items);
        Assert.AreSame(agrupado.Series, cartesianChart.Series);
        Assert.IsTrue(cartesianChart.ActualWidth > agrupado.LarguraMinima);

        agrupamento.SelectedValue = AgrupamentoGraficoDespesas.Deputado;
        window.UpdateLayout();
        var porDeputado = (GraficoCartesianoDespesas)grafico.Content;
        Assert.AreEqual(AgrupamentoGraficoDespesas.Deputado, viewModel.Agrupamento);
        Assert.HasCount(3, porDeputado.Series);
        var nomeLongo = porDeputado.LegendaSeries.Single(item => item.Nome.StartsWith("Nome parlamentar", StringComparison.Ordinal));
        Assert.IsLessThan(nomeLongo.Nome.Length, nomeLongo.Rotulo.Length);

        corte.SetCurrentValue(TextBox.TextProperty, "100,00");
        window.UpdateLayout();
        Assert.AreEqual("100,00", viewModel.Limite);
        Assert.HasCount(1, ((GraficoCartesianoDespesas)grafico.Content).Series);

        corte.SetCurrentValue(TextBox.TextProperty, "0");
        Assert.HasCount(3, ((GraficoCartesianoDespesas)grafico.Content).Series);
        viewModel.LimparFiltrosCommand.Execute(null);
        Assert.AreEqual(AgrupamentoGraficoDespesas.Partido, agrupamento.SelectedValue);
        Assert.HasCount(2, ((GraficoCartesianoDespesas)grafico.Content).Series);
        window.Close();
    });

    [TestMethod]
    public void RankingPaginaGraficoEMantemTodosOsResultadosNaTabela() => ExecutarEmSta(() =>
    {
        var deputados = Enumerable.Range(1, 12).Select(id => new Deputado
        {
            Id = id,
            Nome = $"Deputado {id}",
            SiglaPartido = "ABC",
            Despesas = [new() { Ano = 2026, Mes = 1, ValorLiquido = id }]
        }).ToArray();
        var window = new ChartsWindow(deputados)
        {
            ShowInTaskbar = false,
            ShowActivated = false,
            Opacity = 0,
            Width = 980,
            Height = 680
        };
        window.Show();
        var agrupamento = (ListBox)window.FindName("SeletorAgrupamento");
        var corte = (TextBox)window.FindName("CorteDespesas");
        var anterior = (Button)window.FindName("PaginaAnterior");
        var proxima = (Button)window.FindName("ProximaPagina");
        var sugestao = (Button)window.FindName("UsarSugestao");
        var tabela = (DataGrid)window.FindName("TabelaResultados");
        var viewModel = (ChartsWindowViewModel)window.DataContext;

        agrupamento.SelectedValue = AgrupamentoGraficoDespesas.Deputado;
        window.UpdateLayout();
        Assert.IsTrue(agrupamento.Focusable);
        Assert.IsTrue(corte.IsTabStop);
        Assert.AreEqual("3,00", corte.Text);
        Assert.HasCount(10, tabela.Items);
        Assert.IsFalse(sugestao.IsEnabled);

        corte.SetCurrentValue(TextBox.TextProperty, "0");
        window.UpdateLayout();
        Assert.HasCount(12, tabela.Items);
        Assert.IsTrue(proxima.IsVisible && proxima.IsEnabled && proxima.IsTabStop);
        Assert.IsFalse(anterior.IsEnabled);
        proxima.Command.Execute(null);
        Assert.HasCount(2, viewModel.Resultado.Pontos);
        Assert.HasCount(12, tabela.Items);
        Assert.IsTrue(anterior.IsEnabled);
        Assert.IsFalse(proxima.IsEnabled);

        sugestao.Command.Execute(null);
        window.UpdateLayout();
        Assert.AreEqual("3,00", corte.Text);
        Assert.HasCount(10, tabela.Items);
        Assert.IsFalse(proxima.IsVisible);
        window.Close();
    });

    private static IEnumerable<System.Windows.DependencyObject> DescendentesVisuais(System.Windows.DependencyObject raiz)
    {
        for (var indice = 0; indice < VisualTreeHelper.GetChildrenCount(raiz); indice++)
        {
            var filho = VisualTreeHelper.GetChild(raiz, indice);
            yield return filho;
            foreach (var descendente in DescendentesVisuais(filho))
            {
                yield return descendente;
            }
        }
    }

    private static void ExecutarEmSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private sealed class EmptyApiClient : ICamaraApiClient
    {
        public Task<ProposicoesCamara> BaixarProposicoesAsync(int ano, CancellationToken cancellationToken) =>
            Task.FromResult(new ProposicoesCamara([], [], 0));

        public Task<IReadOnlyList<Deputado>> GetDeputadosAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Deputado>>([]);
        }

        public Task<IReadOnlyList<Despesa>> GetDespesasAsync(
            int deputadoId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Despesa>>([]);
        }
    }

    private sealed class EmptyCache : IDeputadoCache
    {
        public IReadOnlyList<Deputado> Load() => [];

        public void Save(IReadOnlyCollection<Deputado> deputados)
        {
        }
    }

    private sealed class SilentNotifications : IUserNotificationService
    {
        public void ShowWarning(string title, string message)
        {
        }
    }

    private sealed class SilentWindows : IWindowService
    {
        public Uri? ComprovanteAberto { get; private set; }
        public int? AnoAjudaAberta { get; private set; }
        public int? AnoGraficoAberto { get; private set; }
        public int RegistrosDoGrafico { get; private set; }
        public AnaliseProposicoes? GraficoProposicoesAberto { get; private set; }

        public void ShowLinks(Deputado deputado)
        {
        }

        public void ShowCharts(IReadOnlyList<Deputado> deputados, int? anoBase = null)
        {
            AnoGraficoAberto = anoBase;
            RegistrosDoGrafico = deputados.Sum(deputado => deputado.Despesas.Count);
        }

        public void ShowExpenseReceipt(Uri documento) => ComprovanteAberto = documento;

        public void ShowPropositionCharts(AnaliseProposicoes analise, bool somentePl) => GraficoProposicoesAberto = analise;

        public void ShowHelp(int anoCeap) => AnoAjudaAberta = anoCeap;
    }
}

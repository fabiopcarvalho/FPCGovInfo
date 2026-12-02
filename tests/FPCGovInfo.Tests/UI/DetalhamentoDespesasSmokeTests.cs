using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using FPCGovInfo.Models;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.UI;

public sealed partial class MainWindowSmokeTests
{
    [TestMethod]
    public void GraficosDoSenadoMostramCoberturaEAbrirUsaOLancamentoOriginal() => ExecutarEmSta(() =>
    {
        var mesAtual = new DespesaSenado(1, 12, 2026, 2, "Passagens nacionais", new DateOnly(2026, 2, 1),
            "Fornecedor", "", "NF 1", "Trecho de teste", 80m);
        var anterior = mesAtual with { Id = 2, Mes = 1, Emissao = new DateOnly(2026, 1, 31), ValorReembolsado = -20m };
        var analise = new AnaliseDespesasSenado(2026,
            new RecorteSenado([new(12, "João", "ABC", "SP", "", "")], [mesAtual, anterior], DateTimeOffset.UnixEpoch));
        DetalhamentoDespesasSenado? detalhes = null;
        var charts = new ChartsWindow(analise, (_, resultado) => detalhes = resultado)
        {
            ShowInTaskbar = false,
            ShowActivated = false,
            Opacity = 0
        };
        charts.Show();
        charts.UpdateLayout();
        var cobertura = (TextBlock)charts.FindName("CoberturaCeaps");
        Assert.IsTrue(cobertura.IsVisible);
        Assert.Contains("2 lançamentos vinculados", cobertura.Text);
        var media = (CheckBox)charts.FindName("MediaPorDeputadoPartido");
        Assert.AreEqual("Média por senador", media.Content);
        Assert.IsTrue(media.IsChecked == true);

        var resultados = (DataGrid)charts.FindName("TabelaResultados");
        resultados.SelectedIndex = 0;
        charts.UpdateLayout();
        var linha = (DataGridRow)resultados.ItemContainerGenerator.ContainerFromIndex(0);
        Assert.IsNotNull(linha);
        DispararDuploClique(resultados, linha);
        Assert.IsNotNull(detalhes);

        DespesaSenado? comprovante = null;
        var dialogo = new DetalhamentoDespesasWindow(detalhes, (_, despesa) =>
        {
            comprovante = despesa;
            return Task.CompletedTask;
        })
        {
            Owner = charts,
            ShowActivated = false,
            Opacity = 0
        };
        dialogo.Show();
        dialogo.UpdateLayout();
        var tabela = (DataGrid)dialogo.FindName("TabelaLancamentos");
        Assert.AreEqual("Senador", tabela.Columns[0].Header);
        var reembolso = tabela.Columns.Single(coluna => Equals(coluna.Header, "Reembolso"));
        Assert.IsTrue(reembolso.ActualWidth >= 112);
        Assert.AreEqual(Visibility.Collapsed, tabela.Columns.Single(coluna => Equals(coluna.Header, "Glosa")).Visibility);
        Assert.AreEqual(Visibility.Visible, tabela.Columns.Single(coluna => Equals(coluna.Header, "Detalhamento")).Visibility);
        tabela.Items.SortDescriptions.Add(new SortDescription("OrdemDataDocumento", ListSortDirection.Ascending));
        var item = (LancamentoDetalhadoSenado)tabela.Items[0];
        Assert.AreSame(anterior, item.Despesa);
        var botao = ObterBotaoComprovante(tabela, item);
        Assert.IsTrue(botao.IsEnabled);
        botao.Command.Execute(botao.CommandParameter);
        Assert.AreSame(anterior, comprovante);
        var vm = (DetalhamentoDespesasViewModel)dialogo.DataContext;
        Assert.AreEqual(60m, vm.TotalLiquido);
        vm.SomenteNegativos = true;
        Assert.AreEqual(-20m, vm.TotalLiquido);
        dialogo.Close();
        charts.Close();
    });

    [TestMethod]
    public void DuploCliqueUsaALinhaDoPartidoEAbreDetalhesFiltraveisEOrdenaveis() => ExecutarEmSta(() =>
    {
        DetalhamentoDespesas? detalhes = null;
        var aberturas = 0;
        var charts = new ChartsWindow([
            new Deputado
            {
                Id = 1, Nome = "João", SiglaPartido = "ABC", SiglaUF = "SP",
                Despesas =
                [
                    new() { Ano = 2026, Mes = 1, TipoDespesa = "COMBUSTÍVEL", NomeFornecedor = "Posto Azul", ValorLiquido = 50 },
                    new() { Ano = 2026, Mes = 1, TipoDespesa = "COMBUSTÍVEL", NomeFornecedor = "Posto Azul", ValorLiquido = -12 }
                ]
            },
            new Deputado
            {
                Id = 2, Nome = "Ana", SiglaPartido = "ABC", SiglaUF = "PE",
                Despesas = [new() { Ano = 2026, Mes = 2, TipoDespesa = "PASSAGEM", NomeFornecedor = "Viação", ValorLiquido = 20 }]
            }
        ], resultado =>
        {
            detalhes = resultado;
            aberturas++;
        })
        {
            ShowInTaskbar = false,
            ShowActivated = false,
            Opacity = 0
        };
        charts.Show();
        var resultados = (DataGrid)charts.FindName("TabelaResultados");
        var abrir = (Button)charts.FindName("VerDespesas");
        var linha = resultados.Items.Cast<LinhaGraficoDespesas>().Single();
        resultados.SelectedItem = linha;
        charts.UpdateLayout();
        Assert.IsTrue(abrir.IsEnabled);
        Assert.AreSame(linha, abrir.CommandParameter);

        DispararDuploClique(resultados, resultados);
        Assert.AreEqual(0, aberturas);
        var dataGridRow = (DataGridRow)resultados.ItemContainerGenerator.ContainerFromItem(linha);
        Assert.IsNotNull(dataGridRow);
        DispararDuploClique(resultados, dataGridRow);
        Assert.AreEqual(1, aberturas);
        Assert.IsNotNull(detalhes);
        Assert.AreEqual("ABC", detalhes.Nome);

        var dialogo = new DetalhamentoDespesasWindow(detalhes)
        {
            Owner = charts,
            ShowActivated = false,
            Opacity = 0
        };
        var viewModel = (DetalhamentoDespesasViewModel)dialogo.DataContext;
        dialogo.Show();
        dialogo.UpdateLayout();
        var tabela = (DataGrid)dialogo.FindName("TabelaLancamentos");
        Assert.AreSame(viewModel.Linhas, tabela.ItemsSource);
        Assert.IsTrue(tabela.CanUserSortColumns && tabela.Items.CanSort);
        Assert.HasCount(3, tabela.Items);
        Assert.AreEqual(58m, viewModel.TotalLiquido);

        tabela.Items.SortDescriptions.Add(new SortDescription("Despesa.ValorLiquido", ListSortDirection.Ascending));
        Assert.AreEqual(-12m, ((LancamentoDetalhado)tabela.Items[0]).Despesa.ValorLiquido);
        Assert.AreEqual("Ana", ((LancamentoDetalhado)tabela.Items[1]).NomeDeputado);

        var busca = (TextBox)dialogo.FindName("BuscaLancamentos");
        busca.SetCurrentValue(TextBox.TextProperty, "joao");
        busca.GetBindingExpression(TextBox.TextProperty)!.UpdateSource();
        Assert.HasCount(2, tabela.Items);
        Assert.AreEqual(38m, viewModel.TotalLiquido);
        Assert.HasCount(1, tabela.Items.SortDescriptions);
        Assert.AreEqual(-12m, ((LancamentoDetalhado)tabela.Items[0]).Despesa.ValorLiquido);

        viewModel.SomenteNegativos = true;
        Assert.HasCount(1, tabela.Items);
        Assert.AreEqual(-12m, viewModel.TotalLiquido);
        viewModel.LimparFiltrosCommand.Execute(null);
        viewModel.Mes = 2;
        viewModel.Categoria = viewModel.Categorias.Single(item => item.Rubrica == "PASSAGEM");
        Assert.AreEqual("Ana", tabela.Items.Cast<LancamentoDetalhado>().Single().NomeDeputado);
        Assert.AreEqual(20m, viewModel.TotalLiquido);
        Assert.AreSame(linha, resultados.Items[0]);
        dialogo.Close();
        charts.Close();
    });

    private static void DispararDuploClique(DataGrid grid, UIElement origem)
    {
        grid.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = Control.MouseDoubleClickEvent,
            Source = origem
        });
    }
}

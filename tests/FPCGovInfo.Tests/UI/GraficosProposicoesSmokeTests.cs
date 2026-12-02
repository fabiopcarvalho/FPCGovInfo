using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

using FPCGovInfo.Presentation;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.UI;

public sealed partial class MainWindowSmokeTests
{
    [TestMethod]
    public void GraficosProposicoesTrocamDeTemaEFormatoComAContagemDoMesmoRecorte() => ExecutarEmSta(() =>
    {
        var dados = new AnaliseProposicoes(2026, true,
            [new(1, "Ana", "ABC", "DF"), new(2, "Bia", "ABC", "SP"), new(3, "Caio", "DEF", "MG")],
            [
                new(1, 10, "PL", "Saúde · Saúde Suplementar", false),
                new(1, 10, "PL", "Saúde", false),
                new(2, 10, "PL", "", true),
                new(1, 11, "PEC", "Educação", false),
                new(3, 12, "PL", "", true),
                new(3, 13, "PL", "", false)
            ], 3);
        var vm = new GraficosProposicoesViewModel(dados);
        var janela = new GraficosProposicoesWindow(vm) { ShowInTaskbar = false, ShowActivated = false, Opacity = 0, Width = 1000 };
        janela.Show();
        try
        {
            janela.UpdateLayout();
            Assert.AreEqual(5, vm.Resultado.Total);
            Assert.AreEqual(1, vm.Resultado.MateriasPendentes);
            Assert.AreEqual(1, vm.Resultado.MateriasSemTema);
            var pizza = (ContentControl)janela.FindName("GraficoPizza");
            var barras = (ContentControl)janela.FindName("GraficoBarras");
            var tabela = (DataGrid)janela.FindName("TabelaParticipacoes");
            Assert.IsInstanceOfType<GraficoPizzaDespesas>(pizza.Content);
            Assert.IsTrue(pizza.IsVisible);
            var imagem = new ImagemTemaProposicaoConverter().Convert(3, typeof(BitmapSource), new object(), CultureInfo.InvariantCulture);
            Assert.IsInstanceOfType<BitmapSource>(imagem);

            var saude = vm.TemasAEsquerda.Single(grupo => grupo.Nome == "Saúde");
            vm.SelecionarGrupoCommand.Execute(saude);
            Assert.IsTrue(saude.Selecionado);
            Assert.AreEqual(2, vm.Resultado.Total);
            Assert.HasCount(2, vm.Resultado.Linhas);
            Assert.IsTrue(vm.Resultado.Linhas.All(item => item.Participacoes == 1));
            var escolha = (ComboBox)janela.FindName("TemaOficial");
            Assert.AreEqual(0, escolha.SelectedIndex);
            escolha.SelectedItem = vm.Temas.Single(tema => tema.NomeOficial == "Saúde Suplementar");
            Assert.AreEqual("Saúde Suplementar", vm.TituloRecorte);
            Assert.AreEqual(2, vm.Resultado.Total);

            var formato = (ComboBox)janela.FindName("FormatoGrafico");
            formato.SelectedIndex = 1;
            Assert.IsFalse(pizza.IsVisible);
            Assert.IsTrue(barras.IsVisible);
            Assert.IsInstanceOfType<GraficoCartesianoDespesas>(barras.Content);
            formato.SelectedIndex = 2;
            Assert.IsTrue(tabela.IsVisible);
            Assert.HasCount(2, tabela.Items);
            vm.TodosOsTemasCommand.Execute(null);
            vm.SomentePl = true;
            Assert.AreEqual(4, vm.Resultado.Total);
        }
        finally
        {
            janela.Close();
        }
    });
}

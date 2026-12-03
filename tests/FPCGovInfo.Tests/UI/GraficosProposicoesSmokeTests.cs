using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

using FPCGovInfo.Models;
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
                CriarVinculo(1, 10, "PL", "Saúde · Saúde Suplementar", detalhe: true),
                CriarVinculo(1, 10, "PL", "Saúde", detalhe: true),
                CriarVinculo(2, 10, "PL", "", detalhe: false),
                CriarVinculo(1, 11, "PEC", "Saúde Suplementar · Educação", detalhe: true),
                CriarVinculo(3, 12, "PL", "", detalhe: false),
                CriarVinculo(3, 13, "PL", "", detalhe: true)
            ], 3);
        Uri? fichaAberta = null;
        var vm = new GraficosProposicoesViewModel(dados, ficha => fichaAberta = ficha);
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
            Assert.IsInstanceOfType<GraficoPizzaProposicoes>(pizza.Content);
            Assert.IsTrue(pizza.IsVisible);
            var imagem = new ImagemTemaProposicaoConverter().Convert(3, typeof(BitmapSource), new object(), CultureInfo.InvariantCulture);
            Assert.IsInstanceOfType<BitmapSource>(imagem);

            var saude = vm.TemasAEsquerda.Single(grupo => grupo.Nome == "Saúde");
            vm.SelecionarGrupoCommand.Execute(saude);
            Assert.IsTrue(saude.Selecionado);
            Assert.AreEqual(3, vm.Resultado.Total);
            Assert.HasCount(2, vm.Resultado.Linhas);
            Assert.AreEqual(2, vm.Resultado.Linhas[0].Participacoes);
            var escolha = (ComboBox)janela.FindName("TemaOficial");
            Assert.AreEqual(0, escolha.SelectedIndex);
            escolha.SelectedItem = vm.Temas.Single(tema => tema.NomeOficial == "Saúde Suplementar");
            Assert.AreEqual("Saúde Suplementar", vm.TituloRecorte);
            Assert.AreEqual(3, vm.Resultado.Total);
            vm.SomentePl = true;
            Assert.AreEqual(2, vm.Resultado.Total);

            var formato = (ComboBox)janela.FindName("FormatoGrafico");
            var detalhe = (Grid)janela.FindName("DetalheDoGrafico");
            var materias = (DataGrid)janela.FindName("TabelaProposicoesDetalhadas");
            var voltar = (Button)janela.FindName("VoltarAoGrafico");

            AbrirPeloNome(janela, pizza, "AbrirParticipantePizza", "Bia");
            Assert.IsTrue(detalhe.IsVisible);
            Assert.IsFalse(pizza.IsVisible);
            Assert.AreEqual("Bia", vm.Participante?.Nome);
            Assert.HasCount(1, materias.Items);
            var materia = (ProposicaoAssinada)materias.Items[0];
            Assert.AreEqual(10, materia.Proposicao.Id);
            Assert.AreEqual("Saúde · Saúde Suplementar", materia.TemasExibidos);
            var abrir = DescendentesVisuais(materias).OfType<Button>().Single(botao => botao.Name == "AbrirFichaProposicao");
            abrir.Command.Execute(abrir.CommandParameter);
            Assert.AreEqual(materia.Proposicao.Ficha, fichaAberta);
            voltar.Command.Execute(voltar.CommandParameter);
            Assert.IsTrue(pizza.IsVisible);
            Assert.AreEqual("Saúde Suplementar", escolha.Text);
            Assert.IsTrue(vm.SomentePl);

            formato.SelectedIndex = 1;
            Assert.IsFalse(pizza.IsVisible);
            Assert.IsTrue(barras.IsVisible);
            janela.UpdateLayout();
            var barra = DescendentesVisuais(barras).OfType<ProgressBar>().First();
            var indicador = (FrameworkElement)barra.Template.FindName("PART_Indicator", barra);
            Assert.IsTrue(indicador.ActualWidth > 0);
            AbrirPeloNome(janela, barras, "AbrirParticipanteBarra", "Ana");
            Assert.IsTrue(detalhe.IsVisible);
            Assert.AreEqual("Ana", vm.Participante?.Nome);
            Assert.AreEqual(10, vm.MateriasDoParticipante.Single().Proposicao.Id);
            voltar.Command.Execute(voltar.CommandParameter);
            Assert.IsTrue(barras.IsVisible);

            formato.SelectedIndex = 2;
            Assert.IsTrue(tabela.IsVisible);
            Assert.HasCount(2, tabela.Items);
            AbrirPeloNome(janela, tabela, "AbrirParticipanteTabela", "Ana");
            Assert.IsTrue(detalhe.IsVisible);
            Assert.IsFalse(tabela.IsVisible);
            voltar.Command.Execute(voltar.CommandParameter);
            Assert.IsTrue(tabela.IsVisible);
            Assert.AreEqual("Saúde Suplementar", vm.TituloRecorte);
            vm.TodosOsTemasCommand.Execute(null);
            Assert.AreEqual(4, vm.Resultado.Total);
        }
        finally
        {
            janela.Close();
        }
    });

    private static ParticipacaoProposicao CriarVinculo(int parlamentar, int id, string tipo, string temas, bool detalhe) =>
        new(parlamentar, new ProposicaoAssinada(new(id, $"{tipo} {id}/2026", tipo, "Ementa", new DateOnly(2026, 6, 3),
            "Em tramitação", temas, new Uri($"https://www25.senado.leg.br/web/atividade/materias/-/materia/{id}")), detalhe ? 1 : null)
        { DetalheConsultado = detalhe });

    private static void AbrirPeloNome(Window janela, FrameworkElement area, string nomeBotao, string nomePessoa)
    {
        janela.UpdateLayout();
        var botao = DescendentesVisuais(area).OfType<Button>().Single(item => item.Name == nomeBotao &&
            item.CommandParameter is TotalParticipacaoParlamentar parlamentar && parlamentar.Nome == nomePessoa);
        Assert.IsTrue(botao.IsEnabled);
        botao.Command.Execute(botao.CommandParameter);
        janela.UpdateLayout();
    }
}

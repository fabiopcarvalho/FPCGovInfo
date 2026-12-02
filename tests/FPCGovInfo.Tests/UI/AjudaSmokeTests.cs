using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

using FPCGovInfo.Models;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.UI;

public sealed partial class MainWindowSmokeTests
{
    [TestMethod]
    public void CotaOrdenaNumericamenteEAjudaFicaADireitaDasDuasAbas() => ExecutarEmSta(() =>
    {
        var api = new EmptyApiClient();
        var janelas = new SilentWindows();
        using var viewModel = new MainWindowViewModel(api, new EmptyCache(), new DeputadoExpenseLoader(api),
            new SilentNotifications(), janelas);
        var rr = new Deputado { Id = 1, Nome = "Pessoa RR", SiglaUF = "RR" };
        var df = new Deputado { Id = 2, Nome = "Pessoa DF", SiglaUF = "DF" };
        viewModel.Deputados.Add(rr);
        viewModel.Deputados.Add(df);
        var window = new MainWindow(viewModel) { ShowInTaskbar = false, ShowActivated = false, Opacity = 0 };
        window.Show();
        window.UpdateLayout();
        var tabela = (DataGrid)window.FindName("TabelaDeputados");
        var coluna = tabela.Columns.Single(item => Equals(item.Header, "Cota-base mensal"));
        Assert.AreEqual(nameof(Deputado.CotaBaseMensal), coluna.SortMemberPath);
        tabela.Items.SortDescriptions.Add(new SortDescription(coluna.SortMemberPath, ListSortDirection.Ascending));
        Assert.AreSame(df, tabela.Items[0]);

        var abas = (TabControl)window.FindName("AbasPrincipais");
        var ajuda = (Button)abas.Template.FindName("BotaoAjuda", abas);
        var extremoDireito = ajuda.TransformToAncestor(abas).Transform(new Point(ajuda.ActualWidth, 0)).X;
        Assert.AreEqual(abas.ActualWidth, extremoDireito, 1);
        Assert.IsTrue(ajuda.IsVisible && ajuda.IsEnabled);
        Assert.AreSame(viewModel.AbrirAjudaCommand, window.InputBindings.OfType<KeyBinding>().Single(item => item.Key == Key.F1).Command);
        abas.SelectedIndex = 1;
        window.UpdateLayout();
        Assert.IsTrue(ajuda.IsVisible && ajuda.IsEnabled);
        ajuda.Command.Execute(null);
        Assert.AreEqual(DateTime.Today.Year, janelas.AnoAjudaAberta);
        window.Close();
    });

    [TestMethod]
    public void AjudaMostraTabelaDeCotasEAbreFonteDoAnoSelecionado() => ExecutarEmSta(() =>
    {
        Uri? fonteAberta = null;
        var viewModel = new AjudaViewModel(2025, fonte => fonteAberta = fonte);
        var window = new AjudaWindow(viewModel) { ShowActivated = false, Opacity = 0 };
        window.Show();
        var topicos = (ListBox)window.FindName("TopicosAjuda");
        Assert.AreEqual("Primeiros passos", viewModel.TopicoSelecionado.Nome);

        topicos.SelectedItem = viewModel.Topicos.Single(topico => topico.Nome == "Cota parlamentar");
        window.UpdateLayout();
        var tabelaCotas = DescendentesVisuais(window).OfType<ItemsControl>().Single(item => item.Name == "TabelaCotas");
        Assert.IsTrue(tabelaCotas.IsVisible);
        Assert.HasCount(27, tabelaCotas.Items);
        Assert.IsTrue(viewModel.TopicoSelecionado.Secoes.Any(secao => secao.Texto.Contains("9.392,00", StringComparison.Ordinal)));

        topicos.SelectedItem = viewModel.Topicos.Single(topico => topico.Nome == "Fontes e atualização");
        window.UpdateLayout();
        var uri = CeapExpenseImporter.FonteCsv(2025);
        var link = DescendentesVisuais(window).OfType<Button>()
            .Single(item => item.CommandParameter is AjudaFonte fonte && fonte.Endereco == uri);
        Assert.IsNotNull(link.Command);
        link.Command.Execute(link.CommandParameter);
        Assert.AreEqual(uri, fonteAberta);
        window.Close();
    });

    [TestMethod]
    public void AjudaApresentaQuatroFluxogramasComNavegacaoEFontesNaLarguraMinima() => ExecutarEmSta(() =>
    {
        Uri? fonteAberta = null;
        var viewModel = new AjudaViewModel(2026, fonte => fonteAberta = fonte);
        var window = new AjudaWindow(viewModel) { ShowActivated = false, Opacity = 0 };
        window.Width = window.MinWidth;
        window.Height = window.MinHeight;
        window.Show();

        var menu = (ListBox)window.FindName("TopicosAjuda");
        var grupo = menu.Items.Groups!.OfType<CollectionViewGroup>().Single(item => Equals(item.Name, "Processo legislativo"));
        var topicos = grupo.Items.OfType<AjudaTopico>().ToArray();
        string[] nomesEsperados = ["Quem pode apresentar", "Redação no Legislativo", "Redação no Executivo", "Da proposta à lei"];
        CollectionAssert.AreEqual(nomesEsperados, topicos.Select(topico => topico.Nome).ToArray());

        foreach (var topico in topicos)
        {
            menu.SelectedItem = topico;
            window.UpdateLayout();
            Assert.AreSame(topico, viewModel.TopicoSelecionado);

            var fluxograma = DescendentesVisuais(window).OfType<ItemsControl>().Single(item => item.Name == "FluxogramasAjuda");
            Assert.AreEqual(topico.Caminhos.Count, fluxograma.Items.Count);
            var modeloEtapa = window.FindResource("EtapaFluxogramaAjuda");
            var etapas = DescendentesVisuais(fluxograma).OfType<ContentPresenter>()
                .Where(item => ReferenceEquals(item.ContentTemplate, modeloEtapa)).ToArray();
            Assert.HasCount(topico.Caminhos.Sum(caminho => 2 + caminho.Opcoes.Count), etapas);
            foreach (var etapa in etapas)
            {
                Assert.IsTrue(etapa.ActualWidth > 0 && etapa.ActualHeight >= etapa.DesiredSize.Height);
            }

            var rolagem = DescendentesVisuais(window).OfType<ScrollViewer>().Single(item => item.Name == "RolagemTopicoAjuda");
            Assert.AreEqual(0d, rolagem.VerticalOffset);
            rolagem.ScrollToBottom();
            window.UpdateLayout();
            Assert.IsGreaterThan(0d, rolagem.VerticalOffset);
        }

        Assert.HasCount(4, topicos[0].Caminhos);
        var camara = topicos[1].Caminhos[0];
        string[] apoiosEsperados = ["Assessores do gabinete", "Consultoria Legislativa da Câmara"];
        CollectionAssert.AreEqual(apoiosEsperados, camara.Opcoes.Select(opcao => opcao.Titulo).ToArray());
        Assert.AreEqual("Decisão do deputado", camara.Fim.Titulo);
        menu.SelectedItem = topicos[1];
        window.UpdateLayout();
        var reportagem = topicos[1].Fontes.Single(fonte => fonte.Endereco.Host == "apublica.org");
        var link = DescendentesVisuais(window).OfType<Button>().Single(item => Equals(item.CommandParameter, reportagem));
        link.Command.Execute(link.CommandParameter);
        Assert.AreEqual(reportagem.Endereco, fonteAberta);
        window.Close();
    });
}

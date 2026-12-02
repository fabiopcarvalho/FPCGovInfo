using System.Windows.Controls;
using System.Windows.Threading;

using FPCGovInfo.Models;
using FPCGovInfo.Presentation;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.UI;

public sealed partial class MainWindowSmokeTests
{
    private const string EnderecoComprovante = "https://www.camara.leg.br/cota-parlamentar/documentos/publ/2227/2026/8176302.pdf";

    [TestMethod]
    public void ColunaAbreOComprovanteNasDuasTabelas() => ExecutarEmSta(() =>
    {
        var api = new EmptyApiClient();
        var janelas = new SilentWindows();
        using var viewModel = new MainWindowViewModel(api, new EmptyCache(), new DeputadoExpenseLoader(api),
            new SilentNotifications(), janelas);
        var despesa = new Despesa { Ano = 2026, Mes = 11, UrlDocumento = EnderecoComprovante };
        var semLink = new Despesa { Ano = 2026, Mes = 11 };
        var deputado = new Deputado { Id = 1, Nome = "Deputado de teste", Despesas = [despesa, semLink] };
        viewModel.Deputados.Add(deputado);

        var janela = new MainWindow(viewModel) { ShowInTaskbar = false, ShowActivated = false, Opacity = 0 };
        janela.Show();
        viewModel.SelectedDeputado = deputado;
        janela.UpdateLayout();
        var tabela = (DataGrid)janela.FindName("TabelaDespesas");
        var abrir = ObterBotaoComprovante(tabela, despesa);
        Assert.IsTrue(abrir.IsEnabled);
        abrir.Command.Execute(abrir.CommandParameter);
        Assert.AreEqual(EnderecoComprovante, janelas.ComprovanteAberto?.AbsoluteUri);
        Assert.IsFalse(ObterBotaoComprovante(tabela, semLink).IsEnabled);

        var analise = new AnaliseDespesas([deputado]);
        var linha = analise.Executar(new ConsultaGraficoDespesas(TipoGraficoDespesas.Ranking,
            2026, 0, "", CategoriaGraficoDespesas.Todas)).Linhas[0];
        var detalhes = analise.Detalhar(linha.Nome, linha.Recorte!);
        Uri? abertoNoDetalhe = null;
        var detalhe = new DetalhamentoDespesasWindow(detalhes, uri => abertoNoDetalhe = uri)
        {
            Owner = janela,
            ShowActivated = false,
            Opacity = 0
        };
        detalhe.Show();
        detalhe.UpdateLayout();
        var tabelaDetalhe = (DataGrid)detalhe.FindName("TabelaLancamentos");
        var botaoDetalhe = ObterBotaoComprovante(tabelaDetalhe, detalhes.Lancamentos.Single(item => item.Despesa == despesa));
        Assert.IsTrue(botaoDetalhe.IsEnabled);
        botaoDetalhe.Command.Execute(botaoDetalhe.CommandParameter);
        Assert.AreEqual(EnderecoComprovante, abertoNoDetalhe?.AbsoluteUri);
        detalhe.Close();
        janela.Close();
    });

    [TestMethod]
    public void DialogoMantemUrlSelecionavelECopiavelQuandoPreviaFalha() => ExecutarEmSta(() =>
    {
        const string urlSemPrevia = "https://www.camara.leg.br/outro-servico/nota.pdf";
        string? copiado = null;
        var viewModel = new ComprovanteViewModel(new Uri(urlSemPrevia), url => { copiado = url; return true; });
        var janela = new ComprovanteWindow(viewModel) { ShowActivated = false, Opacity = 0 };
        janela.Show();
        janela.Dispatcher.Invoke(() => janela.UpdateLayout(), DispatcherPriority.ContextIdle);

        var preview = DescendentesVisuais(janela).OfType<ComprovantePreview>().Single();
        var campoUrl = (TextBox)janela.FindName("UrlComprovante");
        var copiar = (Button)janela.FindName("CopiarUrl");
        Assert.Contains("indisponível", preview.Estado);
        Assert.IsTrue(campoUrl.IsReadOnly);
        Assert.AreEqual(urlSemPrevia, campoUrl.Text);
        campoUrl.SelectAll();
        Assert.AreEqual(urlSemPrevia, campoUrl.SelectedText);
        copiar.Command.Execute(null);
        Assert.AreEqual(urlSemPrevia, copiado);
        Assert.AreEqual("URL copiada.", viewModel.MensagemCopia);
        janela.Close();
    });

    [TestMethod]
    public void DialogoMostraFalhaDaConsultaECopiaEnderecoOficial() => ExecutarEmSta(() =>
    {
        const string url = "https://www6g.senado.leg.br/transparencia/sen/5718/?ano=2026";
        const string falha = "Falha na consulta do comprovante.";
        string? copiado = null;
        var viewModel = new ComprovanteViewModel(new Uri(url), endereco => { copiado = endereco; return true; }, falha);
        var janela = new ComprovanteWindow(viewModel) { ShowActivated = false, Opacity = 0 };
        janela.Show();
        try
        {
            janela.Dispatcher.Invoke(() => janela.UpdateLayout(), DispatcherPriority.ContextIdle);
            var area = (ContentControl)janela.FindName("AreaComprovante");
            Assert.IsTrue(DescendentesVisuais(area).OfType<TextBlock>().Any(texto => texto.Text == falha));
            Assert.IsEmpty(DescendentesVisuais(area).OfType<ComprovantePreview>());

            var rotulo = (Label)janela.FindName("RotuloUrl");
            var campo = (TextBox)janela.FindName("UrlComprovante");
            var copiar = (Button)janela.FindName("CopiarUrl");
            Assert.AreEqual("URL da consulta oficial", rotulo.Content);
            campo.SelectAll();
            Assert.AreEqual(url, campo.SelectedText);
            copiar.Command.Execute(null);
            Assert.AreEqual(url, copiado);
        }
        finally
        {
            janela.Close();
        }
    });

    private static Button ObterBotaoComprovante(DataGrid tabela, object item)
    {
        var coluna = tabela.Columns.Single(coluna => Equals(coluna.Header, "Comprovante"));
        tabela.ScrollIntoView(item, coluna);
        tabela.UpdateLayout();
        var linha = (DataGridRow)tabela.ItemContainerGenerator.ContainerFromItem(item);
        Assert.IsNotNull(linha);
        return DescendentesVisuais(linha).OfType<Button>().Single(botao => botao.Name == "AbrirComprovante");
    }
}

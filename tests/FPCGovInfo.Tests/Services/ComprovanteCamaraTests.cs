using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.Services;

[TestClass]
public sealed class ComprovanteCamaraTests
{
    [TestMethod]
    [DataRow("https://www.camara.leg.br/cota-parlamentar/documentos/publ/2227/2026/8176302.pdf")]
    [DataRow("https://www.camara.leg.br/cota-parlamentar/nota-fiscal-eletronica?ideDocumentoFiscal=8176933")]
    public void AceitaOsDoisFormatosDeComprovante(string url)
    {
        Assert.AreEqual(url, ComprovanteCamara.ValidarUrl(url)?.AbsoluteUri);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("file:///C:/nota.pdf")]
    [DataRow("http://www.camara.leg.br/cota-parlamentar/nota.pdf")]
    [DataRow("https://www.camara.leg.br.exemplo.test/cota-parlamentar/nota.pdf")]
    [DataRow("https://www.camara.leg.br:8443/cota-parlamentar/nota.pdf")]
    [DataRow("https://exemplo@www.camara.leg.br/cota-parlamentar/nota.pdf")]
    [DataRow("https://www.camara.leg.br/outro-servico/nota.pdf")]
    public void ComandoFicaIndisponivelEIgnoraEnderecoInvalido(string url)
    {
        var abriu = false;
        var comando = ComprovanteViewModel.CriarComandoAbrir(_ => abriu = true);

        Assert.IsNull(ComprovanteCamara.ValidarUrl(url));
        Assert.IsFalse(comando.CanExecute(url));
        comando.Execute(url);
        Assert.IsFalse(abriu);
    }
}

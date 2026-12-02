using System.Net;
using System.Net.Http;

using FPCGovInfo.Api;

namespace FPCGovInfo.Tests.API;

[TestClass]
public sealed class ProposicoesApiTests
{
    [TestMethod]
    public async Task CamaraCruzaArquivosPorIdEContaAssinaturaUmaVez()
    {
        using var http = new HttpClient(new Resposta(endereco => endereco.AbsolutePath switch
        {
            "/arquivos/proposicoesAutores/csv/proposicoesAutores-2026.csv" => """
                "idProposicao";"idDeputadoAutor";"ordemAssinatura";"proponente"
                "2607156";"221148";"27";"1"
                "2607156";"221148";"";"1"
                "2607156";"7";"1";"1"
                "3";"221148";"1";"1"
                "4";"221148";"1";"1"
                """,
            "/arquivos/proposicoesTemas/csv/proposicoesTemas-2026.csv" => """
                "uriProposicao";"tema"
                "https://dadosabertos.camara.leg.br/api/v2/proposicoes/2607156";"Saúde"
                """,
            "/arquivos/proposicoes/csv/proposicoes-2026.csv" => """
                "id";"siglaTipo";"numero";"ano";"ementa";"dataApresentacao";"ultimoStatus_descricaoSituacao"
                "2607156";"PL";"965";"2026";"Ementa; exemplo";"2026-03-09T10:00";"Em tramitação"
                "4";"PL";"12";"2026";"Regra";"2025-12-30";"Em tramitação"
                """,
            _ => throw new InvalidOperationException(endereco.AbsoluteUri)
        }))
        {
            BaseAddress = new Uri("https://dadosabertos.camara.leg.br/api/v2/")
        };

        var dados = await new CamaraApiClient(http).BaixarProposicoesAsync(2026, CancellationToken.None);
        var pl = dados.Proposicoes.Single();
        Assert.AreEqual("PL 965/2026", pl.Identificacao);
        Assert.AreEqual("Ementa; exemplo", pl.Ementa);
        Assert.AreEqual("Saúde", pl.Temas);
        Assert.AreEqual("?idProposicao=2607156", pl.Ficha.Query);
        Assert.HasCount(2, dados.Assinaturas);
        Assert.AreEqual(27, dados.Assinaturas.Single(item => item.ParlamentarId == 221148).Ordem);
        Assert.AreEqual(1, dados.MateriasSemCorrespondencia);
    }

    [TestMethod]
    public async Task SenadoSeparaIdProcessoEFichaEConsultaOrdemSomenteNoDetalhe()
    {
        using var http = new HttpClient(new Resposta(endereco => endereco.Query switch
        {
            "?codigoParlamentarAutor=6009&ano=2026" => """
                [{"id":8986903,"codigoMateria":172391,"identificacao":"PEC 1/2026",
                  "dataApresentacao":"2026-01-02","autoria":"Primeiro nome, Astronauta Marcos Pontes"}]
                """,
            "" when endereco.AbsolutePath == "/dadosabertos/processo/8986903" => """
                {"id":8986903,"classificacoes":[{"descricao":"Tributos"}],
                 "autoriaIniciativa":[{"codigoParlamentar":6009,"ordem":5,"siglaTipo":"SENADOR","outrosAutoresNaoInformados":"Sim"}]}
                """,
            _ => throw new InvalidOperationException(endereco.AbsoluteUri)
        }));

        var cliente = new SenadoApiClient(http);
        var item = (await cliente.ConsultarProposicoesAsync(6009, 2026, CancellationToken.None)).Single();
        Assert.AreEqual(8986903, item.Proposicao.Id);
        Assert.AreEqual("/web/atividade/materias/-/materia/172391", item.Proposicao.Ficha.AbsolutePath);
        Assert.IsNull(item.Ordem);
        Assert.AreEqual("—", item.TemasExibidos);
        var processo = await cliente.DetalharProposicaoAsync(item.Proposicao.Id, CancellationToken.None);
        var detalhe = processo.Aplicar(6009, item);
        Assert.AreEqual(5, detalhe.Ordem);
        Assert.AreEqual("Tributos", detalhe.Proposicao.Temas);
        Assert.IsTrue(detalhe.AutoriaParcial);
        Assert.IsTrue(detalhe.DetalheConsultado);
    }

    private sealed class Resposta(Func<Uri, string> obter) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(obter(request.RequestUri!)) });
    }
}

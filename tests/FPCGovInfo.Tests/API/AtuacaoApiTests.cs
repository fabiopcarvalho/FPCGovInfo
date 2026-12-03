using System.Globalization;
using System.Net;
using System.Net.Http;

using FPCGovInfo.Api;
using FPCGovInfo.Models;

namespace FPCGovInfo.Tests.API;

[TestClass]
public sealed class AtuacaoApiTests
{
    [TestMethod]
    public async Task RelatoriasCamaraPercorremPaginasEUsamDataDoRelatorCorrespondente()
    {
        using var http = CriarHttp(endereco =>
        {
            Assert.Contains("relatores.ideCadastro: 221148", Uri.UnescapeDataString(endereco.Query));
            return endereco.Query.EndsWith("pagina=1", StringComparison.Ordinal) ? """
                {"timed_out":false,"hits":{"total":{"relation":"eq","value":2},"hits":[
                  {"_source":{"id":100,"titulo":"PL 1/2021","ementa":"Matéria anterior","relatores":[
                    {"ideCadastro":221148,"siglaComissaoRelator":"CULT","dataInicioRelator":"2026-01-04T09:00"},
                    {"ideCadastro":221148,"siglaComissaoRelator":"CCJC","dataInicioRelator":"2026-10-04T09:00"},
                    {"ideCadastro":221148,"dataInicioRelator":"2025-12-01"},
                    {"ideCadastro":99,"dataInicioRelator":"2026-05-12"}]}}]}}
                """ : """
                {"timed_out":false,"hits":{"total":{"relation":"eq","value":2},"hits":[
                  {"_source":{"id":101,"titulo":"PL 2/2025","relatores":[{"ideCadastro":221148,"dataInicioRelator":"2026-12-02"}]}}]}}
                """;
        });

        var relatorias = await new CamaraApiClient(http).ConsultarAtuacaoAsync(IndicadorAtuacao.Relatorias, 2026, 221148, CancellationToken.None);
        Assert.HasCount(3, relatorias.Registros);
        Assert.AreEqual(2, relatorias.Registros.DistinctBy(item => item.Chave).Count());
        Assert.AreEqual(new DateOnly(2026, 1, 4), relatorias.Registros[0].Data);
        Assert.AreEqual("PL 1/2021", relatorias.Registros[0].Referencia);
        Assert.AreEqual("CCJC", relatorias.Registros[1].Orgao);
    }

    [TestMethod]
    public async Task ComissoesCamaraExcluemBancadaEMantemVinculoQueCruzaViradaDoAno()
    {
        using var http = CriarHttp(endereco => endereco.AbsolutePath == "/arquivos/orgaos/csv/orgaos.csv" ? """
            uri;codTipoOrgao
            https://dadosabertos.camara.leg.br/api/v2/orgaos/30;2
            https://dadosabertos.camara.leg.br/api/v2/orgaos/40;10
            """ : """
            {"dados":[
                {"idOrgao":30,"siglaOrgao":"CE","titulo":"Titular","dataInicio":"2025-03-20","dataFim":"2026-01-31"},
                {"idOrgao":30,"siglaOrgao":"CE","titulo":"Suplente","dataInicio":"2026-02-02"},
                {"idOrgao":30,"siglaOrgao":"CE","titulo":"Titular","dataInicio":"2024-01-01","dataFim":"2025-01-31"},
                {"idOrgao":40,"siglaOrgao":"GRUPO","titulo":"Titular","dataInicio":"2026-01-01"}],"links":[]}
            """);

        var comissoes = await new CamaraApiClient(http).ConsultarAtuacaoAsync(IndicadorAtuacao.Comissoes, 2026, 42, CancellationToken.None);
        Assert.HasCount(2, comissoes.Registros);
        Assert.AreEqual("30", comissoes.Registros.Select(item => item.Chave).Distinct().Single());
        Assert.AreEqual(new DateOnly(2026, 1, 31), comissoes.Registros[0].Fim);
        Assert.AreEqual("Suplente", comissoes.Registros[1].Papel);
    }

    [TestMethod]
    public async Task VotosCamaraCruzamVotacaoEConservamApenasUmRegistroPorParlamentar()
    {
        using var http = CriarHttp(endereco => endereco.AbsolutePath.Contains("/votacoesVotos/", StringComparison.Ordinal) ? """
            idVotacao;deputado_id;voto;dataHoraVoto
            111-9;42;Sim;2026-04-10T13:10:00
            111-9;42;Não;2026-04-10T13:00:00
            111-9;;Sim;2026-04-10T13:00:00
            999-3;42;Sim;2026-04-10T13:00:00
            """ : """
            id;data;siglaOrgao;descricao
            111-9;2026-04-10;PLEN;"Votação de um destaque"
            """);
        var dados = await new CamaraApiClient(http).ConsultarAtuacaoAsync(IndicadorAtuacao.Votos, 2026, 0, CancellationToken.None);
        var voto = dados.Registros.Single();
        Assert.AreEqual("Sim", voto.Papel);
        Assert.AreEqual(42, voto.Parlamentar);
        Assert.AreEqual(new DateOnly(2026, 4, 10), voto.Data);
        Assert.AreEqual("Votação de um destaque", voto.Descricao);
        Assert.Contains("sem votação correspondente", dados.Aviso);
    }

    [TestMethod]
    public async Task SenadoSeparaDesignacoesPareceresEVotosDeFrequencia()
    {
        using var http = CriarHttp(endereco => endereco.AbsolutePath switch
        {
            "/dadosabertos/processo/relatoria" => """
                [{"id":77,"casaRelator":"SF","codigoParlamentar":6009,"idProcesso":300,"codigoMateria":151432,
                  "dataDesignacao":"2026-02-04 10:28:37","identificacaoProcesso":"PL 4590/2021","siglaColegiado":"CE"}]
                """,
            "/dadosabertos/processo/documento" => """
                [{"id":22,"siglaTipo":"PARECER","dataRecebimento":"2026-02-07","identificacao":"P.S 1/2026",
                  "autores":[{"codigoParlamentar":6009,"siglaTipo":"SENADOR"},{"codigoParlamentar":7,"siglaTipo":"DEPUTADO"},
                    {"codigoParlamentar":null,"siglaTipo":"ENTIDADE"}],
                  "apresentadoNosProcessos":[{"identificacao":"PL 1/2020"}],
                  "urlDocumento":"https://legis.senado.leg.br/sdleg-getter/dadosabertos/documento/exemplo"}]
                """,
            "/dadosabertos/votacao" => """
                [{"codigoSessao":8,"codigoSessaoVotacao":5,"casaSessao":"SF","votacaoSecreta":"N",
                  "dataSessao":"2026-01-02","descricaoVotacao":"Substitutivo","votos":[
                    {"codigoParlamentar":6009,"siglaVotoParlamentar":"Sim"},
                    {"codigoParlamentar":6008,"siglaVotoParlamentar":"NCom"},
                    {"codigoParlamentar":6007,"siglaVotoParlamentar":"P-NRV"},
                    {"codigoParlamentar":6006,"siglaVotoParlamentar":"LS"}]},
                 {"codigoSessao":8,"codigoSessaoVotacao":6,"casaSessao":"SF","votacaoSecreta":"S",
                  "dataSessao":"2026-01-02","votos":[{"codigoParlamentar":6009,"siglaVotoParlamentar":"Não"}]}]
                """,
            _ => throw new InvalidOperationException(endereco.AbsoluteUri)
        });

        var cliente = new SenadoApiClient(http);
        var relatoria = (await cliente.ConsultarAtuacaoAsync(IndicadorAtuacao.Relatorias, 2026, 0, CancellationToken.None)).Registros.Single();
        Assert.AreEqual(new DateOnly(2026, 2, 4), relatoria.Data);
        Assert.AreEqual("PL 4590/2021", relatoria.Referencia);
        Assert.AreEqual("/web/atividade/materias/-/materia/151432", relatoria.Fonte?.AbsolutePath);
        var parecer = (await cliente.ConsultarAtuacaoAsync(IndicadorAtuacao.Pareceres, 2026, 0, CancellationToken.None)).Registros.Single();
        Assert.AreEqual(6009, parecer.Parlamentar);
        Assert.Contains("PL 1/2020", parecer.Descricao);
        var voto = (await cliente.ConsultarAtuacaoAsync(IndicadorAtuacao.Votos, 2026, 0, CancellationToken.None)).Registros.Single();
        Assert.AreEqual("Sim", voto.Papel);
        Assert.AreEqual("Substitutivo", voto.Descricao);
        var comparecimento = await cliente.ConsultarAtuacaoAsync(IndicadorAtuacao.Presenca, 2026, 0, CancellationToken.None);
        Assert.HasCount(2, comparecimento.Registros);
        Assert.AreEqual("Não compareceu", comparecimento.Registros.Single(item => item.Parlamentar == 6008).Papel);
        Assert.AreEqual("Presente sem voto", comparecimento.Registros.Single(item => item.Parlamentar == 6007).Papel);
    }

    [TestMethod]
    public async Task CamaraLerLeiEDecisaoDoIndiceOficialIgnorandoApensados()
    {
        using var http = CriarHttp(_ => """
            {"timed_out":false,"hits":{"total":{"relation":"eq","value":3},"hits":[
                {"_source":{"id":"2638483","siglaProposicao":"PL","titulo":"PL 3085/2026","anoApresentacao":2026,
                  "codProposicaoApensadaPai":0,"aprovado":"Aprovado","orgaoAprovacao":"Plenário","dataAprovacao":"2026-07-14T13:55:00-0300",
                  "normasJuridicas":[{"sigla":"LEI","numero":15484,"ano":2026,"textoTramitacao":"DOU 04 08 2026"}]}},
                {"_source":{"id":2601498,"siglaProposicao":"PL","anoApresentacao":2026,"aprovado":"Rejeitado"}},
                {"_source":{"id":3,"siglaProposicao":"PL","anoApresentacao":2026,"codProposicaoApensadaPai":2638483,
                  "aprovado":"Rejeitado","normasJuridicas":[{"sigla":"LEI","numero":15484,"ano":2026}]}}]}}
            """);
        var cliente = new CamaraApiClient(http);
        var aprovados = await cliente.ConsultarAtuacaoAsync(IndicadorAtuacao.Aprovados, 2026, 0, CancellationToken.None);
        var rejeitados = await cliente.ConsultarAtuacaoAsync(IndicadorAtuacao.Rejeitados, 2026, 0, CancellationToken.None);
        var leis = await cliente.ConsultarAtuacaoAsync(IndicadorAtuacao.Leis, 2026, 0, CancellationToken.None);
        Assert.AreEqual("Plenário", aprovados.Registros.Single().Orgao);
        Assert.AreEqual("2601498", rejeitados.Registros.Single().Chave);
        Assert.AreEqual("Lei nº 15484/2026", leis.Registros.Single().Papel);
        Assert.Contains("DOU", leis.Registros.Single().Descricao);
    }

    [TestMethod]
    public async Task SenadoExigeDecisaoFinalOuLeiIdentificadaParaDesfechos()
    {
        using var http = CriarHttp(_ => """
            [{"id":1,"casaIdentificadora":"SF","identificacao":"PL 1/2026","dataDeliberacao":"2026-03-03",
              "siglaTipoDeliberacao":"APROVADA_EM_COMISSAO_TERMINATIVA","normaGerada":"Lei nº 15.200 de 04/03/2026"},
             {"id":2,"casaIdentificadora":"SF","identificacao":"PL 2/2026","dataDeliberacao":"2026-02-05",
              "siglaTipoDeliberacao":"REJEITADO_PLENARIO"},
             {"id":3,"casaIdentificadora":"SF","identificacao":"PL 3/2026","dataDeliberacao":"2026-02-05",
              "siglaTipoDeliberacao":"REJEITADO_COMISSAO_NAO_TERM"},
             {"id":4,"casaIdentificadora":"SF","identificacao":"PL 4/2026","normaGerada":"Decreto Legislativo nº 1 de 01/01/2026"}]
            """);
        var cliente = new SenadoApiClient(http);
        var aprovados = await cliente.ConsultarAtuacaoAsync(IndicadorAtuacao.Aprovados, 2026, 0, CancellationToken.None);
        var rejeitados = await cliente.ConsultarAtuacaoAsync(IndicadorAtuacao.Rejeitados, 2026, 0, CancellationToken.None);
        var leis = await cliente.ConsultarAtuacaoAsync(IndicadorAtuacao.Leis, 2026, 0, CancellationToken.None);
        Assert.AreEqual("1", aprovados.Registros.Single().Chave);
        Assert.AreEqual("2", rejeitados.Registros.Single().Chave);
        Assert.AreEqual("1", leis.Registros.Single().Chave);
    }

    [TestMethod]
    public async Task PresencaCamaraVinculaMatriculaEPreservaJustificativaDoDia()
    {
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var anoDaLegislatura = hoje.AddMonths(-1).Year;
        var legislatura = 57 + (int)Math.Floor((anoDaLegislatura - 2023) / 4d);
        var data = new DateOnly(anoDaLegislatura, (anoDaLegislatura - 2023) % 4 == 0 ? 2 : 1, 1);
        using var http = CriarHttp(endereco =>
        {
            if (endereco.AbsolutePath.EndsWith("ObterDeputados", StringComparison.Ordinal))
            {
                return "<deputados><deputado><ideCadastro>42</ideCadastro><matricula>529</matricula><nomeParlamentar>Álvaro</nomeParlamentar></deputado></deputados>";
            }

            Assert.Contains("numMatriculaParlamentar=529", endereco.Query);
            return string.Create(CultureInfo.InvariantCulture, $"""
                <parlamentar><legislatura>{legislatura}</legislatura><carteiraParlamentar>529</carteiraParlamentar>
                  <nomeParlamentar>Álvaro-PT/SP</nomeParlamentar><siglaPartido>PT </siglaPartido><siglaUF>SP</siglaUF>
                  <diasDeSessoes2><dia><data>{data:dd/MM/yyyy} 19:00:00</data>
                  <frequencianoDia>Ausência justificada</frequencianoDia><justificativa>Missão Autorizada</justificativa></dia>
                  </diasDeSessoes2></parlamentar>
                """);
        });

        var dias = await new CamaraApiClient(http).ConsultarAtuacaoAsync(IndicadorAtuacao.Presenca, anoDaLegislatura, 42, CancellationToken.None);
        var ausencia = dias.Registros.Single();
        Assert.AreEqual(data, ausencia.Data);
        Assert.AreEqual("Ausência justificada", ausencia.Papel);
        Assert.AreEqual("Missão Autorizada", ausencia.Descricao);
    }

    private static HttpClient CriarHttp(Func<Uri, string> resposta) =>
        new(new FonteOficial(resposta)) { BaseAddress = new Uri("https://dadosabertos.camara.leg.br/api/v2/") };

    private sealed class FonteOficial(Func<Uri, string> resposta) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(resposta(request.RequestUri!)) });
    }
}

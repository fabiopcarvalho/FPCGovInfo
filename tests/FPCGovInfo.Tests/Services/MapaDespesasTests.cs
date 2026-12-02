using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.Tests.Services;

[TestClass]
public sealed class MapaDespesasTests
{
    private const string Combustivel = "COMBUSTÍVEIS E LUBRIFICANTES";

    [TestMethod]
    public void MediaRegionalUsaCompetenciasDistintasEPreservaOSinalEORecorte()
    {
        var analise = new AnaliseDespesas([
            Deputado(1, " sp ", [Despesa(1, 100), Despesa(3, 300), Despesa(1, 700, "TELEFONIA")]),
            Deputado(2, "RJ", [Despesa(1, -40)]),
            Deputado(3, "RS", [Despesa(1, -100)]),
            Deputado(4, string.Empty, [Despesa(1, 20)])
        ]);
        var categoria = analise.Categorias.Single(item => item.Rubrica == Combustivel);
        var consulta = new ConsultaGraficoDespesas(TipoGraficoDespesas.Mapa, 2026, 0, string.Empty, categoria,
            Mapa: new(MetricaMapaDespesas.MediaMensal, EscalaMapaDespesas.Regiao));
        var resultado = analise.Executar(consulta);
        Assert.IsNotNull(resultado.Mapa);
        var sudeste = resultado.Linhas.Single(linha => linha.AreaMapa == "Sudeste");
        Assert.AreEqual(360m, sudeste.Total);
        Assert.AreEqual(180m, sudeste.ValorExibido);
        Assert.AreEqual(-100m, resultado.Linhas.Single(linha => linha.AreaMapa == "Sul").ValorExibido);
        Assert.AreEqual(2, resultado.Mapa.Areas.Single(area => area.Chave == "Sudeste").Meses);
        Assert.Contains("Sem UF válida", resultado.Legenda);
        var detalhe = analise.Detalhar(sudeste.Nome, sudeste.Recorte!);
        Assert.HasCount(3, detalhe.Lancamentos);
        Assert.AreEqual(sudeste.Total, detalhe.Lancamentos.Sum(item => item.Despesa.ValorLiquido));

        var janeiro = analise.Executar(consulta with { Mes = 1, Mapa = new(Escala: EscalaMapaDespesas.Uf) });
        Assert.HasCount(3, janeiro.Linhas);
        Assert.AreEqual(100m, janeiro.Linhas.Single(linha => linha.AreaMapa == "SP").ValorExibido);
        Assert.AreEqual(-40m, janeiro.Linhas.Single(linha => linha.AreaMapa == "RJ").ValorExibido);
    }

    [TestMethod]
    public void TopDoSenadoLimitaPorParlamentarEAgrupaMarcadoresPorUf()
    {
        var cadastro = Enumerable.Range(1, 13).Select(id => new Senador(id, $"Senador {id:00}", "ABC",
            id >= 9 ? "AC" : "DF", "", "")).ToArray();
        var despesas = cadastro.Select(senador => new DespesaSenado(senador.Codigo, senador.Codigo, 2026, 2,
            "Passagens", null, "", "", "", "", senador.Codigo)).Append(
                new DespesaSenado(50, 50, 2026, 2, "Passagens", null, "", "", "", "", 900m)).ToArray();
        var analise = new AnaliseDespesasSenado(2026, new RecorteSenado(cadastro, despesas, DateTimeOffset.UnixEpoch));
        var consulta = new ConsultaGraficoDespesas(TipoGraficoDespesas.Mapa, 2026, 2, "ABC", CategoriaGraficoDespesas.Todas,
            Mapa: new(MetricaMapaDespesas.Top));
        var resultado = analise.Graficos.Executar(consulta);
        Assert.IsNotNull(resultado.Mapa);
        Assert.HasCount(10, resultado.Linhas);
        Assert.AreEqual(13m, resultado.Linhas[0].Total);
        Assert.AreEqual(4m, resultado.Linhas[^1].Total);
        Assert.AreEqual(5, resultado.Mapa.Areas.Single(area => area.Chave == "AC").Parlamentares);
        Assert.AreEqual(5, resultado.Mapa.Areas.Single(area => area.Chave == "DF").Parlamentares);
        var linha = resultado.Linhas[0];
        Assert.AreEqual(13, analise.Detalhar(linha.Nome, linha.Recorte!).Lancamentos.Single().CodigoSenador);
        var todos = analise.Graficos.Executar(consulta with { Mapa = new(MetricaMapaDespesas.Top, Top: 0) });
        Assert.HasCount(13, todos.Linhas);
        Assert.IsEmpty(analise.Graficos.Executar(consulta with { Mes = 4 }).Linhas);
    }

    private static Deputado Deputado(int id, string uf, Despesa[] despesas) =>
        new() { Id = id, Nome = $"Deputado {id}", SiglaUF = uf, SiglaPartido = "ABC", Despesas = [.. despesas] };

    private static Despesa Despesa(int mes, decimal valor, string categoria = Combustivel) =>
        new() { Ano = 2026, Mes = mes, ValorLiquido = valor, TipoDespesa = categoria };
}

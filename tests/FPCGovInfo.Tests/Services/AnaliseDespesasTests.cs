using FPCGovInfo.Models;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.Services;

[TestClass]
public sealed class AnaliseDespesasTests
{
    private const string Combustiveis = "COMBUSTÍVEIS E LUBRIFICANTES";
    private const string Hospedagem = "HOSPEDAGEM";

    [TestMethod]
    public void PartidosRespeitamAnoCategoriaMesEOrdemDoTotalLiquido()
    {
        var analise = new AnaliseDespesas([
            Deputado(1, "ABC", Despesa(Combustiveis + ".", 1, 500), Despesa(Combustiveis, 1, -20),
                Despesa(Hospedagem, 1, 900), Despesa(Combustiveis, 2, 900), Despesa(Combustiveis, 1, 900, 2025)),
            Deputado(2, "ABC", Despesa(Combustiveis, 1, 120)),
            Deputado(3, "DEF", Despesa(Combustiveis, 1, 300))
        ]);
        var filtro = new ConsultaGraficoDespesas(TipoGraficoDespesas.Ranking, 2026, 1, "",
            analise.Categorias.Single(item => item.Rubrica == Combustiveis), MediaPorDeputado: false);

        var maiores = analise.Executar(filtro);
        var menores = analise.Executar(filtro with { MenoresPrimeiro = true });
        var unico = analise.Executar(filtro with { Partido = "DEF" });

        Assert.AreEqual("ABC", maiores.Linhas[0].Nome);
        Assert.AreEqual(600m, maiores.Linhas[0].Total);
        Assert.AreEqual(3, maiores.Linhas[0].Registros);
        Assert.AreEqual("DEF", menores.Linhas[0].Nome);
        Assert.AreEqual(300m, unico.Linhas.Single().Total);
    }

    [TestMethod]
    public void MediaPorPartidoUsaBancadaCompletaMesmoComFiltroDeCategoria()
    {
        var analise = new AnaliseDespesas([
            Deputado(1, "ABC", Despesa(Combustiveis, 1, 100_000)),
            Deputado(2, "ABC", Despesa(Hospedagem, 1, 5_000)),
            .. Enumerable.Range(3, 8).Select(id => Deputado(id, "ABC")),
            Deputado(11, "DEF", Despesa(Combustiveis, 1, 50_000)),
            Deputado(12, "DEF", Despesa(Combustiveis, 2, 10_000))
        ]);
        var filtro = new ConsultaGraficoDespesas(TipoGraficoDespesas.Ranking, 2026, 1, "",
            analise.Categorias.Single(item => item.Rubrica == Combustiveis));

        var medias = analise.Executar(filtro);
        var menoresMedias = analise.Executar(filtro with { MenoresPrimeiro = true });
        var totais = analise.Executar(filtro with { MediaPorDeputado = false });

        Assert.AreEqual("Média por deputado", medias.RotuloValor);
        Assert.AreEqual("DEF", medias.Linhas[0].Nome);
        Assert.AreEqual(50_000m, medias.Linhas[0].Total);
        Assert.AreEqual(25_000m, medias.Linhas[0].ValorExibido);
        Assert.AreEqual(25_000m, medias.Pontos[0].Valor);
        Assert.Contains("10 na bancada", medias.Linhas[1].Detalhe);
        Assert.AreEqual("ABC", menoresMedias.Pontos[0].Nome);
        Assert.AreEqual(10_000m, menoresMedias.Pontos[0].Valor);
        Assert.AreEqual("Total líquido", totais.RotuloValor);
        Assert.AreEqual("ABC", totais.Pontos[0].Nome);
        Assert.AreEqual(100_000m, totais.Pontos[0].Valor);
    }

    [TestMethod]
    public void LimiteEhEstritoEAplicadoPorDeputadoDepoisDeSomarRegistrosNoMes()
    {
        var analise = new AnaliseDespesas([
            Deputado(1, "ABC", Despesa(Combustiveis, 1, 600), Despesa(Combustiveis, 1, 450),
                Despesa(Combustiveis, 2, 1000), Despesa(Hospedagem, 2, 100)),
            Deputado(2, "ABC", Despesa(Combustiveis, 1, 500), Despesa(Combustiveis, 2, 600)),
            Deputado(3, "DEF", Despesa(Combustiveis, 1, 1250), Despesa(Combustiveis, 1, -200))
        ]);
        var filtro = new ConsultaGraficoDespesas(
            TipoGraficoDespesas.AcimaDoLimite, 2026, 0, "", new("Combustíveis", Combustiveis),
            AgrupamentoGraficoDespesas.Deputado, Limite: 1000m);
        var resultado = analise.Executar(filtro);
        var partidos = analise.Executar(filtro with { Agrupamento = AgrupamentoGraficoDespesas.Partido });

        Assert.HasCount(2, resultado.Linhas);
        Assert.AreEqual("janeiro · ID 1", resultado.Linhas[0].Detalhe);
        Assert.AreEqual("Deputado 1 · ABC", resultado.Linhas[0].Nome);
        Assert.IsTrue(resultado.Linhas.All(item => item.Total == 1050m));
        Assert.AreEqual(2m, resultado.Pontos[0].Valor);
        Assert.AreEqual(0m, resultado.Pontos[1].Valor);
        Assert.AreEqual(1600m, partidos.Linhas.Single(item => item.Detalhe.StartsWith("fevereiro", StringComparison.Ordinal)).Total);
        Assert.AreEqual(1m, partidos.Pontos[1].Valor);
    }

    [TestMethod]
    public void ViagensAgrupaPassagensEHospedagemPorMesDeCompetencia()
    {
        var analise = new AnaliseDespesas([
            Deputado(1, "ABC", Despesa("PASSAGEM AÉREA - RPA", 2, 600), Despesa("PASSAGENS TERRESTRES", 2, 40),
                Despesa(Hospedagem, 2, 150), Despesa(Combustiveis, 2, 500), Despesa(Hospedagem, 3, 70))
        ]);
        var resultado = analise.Executar(new ConsultaGraficoDespesas(
            TipoGraficoDespesas.Mensal, 2026, 0, "", CategoriaGraficoDespesas.GrupoViagens));

        Assert.HasCount(2, resultado.Pontos);
        Assert.AreEqual("ABC", resultado.Linhas[0].Nome);
        Assert.Contains("fevereiro", resultado.Linhas[0].Detalhe);
        Assert.AreEqual(790m, resultado.Pontos[0].Valor);
        Assert.AreEqual(70m, resultado.Pontos[1].Valor);
    }

    [TestMethod]
    public void EvolucaoMensalAgrupaTotaisLiquidosPorPartidoDepoisDeAplicarFiltros()
    {
        var analise = new AnaliseDespesas([
            Deputado(1, "ABC", Despesa(Combustiveis, 3, 500), Despesa(Combustiveis, 3, -30),
                Despesa(Combustiveis, 1, 700), Despesa(Combustiveis, 3, 800, 2025)),
            Deputado(2, "ABC", Despesa(Combustiveis, 3, 50), Despesa(Hospedagem, 3, 900)),
            Deputado(3, "DEF", Despesa(Combustiveis, 3, -15))
        ]);
        var filtro = new ConsultaGraficoDespesas(TipoGraficoDespesas.Mensal, 2026, 0, "",
            new("Combustíveis", Combustiveis));

        var agrupado = analise.Executar(filtro);
        var porDeputado = analise.Executar(filtro with { Agrupamento = AgrupamentoGraficoDespesas.Deputado, Limite = 1000m });
        var marco = analise.Executar(filtro with { Mes = 3 });
        var partido = analise.Executar(filtro with { Partido = "DEF" });

        CollectionAssert.AreEqual(new[]
        {
            new PontoGraficoDespesas("jan", 700m, "ABC"),
            new PontoGraficoDespesas("mar", 520m, "ABC"),
            new PontoGraficoDespesas("mar", -15m, "DEF")
        }, agrupado.Pontos.ToArray());
        Assert.AreEqual("ABC", agrupado.Linhas[1].Nome);
        Assert.AreEqual("março · 2 com registros", agrupado.Linhas[1].Detalhe);
        Assert.AreEqual(3, agrupado.Linhas[1].Registros);
        Assert.AreEqual("Total líquido", agrupado.RotuloValor);
        Assert.HasCount(2, porDeputado.Pontos);
        Assert.AreEqual(470m, porDeputado.Pontos.Single(ponto => ponto.Nome == "mar").Valor);
        Assert.IsTrue(porDeputado.Pontos.All(ponto => ponto.Serie == "Deputado 1 · ABC"));
        Assert.HasCount(2, marco.Pontos);
        Assert.AreEqual(-15m, partido.Linhas.Single().Total);
        Assert.IsEmpty(analise.Executar(filtro with { Mes = 2 }).Pontos);
    }

    [TestMethod]
    public void PizzaAgrupaFatiasPositivasEPreservaCreditosNaTabela()
    {
        var analise = new AnaliseDespesas(
            Enumerable.Range(1, 12).Select(id => Deputado(id, $"P{id}", Despesa($"Rubrica {id}", 1, id == 12 ? -10 : 10))));
        var filtro = new ConsultaGraficoDespesas(TipoGraficoDespesas.Composicao, 2026, 0, "", CategoriaGraficoDespesas.Todas, Limite: 0);
        var composicao = analise.Executar(filtro);
        var porCategoria = analise.Executar(filtro with { FatiasPorCategoria = true });
        var porDeputado = analise.Executar(filtro with { Agrupamento = AgrupamentoGraficoDespesas.Deputado });

        Assert.HasCount(12, composicao.Linhas);
        Assert.AreEqual(-10m, composicao.Linhas[^1].Total);
        Assert.HasCount(10, composicao.Pontos);
        Assert.AreEqual("Demais", composicao.Pontos[^1].Nome);
        Assert.AreEqual(20m, composicao.Pontos[^1].Valor);
        Assert.AreEqual(110m, composicao.Pontos.Sum(item => item.Valor));
        Assert.AreEqual("P12", composicao.Linhas[^1].Nome);
        Assert.AreEqual("Rubrica 12", porCategoria.Linhas[^1].Nome);
        Assert.AreEqual("Deputado 12 · P12", porDeputado.Linhas[^1].Nome);
    }

    [TestMethod]
    public void LimiteUsaFormatoBrasileiroEApresentaMensagemQuandoInvalido()
    {
        var viewModel = new ChartsWindowViewModel(new AnaliseDespesas([
            Deputado(1, "ABC", Despesa(Combustiveis, 1, 1000.50m))
        ]))
        {
            Tipo = TipoGraficoDespesas.AcimaDoLimite,
            Limite = "1.000,50"
        };
        Assert.IsEmpty(viewModel.Resultado.Linhas);

        viewModel.Limite = "1.000,49";
        Assert.HasCount(1, viewModel.Resultado.Linhas);

        viewModel.Limite = "inválido";
        Assert.Contains("Informe um valor em reais", viewModel.ResumoCorte);
        Assert.IsEmpty(viewModel.Resultado.Pontos);
        viewModel.LimparFiltrosCommand.Execute(null);
        Assert.HasCount(1, viewModel.Resultado.Linhas);
    }

    [TestMethod]
    [DataRow(TipoGraficoDespesas.Ranking)]
    [DataRow(TipoGraficoDespesas.Composicao)]
    [DataRow(TipoGraficoDespesas.Mensal)]
    [DataRow(TipoGraficoDespesas.AcimaDoLimite)]
    public void CorteSugeridoRespeitaCategoriaEDesempataPeloIdentificador(TipoGraficoDespesas tipo)
    {
        var deputados = Enumerable.Range(1, 12).Reverse().Select(id =>
        {
            var deputado = Deputado(id, "ABC", Despesa(Combustiveis, 1, 100), Despesa(Hospedagem, 1, id * 50));
            deputado.Nome = "Mesmo nome parlamentar";
            return deputado;
        });
        var analise = new AnaliseDespesas(deputados);
        var filtro = new ConsultaGraficoDespesas(tipo, 2026, 0, "", new("Combustíveis", Combustiveis),
            AgrupamentoGraficoDespesas.Deputado);

        var resultado = analise.Executar(filtro);
        Assert.AreEqual(12, resultado.TotalGrupos);
        Assert.AreEqual(10, resultado.GruposSelecionados);
        Assert.AreEqual(100m, resultado.CorteSugerido);
        Assert.IsTrue(resultado.EmpateNoCorte);
        Assert.HasCount(10, resultado.Linhas);
        Assert.HasCount(10, resultado.Linhas.Select(linha => linha.Nome).Distinct().ToArray());
        Assert.EndsWith("ID 10", resultado.Linhas[^1].Nome);

        var hospedagem = analise.Executar(filtro with { Categoria = new("Hospedagem", Hospedagem) });
        Assert.AreEqual(150m, hospedagem.CorteSugerido);
        Assert.IsFalse(hospedagem.EmpateNoCorte);
        Assert.EndsWith("ID 12", hospedagem.Linhas[0].Nome);
    }

    [TestMethod]
    public void CorteMensalSugeridoUsaPicoDosGruposEAplicaOValorPorMes()
    {
        var analise = new AnaliseDespesas([
            .. Enumerable.Range(1, 10).Select(id => Deputado(id, $"P{id}",
                Despesa(Combustiveis, 1, 100 + id), Despesa(Combustiveis, 2, 20))),
            Deputado(11, "PTS", Despesa(Combustiveis, 1, 95), Despesa(Combustiveis, 2, 99))
        ]);
        var filtro = new ConsultaGraficoDespesas(TipoGraficoDespesas.AcimaDoLimite, 2026, 0, "", CategoriaGraficoDespesas.Todas);

        var resultado = analise.Executar(filtro);
        Assert.AreEqual(101m, resultado.CorteSugerido);
        Assert.AreEqual(10m, resultado.Pontos[0].Valor);
        Assert.AreEqual(0m, resultado.Pontos[1].Valor);
        Assert.HasCount(10, resultado.Linhas);
        Assert.IsFalse(resultado.Linhas.Any(linha => linha.Nome == "PTS"));
    }

    [TestMethod]
    public void ZeroMantemOsDozeMesesEPermitePaginarTodosOs513Deputados()
    {
        var analise = new AnaliseDespesas(Enumerable.Range(1, 513).Select(id => Deputado(id, "ABC",
            Enumerable.Range(1, 12).Select(mes => Despesa(Combustiveis, mes, id - 2)).ToArray())));
        var filtro = new ConsultaGraficoDespesas(TipoGraficoDespesas.Mensal, 2026, 0, "", CategoriaGraficoDespesas.Todas,
            AgrupamentoGraficoDespesas.Deputado, Limite: 0);

        var primeira = analise.Executar(filtro);
        var ultima = analise.Executar(filtro with { PaginaGrafico = 999 });
        var ranking = analise.Executar(filtro with { Tipo = TipoGraficoDespesas.Ranking, PaginaGrafico = 51 });
        var limiteMensal = analise.Executar(filtro with { Tipo = TipoGraficoDespesas.AcimaDoLimite });

        Assert.HasCount(12 * 513, primeira.Linhas);
        Assert.HasCount(12, primeira.MesesEixo!);
        Assert.HasCount(120, primeira.Pontos);
        Assert.AreEqual(52, ultima.TotalPaginasGrafico);
        Assert.AreEqual(51, ultima.PaginaGrafico);
        Assert.HasCount(36, ultima.Pontos);
        Assert.IsTrue(ultima.Pontos.Any(ponto => ponto.Valor == -1m));
        Assert.IsTrue(ultima.Pontos.Any(ponto => ponto.Valor == 0m));
        Assert.HasCount(513, ranking.Linhas);
        Assert.HasCount(3, ranking.Pontos);
        Assert.AreEqual(-12m, ranking.Pontos[^1].Valor);
        Assert.HasCount(12 * 513, limiteMensal.Linhas);
        Assert.IsTrue(limiteMensal.Pontos.All(ponto => ponto.Valor == 513m));
    }

    [TestMethod]
    public void CorteManualPersisteNoRecorteEVoltaAoAutomaticoQuandoMudaABase()
    {
        var viewModel = new ChartsWindowViewModel(new AnaliseDespesas([
            Deputado(1, "ABC", Despesa(Combustiveis, 1, 100)),
            Deputado(2, "ABC", Despesa(Combustiveis, 2, 50))
        ]));
        viewModel.Agrupamento = AgrupamentoGraficoDespesas.Deputado;
        viewModel.Limite = "100,00";
        Assert.AreEqual(100m, viewModel.Resultado.Linhas.Single().Total);
        viewModel.Mes = 2;
        Assert.AreEqual("100,00", viewModel.Limite);
        Assert.IsEmpty(viewModel.Resultado.Linhas);

        viewModel.Tipo = TipoGraficoDespesas.AcimaDoLimite;
        Assert.Contains("Sugerido", viewModel.ResumoCorte);
        Assert.AreEqual(50m, viewModel.Resultado.Linhas.Single().Total);
        viewModel.Limite = "100,00";
        Assert.IsTrue(viewModel.UsarSugestaoCommand.CanExecute(null));
        viewModel.UsarSugestaoCommand.Execute(null);
        Assert.AreEqual(50m, viewModel.Resultado.Linhas.Single().Total);

        viewModel.Limite = "100,00";
        viewModel.Agrupamento = AgrupamentoGraficoDespesas.Partido;
        Assert.Contains("Sugerido", viewModel.ResumoCorte);
        Assert.AreEqual("ABC", viewModel.Resultado.Linhas.Single().Nome);
    }

    [TestMethod]
    public void CorteNegativoSugeridoPreservaSinalEZeroListaTodos()
    {
        var viewModel = new ChartsWindowViewModel(new AnaliseDespesas(Enumerable.Range(1, 12)
            .Select(id => Deputado(id, "ABC", Despesa(Combustiveis, 1, -id)))))
        {
            Agrupamento = AgrupamentoGraficoDespesas.Deputado
        };

        Assert.AreEqual(-10m, viewModel.Resultado.CorteSugerido);
        Assert.HasCount(10, viewModel.Resultado.Linhas);
        Assert.AreEqual(string.Empty, viewModel.Limite);
        Assert.Contains("Corte de -R$", viewModel.ResumoCorte);

        viewModel.Tipo = TipoGraficoDespesas.Composicao;
        viewModel.Limite = "0";
        Assert.HasCount(12, viewModel.Resultado.Linhas);
        Assert.IsEmpty(viewModel.Resultado.Pontos);
    }

    private static Deputado Deputado(int id, string partido, params Despesa[] despesas) =>
        new() { Id = id, Nome = $"Deputado {id}", SiglaPartido = partido, Despesas = [.. despesas] };

    private static Despesa Despesa(string tipo, int mes, decimal valor, int ano = 2026) =>
        new() { TipoDespesa = tipo, Ano = ano, Mes = mes, ValorLiquido = valor };
}

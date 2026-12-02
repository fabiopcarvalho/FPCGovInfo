using FPCGovInfo.Models;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.Services;

[TestClass]
public sealed class AnaliseDespesasSenadoTests
{
    private const string Locomocao = "Locomoção, hospedagem, alimentação, combustíveis e lubrificantes";
    private const string Passagens = "Passagens aéreas, aquáticas e terrestres nacionais";

    [TestMethod]
    public void MantemRubricasOficiaisEAtribuiCoberturaSomenteAoCadastroDoAno()
    {
        var analise = CriarAnalise();
        var vm = new ChartsWindowViewModel(analise, _ => { }) { Limite = "0" };
        Assert.AreEqual(2026, vm.Ano);
        Assert.IsTrue(vm.Agrupamentos.Any(opcao => opcao.Nome == "Senador"));
        Assert.IsFalse(vm.Categorias.Any(categoria => categoria.Viagens));
        Assert.IsTrue(vm.Categorias.Any(categoria => categoria.Nome == Locomocao));
        Assert.IsTrue(vm.Categorias.Any(categoria => categoria.Nome == Passagens));
        Assert.IsTrue(vm.Categorias.Any(categoria => categoria.Nome == "Sem categoria"));
        Assert.IsTrue(vm.Categorias.Any(categoria => categoria.Nome == "Serviços de Segurança Privada"));
        Assert.DoesNotContain("2025", vm.Cobertura);
        Assert.Contains("2/3", vm.Cobertura);
        Assert.Contains("5 lançamentos vinculados", vm.Cobertura);
        Assert.Contains("R$ 905,00", vm.Cobertura);
        Assert.Contains("1 lançamento, 1 código (R$ 400,00)", vm.Cobertura);

        vm.Categoria = vm.Categorias.Single(categoria => categoria.Nome == Locomocao);
        var linhaAbc = vm.Resultado.Linhas.Single(linha => linha.Nome == "ABC");
        Assert.AreEqual(200m, linhaAbc.Total);
        Assert.AreEqual(100m, linhaAbc.ValorExibido);
        Assert.AreEqual("Média por senador", vm.Resultado.RotuloValor);
        vm.MediaPorDeputado = false;
        Assert.AreEqual(200m, vm.Resultado.Linhas.Single(linha => linha.Nome == "ABC").ValorExibido);
        vm.Tipo = TipoGraficoDespesas.Composicao;
        vm.FatiasPorCategoria = true;
        Assert.AreEqual(Locomocao, vm.Resultado.Linhas.Single().Nome);
        vm.Categoria = vm.Categorias.Single(categoria => categoria.Nome == "Serviços de Segurança Privada");
        Assert.IsEmpty(vm.Resultado.Linhas);
    }

    [TestMethod]
    [DataRow(TipoGraficoDespesas.Ranking, AgrupamentoGraficoDespesas.Partido)]
    [DataRow(TipoGraficoDespesas.Ranking, AgrupamentoGraficoDespesas.Deputado)]
    [DataRow(TipoGraficoDespesas.Composicao, AgrupamentoGraficoDespesas.Partido)]
    [DataRow(TipoGraficoDespesas.Composicao, AgrupamentoGraficoDespesas.Deputado)]
    [DataRow(TipoGraficoDespesas.Mensal, AgrupamentoGraficoDespesas.Partido)]
    [DataRow(TipoGraficoDespesas.Mensal, AgrupamentoGraficoDespesas.Deputado)]
    [DataRow(TipoGraficoDespesas.AcimaDoLimite, AgrupamentoGraficoDespesas.Partido)]
    [DataRow(TipoGraficoDespesas.AcimaDoLimite, AgrupamentoGraficoDespesas.Deputado)]
    public void GraficosAbremDetalhesComOMesmoRecorteDaLinha(TipoGraficoDespesas tipo, AgrupamentoGraficoDespesas agrupamento)
    {
        var analise = CriarAnalise();
        DetalhamentoDespesasSenado? detalhes = null;
        var vm = new ChartsWindowViewModel(analise, resultado => detalhes = resultado)
        {
            Tipo = tipo,
            Agrupamento = agrupamento,
            Partido = "ABC",
            Limite = "0"
        };
        vm.Categoria = vm.Categorias.Single(categoria => categoria.Nome == Locomocao);
        var mensal = tipo is TipoGraficoDespesas.Mensal or TipoGraficoDespesas.AcimaDoLimite;
        foreach (var linha in vm.Resultado.Linhas)
        {
            Assert.IsTrue(vm.VerDespesasCommand.CanExecute(linha));
            vm.VerDespesasCommand.Execute(linha);
            Assert.IsNotNull(detalhes);
            Assert.AreEqual(agrupamento == AgrupamentoGraficoDespesas.Deputado, detalhes.Recorte.DeputadoId.HasValue);
            Assert.AreEqual(mensal, detalhes.Recorte.Mes != 0);
            Assert.HasCount(linha.Registros, detalhes.Lancamentos);
            Assert.AreEqual(linha.Total, detalhes.Lancamentos.Sum(item => item.Despesa.ValorReembolsado));
            Assert.IsTrue(detalhes.Lancamentos.All(item => item.CodigoSenador == 1 && item.Categoria.Nome == Locomocao));
        }

        Assert.IsNotEmpty(vm.Resultado.Linhas);
        if (mensal)
        {
            Assert.IsTrue(vm.Resultado.Linhas.Any(linha => linha.Total == -100m));
        }
    }

    [TestMethod]
    public void CorteMensalManualContaSomenteReembolsosAcimaDoValor()
    {
        var analise = CriarAnalise();
        var consulta = new ConsultaGraficoDespesas(TipoGraficoDespesas.AcimaDoLimite, 2026, 0, string.Empty,
            CategoriaGraficoDespesas.Todas, AgrupamentoGraficoDespesas.Deputado, Limite: 500m);
        var resultado = analise.Graficos.Executar(consulta);
        Assert.AreEqual("Senadores que passaram no corte", resultado.RotuloSerie);
        Assert.AreEqual(550m, resultado.Linhas.Single().Total);
        Assert.IsEmpty(analise.Graficos.Executar(consulta with { Limite = 550m }).Linhas);
    }

    private static AnaliseDespesasSenado CriarAnalise() => new(2026, new RecorteSenado(
        [new(1, "Ana", "ABC", "PE", "", ""), new(2, "Bia", "ABC", "SC", "", ""), new(3, "Caio", "DEF", "SP", "", "")],
        [Despesa(1, 1, 1, Locomocao, 300m), Despesa(2, 1, 2, Locomocao, -100m), Despesa(3, 1, 1, Passagens, 250m),
         Despesa(4, 3, 1, Passagens, 450m), Despesa(5, 3, 2, "", 5m), Despesa(6, 9, 1, "Serviços de Segurança Privada", 400m),
         Despesa(7, 1, 1, Passagens, 2000m, 2025)], DateTimeOffset.UnixEpoch));

    private static DespesaSenado Despesa(int id, int senador, int mes, string categoria, decimal valor, int ano = 2026) =>
        new(id, senador, ano, mes, categoria, null, "Fornecedor", "", "NF", "", valor);
}

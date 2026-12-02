using FPCGovInfo.Models;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.Services;

[TestClass]
public sealed class DetalhamentoDespesasTests
{
    private const string Passagens = "PASSAGEM AÉREA";
    private const string Hospedagem = "HOSPEDAGEM";

    [TestMethod]
    [DataRow(TipoGraficoDespesas.Ranking, AgrupamentoGraficoDespesas.Partido)]
    [DataRow(TipoGraficoDespesas.Ranking, AgrupamentoGraficoDespesas.Deputado)]
    [DataRow(TipoGraficoDespesas.Composicao, AgrupamentoGraficoDespesas.Partido)]
    [DataRow(TipoGraficoDespesas.Composicao, AgrupamentoGraficoDespesas.Deputado)]
    [DataRow(TipoGraficoDespesas.Mensal, AgrupamentoGraficoDespesas.Partido)]
    [DataRow(TipoGraficoDespesas.Mensal, AgrupamentoGraficoDespesas.Deputado)]
    [DataRow(TipoGraficoDespesas.AcimaDoLimite, AgrupamentoGraficoDespesas.Partido)]
    [DataRow(TipoGraficoDespesas.AcimaDoLimite, AgrupamentoGraficoDespesas.Deputado)]
    public void LancamentosReproduzemTotalEContagemDasLinhas(TipoGraficoDespesas tipo, AgrupamentoGraficoDespesas agrupamento)
    {
        var analise = new AnaliseDespesas(Cadastro());
        var consulta = new ConsultaGraficoDespesas(tipo, 2026, 0, "ABC", CategoriaGraficoDespesas.GrupoViagens,
            agrupamento, Limite: 0);
        var resultado = analise.Executar(consulta);
        var porMes = tipo is TipoGraficoDespesas.Mensal or TipoGraficoDespesas.AcimaDoLimite;
        Assert.IsNotEmpty(resultado.Linhas);
        Assert.AreEqual(tipo == TipoGraficoDespesas.Ranking && agrupamento == AgrupamentoGraficoDespesas.Partido
            ? "Média por deputado" : "Total líquido", resultado.RotuloValor);

        foreach (var linha in resultado.Linhas)
        {
            var recorte = linha.Recorte!;
            Assert.AreEqual(agrupamento == AgrupamentoGraficoDespesas.Deputado, recorte.DeputadoId.HasValue);
            Assert.AreEqual(porMes, recorte.Mes != 0);
            var detalhe = analise.Detalhar(linha.Nome, recorte);

            Assert.HasCount(linha.Registros, detalhe.Lancamentos);
            Assert.AreEqual(linha.Total, detalhe.Lancamentos.Sum(item => item.Despesa.ValorLiquido));
            Assert.IsTrue(detalhe.Lancamentos.All(item =>
                item.Partido == "ABC" && item.Despesa.Ano == 2026 &&
                (recorte.Mes == 0 || item.Despesa.Mes == recorte.Mes) &&
                (recorte.DeputadoId is null || item.DeputadoId == recorte.DeputadoId) &&
                consulta.Categoria.Aceita(item.Categoria.Rubrica!)));
        }
    }

    [TestMethod]
    public void DadosCarregadosContinuamConsistentesQuandoOParlamentarRecebeOutraLista()
    {
        var cadastro = Cadastro();
        var analise = new AnaliseDespesas(cadastro);
        var consulta = new ConsultaGraficoDespesas(TipoGraficoDespesas.Ranking, 2026, 1, "ABC", CategoriaGraficoDespesas.GrupoViagens,
            AgrupamentoGraficoDespesas.Deputado);
        var linha = analise.Executar(consulta).Linhas.Single(item => item.Recorte?.DeputadoId == 1);
        cadastro[0].Despesas.Clear();

        var detalhe = analise.Detalhar(linha.Nome, linha.Recorte!);
        Assert.HasCount(2, detalhe.Lancamentos);
        Assert.AreEqual(15m, detalhe.Lancamentos.Sum(item => item.Despesa.ValorLiquido));
        Assert.IsTrue(detalhe.Lancamentos.All(item => item.DeputadoId == 1 && item.Despesa.Mes == 1));
    }

    [TestMethod]
    public void LinhaDeCategoriaNaoDisparaDetalhamentoDeGrupo()
    {
        var aberturas = 0;
        var viewModel = new ChartsWindowViewModel(new AnaliseDespesas(Cadastro()), _ => aberturas++)
        {
            Tipo = TipoGraficoDespesas.Composicao,
            FatiasPorCategoria = true
        };
        var linha = viewModel.Resultado.Linhas[0];
        Assert.IsNull(linha.Recorte);
        Assert.IsFalse(viewModel.VerDespesasCommand.CanExecute(linha));
        viewModel.VerDespesasCommand.Execute(linha);
        Assert.AreEqual(0, aberturas);
    }

    private static Deputado[] Cadastro() =>
    [
        new()
        {
            Id = 1, Nome = "Nome repetido", SiglaPartido = "abc",
            Despesas =
            [
                Despesa(1, 20, Passagens + "."), Despesa(1, -5, Passagens), Despesa(2, 50, Hospedagem),
                Despesa(1, 99, Passagens, 2025), Despesa(1, 99, "COMBUSTÍVEIS"), Despesa(13, 99, Passagens)
            ]
        },
        new() { Id = 2, Nome = "Nome repetido", SiglaPartido = "ABC", Despesas = [Despesa(1, 35, Hospedagem)] },
        new() { Id = 3, Nome = "Outro partido", SiglaPartido = "DEF", Despesas = [Despesa(1, 200, Passagens)] }
    ];

    private static Despesa Despesa(int mes, decimal valor, string rubrica, int ano = 2026) =>
        new() { Ano = ano, Mes = mes, ValorLiquido = valor, TipoDespesa = rubrica };
}

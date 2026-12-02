using FPCGovInfo.Models;

namespace FPCGovInfo.Tests.Models;

[TestClass]
public sealed class PeriodoDeclaracaoDespesasTests
{
    [TestMethod]
    [DataRow(11)]
    [DataRow(12)]
    public void AnoAtualUsaMesDoCalendarioEContaCompetenciasDistintas(int mesAtual)
    {
        var periodo = PeriodoDeclaracaoDespesas.ParaAno(2026, new DateOnly(2026, mesAtual, 1));
        Despesa[] despesas =
        [
            new() { Ano = 2025, Mes = 12 },
            new() { Ano = 2026, Mes = 0 },
            new() { Ano = 2026, Mes = 2 },
            new() { Ano = 2026, Mes = 2 },
            new() { Ano = 2026, Mes = 3 },
            new() { Ano = 2026, Mes = 6 },
            new() { Ano = 2026, Mes = 8 },
            new() { Ano = 2026, Mes = 10 },
            new() { Ano = 2026, Mes = 13 }
        ];

        Assert.AreEqual(5, periodo.ContarMesesDeclarados(despesas));
        Assert.AreEqual(mesAtual, periodo.MesesDecorridos);
    }

    [TestMethod]
    public void AnoEncerradoTemDozeMesesEAnoAindaNaoImportadoUsaOAnoAtual()
    {
        var data = new DateOnly(2026, 11, 25);
        var anoEncerrado = PeriodoDeclaracaoDespesas.ParaAno(2025, data);
        var atual = PeriodoDeclaracaoDespesas.ParaAno(null, data);
        Despesa[] despesas = [new() { Ano = 2025, Mes = 12 }, new() { Ano = 2026, Mes = 12 }];

        Assert.AreEqual(12, anoEncerrado.MesesDecorridos);
        Assert.AreEqual(1, anoEncerrado.ContarMesesDeclarados(despesas));
        Assert.AreEqual(2026, atual.Ano);
        Assert.AreEqual(11, atual.MesesDecorridos);
        Assert.AreEqual(0, atual.ContarMesesDeclarados(despesas));
    }
}

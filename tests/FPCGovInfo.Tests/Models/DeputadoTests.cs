using FPCGovInfo.Models;

namespace FPCGovInfo.Tests.Models;

[TestClass]
public sealed class DeputadoTests
{
    [TestMethod]
    public void TotaisSomamValoresDasDespesas()
    {
        var deputado = new Deputado
        {
            Despesas =
            [
                new Despesa { ValorLiquido = 10.50m, ValorGlosa = 1.25m },
                new Despesa { ValorLiquido = 20.25m, ValorGlosa = 2.75m }
            ]
        };

        Assert.AreEqual(30.75m, deputado.TotalDespesasLiquido);
        Assert.AreEqual(4.00m, deputado.TotalDespesasGlosa);
    }

    [TestMethod]
    public void TotaisSaoZeroSemDespesas()
    {
        var deputado = new Deputado();

        Assert.AreEqual(0m, deputado.TotalDespesasLiquido);
        Assert.AreEqual(0m, deputado.TotalDespesasGlosa);
        Assert.AreEqual(0m, deputado.TotalDespesasNegativas);
        Assert.IsNull(deputado.MediaMensalDespesasLiquidas);
    }

    [TestMethod]
    public void TotalNegativoMantemSinalESomaSomenteOsValoresLiquidosNegativos()
    {
        var deputado = new Deputado();
        var propriedadesAlteradas = new List<string?>();
        deputado.PropertyChanged += (_, args) => propriedadesAlteradas.Add(args.PropertyName);

        deputado.RegistrarConsultaDeDespesas([
            new Despesa { ValorLiquido = 50m, ValorGlosa = 10m },
            new Despesa { ValorLiquido = -12.50m, ValorDocumento = 12.50m },
            new Despesa { ValorLiquido = 0m },
            new Despesa { ValorLiquido = -7.25m }
        ]);

        Assert.AreEqual(-19.75m, deputado.TotalDespesasNegativas);
        Assert.AreEqual(30.25m, deputado.TotalDespesasLiquido);
        CollectionAssert.Contains(propriedadesAlteradas, nameof(Deputado.TotalDespesasNegativas));
    }

    [TestMethod]
    public void MediaContaSomenteCompetenciasValidasEDistintas()
    {
        var deputado = new Deputado
        {
            Despesas =
            [
                new Despesa { Ano = 2025, Mes = 3, ValorLiquido = 100m },
                new Despesa { Ano = 2025, Mes = 3, ValorLiquido = -20m },
                new Despesa { Ano = 2026, Mes = 3, ValorLiquido = 40m },
                new Despesa { Ano = 2026, Mes = 6, ValorLiquido = 0m },
                new Despesa { Ano = 2026, Mes = 0, ValorLiquido = 1000m }
            ]
        };

        Assert.AreEqual(40m, deputado.MediaMensalDespesasLiquidas);
    }
}

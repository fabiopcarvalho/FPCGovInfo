using FPCGovInfo.Models;

namespace FPCGovInfo.Tests.Models;

[TestClass]
public sealed class CotaBaseCeapTests
{
    [TestMethod]
    public void TabelaContemAsVinteESeteUfsEVigenciaDoReajuste()
    {
        Assert.HasCount(27, CotaBaseCeap.Valores);
        Assert.HasCount(27, CotaBaseCeap.Valores.Select(cota => cota.Uf).Distinct().ToArray());
        Assert.AreEqual(new DateOnly(2026, 2, 20), CotaBaseCeap.Vigencia);
        Assert.AreEqual(9_392.00m, CotaBaseCeap.LimiteMensalCombustiveis);
        Assert.AreEqual(41_612.55m, CotaBaseCeap.Valores.Min(cota => cota.Valor));
        Assert.AreEqual(58_474.70m, CotaBaseCeap.Valores.Max(cota => cota.Valor));
        Assert.AreEqual(56_267.90m, CotaBaseCeap.ObterValor("RO"));
    }

    [TestMethod]
    public void DeputadoObtemCotaDaUfEAusenciaFicaSemValor()
    {
        var deputado = new Deputado { SiglaUF = " sp " };
        Assert.AreEqual(48_727.46m, deputado.CotaBaseMensal);

        deputado.SiglaUF = "NE";
        Assert.IsNull(deputado.CotaBaseMensal);
        Assert.IsNull(new Deputado().CotaBaseMensal);
        Assert.IsNull(CotaBaseCeap.ObterValor(null));
    }
}

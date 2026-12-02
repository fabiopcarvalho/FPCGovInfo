namespace FPCGovInfo.Models;

public readonly record struct PeriodoDeclaracaoDespesas(int Ano, int MesesDecorridos)
{
    public static PeriodoDeclaracaoDespesas ParaAno(int? anoImportado, DateOnly dataAtual)
    {
        var ano = anoImportado ?? dataAtual.Year;
        var meses = ano < dataAtual.Year ? 12 : ano == dataAtual.Year ? dataAtual.Month : 0;
        return new PeriodoDeclaracaoDespesas(ano, meses);
    }

    public int ContarMesesDeclarados(IEnumerable<Despesa> despesas)
    {
        ArgumentNullException.ThrowIfNull(despesas);
        var meses = new HashSet<int>();
        foreach (var despesa in despesas)
        {
            if (despesa.Ano == Ano && despesa.Mes >= 1 && despesa.Mes <= MesesDecorridos)
            {
                meses.Add(despesa.Mes);
            }
        }

        return meses.Count;
    }
}

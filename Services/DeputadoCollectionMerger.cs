using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public static class DeputadoCollectionMerger
{
    public static IReadOnlyList<Deputado> MergeFreshWithCachedExpenses(
        IReadOnlyList<Deputado> freshDeputados,
        IReadOnlyCollection<Deputado> cachedDeputados)
    {
        ArgumentNullException.ThrowIfNull(freshDeputados);
        ArgumentNullException.ThrowIfNull(cachedDeputados);

        var cachedById = cachedDeputados.ToDictionary(deputado => deputado.Id);
        foreach (var fresh in freshDeputados)
        {
            if (cachedById.TryGetValue(fresh.Id, out var cached))
            {
                if (cached.Despesas.Count > 0)
                {
                    fresh.Despesas = cached.Despesas;
                }

                fresh.SituacaoDespesas = cached.SituacaoDespesas;
            }
        }

        return freshDeputados;
    }
}

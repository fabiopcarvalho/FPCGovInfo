using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

public interface ICamaraApiClient
{
    Task<ProposicoesCamara> BaixarProposicoesAsync(int ano, CancellationToken cancellationToken);

    Task<IReadOnlyList<Deputado>> GetDeputadosAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Despesa>> GetDespesasAsync(
        int deputadoId,
        CancellationToken cancellationToken = default);
}

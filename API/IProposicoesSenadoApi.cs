using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

public interface IProposicoesSenadoApi
{
    Task<ProposicaoAssinada[]> ConsultarProposicoesAsync(int senador, int ano, CancellationToken cancellationToken);
    Task<DetalheProposicaoSenado> DetalharProposicaoAsync(int processoId, CancellationToken cancellationToken);
}

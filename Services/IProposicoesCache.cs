using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public sealed record ProposicoesImportadas<T>(DateTimeOffset AtualizadoEm, T Dados);

public interface IProposicoesCache
{
    ProposicoesImportadas<ProposicoesCamara>? LerProposicoesCamara(int ano);
    IReadOnlyDictionary<int, ProposicoesImportadas<ProposicaoAssinada[]>> LerProposicoesSenado(int ano);
    void SalvarProposicoesCamara(int ano, ProposicoesImportadas<ProposicoesCamara> importacao, CancellationToken cancellationToken);
    void SalvarProposicoesSenado(int ano, int senador, ProposicoesImportadas<ProposicaoAssinada[]> importacao, CancellationToken cancellationToken);
}

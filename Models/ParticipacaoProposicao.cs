namespace FPCGovInfo.Models;

public sealed record ParlamentarDaAnalise(int Id, string Nome, string Partido, string Uf);

public sealed record ParticipacaoProposicao(int ParlamentarId, int ProposicaoId, string Tipo, string Temas,
    bool ClassificacaoPendente);

public sealed record TotalParticipacaoParlamentar(string Nome, string Partido, string Uf, int Participacoes);

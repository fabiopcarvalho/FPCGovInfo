namespace FPCGovInfo.Models;

public sealed record ParlamentarDaAnalise(int Id, string Nome, string Partido, string Uf);

public sealed record ParticipacaoProposicao(int ParlamentarId, ProposicaoAssinada Vinculo);

public sealed record TotalParticipacaoParlamentar(ParlamentarDaAnalise Parlamentar, IReadOnlyList<ProposicaoAssinada> Materias)
{
    public string Nome => Parlamentar.Nome;
    public string Partido => Parlamentar.Partido;
    public string Uf => Parlamentar.Uf;
    public int Participacoes => Materias.Count;
}

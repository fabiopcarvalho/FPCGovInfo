namespace FPCGovInfo.Models;

public sealed record DetalheProposicaoSenado(string Temas, string? Situacao,
    IReadOnlyDictionary<int, int?> OrdensPorSenador, bool AutoriaParcial)
{
    public ProposicaoAssinada Aplicar(int senador, ProposicaoAssinada materia)
    {
        var temAutor = OrdensPorSenador.TryGetValue(senador, out var ordem);
        return materia with
        {
            Proposicao = materia.Proposicao with { Temas = Temas, Situacao = Situacao ?? materia.Proposicao.Situacao },
            Ordem = ordem,
            AutoriaParcial = AutoriaParcial || !temAutor,
            DetalheConsultado = true
        };
    }
}

using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed partial class ProposicoesViewModel
{
    internal Task<AnaliseProposicoes> CriarAnaliseAsync(CancellationToken token)
    {
        var ano = _ano;
        var cadastro = _cadastro.Select(pessoa => new ParlamentarDaAnalise(pessoa.Id, pessoa.Nome, pessoa.Partido, pessoa.Uf)).ToArray();
        return Task.Run(() => Senado ? AnalisarSenado(ano, cadastro) : AnalisarCamara(ano, cadastro), token);
    }

    private AnaliseProposicoes AnalisarCamara(int ano, ParlamentarDaAnalise[] cadastro)
    {
        var importacao = _cache.LerProposicoesCamara(ano);
        if (importacao is null)
        {
            return new AnaliseProposicoes(ano, false, cadastro, [], 0);
        }

        var dados = importacao.Dados;
        var participacoes = from vinculo in dados.Assinaturas
                            join materia in dados.Proposicoes on vinculo.ProposicaoId equals materia.Id
                            select new ParticipacaoProposicao(vinculo.ParlamentarId, materia.Id, materia.Tipo, materia.Temas, false);
        return new AnaliseProposicoes(ano, false, cadastro, participacoes, cadastro.Length, dados.MateriasSemCorrespondencia);
    }

    private AnaliseProposicoes AnalisarSenado(int ano, ParlamentarDaAnalise[] cadastro)
    {
        var dados = _cache.LerProposicoesSenado(ano);
        var consultados = cadastro.Where(pessoa => dados.ContainsKey(pessoa.Id)).ToArray();
        var participacoes = consultados.SelectMany(pessoa => dados[pessoa.Id].Dados.Select(item =>
            new ParticipacaoProposicao(pessoa.Id, item.Proposicao.Id, item.Proposicao.Tipo, item.Proposicao.Temas, !item.DetalheConsultado)));
        return new AnaliseProposicoes(ano, true, cadastro, participacoes, consultados.Length);
    }
}

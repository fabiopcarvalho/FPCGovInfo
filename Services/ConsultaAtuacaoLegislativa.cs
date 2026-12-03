using System.Globalization;
using System.IO;

using FPCGovInfo.Api;
using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

internal sealed class ConsultaAtuacaoLegislativa(IAtuacaoApi api, IProposicoesCache proposicoes, bool senado)
{
    public async Task<DadosAtuacao> AtualizarAsync(IndicadorAtuacao indicador, int ano, int parlamentar, CancellationToken token)
    {
        if (!senado && indicador == IndicadorAtuacao.Pareceres)
        {
            return PareceresCamara(ano, token);
        }

        if (!EhDesfecho(indicador))
        {
            return await api.ConsultarAtuacaoAsync(indicador, ano, parlamentar, token).ConfigureAwait(false);
        }

        var assinaturas = LerAssinaturas(ano);
        var dados = await api.ConsultarAtuacaoAsync(indicador, ano, parlamentar, token).ConfigureAwait(false);
        var autores = assinaturas.Vinculos.ToLookup(item => item.ProposicaoId.ToString(CultureInfo.InvariantCulture));
        var vinculados = dados.Registros.SelectMany(registro =>
            autores[registro.Chave].Select(autor => registro with { Parlamentar = autor.ParlamentarId }))
            .DistinctBy(item => (item.Parlamentar, item.Chave)).ToArray();
        return dados with
        {
            Registros = vinculados,
            CadastroCoberto = assinaturas.CadastroCoberto,
            Aviso = string.Join(" ", new[] { dados.Aviso, assinaturas.Aviso }.Where(aviso => aviso.Length > 0))
        };
    }

    private DadosAtuacao PareceresCamara(int ano, CancellationToken token)
    {
        var dados = DadosCamara(ano).Dados;
        var pareceres = dados.Proposicoes.Where(item => item.Tipo is
            "PRL" or "PRV" or "PPP" or "PRR" or "PES" or "PEP" or "PSS" or "PPR" or "PEA" or "PRP" or "PRLP" or "PRLP(V)" or "PRLE")
            .ToDictionary(item => item.Id);
        var registros = new List<RegistroAtuacao>();
        foreach (var vinculo in dados.Assinaturas)
        {
            token.ThrowIfCancellationRequested();
            if (pareceres.TryGetValue(vinculo.ProposicaoId, out var item))
            {
                registros.Add(new(vinculo.ParlamentarId, item.Id.ToString(CultureInfo.InvariantCulture),
                    item.Apresentacao, item.Identificacao, string.Empty, "Assinatura registrada", item.Ementa, item.Ficha));
            }
        }

        return new(registros.ToArray(), AvisoCamara(dados));
    }

    private (AssinaturaLegislativa[] Vinculos, int[]? CadastroCoberto, string Aviso) LerAssinaturas(int ano)
    {
        if (!senado)
        {
            var dados = DadosCamara(ano).Dados;
            return (dados.Assinaturas, null, AvisoCamara(dados));
        }

        var anoSenado = proposicoes.LerProposicoesSenado(ano);
        if (anoSenado.Count == 0)
        {
            throw new InvalidDataException("Carregue as assinaturas do Senado antes de consultar os desfechos.");
        }

        return (anoSenado.SelectMany(pessoa => pessoa.Value.Dados
            .Where(item => item.Proposicao.Tipo == "PL")
            .Select(item => new AssinaturaLegislativa(pessoa.Key, item.Proposicao.Id, item.Ordem))).ToArray(),
            anoSenado.Keys.ToArray(), string.Empty);
    }

    private ProposicoesImportadas<ProposicoesCamara> DadosCamara(int ano) => proposicoes.LerProposicoesCamara(ano)
        ?? throw new InvalidDataException("Carregue as assinaturas da Câmara antes de consultar este indicador.");

    private static string AvisoCamara(ProposicoesCamara dados) => dados.MateriasSemCorrespondencia > 0
        ? "Há assinaturas sem matéria no arquivo anual da Câmara." : string.Empty;

    internal static bool EhDesfecho(IndicadorAtuacao indicador) =>
        indicador is IndicadorAtuacao.Aprovados or IndicadorAtuacao.Rejeitados or IndicadorAtuacao.Leis;
}

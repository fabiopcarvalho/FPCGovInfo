using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;

using FPCGovInfo.Api;
using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed partial class ProposicoesViewModel
{
    private async Task<int> CarregarDetalhesAsync(IProposicoesSenadoApi api, int ano, int senador,
        ProposicaoAssinada[] pendentes, string progresso, Dictionary<int, DetalheProposicaoSenado?> processos, CancellationToken token)
    {
        var consultados = 0;
        var falhas = 0;
        foreach (var lote in pendentes.Chunk(6))
        {
            var detalhes = new Dictionary<int, ProposicaoAssinada>();
            try
            {
                foreach (var item in lote)
                {
                    token.ThrowIfCancellationRequested();
                    Mensagem = $"{progresso} · {++consultados}/{pendentes.Length} matérias";
                    var processoId = item.Proposicao.Id;
                    if (!processos.TryGetValue(processoId, out var processo))
                    {
                        try
                        {
                            processo = await api.DetalharProposicaoAsync(processoId, token);
                            token.ThrowIfCancellationRequested();
                        }
                        catch (Exception erro) when (FalhaEmRegistroDoSenado(erro))
                        {
                            processo = null;
                        }

                        processos.Add(processoId, processo);
                    }

                    if (processo is null)
                    {
                        falhas++;
                        continue;
                    }

                    detalhes.Add(processoId, processo.Aplicar(senador, item));
                }
            }
            finally
            {
                if (detalhes.Count > 0 && !token.IsCancellationRequested)
                {
                    await AplicarDetalhesAsync(ano, senador, detalhes, token);
                }
            }
        }

        return falhas;
    }

    private async Task AtualizarListaSenadoAsync(IProposicoesSenadoApi api, int ano, int senador, CancellationToken token)
    {
        var dados = await api.ConsultarProposicoesAsync(senador, ano, token);
        var anteriores = _importacoesSenado.GetValueOrDefault(senador)?.Dados;
        var importacao = new ProposicoesImportadas<ProposicaoAssinada[]>(DateTimeOffset.UtcNow,
            ManterTemasSalvos(dados, anteriores));
        await SalvarSenadoAsync(ano, senador, importacao, token);
        AtualizarContagens();
        if (Selecionado?.Id == senador)
        {
            MostrarMaterias();
        }
    }

    private async Task AplicarDetalhesAsync(int ano, int senador, Dictionary<int, ProposicaoAssinada> detalhes,
        CancellationToken token)
    {
        var importacao = _importacoesSenado[senador];
        var dados = importacao.Dados.Select(item => detalhes.GetValueOrDefault(item.Proposicao.Id, item)).ToArray();
        await SalvarSenadoAsync(ano, senador, importacao with { Dados = dados }, token);
        _cadastro.FirstOrDefault(pessoa => pessoa.Id == senador)?.AtualizarContagens(dados, SomentePl);
        if (Selecionado?.Id != senador)
        {
            return;
        }

        if (_recorteAssinaturas != RecorteAssinaturas.Todas)
        {
            MostrarMaterias();
            return;
        }

        var idSelecionado = Materia?.Proposicao.Id;
        for (var i = 0; i < _materias.Count; i++)
        {
            var id = _materias[i].Proposicao.Id;
            if (detalhes.TryGetValue(id, out var detalhe))
            {
                _materias[i] = detalhe;
                if (id == idSelecionado)
                {
                    Materia = detalhe;
                }
            }
        }
    }

    private async Task SalvarSenadoAsync(int ano, int senador, ProposicoesImportadas<ProposicaoAssinada[]> importacao,
        CancellationToken token)
    {
        await Task.Run(() => _cache.SalvarProposicoesSenado(ano, senador, importacao, token), token);
        token.ThrowIfCancellationRequested();
        _importacoesSenado[senador] = importacao;
    }

    private static ProposicaoAssinada[] ManterTemasSalvos(ProposicaoAssinada[] atuais, ProposicaoAssinada[]? anteriores)
    {
        if (anteriores is null)
        {
            return atuais;
        }

        var detalhes = anteriores.Where(item => item.DetalheConsultado).ToDictionary(item => item.Proposicao.Id);
        return atuais.Select(item => detalhes.TryGetValue(item.Proposicao.Id, out var anterior)
            ? anterior with { Proposicao = item.Proposicao with { Temas = anterior.Proposicao.Temas } }
            : item).ToArray();
    }

    private static bool FalhaEmRegistroDoSenado(Exception erro) =>
        erro is HttpRequestException { StatusCode: HttpStatusCode.NotFound } or InvalidDataException or JsonException;
}

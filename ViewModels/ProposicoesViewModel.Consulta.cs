using System.IO;
using System.Net;
using System.Net.Http;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed partial class ProposicoesViewModel
{
    private void Consultar(bool atualizar = false)
    {
        Cancelar();
        var pessoa = Selecionado?.Id;
        if (_ano > _anoCivil)
        {
            Mensagem = "Proposições indisponíveis para este ano-base.";
            return;
        }

        if (_cacheLido && !atualizar && (Senado
                ? pessoa is null || (_importacoesSenado.ContainsKey(pessoa.Value) && !HaDetalhesPendentes)
                : _importacaoCamara is not null))
        {
            return;
        }

        Iniciar("Consultando proposições oficiais…", token => CarregarAsync(_ano, pessoa, atualizar, token));
    }

    private void Iniciar(string mensagem, Func<CancellationToken, Task<string>> acao, bool cargaGeral = false)
    {
        var consulta = new CancellationTokenSource();
        _consulta = consulta;
        _cargaGeral = cargaGeral;
        Ocupado = true;
        Mensagem = mensagem;
        ConsultaAtual = ExecutarAsync(consulta, acao);
    }

    private async Task ExecutarAsync(CancellationTokenSource consulta, Func<CancellationToken, Task<string>> acao)
    {
        try
        {
            var resultado = await acao(consulta.Token);
            if (!consulta.IsCancellationRequested)
            {
                Mensagem = resultado;
            }
        }
        catch (Exception erro) when (FalhaDeDados(erro))
        {
            if (!consulta.IsCancellationRequested)
            {
                Mensagem = erro switch
                {
                    HttpRequestException { StatusCode: HttpStatusCode.NotFound } =>
                        "A fonte oficial ainda não disponibilizou este recorte.",
                    HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests } when _cargaGeral =>
                        "O Senado limitou as consultas. Use Carregar todos os senadores para retomar mais tarde.",
                    HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests } when Senado =>
                        HaDetalhesPendentes
                            ? "O Senado limitou as consultas. Use Carregar temas para retomar mais tarde."
                            : "O Senado limitou as consultas. Aguarde antes de atualizar.",
                    _ => $"Não foi possível consultar as proposições. {erro.Message}"
                };
            }
        }
        finally
        {
            if (ReferenceEquals(_consulta, consulta))
            {
                _consulta = null;
                _cargaGeral = false;
                Ocupado = false;
            }

            consulta.Dispose();
        }
    }

    private async Task<string> CarregarAsync(int ano, int? pessoa, bool atualizar, CancellationToken token)
    {
        await GarantirCacheLidoAsync(ano, token);

        if (_camara is { } camara && (atualizar || _importacaoCamara is null))
        {
            var resultado = await Task.Run(async () =>
            {
                var dados = await camara.BaixarProposicoesAsync(ano, token);
                var importacao = new ProposicoesImportadas<ProposicoesCamara>(DateTimeOffset.UtcNow, dados);
                var consulta = Indexar(importacao);
                token.ThrowIfCancellationRequested();
                _cache.SalvarProposicoesCamara(ano, importacao, token);
                return consulta;
            }, token);
            token.ThrowIfCancellationRequested();
            AplicarCamara(resultado);
        }
        else if (_senado is { } senado && pessoa is { } id)
        {
            if (atualizar || !_importacoesSenado.ContainsKey(id))
            {
                await AtualizarListaSenadoAsync(senado, ano, id, token);
            }

            var pendentes = MateriasParaConsultar().Where(item => atualizar || !item.DetalheConsultado).ToArray();
            var falhas = await CarregarDetalhesAsync(senado, ano, id, pendentes, "Consultando temas no Senado", [], token);
            if (falhas > 0)
            {
                var comando = HaDetalhesPendentes ? "Carregar temas" : "Atualizar selecionado";
                return $"Detalhes indisponíveis em {falhas} matéria(s). Use {comando} para tentar novamente.";
            }

            return string.Empty;
        }

        AtualizarContagens();
        MostrarMaterias();
        return string.Empty;
    }

    private async Task GarantirCacheLidoAsync(int ano, CancellationToken token)
    {
        if (_cacheLido)
        {
            return;
        }

        try
        {
            await LerCacheAsync(ano, token);
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                _cacheLido = true;
            }
        }
    }

    private async Task LerCacheAsync(int ano, CancellationToken token)
    {
        if (Senado)
        {
            var salvo = await Task.Run(() => _cache.LerProposicoesSenado(ano), token);
            token.ThrowIfCancellationRequested();
            _importacoesSenado = new(salvo);
        }
        else
        {
            var salvo = await Task.Run(() => Indexar(_cache.LerProposicoesCamara(ano)), token);
            token.ThrowIfCancellationRequested();
            AplicarCamara(salvo);
        }

        AtualizarContagens();
        MostrarMaterias();
    }

    private void AplicarCamara(ImportacaoIndexada? importacao)
    {
        _importacaoCamara = importacao?.Consulta;
        _materiasSemCorrespondencia = importacao?.MateriasSemCorrespondencia ?? 0;
        OnPropertyChanged(nameof(Fonte));
    }

    private static ImportacaoIndexada? Indexar(ProposicoesImportadas<ProposicoesCamara>? importacao)
    {
        if (importacao is null)
        {
            return null;
        }

        var materiasPorId = importacao.Dados.Proposicoes.ToDictionary(item => item.Id);
        var indice = importacao.Dados.Assinaturas.ToLookup(
            item => item.ParlamentarId,
            item => materiasPorId.TryGetValue(item.ProposicaoId, out var materia)
                ? new ProposicaoAssinada(materia, item.Ordem)
                : throw new InvalidDataException("Assinatura local sem proposição correspondente."));
        return new ImportacaoIndexada(new(importacao.AtualizadoEm, indice), importacao.Dados.MateriasSemCorrespondencia);
    }

    private sealed record ImportacaoIndexada(
        ProposicoesImportadas<ILookup<int, ProposicaoAssinada>> Consulta, int MateriasSemCorrespondencia);
}

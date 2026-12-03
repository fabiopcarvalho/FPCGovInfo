using System.Net;
using System.Net.Http;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed partial class AtuacaoLegislativaViewModel
{
    private async Task CarregarTodosIndicadoresAsync(CancellationToken token)
    {
        var geracao = _geracaoCarga;
        var ano = _ano;
        var cadastro = _cadastro.Select(item => item.Id).Distinct().ToArray();
        var fila = Indicadores.OrderBy(item => item.Individual ? 2 : DependeDeAssinaturas(item.Id) ? 1 : 0).ToArray();
        var pendencias = new List<string>();
        var concluidos = 0;
        var preparouAssinaturas = false;
        var assinaturasDisponiveis = true;
        int[]? cobertos = null;
        _carregandoTodos = true;
        Carregando = true;
        NotificarComandos();

        try
        {
            for (var i = 0; i < fila.Length; i++)
            {
                token.ThrowIfCancellationRequested();
                var etapa = fila[i];
                var dependeDeAssinaturas = DependeDeAssinaturas(etapa.Id);
                var progresso = $"Indicador {i + 1}/{fila.Length} · {etapa.Nome}";
                Mensagem = progresso;
                if (dependeDeAssinaturas && !preparouAssinaturas)
                {
                    preparouAssinaturas = true;
                    try
                    {
                        cobertos = await _prepararAssinaturas(ano, cadastro, etapaAtual => Mensagem = etapaAtual, token);
                        token.ThrowIfCancellationRequested();
                        assinaturasDisponiveis = cobertos is null || cobertos.Length > 0;
                    }
                    catch (Exception erro) when (PodeProsseguir(erro, token))
                    {
                        assinaturasDisponiveis = false;
                        pendencias.Add($"Assinaturas · {erro.Message}");
                    }
                }

                if (dependeDeAssinaturas && !assinaturasDisponiveis)
                {
                    pendencias.Add($"{etapa.Nome} · aguardando assinaturas");
                    continue;
                }

                try
                {
                    var faltas = await CompletarIndicadorAsync(etapa, ano, cadastro, cobertos, progresso, token);
                    if (faltas == 0)
                    {
                        concluidos++;
                    }
                    else
                    {
                        pendencias.Add($"{etapa.Nome} · {faltas:N0} sem dados consultados");
                    }
                }
                catch (Exception erro) when (PodeProsseguir(erro, token))
                {
                    pendencias.Add($"{etapa.Nome} · {erro.Message}");
                }
            }

            Mensagem = pendencias.Count == 0 ? $"Carga concluída · {fila.Length}/{fila.Length} indicadores."
                : $"Carga parcial · {concluidos}/{fila.Length} indicadores completos. {string.Join(" · ", pendencias)}";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            if (geracao == _geracaoCarga)
            {
                Mensagem = $"Carga cancelada · {concluidos}/{fila.Length} indicadores completos. Use Carregar todos os indicadores para retomar.";
            }
        }
        catch (Exception erro) when (FalhaNaConsulta(erro))
        {
            if (geracao == _geracaoCarga)
            {
                Mensagem = erro is HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests }
                    ? "A fonte limitou as consultas (HTTP 429). Use Carregar todos os indicadores para retomar mais tarde."
                    : $"Carga interrompida. {erro.Message}";
            }
        }
        finally
        {
            if (geracao == _geracaoCarga)
            {
                _carregandoTodos = false;
                Carregando = false;
            }

            NotificarComandos();
        }
    }

    private async Task<int> CompletarIndicadorAsync(IndicadorLegislativo etapa, int ano, int[] cadastro, int[]? cobertos,
        string progresso, CancellationToken token)
    {
        var salvos = await Task.Run(() => _cache.LerAtuacao(_senado, ano, etapa.Id), token);
        token.ThrowIfCancellationRequested();
        var cobertura = _senado && DependeDeAssinaturas(etapa.Id) ? cobertos : null;
        if (!etapa.Individual)
        {
            if (salvos.GetValueOrDefault(0)?.Dados is not { Disponivel: true } dados ||
                cobertura?.Except(dados.CadastroCoberto ?? []).Any() == true)
            {
                Mensagem = progresso;
                var lote = await ConsultarESalvarAsync(etapa.Id, ano, 0, token);
                AplicarEtapa(etapa.Id, 0, lote, token);
                if (!lote.Dados.Disponivel)
                {
                    return cadastro.Length;
                }
            }

            return cobertura is null ? 0 : cadastro.Except(cobertura).Count();
        }

        var pendentes = cadastro.Where(id => salvos.GetValueOrDefault(id)?.Dados.Disponivel != true).ToArray();
        var concluidos = cadastro.Length - pendentes.Length;
        var faltas = 0;
        for (var i = 0; i < pendentes.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            var id = pendentes[i];
            Mensagem = $"{progresso} · {concluidos + i + 1}/{cadastro.Length} parlamentares";
            try
            {
                var dados = await ConsultarESalvarAsync(etapa.Id, ano, id, token);
                AplicarEtapa(etapa.Id, id, dados, token);
                if (!dados.Dados.Disponivel)
                {
                    faltas++;
                }
            }
            catch (Exception erro) when (PodeProsseguir(erro, token))
            {
                faltas++;
            }

            if (i + 1 < pendentes.Length)
            {
                await Task.Delay(PausaEntreConsultas, token);
            }
        }

        return faltas;
    }

    private void AplicarEtapa(IndicadorAtuacao indicador, int id, ProposicoesImportadas<DadosAtuacao> dados, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (Indicador.Id == indicador)
        {
            AplicarConsulta(id, dados);
        }
    }

    private bool DependeDeAssinaturas(IndicadorAtuacao indicador) =>
        ConsultaAtuacaoLegislativa.EhDesfecho(indicador) || (!_senado && indicador == IndicadorAtuacao.Pareceres);

    private static bool PodeProsseguir(Exception erro, CancellationToken token) => !token.IsCancellationRequested &&
        (FalhaIndividual(erro) || erro is HttpRequestException { StatusCode: not HttpStatusCode.TooManyRequests } or OperationCanceledException);
}

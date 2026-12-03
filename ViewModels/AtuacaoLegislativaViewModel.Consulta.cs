using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Xml;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed partial class AtuacaoLegislativaViewModel
{
    private static readonly TimeSpan PausaEntreConsultas = TimeSpan.FromMilliseconds(180);

    private async Task LerCacheAsync(int ano, IndicadorAtuacao indicador, int geracao)
    {
        try
        {
            var dados = await Task.Run(() => _cache.LerAtuacao(_senado, ano, indicador));
            if (geracao == _geracao)
            {
                foreach (var item in dados)
                {
                    _dados.TryAdd(item.Key, item.Value);
                }

                AtualizarIndice();
                MostrarLinhas();
            }
        }
        catch (Exception erro) when (FalhaNaConsulta(erro))
        {
            if (geracao == _geracao && !_carregandoTodos)
            {
                Mensagem = $"Falha ao ler o cache. {erro.Message}";
            }
        }
        finally
        {
            if (geracao == _geracao)
            {
                _lido = true;
                NotificarComandos();
            }
        }
    }

    private async Task AtualizarAsync(bool completar, CancellationToken token)
    {
        var geracao = _geracao;
        var ano = _ano;
        var indicador = Indicador.Id;
        var ids = completar ? _cadastro.Select(item => item.Id).Where(id => !_dados.ContainsKey(id)).ToArray()
            : [Indicador.Individual ? Selecionado!.Id : 0];
        Carregando = true;
        NotificarComandos();
        var falhas = 0;
        var consultados = 0;
        try
        {
            foreach (var id in ids)
            {
                token.ThrowIfCancellationRequested();
                consultados++;
                Mensagem = ids.Length == 1 ? "Consultando fonte oficial…" : $"Consultando fonte oficial · {consultados}/{ids.Length}";
                try
                {
                    var dados = await ConsultarESalvarAsync(indicador, ano, id, token);
                    token.ThrowIfCancellationRequested();
                    AplicarConsulta(id, dados);
                }
                catch (Exception erro) when (completar && FalhaIndividual(erro))
                {
                    falhas++;
                }

                if (consultados < ids.Length)
                {
                    await Task.Delay(PausaEntreConsultas, token);
                }
            }

            Mensagem = falhas > 0 ? $"Carga parcial · {falhas:N0} consultas podem ser retomadas."
                : ids.Length == 0 ? "O cadastro já foi consultado." : "Consulta concluída.";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            if (geracao == _geracao)
            {
                Mensagem = "Consulta cancelada.";
            }
        }
        catch (Exception erro) when (FalhaNaConsulta(erro))
        {
            if (geracao == _geracao)
            {
                Mensagem = erro is HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests }
                    ? "A fonte limitou as consultas (HTTP 429). Tente novamente mais tarde."
                    : $"Não foi possível concluir a consulta. {erro.Message}";
            }
        }
        finally
        {
            if (geracao == _geracao)
            {
                Carregando = false;
            }

            NotificarComandos();
        }
    }

    private Task<ProposicoesImportadas<DadosAtuacao>> ConsultarESalvarAsync(
        IndicadorAtuacao indicador, int ano, int id, CancellationToken token) => Task.Run(async () =>
    {
        var resultado = await _consulta.AtualizarAsync(indicador, ano, id, token).ConfigureAwait(false);
        var importacao = new ProposicoesImportadas<DadosAtuacao>(DateTimeOffset.UtcNow, resultado);
        if (resultado.Disponivel)
        {
            _cache.SalvarAtuacao(_senado, ano, indicador, id, importacao, token);
        }

        return importacao;
    }, token);

    private static bool FalhaIndividual(Exception erro) => erro is
        HttpRequestException { StatusCode: HttpStatusCode.NotFound } or InvalidDataException or JsonException or XmlException;

    private static bool FalhaNaConsulta(Exception erro) => erro is
        IOException or InvalidDataException or HttpRequestException or JsonException or XmlException or UnauthorizedAccessException or OperationCanceledException;
}

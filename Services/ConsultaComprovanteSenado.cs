using System.IO;
using System.Net.Http;
using System.Text.Json;

using FPCGovInfo.Api;
using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public sealed class ConsultaComprovanteSenado(ISenadoApiClient api)
{
    public async Task<ResultadoComprovanteSenado> ConsultarAsync(DespesaSenado despesa, CancellationToken token)
    {
        try
        {
            var documento = await api.LocalizarComprovanteAsync(despesa, token).ConfigureAwait(false);
            var pdf = ComprovanteSenado.ValidarPdf(documento?.AbsoluteUri);
            return pdf is not null
                ? new(pdf, null)
                : new(ComprovanteSenado.PaginaMensal(despesa) ?? ComprovanteSenado.PaginaAnual(despesa),
                    "Não foi possível confirmar o comprovante deste lançamento.");
        }
        catch (Exception erro) when (erro is IOException or InvalidDataException or HttpRequestException or JsonException
            or UnauthorizedAccessException or OverflowException || erro is OperationCanceledException && !token.IsCancellationRequested)
        {
            return new(ComprovanteSenado.PaginaAnual(despesa),
                "Falha na consulta do comprovante. O link abaixo leva à página oficial de despesas do senador.");
        }
    }
}

public sealed record ResultadoComprovanteSenado(Uri Endereco, string? Falha);

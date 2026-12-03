using System.Globalization;
using System.IO;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

public sealed partial class CamaraApiClient
{
    private const string BuscaPortalCamara = "https://www.camara.leg.br/busca-api/api/v1/busca/proposicoes/_search";

    private async Task<DadosAtuacao> CarregarRelatoriasCamaraAsync(int ano, int parlamentar, CancellationToken token)
    {
        var pesquisa = string.Create(CultureInfo.InvariantCulture,
            $"relatores.ideCadastro: {parlamentar} AND relatores.dataInicioRelator:[{ano}-01-01 TO {ano}-12-31]");
        var materias = await PesquisarPortalAsync<MateriaRelatoriaDto>(pesquisa, item => item.Id, token).ConfigureAwait(false);
        var registros = new List<RegistroAtuacao>();
        foreach (var materia in materias)
        {
            var chave = materia.Id.ToString(CultureInfo.InvariantCulture);
            foreach (var relator in materia.Relatores ?? [])
            {
                if (relator?.IdeCadastro == parlamentar &&
                    DataApresentacao(relator.DataInicioRelator ?? string.Empty) is { } inicio && inicio.Year == ano)
                {
                    registros.Add(new(parlamentar, chave, inicio, materia.Titulo ?? chave,
                        relator.SiglaComissaoRelator ?? string.Empty, "Designação", materia.Ementa ?? string.Empty,
                        FichaCamara(chave), DataApresentacao(relator.DataFimRelator ?? string.Empty)));
                }
            }
        }

        var faltam = materias.Length != registros.Select(item => item.Chave).Distinct().Count();
        return new(registros.Distinct().ToArray(), faltam
            ? "O índice oficial retornou matérias sem designação atribuível no ano-base." : string.Empty);
    }

    private async Task<T[]> PesquisarPortalAsync<T>(string pesquisa, Func<T, int> obterId, CancellationToken token) where T : class
    {
        var consulta = Uri.EscapeDataString(pesquisa);
        var materias = new Dictionary<int, T>();
        for (var pagina = 1; pagina <= MaximumPagesPerRequest; pagina++)
        {
            await WaitForRateLimitAsync(token).ConfigureAwait(false);
            var uri = new Uri(string.Create(CultureInfo.InvariantCulture, $"{BuscaPortalCamara}?q={consulta}&order=data&pagina={pagina}"));
            using var resposta = await _httpClient.GetAsync(uri, token).ConfigureAwait(false);
            resposta.EnsureSuccessStatusCode();
            var dados = await resposta.Content.ReadFromJsonAsync<BuscaPortalDto<T>>(JsonOptions, token).ConfigureAwait(false);
            if (dados is not { TimedOut: false, Hits: { Total: { Relation: "eq", Value: >= 0 }, Hits: { } itens } lote })
            {
                throw new InvalidDataException("A busca do portal da Câmara retornou cobertura indeterminada.");
            }

            foreach (var item in itens)
            {
                if (item?.Materia is not { } materia || obterId(materia) is not (> 0 and var id) || !materias.TryAdd(id, materia))
                {
                    throw new InvalidDataException("A busca da Câmara devolveu uma matéria ausente ou repetida.");
                }
            }

            if (materias.Count == lote.Total!.Value)
            {
                return materias.Values.ToArray();
            }

            if (itens.Length == 0 || materias.Count > lote.Total.Value)
            {
                break;
            }
        }

        throw new InvalidDataException("A busca do portal da Câmara não retornou todas as páginas.");
    }

    private static Uri FichaCamara(string chave) => new($"https://www.camara.leg.br/proposicoesWeb/fichadetramitacao?idProposicao={chave}");

    private sealed record BuscaPortalDto<T>([property: JsonPropertyName("timed_out")] bool TimedOut, ResultadosDto<T>? Hits);
    private sealed record ResultadosDto<T>(TotalBuscaDto? Total, ResultadoDto<T>?[]? Hits);
    private sealed record TotalBuscaDto(int Value, string? Relation);
    private sealed record ResultadoDto<T>([property: JsonPropertyName("_source")] T? Materia);
    private sealed record MateriaRelatoriaDto(
        [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] int Id, string? Titulo, string? Ementa, RelatorCamaraDto?[]? Relatores);
    private sealed record RelatorCamaraDto(int IdeCadastro, string? SiglaComissaoRelator, string? DataInicioRelator, string? DataFimRelator);
}

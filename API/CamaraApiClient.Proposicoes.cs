using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;

using FPCGovInfo.Models;

using Microsoft.VisualBasic.FileIO;

namespace FPCGovInfo.Api;

public sealed partial class CamaraApiClient
{
    public async Task<ProposicoesCamara> BaixarProposicoesAsync(int ano, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        var token = timeout.Token;
        var assinaturas = new Dictionary<(int, int), AssinaturaLegislativa>();
        using (var csv = await AbrirArquivoAsync("proposicoesAutores", ano, token).ConfigureAwait(false))
        {
            foreach (var linha in LerLinhas(csv, token, "idProposicao", "idDeputadoAutor", "ordemAssinatura"))
            {
                if (Inteiro(linha[1]) is not { } deputado)
                {
                    continue;
                }

                var id = Inteiro(linha[0]) ?? throw new InvalidDataException("Assinatura sem ID de proposição.");
                var ordem = Inteiro(linha[2]);
                if (!assinaturas.TryGetValue((deputado, id), out var existente) ||
                    ordem.GetValueOrDefault(int.MaxValue) < existente.Ordem.GetValueOrDefault(int.MaxValue))
                {
                    assinaturas[(deputado, id)] = new AssinaturaLegislativa(deputado, id, ordem);
                }
            }
        }

        var ids = assinaturas.Values.Select(assinatura => assinatura.ProposicaoId).ToHashSet();
        var temas = new Dictionary<int, HashSet<string>>();
        using (var csv = await AbrirArquivoAsync("proposicoesTemas", ano, token).ConfigureAwait(false))
        {
            foreach (var linha in LerLinhas(csv, token, "uriProposicao", "tema"))
            {
                var uri = linha[0].AsSpan().TrimEnd('/');
                var id = Inteiro(uri[(uri.LastIndexOf('/') + 1)..]);
                if (id is not { } codigo || !ids.Contains(codigo) || string.IsNullOrWhiteSpace(linha[1]))
                {
                    continue;
                }

                if (!temas.TryGetValue(codigo, out var nomes))
                {
                    nomes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    temas.Add(codigo, nomes);
                }

                nomes.Add(linha[1]);
            }
        }

        var proposicoes = new Dictionary<int, ProposicaoLegislativa>();
        using (var csv = await AbrirArquivoAsync("proposicoes", ano, token).ConfigureAwait(false))
        {
            foreach (var linha in LerLinhas(csv, token, "id", "siglaTipo", "numero", "ano", "ementa",
                         "dataApresentacao", "ultimoStatus_descricaoSituacao"))
            {
                var id = Inteiro(linha[0]) ?? throw new InvalidDataException("Proposição da Câmara sem ID.");
                if (!ids.Contains(id))
                {
                    continue;
                }

                var data = DataApresentacao(linha[5]);
                var tipo = linha[1];
                var ficha = new Uri(string.Create(CultureInfo.InvariantCulture,
                    $"https://www.camara.leg.br/proposicoesWeb/fichadetramitacao?idProposicao={id}"));
                var nomes = temas.TryGetValue(id, out var valores) ? string.Join(" · ", valores.Order()) : string.Empty;
                if ((data?.Year ?? Inteiro(linha[3])) == ano)
                {
                    var rotulo = Inteiro(linha[2]) is not null && Inteiro(linha[3]) is not null
                        ? $"{tipo} {linha[2]}/{linha[3]}" : $"{tipo} · ID {linha[0]}";
                    proposicoes[id] = new ProposicaoLegislativa(id, rotulo, tipo,
                        linha[4], data, linha[6], nomes, ficha);
                }

                ids.Remove(id);
            }
        }

        return new ProposicoesCamara(proposicoes.Values.ToArray(),
            assinaturas.Values.Where(assinatura => proposicoes.ContainsKey(assinatura.ProposicaoId)).ToArray(), ids.Count);
    }

    private async Task<Stream> AbrirArquivoAsync(string conjunto, int ano, CancellationToken token)
    {
        var arquivo = string.Create(CultureInfo.InvariantCulture, $"{conjunto}-{ano}");
        return await AbrirArquivoAsync(conjunto, arquivo, token).ConfigureAwait(false);
    }

    private async Task<Stream> AbrirArquivoAsync(string conjunto, string arquivo, CancellationToken token)
    {
        var uri = new Uri(_httpClient.BaseAddress!, $"/arquivos/{conjunto}/csv/{arquivo}.csv");
        await WaitForRateLimitAsync(token).ConfigureAwait(false);
        using var resposta = await _httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        resposta.EnsureSuccessStatusCode();
        return new MemoryStream(await LerArquivoAsync(resposta.Content, token).ConfigureAwait(false), writable: false);
    }

    private static async Task<byte[]> LerArquivoAsync(HttpContent conteudo, CancellationToken token)
    {
        await conteudo.LoadIntoBufferAsync(128 * 1024 * 1024, token).ConfigureAwait(false);
        return await conteudo.ReadAsByteArrayAsync(token).ConfigureAwait(false);
    }

    private static IEnumerable<string[]> LerLinhas(Stream stream, CancellationToken token, params string[] colunas)
    {
        using var csv = new TextFieldParser(stream, Encoding.UTF8);
        csv.SetDelimiters(";");
        var cabecalho = LerCampos(csv) ?? [];
        var indices = colunas.Select(coluna => Array.IndexOf(cabecalho, coluna)).ToArray();
        if (indices.Contains(-1))
        {
            throw new InvalidDataException("O arquivo da Câmara não contém as colunas esperadas.");
        }

        while (!csv.EndOfData)
        {
            token.ThrowIfCancellationRequested();
            var campos = LerCampos(csv);
            if (campos is null || campos.Length != cabecalho.Length)
            {
                throw new InvalidDataException("Quantidade de campos inválida no arquivo da Câmara.");
            }

            yield return indices.Select(indice => campos[indice]).ToArray();
        }
    }

    private static string[]? LerCampos(TextFieldParser csv)
    {
        try
        {
            return csv.ReadFields();
        }
        catch (MalformedLineException erro)
        {
            throw new InvalidDataException($"Linha {csv.ErrorLineNumber} malformada no arquivo da Câmara.", erro);
        }
    }

    private static int? Inteiro(ReadOnlySpan<char> valor) =>
        int.TryParse(valor, NumberStyles.None, CultureInfo.InvariantCulture, out var numero) && numero > 0 ? numero : null;

    private static DateOnly? DataApresentacao(string valor) =>
        valor.Length >= 10 && DateOnly.TryParseExact(valor.AsSpan(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var data) ? data : null;
}

using System.Globalization;
using System.Text.Json.Serialization;

using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

public sealed partial class CamaraApiClient
{
    public Task<DadosAtuacao> ConsultarAtuacaoAsync(IndicadorAtuacao indicador, int ano, int parlamentar,
        CancellationToken cancellationToken) => indicador switch
        {
            IndicadorAtuacao.Relatorias => CarregarRelatoriasCamaraAsync(ano, parlamentar, cancellationToken),
            IndicadorAtuacao.Comissoes => CarregarComissoesCamaraAsync(ano, parlamentar, cancellationToken),
            IndicadorAtuacao.Votos => CarregarVotosCamaraAsync(ano, cancellationToken),
            IndicadorAtuacao.Presenca => CarregarPresencaCamaraAsync(ano, parlamentar, cancellationToken),
            IndicadorAtuacao.Aprovados or IndicadorAtuacao.Rejeitados or IndicadorAtuacao.Leis =>
                CarregarDesfechosCamaraAsync(indicador, ano, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(indicador))
        };

    private Dictionary<int, string>? _classificacaoOrgaos;

    private async Task<DadosAtuacao> CarregarComissoesCamaraAsync(int ano, int parlamentar, CancellationToken token)
    {
        var classificacao = _classificacaoOrgaos;
        if (classificacao is null)
        {
            using var csv = await AbrirArquivoAsync("orgaos", "orgaos", token).ConfigureAwait(false);
            classificacao = [];
            foreach (var linha in LerLinhas(csv, token, "uri", "codTipoOrgao"))
            {
                if (IdFinal(linha[0]) is { } id && !string.IsNullOrWhiteSpace(linha[1]))
                {
                    classificacao[id] = linha[1];
                }
            }

            _classificacaoOrgaos = classificacao;
        }

        var rota = string.Create(CultureInfo.InvariantCulture,
            $"deputados/{parlamentar}/orgaos?dataInicio={ano}-01-01&dataFim={ano}-12-31&itens=100");
        var vinculos = await GetAllPagesAsync<OrgaosDeputado, VinculoOrgao>(rota, token).ConfigureAwait(false);
        var registros = new List<RegistroAtuacao>();
        var ignorados = new HashSet<int>();
        foreach (var vinculo in vinculos)
        {
            if (vinculo.IdOrgao <= 0 || !CruzaAno(vinculo.DataInicio, vinculo.DataFim, ano, out var inicio, out var fim))
            {
                continue;
            }

            if (!classificacao.TryGetValue(vinculo.IdOrgao, out var tipo))
            {
                ignorados.Add(vinculo.IdOrgao);
            }
            else if (TipoComissaoCamara(tipo) && vinculo.Titulo is "Titular" or "Suplente")
            {
                var chave = vinculo.IdOrgao.ToString(CultureInfo.InvariantCulture);
                registros.Add(new RegistroAtuacao(parlamentar, chave, inicio, vinculo.SiglaOrgao ?? chave,
                    string.Empty, vinculo.Titulo, vinculo.NomeOrgao ?? string.Empty,
                    new Uri($"https://dadosabertos.camara.leg.br/api/v2/orgaos/{chave}"), fim));
            }
        }

        return new(registros.Distinct().ToArray(), ignorados.Count == 0 ? string.Empty
            : "Há órgãos sem tipo no arquivo oficial da Câmara.");
    }

    internal static bool TipoComissaoCamara(string tipo) => tipo is
        "1" or "2" or "3" or "4" or "5" or "6" or "7" or "8" or "9" or "20" or "21" or "25" or "110" or "13000" or "21000" or "81002" or "81003" or "81004";

    private async Task<DadosAtuacao> CarregarVotosCamaraAsync(int ano, CancellationToken token)
    {
        var votacoes = new Dictionary<string, (DateOnly Data, string Orgao, string Descricao)>(StringComparer.Ordinal);
        using (var csv = await AbrirArquivoAsync("votacoes", ano, token).ConfigureAwait(false))
        {
            foreach (var linha in LerLinhas(csv, token, "id", "data", "siglaOrgao", "descricao"))
            {
                if (!string.IsNullOrWhiteSpace(linha[0]) && DataApresentacao(linha[1]) is { } data && data.Year == ano)
                {
                    votacoes[linha[0]] = (data, linha[2], linha[3]);
                }
            }
        }

        using var arquivoVotos = await AbrirArquivoAsync("votacoesVotos", ano, token).ConfigureAwait(false);
        var votos = new Dictionary<(int, string), (RegistroAtuacao Registro, string Horario)>();
        var lacunas = false;
        foreach (var linha in LerLinhas(arquivoVotos, token, "idVotacao", "deputado_id", "voto", "dataHoraVoto"))
        {
            if (Inteiro(linha[1]) is not { } id || !votacoes.TryGetValue(linha[0], out var votacao))
            {
                lacunas = true;
                continue;
            }

            var chave = (id, linha[0]);
            if (!votos.TryGetValue(chave, out var anterior) || string.CompareOrdinal(linha[3], anterior.Horario) > 0)
            {
                var fonte = new Uri($"https://dadosabertos.camara.leg.br/api/v2/votacoes/{Uri.EscapeDataString(linha[0])}/votos");
                var registro = new RegistroAtuacao(id, linha[0], votacao.Data, linha[0], votacao.Orgao, linha[2], votacao.Descricao, fonte);
                votos[chave] = (registro, linha[3]);
            }
        }

        return new(votos.Values.Select(item => item.Registro).ToArray(),
            lacunas ? "Há registros sem ID de deputado ou sem votação correspondente." : string.Empty);
    }

    private async Task<DadosAtuacao> CarregarDesfechosCamaraAsync(IndicadorAtuacao indicador, int ano, CancellationToken token)
    {
        var filtro = indicador switch
        {
            IndicadorAtuacao.Aprovados => "aprovado: Aprovado",
            IndicadorAtuacao.Rejeitados => "aprovado: Rejeitado",
            _ => "normasJuridicas.sigla: LEI"
        };
        var pesquisa = string.Create(CultureInfo.InvariantCulture, $"anoApresentacao: {ano} AND siglaProposicao: PL AND {filtro}");
        var materias = await PesquisarPortalAsync<DesfechoCamaraDto>(pesquisa, item => item.Id, token).ConfigureAwait(false);
        var registros = new List<RegistroAtuacao>();
        foreach (var materia in materias)
        {
            if (materia.SiglaProposicao != "PL" || materia.AnoApresentacao != ano || materia.CodProposicaoApensadaPai > 0)
            {
                continue;
            }

            var chave = materia.Id.ToString(CultureInfo.InvariantCulture);
            var rotulo = materia.Titulo ?? chave;
            var descricao = materia.Ementa ?? string.Empty;
            if (indicador == IndicadorAtuacao.Leis)
            {
                var norma = materia.NormasJuridicas?.FirstOrDefault(item => item is { Sigla: "LEI", Numero: > 0, Ano: > 0 });
                if (norma is not null)
                {
                    var identificacao = string.Create(CultureInfo.InvariantCulture, $"Lei nº {norma.Numero}/{norma.Ano}");
                    registros.Add(new(0, chave, null, rotulo, "Câmara", identificacao,
                        string.IsNullOrWhiteSpace(norma.TextoTramitacao) ? descricao : $"{norma.TextoTramitacao} · {descricao}", FichaCamara(chave)));
                }
            }
            else if (indicador == IndicadorAtuacao.Aprovados && materia.Aprovado == "Aprovado" &&
                     materia.OrgaoAprovacao is "Plenário" or "Comissões" &&
                     DataApresentacao(materia.DataAprovacao ?? string.Empty) is { } data)
            {
                registros.Add(new(0, chave, data, rotulo, materia.OrgaoAprovacao, "Aprovado", descricao, FichaCamara(chave)));
            }
            else if (indicador == IndicadorAtuacao.Rejeitados && materia.Aprovado == "Rejeitado")
            {
                registros.Add(new(0, chave, null, rotulo, "Câmara", "Rejeitado", descricao, FichaCamara(chave)));
            }
        }

        return new(registros.ToArray());
    }

    private static int? IdFinal(string uri) => Inteiro(uri.AsSpan((uri.LastIndexOf('/') + 1)..));

    private static bool CruzaAno(string? dataInicio, string? dataFim, int ano, out DateOnly inicio, out DateOnly? fim)
    {
        inicio = DataApresentacao(dataInicio ?? string.Empty).GetValueOrDefault();
        fim = DataApresentacao(dataFim ?? string.Empty);
        return inicio != default && inicio <= new DateOnly(ano, 12, 31) &&
               (fim is null || fim >= new DateOnly(ano, 1, 1));
    }

    private sealed class OrgaosDeputado : IPagedApiResponse<VinculoOrgao>
    {
        public List<VinculoOrgao> Dados { get; set; } = [];
        public List<Link> Links { get; set; } = [];
    }

    private sealed record VinculoOrgao(int IdOrgao, string? SiglaOrgao, string? NomeOrgao,
        string? Titulo, string? DataInicio, string? DataFim);
    private sealed record DesfechoCamaraDto(
        [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] int Id,
        string? Titulo, string? SiglaProposicao, int AnoApresentacao, int? CodProposicaoApensadaPai, string? Ementa,
        string? Aprovado, string? DataAprovacao, string? OrgaoAprovacao, NormaCamaraDto?[]? NormasJuridicas);
    private sealed record NormaCamaraDto(string? Sigla, int Numero, int Ano, string? TextoTramitacao);
}

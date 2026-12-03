using System.Globalization;

using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

public sealed partial class SenadoApiClient
{
    private const string DadosLegislativos = "https://legis.senado.leg.br/dadosabertos/";

    public Task<DadosAtuacao> ConsultarAtuacaoAsync(IndicadorAtuacao indicador, int ano, int parlamentar,
        CancellationToken cancellationToken) => indicador switch
        {
            IndicadorAtuacao.Relatorias => CarregarRelatoriasSenadoAsync(ano, cancellationToken),
            IndicadorAtuacao.Pareceres => CarregarPareceresSenadoAsync(ano, cancellationToken),
            IndicadorAtuacao.Comissoes => CarregarComissoesSenadoAsync(ano, parlamentar, cancellationToken),
            IndicadorAtuacao.Votos or IndicadorAtuacao.Presenca => CarregarVotosSenadoAsync(indicador, ano, cancellationToken),
            IndicadorAtuacao.Aprovados or IndicadorAtuacao.Rejeitados or IndicadorAtuacao.Leis =>
                CarregarDesfechosSenadoAsync(indicador, ano, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(indicador))
        };

    private static string Intervalo(int ano) => string.Create(CultureInfo.InvariantCulture,
        $"dataInicio={ano}-01-01&dataFim={ano}-12-31");

    private async Task<DadosAtuacao> CarregarRelatoriasSenadoAsync(int ano, CancellationToken token)
    {
        var linhas = await LerJsonAsync<RelatoriaSenadoDto[]>(
            new Uri($"{Processos}/relatoria?{Intervalo(ano)}"), token).ConfigureAwait(false);
        var registros = new List<RegistroAtuacao>();
        foreach (var linha in linhas)
        {
            if (linha is not { CasaRelator: "SF", CodigoParlamentar: > 0, IdProcesso: > 0, Id: > 0 } ||
                !DateOnly.TryParseExact(linha.DataDesignacao?.Split(' ', 'T')[0], "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var designacao) || designacao.Year != ano)
            {
                continue;
            }

            var chave = linha.IdProcesso.ToString(CultureInfo.InvariantCulture);
            registros.Add(new(linha.CodigoParlamentar, chave, designacao, linha.IdentificacaoProcesso ?? chave,
                linha.SiglaColegiado ?? linha.SiglaCasa ?? string.Empty, linha.DescricaoTipoRelator ?? "Relator",
                linha.EmentaProcesso ?? string.Empty, FichaProcesso(linha.CodigoMateria, linha.IdProcesso), DiaIso(linha.DataDestituicao)));
        }

        return new(registros.Distinct().ToArray());
    }

    private async Task<DadosAtuacao> CarregarPareceresSenadoAsync(int ano, CancellationToken token)
    {
        var registros = new List<RegistroAtuacao>();
        for (var mes = 1; mes <= 12; mes += 3)
        {
            var inicio = new DateOnly(ano, mes, 1);
            var fim = inicio.AddMonths(3).AddDays(-1);
            var endereco = new Uri(string.Create(CultureInfo.InvariantCulture,
                $"{Processos}/documento?siglaTipo=PARECER&dataInicio={inicio:yyyy-MM-dd}&dataFim={fim:yyyy-MM-dd}"));
            var linhas = await LerJsonAsync<ParecerSenadoDto[]>(endereco, token).ConfigureAwait(false);
            registros.AddRange(MapearPareceres(linhas, inicio, fim));
        }

        return new(registros.DistinctBy(item => (item.Parlamentar, item.Chave)).ToArray());
    }

    private static IEnumerable<RegistroAtuacao> MapearPareceres(ParecerSenadoDto[] linhas, DateOnly inicio, DateOnly fim)
    {
        foreach (var linha in linhas)
        {
            if (linha is not { Id: > 0, SiglaTipo: "PARECER", DataRecebimento: { } data } || data < inicio || data > fim)
            {
                continue;
            }

            var chave = linha.Id.ToString(CultureInfo.InvariantCulture);
            var materias = string.Join(" · ", (linha.ApresentadoNosProcessos ?? []).Select(item => item?.Identificacao)
                .Where(item => !string.IsNullOrWhiteSpace(item)).Distinct());
            var descricao = string.IsNullOrWhiteSpace(materias) ? linha.Descricao ?? string.Empty : $"{materias} · {linha.Descricao}";
            foreach (var autor in linha.Autores ?? [])
            {
                if (autor is { CodigoParlamentar: > 0 and { } codigo, SiglaTipo: "SENADOR" })
                {
                    yield return new(codigo, chave, data, linha.Identificacao ?? chave,
                        linha.SiglaColegiadoRecebedor ?? string.Empty, "Autor do parecer", descricao,
                        EnderecoDocumentoSenado(linha.UrlDocumento));
                }
            }
        }
    }

    private async Task<DadosAtuacao> CarregarVotosSenadoAsync(IndicadorAtuacao indicador, int ano, CancellationToken token)
    {
        var linhas = await LerJsonAsync<VotacaoSenadoDto[]>(
            new Uri($"{DadosLegislativos}votacao?{Intervalo(ano)}"), token).ConfigureAwait(false);
        var registros = new List<RegistroAtuacao>();
        foreach (var linha in linhas)
        {
            if (linha is not { CasaSessao: "SF", VotacaoSecreta: "N", CodigoSessaoVotacao: > 0, DataSessao: { } data } || data.Year != ano)
            {
                continue;
            }

            var chave = linha.CodigoSessaoVotacao.ToString(CultureInfo.InvariantCulture);
            foreach (var voto in linha.Votos ?? [])
            {
                if (voto is not { CodigoParlamentar: > 0 } ||
                    PapelDaVotacao(indicador, voto.SiglaVotoParlamentar) is not { } papel)
                {
                    continue;
                }

                var fonte = new Uri($"{DadosLegislativos}votacao?codigoSessao={linha.CodigoSessao.ToString(CultureInfo.InvariantCulture)}");
                registros.Add(new(voto.CodigoParlamentar, chave, data, linha.Identificacao ?? chave,
                    linha.InformeLegislativo?.SiglaColegiado ?? "Plenário", papel, linha.DescricaoVotacao ?? string.Empty, fonte));
            }
        }

        return new(registros.DistinctBy(item => (item.Parlamentar, item.Chave)).ToArray());
    }

    private static string? PapelDaVotacao(IndicadorAtuacao indicador, string? sigla) =>
        indicador == IndicadorAtuacao.Presenca ? sigla switch
        {
            "NCom" => "Não compareceu",
            "P-NRV" => "Presente sem voto",
            _ => null
        } : sigla is "Sim" or "Não" or "Abstenção" or "Obstrução" ? sigla : null;

    private async Task<DadosAtuacao> CarregarDesfechosSenadoAsync(IndicadorAtuacao indicador, int ano, CancellationToken token)
    {
        var endereco = new Uri(string.Create(CultureInfo.InvariantCulture, $"{Processos}?ano={ano}&sigla=PL"));
        var fontes = await LerJsonAsync<DesfechoSenadoDto[]>(endereco, token).ConfigureAwait(false);
        var registros = new List<RegistroAtuacao>();
        foreach (var linha in fontes)
        {
            if (linha is not { Id: > 0, CasaIdentificadora: "SF", Identificacao: { } identificacao } ||
                !identificacao.StartsWith("PL ", StringComparison.Ordinal))
            {
                continue;
            }

            var incluir = indicador switch
            {
                IndicadorAtuacao.Aprovados => linha.DataDeliberacao is not null && linha.SiglaTipoDeliberacao is
                    "APROVADA_NO_PLENARIO" or "APROVADA_EM_COMISSAO_TERMINATIVA",
                IndicadorAtuacao.Rejeitados => linha.DataDeliberacao is not null && linha.SiglaTipoDeliberacao is
                    "REJEITADO_PLENARIO" or "REJEITADO_COMISSAO_TERM",
                IndicadorAtuacao.Leis => linha.NormaGerada?.StartsWith("Lei nº ", StringComparison.OrdinalIgnoreCase) == true,
                _ => false
            };
            if (incluir)
            {
                var lei = indicador == IndicadorAtuacao.Leis;
                var chave = linha.Id.ToString(CultureInfo.InvariantCulture);
                var descricao = lei ? $"{linha.NormaGerada} · {linha.Ementa}" : linha.Ementa ?? string.Empty;
                registros.Add(new(0, chave, lei ? DataDaLei(linha.NormaGerada!) : linha.DataDeliberacao, identificacao,
                    "Senado", lei ? linha.NormaGerada! : RotuloDecisaoSenado(linha.SiglaTipoDeliberacao), descricao,
                    FichaProcesso(linha.CodigoMateria, linha.Id)));
            }
        }

        return new(registros.DistinctBy(item => item.Chave).ToArray());
    }

    private static DateOnly? DataDaLei(string norma) => norma.Length >= 10 &&
        DateOnly.TryParseExact(norma.AsSpan(norma.Length - 10), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var data)
            ? data : null;

    private static string RotuloDecisaoSenado(string? sigla) => sigla switch
    {
        "APROVADA_NO_PLENARIO" => "Aprovado no Plenário",
        "APROVADA_EM_COMISSAO_TERMINATIVA" => "Aprovado em decisão terminativa",
        "REJEITADO_PLENARIO" => "Rejeitado no Plenário",
        _ => "Rejeitado em decisão terminativa"
    };

    private static Uri FichaProcesso(int? codigoMateria, int id) => codigoMateria is > 0
        ? new Uri(string.Create(CultureInfo.InvariantCulture, $"https://www25.senado.leg.br/web/atividade/materias/-/materia/{codigoMateria}"))
        : EnderecoProcesso(id);

    private static Uri? EnderecoDocumentoSenado(string? endereco) =>
        Uri.TryCreate(endereco, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        uri.Host is "legis.senado.leg.br" or "legis.senado.gov.br"
            ? uri : null;

    private static DateOnly? DiaIso(string? data) => DateOnly.TryParseExact(data?.Split(' ', 'T')[0], "yyyy-MM-dd",
        CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia) ? dia : null;

    private sealed record RelatoriaSenadoDto(int Id, string? CasaRelator, int CodigoParlamentar, int IdProcesso, int? CodigoMateria,
        string? IdentificacaoProcesso, string? DataDesignacao, string? DataDestituicao, string? SiglaColegiado, string? SiglaCasa,
        string? DescricaoTipoRelator, string? EmentaProcesso);
    private sealed record ParecerSenadoDto(int Id, string? SiglaTipo, DateOnly? DataRecebimento, string? Identificacao, string? Descricao,
        string? SiglaColegiadoRecebedor, string? UrlDocumento, AutorParecer?[]? Autores, ProcessoNoParecer?[]? ApresentadoNosProcessos);
    private sealed record AutorParecer(int? CodigoParlamentar, string? SiglaTipo);
    private sealed record ProcessoNoParecer(string? Identificacao);
    private sealed record VotacaoSenadoDto(int CodigoSessaoVotacao, int CodigoSessao, string? CasaSessao, string? VotacaoSecreta,
        DateOnly? DataSessao, string? Identificacao, string? DescricaoVotacao, OrgaoDaVotacao? InformeLegislativo, VotoAtuacao[]? Votos);
    private sealed record OrgaoDaVotacao(string? SiglaColegiado);
    private sealed record VotoAtuacao(int CodigoParlamentar, string? SiglaVotoParlamentar);
    private sealed record DesfechoSenadoDto(int Id, int? CodigoMateria, string? CasaIdentificadora, string? Identificacao, string? Ementa,
        string? NormaGerada, DateOnly? DataDeliberacao, string? SiglaTipoDeliberacao);
}

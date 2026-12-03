using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;

using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

public sealed partial class SenadoApiClient(HttpClient httpClient, TimeProvider? relogio = null) :
    ISenadoApiClient, IProposicoesSenadoApi, IAtuacaoApi
{
    private static readonly Uri Cadastro = new("https://legis.senado.leg.br/dadosabertos/senador/lista/atual");

    public static Uri FonteDespesas(int ano) => new(string.Create(CultureInfo.InvariantCulture,
        $"https://adm.senado.gov.br/adm-dadosabertos/api/v1/senadores/despesas_ceaps/{ano}"));

    public async Task<IReadOnlyList<Senador>> GetSenadoresAsync(int ano, CancellationToken cancellationToken)
    {
        var hoje = DateOnly.FromDateTime((relogio ?? TimeProvider.System).GetLocalNow().DateTime);
        var inicioDeLegislatura = (ano - 2023) % 4 == 0;
        if (ano > hoje.Year || (ano == hoje.Year && inicioDeLegislatura && hoje.Month == 1))
        {
            return [];
        }

        var legislatura = 57 + (int)Math.Floor((ano - 2023) / 4d);
        if (ano == hoje.Year)
        {
            var atual = await LerJsonAsync<RespostaCadastro>(Cadastro, cancellationToken).ConfigureAwait(false);
            var parlamentares = atual.ListaParlamentarEmExercicio?.Parlamentares?.Parlamentar ?? [];
            var numero = legislatura.ToString(CultureInfo.InvariantCulture);
            if (inicioDeLegislatura && parlamentares.Any(item =>
                item?.Mandato?.PrimeiraLegislaturaDoMandato?.NumeroLegislatura != numero &&
                item?.Mandato?.SegundaLegislaturaDoMandato?.NumeroLegislatura != numero))
            {
                return [];
            }

            return parlamentares.Select(item => MapearSenador(item?.IdentificacaoParlamentar)).ToArray();
        }

        const string origem = "https://legis.senado.leg.br/dadosabertos/senador/lista/legislatura/";
        var endereco = new Uri(origem + legislatura.ToString(CultureInfo.InvariantCulture));
        var historico = await LerJsonAsync<RespostaCadastro>(endereco, cancellationToken).ConfigureAwait(false);
        var fimDoAno = new DateOnly(ano, 12, 31);
        var registros = historico.ListaParlamentarLegislatura?.Parlamentares?.Parlamentar ?? [];
        return registros.Where(item => item?.Mandatos?.Mandato?.Any(mandato =>
                mandato.Exercicios?.Exercicio?.Any(exercicio => exercicio.DataInicio <= fimDoAno &&
                    (exercicio.DataFim is null || exercicio.DataFim >= fimDoAno)) == true) == true)
            .Select(item => MapearSenador(item?.IdentificacaoParlamentar)).ToArray();
    }

    public async Task<IReadOnlyList<DespesaSenado>> GetDespesasAsync(int ano, CancellationToken cancellationToken)
    {
        var registros = await LerJsonAsync<DespesaDto?[]>(FonteDespesas(ano), cancellationToken).ConfigureAwait(false);
        var ids = new HashSet<long>();
        var despesas = new List<DespesaSenado>(registros.Length);
        foreach (var registro in registros)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (registro is null || registro.Id <= 0 || registro.CodSenador <= 0 || registro.Ano != ano ||
                registro.Mes is < 1 or > 12 || registro.ValorReembolsado is not { } valor || !ids.Add(registro.Id))
            {
                throw new InvalidDataException("O Senado retornou um lançamento da CEAPS inválido ou repetido.");
            }

            despesas.Add(new DespesaSenado(registro.Id, registro.CodSenador, ano, registro.Mes,
                registro.TipoDespesa?.Trim() ?? string.Empty, registro.Data, registro.Fornecedor ?? string.Empty,
                registro.CpfCnpj ?? string.Empty, registro.Documento ?? string.Empty, registro.Detalhamento ?? string.Empty, valor));
        }

        return despesas;
    }

    public async Task<Uri?> LocalizarComprovanteAsync(DespesaSenado despesa, CancellationToken cancellationToken)
    {
        if (ComprovanteSenado.PaginaMensal(despesa) is not { } pagina)
        {
            return null;
        }

        var html = await httpClient.GetStringAsync(pagina, cancellationToken).ConfigureAwait(false);
        try
        {
            if (ComprovanteSenado.Localizar(html, despesa) is not { } pdf)
            {
                return null;
            }

            var detalhe = await httpClient.GetStringAsync(ComprovanteSenado.PaginaDocumento(pagina, pdf), cancellationToken)
                .ConfigureAwait(false);
            return ComprovanteSenado.ConfereNumero(detalhe, despesa.Documento) ? pdf : null;
        }
        catch (RegexMatchTimeoutException exception)
        {
            throw new InvalidDataException("Não foi possível ler a lista de comprovantes do Senado.", exception);
        }
    }

    private async Task<T> LerJsonAsync<T>(Uri endereco, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, endereco);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidDataException("O Senado retornou uma resposta vazia.");
    }

    private static Senador MapearSenador(IdentificacaoDto? identificacao)
    {
        if (identificacao is null || !int.TryParse(identificacao.CodigoParlamentar,
                NumberStyles.None, CultureInfo.InvariantCulture, out var codigo) || codigo <= 0 ||
            string.IsNullOrWhiteSpace(identificacao.NomeParlamentar))
        {
            throw new InvalidDataException("O Senado retornou um cadastro parlamentar inválido.");
        }

        return new Senador(codigo, identificacao.NomeParlamentar,
            identificacao.SiglaPartidoParlamentar ?? string.Empty, identificacao.UfParlamentar ?? string.Empty,
            identificacao.EmailParlamentar ?? string.Empty,
            string.Create(CultureInfo.InvariantCulture, $"https://legis.senado.leg.br/senadores/fotos-oficiais/{codigo}"));
    }

    private sealed record RespostaCadastro(ListaDto? ListaParlamentarEmExercicio, ListaDto? ListaParlamentarLegislatura);
    private sealed record ListaDto(ParlamentaresDto? Parlamentares);
    private sealed record ParlamentaresDto(List<ParlamentarDto?>? Parlamentar);
    private sealed record ParlamentarDto(IdentificacaoDto? IdentificacaoParlamentar, MandatosDto? Mandatos, MandatoDto? Mandato);
    private sealed record MandatosDto(List<MandatoDto>? Mandato);
    private sealed record MandatoDto(ExerciciosDto? Exercicios, LegislaturaDto? PrimeiraLegislaturaDoMandato,
        LegislaturaDto? SegundaLegislaturaDoMandato);
    private sealed record LegislaturaDto(string? NumeroLegislatura);
    private sealed record ExerciciosDto(List<ExercicioDto>? Exercicio);
    private sealed record ExercicioDto(DateOnly? DataInicio, DateOnly? DataFim);
    private sealed record IdentificacaoDto(string? CodigoParlamentar, string? NomeParlamentar,
        string? SiglaPartidoParlamentar, string? UfParlamentar, string? EmailParlamentar);
    private sealed record DespesaDto(long Id, int CodSenador, int Ano, int Mes, string? TipoDespesa, DateOnly? Data,
        string? Fornecedor, string? CpfCnpj, string? Documento, string? Detalhamento, decimal? ValorReembolsado);
}

using System.Globalization;
using System.IO;

using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

public sealed partial class SenadoApiClient
{
    private Dictionary<string, string?>? _tiposDosColegiados;

    private async Task<DadosAtuacao> CarregarComissoesSenadoAsync(int ano, int parlamentar, CancellationToken token)
    {
        var catalogo = _tiposDosColegiados;
        if (catalogo is null)
        {
            var colegiados = await LerJsonAsync<RespostaColegiados>(
                new Uri(DadosLegislativos + "comissao/lista/colegiados"), token).ConfigureAwait(false);
            var itens = colegiados.ListaColegiados?.Colegiados?.Colegiado
                ?? throw new InvalidDataException("O Senado não retornou o catálogo de colegiados.");
            catalogo = itens.Where(item => !string.IsNullOrWhiteSpace(item?.Codigo))
                .GroupBy(item => item!.Codigo!)
                .ToDictionary(grupo => grupo.Key, grupo => grupo.First()!.CodigoTipoColegiado);
            _tiposDosColegiados = catalogo;
        }

        var endereco = new Uri(string.Create(CultureInfo.InvariantCulture, $"{DadosLegislativos}senador/{parlamentar}/comissoes"));
        var resposta = await LerJsonAsync<RespostaComissoesSenado>(endereco, token).ConfigureAwait(false);
        var senador = resposta.MembroComissaoParlamentar?.Parlamentar;
        if (!int.TryParse(senador?.Codigo, NumberStyles.None, CultureInfo.InvariantCulture, out var codigo) || codigo != parlamentar)
        {
            throw new InvalidDataException("A resposta de comissões não confirmou o código do senador.");
        }

        var registros = new List<RegistroAtuacao>();
        var semTipo = false;
        var inicioAno = new DateOnly(ano, 1, 1);
        var fimAno = new DateOnly(ano, 12, 31);
        foreach (var item in senador!.MembroComissoes?.Comissao ?? [])
        {
            if (item is not
                {
                    IdentificacaoComissao: { CodigoComissao: { } chave } identidade,
                    DescricaoParticipacao: "Titular" or "Suplente",
                    DataInicio: { } inicio
                } || inicio > fimAno || item.DataFim < inicioAno)
            {
                continue;
            }

            if (!catalogo.TryGetValue(chave, out var tipo) || tipo is null)
            {
                semTipo = true;
                continue;
            }

            if (tipo is "21" or "22" or "23" or "24" or "25" or "41" or "42" or "43" or "45" or "65" or "66" or "112" or "118" or "121" or "132" or "133")
            {
                registros.Add(new(parlamentar, chave, inicio, identidade.SiglaComissao ?? chave,
                    identidade.SiglaCasaComissao ?? string.Empty, item.DescricaoParticipacao,
                    identidade.NomeComissao ?? string.Empty, new Uri($"{DadosLegislativos}comissao/{Uri.EscapeDataString(chave)}"), item.DataFim));
            }
        }

        return new(registros.Distinct().ToArray(), semTipo
            ? "O catálogo em atividade não classifica todos os vínculos históricos deste senador." : string.Empty);
    }

    private sealed record RespostaColegiados(ListaColegiadosSenado? ListaColegiados);
    private sealed record ListaColegiadosSenado(ColegiadosSenado? Colegiados);
    private sealed record ColegiadosSenado(ColegiadoSenado?[]? Colegiado);
    private sealed record ColegiadoSenado(string? Codigo, string? CodigoTipoColegiado);
    private sealed record RespostaComissoesSenado(MembroComissaoSenado? MembroComissaoParlamentar);
    private sealed record MembroComissaoSenado(ParlamentarComissaoSenado? Parlamentar);
    private sealed record ParlamentarComissaoSenado(string? Codigo, VinculosSenado? MembroComissoes);
    private sealed record VinculosSenado(VinculoSenado?[]? Comissao);
    private sealed record VinculoSenado(IdentidadeComissaoSenado? IdentificacaoComissao, string DescricaoParticipacao,
        DateOnly? DataInicio, DateOnly? DataFim);
    private sealed record IdentidadeComissaoSenado(string? CodigoComissao, string? SiglaComissao, string? NomeComissao, string? SiglaCasaComissao);
}

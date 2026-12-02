using System.Globalization;
using System.IO;

using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

public sealed partial class SenadoApiClient
{
    private const string Processos = "https://legis.senado.leg.br/dadosabertos/processo";

    public async Task<ProposicaoAssinada[]> ConsultarProposicoesAsync(int senador, int ano, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(senador);
        var endereco = new Uri(string.Create(CultureInfo.InvariantCulture,
            $"{Processos}?codigoParlamentarAutor={senador}&ano={ano}"));
        var resultados = await LerJsonAsync<ProcessoResumo?[]>(endereco, cancellationToken).ConfigureAwait(false);
        var assinadas = new Dictionary<int, ProposicaoAssinada>();
        foreach (var linha in resultados)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (linha is null || linha.Id <= 0 || string.IsNullOrWhiteSpace(linha.Identificacao))
            {
                throw new InvalidDataException("O Senado retornou uma proposição sem identificação.");
            }

            var tipo = linha.Identificacao.Split(' ', 2)[0];
            var ficha = linha.CodigoMateria > 0
                ? new Uri(string.Create(CultureInfo.InvariantCulture,
                    $"https://www25.senado.leg.br/web/atividade/materias/-/materia/{linha.CodigoMateria}"))
                : EnderecoProcesso(linha.Id);
            assinadas.TryAdd(linha.Id, new ProposicaoAssinada(new ProposicaoLegislativa(linha.Id, linha.Identificacao,
                tipo, linha.Ementa ?? string.Empty, linha.DataApresentacao, linha.SituacaoAtual ?? string.Empty,
                string.Empty, ficha), null));
        }

        return assinadas.Values.ToArray();
    }

    public async Task<DetalheProposicaoSenado> DetalharProposicaoAsync(int processoId,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(processoId);
        var detalhe = await LerJsonAsync<ProcessoDetalhe>(EnderecoProcesso(processoId), cancellationToken)
            .ConfigureAwait(false);
        if (detalhe.Id != processoId)
        {
            throw new InvalidDataException("O Senado retornou o detalhe de outra proposição.");
        }

        var autores = (detalhe.AutoriaIniciativa ?? []).OfType<AutorDto>().ToArray();
        var assinaturas = new Dictionary<int, int?>();
        foreach (var autor in autores)
        {
            if (autor.CodigoParlamentar is > 0 and { } codigo &&
                string.Equals(autor.SiglaTipo, "SENADOR", StringComparison.OrdinalIgnoreCase))
            {
                assinaturas.TryAdd(codigo, autor.Ordem is > 0 ? autor.Ordem : null);
            }
        }

        var parcial = autores.Any(autor =>
            string.Equals(autor.OutrosAutoresNaoInformados, "Sim", StringComparison.OrdinalIgnoreCase));
        var temas = (detalhe.Classificacoes ?? []).OfType<TemaDto>().Select(tema => tema.Descricao)
            .Where(nome => !string.IsNullOrWhiteSpace(nome)).Distinct(StringComparer.OrdinalIgnoreCase);
        return new DetalheProposicaoSenado(string.Join(" · ", temas), detalhe.SituacaoAtual, assinaturas, parcial);
    }

    private static Uri EnderecoProcesso(int id) => new(string.Create(CultureInfo.InvariantCulture, $"{Processos}/{id}"));

    private sealed record ProcessoResumo(int Id, int? CodigoMateria, string? Identificacao,
        string? Ementa, DateOnly? DataApresentacao, string? SituacaoAtual);
    private sealed record ProcessoDetalhe(int Id, string? SituacaoAtual, TemaDto?[]? Classificacoes, AutorDto?[]? AutoriaIniciativa);
    private sealed record TemaDto(string? Descricao);
    private sealed record AutorDto(int? CodigoParlamentar, string? SiglaTipo, int? Ordem, string? OutrosAutoresNaoInformados);
}

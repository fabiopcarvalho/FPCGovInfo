using System.Globalization;

using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public sealed class AnaliseProposicoes
{
    private static readonly StringComparer ComparadorTemas = StringComparer.OrdinalIgnoreCase;
    private static readonly StringComparer OrdemPt = StringComparer.Create(CultureInfo.GetCultureInfo("pt-BR"), ignoreCase: true);
    private readonly Dictionary<int, ParlamentarDaAnalise> _cadastro;
    private readonly Materia[] _materias;

    public AnaliseProposicoes(int ano, bool senado, IEnumerable<ParlamentarDaAnalise> cadastro,
        IEnumerable<ParticipacaoProposicao> vinculadas, int parlamentaresComConsulta, int materiasSemCorrespondencia = 0)
    {
        Ano = ano;
        Senado = senado;
        ParlamentaresComConsulta = parlamentaresComConsulta;
        MateriasSemCorrespondencia = materiasSemCorrespondencia;
        _cadastro = cadastro.DistinctBy(pessoa => pessoa.Id).ToDictionary(pessoa => pessoa.Id);
        var materias = vinculadas.Where(item => _cadastro.ContainsKey(item.ParlamentarId))
            .GroupBy(item => item.Vinculo.Proposicao.Id);
        var grupoPorTema = new Dictionary<string, int>(ComparadorTemas);
        var catalogo = new List<Materia>();
        foreach (var materia in materias)
        {
            var temas = materia.SelectMany(item => item.Vinculo.Proposicao.Temas.Split(" · ",
                    StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                .Distinct(ComparadorTemas).ToArray();
            foreach (var tema in temas)
            {
                if (!grupoPorTema.ContainsKey(tema))
                {
                    grupoPorTema.Add(tema, TemasDasProposicoes.Classificar(tema));
                }
            }

            var classificacao = string.Join(" · ", temas);
            var autores = materia.GroupBy(vinculo => vinculo.ParlamentarId)
                .Select(grupo =>
                {
                    var original = grupo.OrderByDescending(item => item.Vinculo.DetalheConsultado).First();
                    var assinado = original.Vinculo;
                    return assinado.Proposicao.Temas == classificacao ? original
                        : original with { Vinculo = assinado with { Proposicao = assinado.Proposicao with { Temas = classificacao } } };
                }).ToArray();
            catalogo.Add(new Materia(materia.First().Vinculo.Proposicao.Tipo, temas,
                temas.Select(tema => grupoPorTema[tema]).Distinct().ToArray(), autores,
                senado && temas.Length == 0 && materia.All(item => !item.Vinculo.DetalheConsultado)));
        }

        _materias = catalogo.ToArray();
        Grupos = TemasDasProposicoes.Grupos.Select((nome, indice) => new GrupoTematico(indice, nome,
            grupoPorTema.Where(tema => tema.Value == indice).Select(tema => tema.Key).Order(OrdemPt).ToArray())).ToArray();
        TemasOficiais = grupoPorTema.Keys.Order(OrdemPt).ToArray();
    }

    public int Ano { get; }
    public bool Senado { get; }
    public int ParlamentaresCadastrados => _cadastro.Count;
    public int ParlamentaresComConsulta { get; }
    public int MateriasSemCorrespondencia { get; }
    public IReadOnlyList<GrupoTematico> Grupos { get; }
    public IReadOnlyList<string> TemasOficiais { get; }

    public ResultadoParticipacao Consultar(int? grupo, string? tema, bool somentePl)
    {
        var totais = new Dictionary<int, List<ProposicaoAssinada>>();
        var pendentes = 0;
        var semTema = 0;
        foreach (var materia in _materias)
        {
            if (somentePl && materia.Tipo != "PL")
            {
                continue;
            }

            if (materia.Pendente)
            {
                pendentes++;
            }
            else if (materia.Temas.Length == 0)
            {
                semTema++;
            }

            if (tema is not null ? !materia.Temas.Contains(tema, ComparadorTemas)
                    : grupo is { } selecionado && !materia.Grupos.Contains(selecionado))
            {
                continue;
            }

            foreach (var autor in materia.Autores)
            {
                if (!totais.TryGetValue(autor.ParlamentarId, out var registros))
                {
                    registros = [];
                    totais.Add(autor.ParlamentarId, registros);
                }

                registros.Add(autor.Vinculo);
            }
        }

        var linhas = totais.Select(total => new TotalParticipacaoParlamentar(_cadastro[total.Key], total.Value))
            .OrderByDescending(item => item.Participacoes).ThenBy(item => item.Nome, OrdemPt).ToArray();
        return new ResultadoParticipacao(linhas, linhas.Sum(item => item.Participacoes), pendentes, semTema);
    }

    private sealed record Materia(string Tipo, string[] Temas, int[] Grupos, ParticipacaoProposicao[] Autores, bool Pendente);
}

public sealed record GrupoTematico(int Id, string Nome, IReadOnlyList<string> Temas);

public sealed record ResultadoParticipacao(IReadOnlyList<TotalParticipacaoParlamentar> Linhas, int Total,
    int MateriasPendentes, int MateriasSemTema);

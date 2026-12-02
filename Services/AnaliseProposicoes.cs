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
        var materias = vinculadas.Where(item => _cadastro.ContainsKey(item.ParlamentarId)).GroupBy(item => item.ProposicaoId);
        var grupoPorTema = new Dictionary<string, int>(ComparadorTemas);
        var catalogo = new List<Materia>();
        foreach (var materia in materias)
        {
            var temas = materia.SelectMany(item => item.Temas.Split(" · ", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                .Distinct(ComparadorTemas).ToArray();
            foreach (var tema in temas)
            {
                if (!grupoPorTema.ContainsKey(tema))
                {
                    grupoPorTema.Add(tema, TemasDasProposicoes.Classificar(tema));
                }
            }

            catalogo.Add(new Materia(materia.First().Tipo, temas, temas.Select(tema => grupoPorTema[tema]).Distinct().ToArray(),
                materia.Select(item => item.ParlamentarId).Distinct().ToArray(),
                temas.Length == 0 && materia.All(item => item.ClassificacaoPendente)));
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
        var totais = new Dictionary<int, int>();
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

            foreach (var id in materia.Autores)
            {
                totais[id] = totais.GetValueOrDefault(id) + 1;
            }
        }

        var linhas = totais.Select(total =>
            {
                var pessoa = _cadastro[total.Key];
                return new TotalParticipacaoParlamentar(pessoa.Nome, pessoa.Partido, pessoa.Uf, total.Value);
            })
            .OrderByDescending(item => item.Participacoes).ThenBy(item => item.Nome, OrdemPt).ToArray();
        return new ResultadoParticipacao(linhas, linhas.Sum(item => item.Participacoes), pendentes, semTema);
    }

    private sealed record Materia(string Tipo, string[] Temas, int[] Grupos, int[] Autores, bool Pendente);
}

public sealed record GrupoTematico(int Id, string Nome, IReadOnlyList<string> Temas);

public sealed record ResultadoParticipacao(IReadOnlyList<TotalParticipacaoParlamentar> Linhas, int Total,
    int MateriasPendentes, int MateriasSemTema);

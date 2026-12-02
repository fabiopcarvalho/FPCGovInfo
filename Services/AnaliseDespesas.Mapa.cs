using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public sealed partial class AnaliseDespesas
{
    private ResultadoGraficoDespesas MontarMapa(IEnumerable<Competencia> recorte, ConsultaGraficoDespesas consulta, OpcoesMapaDespesas opcoes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(opcoes.Top);
        var agrupados = recorte.ToLookup(item => item.Uf is not null);
        var semUf = agrupados[false].Sum(item => item.Registros);
        var aviso = semUf == 0 ? string.Empty : string.Create(Brasil,
            $" · Sem UF válida: {semUf:N0} lançamento(s) ({agrupados[false].Sum(item => item.Total):C2}) fora do mapa");
        var escopo = new RecorteDetalhamentoDespesas(consulta.Ano, consulta.Mes, consulta.Categoria, null, consulta.Partido);
        if (opcoes.Metrica == MetricaMapaDespesas.Top)
        {
            return MontarMapaTop(agrupados[true], escopo, opcoes, aviso);
        }

        var media = opcoes.Metrica == MetricaMapaDespesas.MediaMensal;
        var grupos = agrupados[true].GroupBy(item => opcoes.Escala == EscalaMapaDespesas.Regiao ? item.Uf!.Regiao : item.Uf!.Sigla);
        var resultados = grupos.Select(grupo =>
        {
            var unidade = grupo.First().Uf!;
            var nome = opcoes.Escala == EscalaMapaDespesas.Regiao ? grupo.Key : $"{unidade.Nome} · {unidade.Sigla}";
            var meses = grupo.Select(item => item.Mes).Distinct().Count();
            var pessoas = grupo.Select(item => item.DeputadoId).Distinct().Count();
            var total = grupo.Sum(item => item.Total);
            var registros = grupo.Sum(item => item.Registros);
            var linha = new LinhaGraficoDespesas(nome,
                string.Create(Brasil, $"{pessoas:N0} com registros · {meses:N0} competência(s)"), registros, total)
            {
                Recorte = escopo with { Ufs = grupo.Select(item => item.Uf!.Sigla).ToHashSet(StringComparer.Ordinal) },
                AreaMapa = grupo.Key,
                MediaMensalMapa = media ? decimal.Round(total / meses, 2, MidpointRounding.AwayFromZero) : null
            };
            return (Linha: linha, Area: new AreaMapaDespesas(grupo.Key, nome, linha.ValorExibido, pessoas, registros, meses));
        }).OrderByDescending(item => item.Linha.ValorExibido).ThenBy(item => item.Area.Nome, StringComparer.Create(Brasil, true)).ToArray();

        var resumo = resultados.Length == 0 ? "Nenhum registro com UF válida nos filtros." : string.Empty;
        return CriarResultadoMapa(resultados.Select(item => item.Linha).ToArray(),
            new ResultadoMapaDespesas(opcoes.Metrica, opcoes.Escala, resultados.Select(item => item.Area).ToArray(), resumo),
            (media ? "Total da área dividido pelos meses de competência com registros" : "Total líquido no período") +
                " · UF conforme o cadastro parlamentar" + aviso,
            media ? "Média mensal" : RotuloTotal);
    }

    private ResultadoGraficoDespesas MontarMapaTop(IEnumerable<Competencia> recorte, RecorteDetalhamentoDespesas escopo,
        OpcoesMapaDespesas opcoes, string aviso)
    {
        var candidatos = recorte.GroupBy(item => item.DeputadoId).Select(grupo => (Grupo: grupo, Total: grupo.Sum(item => item.Total)))
            .OrderByDescending(item => item.Total).ThenBy(item => item.Grupo.First().Nome, StringComparer.Create(Brasil, true))
            .ThenBy(item => item.Grupo.Key).ToArray();
        var limite = opcoes.Top == 0 ? candidatos.Length : opcoes.Top;
        var linhas = candidatos.Take(limite).Select((item, ordem) =>
        {
            var pessoa = item.Grupo.First();
            var nome = _rotulosParlamentares[pessoa.DeputadoId];
            return new LinhaGraficoDespesas(nome, string.Create(Brasil, $"{ordem + 1:N0}º · {pessoa.Uf!.Sigla}"),
                item.Grupo.Sum(competencia => competencia.Registros), item.Total)
            {
                AreaMapa = pessoa.Uf!.Sigla,
                Recorte = escopo with { DeputadoId = pessoa.DeputadoId }
            };
        }).ToArray();
        var areas = linhas.GroupBy(linha => linha.AreaMapa!).Select(grupo =>
        {
            var uf = GeografiaBrasil.Buscar(grupo.Key)!;
            return new AreaMapaDespesas(grupo.Key, $"{uf.Nome} · {uf.Sigla}", grupo.Sum(linha => linha.Total),
                grupo.Count(), grupo.Sum(linha => linha.Registros), 0);
        }).ToArray();
        var resumo = linhas.Length == 0 ? "Nenhum parlamentar com UF válida nos filtros."
            : string.Create(Brasil, $"{linhas.Length:N0} de {candidatos.Length:N0} com registros e UF válida");
        return CriarResultadoMapa(linhas, new ResultadoMapaDespesas(opcoes.Metrica, EscalaMapaDespesas.Uf, areas, resumo),
            "Posições ordenadas pelo total líquido no período · UF conforme o cadastro parlamentar" + aviso, RotuloTotal);
    }

    private static ResultadoGraficoDespesas CriarResultadoMapa(IReadOnlyList<LinhaGraficoDespesas> linhas,
        ResultadoMapaDespesas mapa, string legenda, string rotulo) =>
        new(TipoGraficoDespesas.Mapa, linhas, [], legenda, string.Empty, rotulo) { Mapa = mapa };
}

using System.Globalization;

using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public sealed partial class AnaliseDespesas
{
    private const int GruposPorPagina = 10;
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private readonly DespesasDeputado[] _despesasDeputados = [];
    private readonly Competencia[] _competencias;
    private readonly Dictionary<string, int> _tamanhoBancada;
    private readonly Dictionary<int, string> _rotulosParlamentares;
    private readonly Dictionary<string, CategoriaGraficoDespesas> _categoriasPorRubrica;

    public AnaliseDespesas(IEnumerable<Deputado> deputados) : this(PrepararDeputados(deputados))
    {
    }

    private AnaliseDespesas(DespesasDeputado[] deputados) : this(
        deputados.Select(deputado => new ParlamentarGrafico(deputado.Id, deputado.Nome, deputado.Partido, deputado.UF)),
        deputados.SelectMany(deputado => deputado.Despesas.Select(despesa => new LancamentoGrafico(
            deputado.Id, despesa.Ano, despesa.Mes, despesa.TipoDespesa, despesa.ValorLiquido))), false)
    {
        _despesasDeputados = deputados;
    }

    internal AnaliseDespesas(IEnumerable<ParlamentarGrafico> parlamentares,
        IEnumerable<LancamentoGrafico> lancamentos, bool senado, IEnumerable<string>? rubricasDoAno = null)
    {
        Senado = senado;
        var cadastro = parlamentares.DistinctBy(parlamentar => parlamentar.Id).ToDictionary(parlamentar => parlamentar.Id);
        _tamanhoBancada = cadastro.Values.GroupBy(parlamentar => parlamentar.Partido, StringComparer.Ordinal)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.Count(), StringComparer.Ordinal);
        _rotulosParlamentares = cadastro.Values
            .GroupBy(parlamentar => $"{parlamentar.Nome} · {parlamentar.Partido}", StringComparer.OrdinalIgnoreCase)
            .SelectMany(grupo => grupo.Select(parlamentar => (parlamentar.Id, Rotulo: grupo.Count() == 1
                ? grupo.Key : string.Create(Brasil, $"{grupo.Key} · {RotuloId} {parlamentar.Id}"))))
            .ToDictionary(item => item.Id, item => item.Rotulo);
        var rubricas = new Dictionary<string, CategoriaGraficoDespesas>(StringComparer.Ordinal);
        foreach (var rubrica in rubricasDoAno ?? [])
        {
            var chave = NormalizarRubrica(rubrica);
            if (!rubricas.ContainsKey(chave))
            {
                rubricas.Add(chave, CriarCategoria(rubrica, chave));
            }
        }

        _competencias = lancamentos.GroupBy(item => (item.Id, item.Ano, item.Mes, Rubrica: NormalizarRubrica(item.Rubrica)))
            .Select(grupo =>
            {
                var (id, ano, mes, rubrica) = grupo.Key;
                var parlamentar = cadastro[id];
                if (!rubricas.ContainsKey(rubrica))
                {
                    rubricas.Add(rubrica, CriarCategoria(grupo.First().Rubrica, rubrica));
                }

                return new Competencia(id, parlamentar.Nome, parlamentar.Partido, GeografiaBrasil.Buscar(parlamentar.Uf), ano, mes, rubrica,
                    grupo.Sum(item => item.Valor), grupo.Count());
            }).ToArray();

        Anos = _competencias.Select(item => item.Ano).Distinct().OrderDescending().ToArray();
        Partidos = _competencias.Select(item => item.Partido).Distinct().Order(StringComparer.Ordinal).ToArray();
        Categorias = rubricas.Values
            .OrderBy(categoria => categoria.Nome, StringComparer.Create(Brasil, ignoreCase: true)).ToArray();
        _categoriasPorRubrica = rubricas;
    }

    public bool Senado { get; }
    public string Parlamentar => Senado ? "Senador" : "Deputado";
    public string Parlamentares => Senado ? "Senadores" : "Deputados";
    public string RotuloMedia => Senado ? "Média por senador" : "Média por deputado";
    private string RotuloId => Senado ? "Código" : "ID";
    private string RotuloTotal => Senado ? "Total reembolsado" : "Total líquido";

    public IReadOnlyList<int> Anos { get; }

    public IReadOnlyList<string> Partidos { get; }

    public IReadOnlyList<CategoriaGraficoDespesas> Categorias { get; }

    public DetalhamentoDespesas Detalhar(string nome, RecorteDetalhamentoDespesas recorte)
    {
        ArgumentNullException.ThrowIfNull(recorte);
        var lancamentos = _despesasDeputados
            .Where(deputado => (!recorte.DeputadoId.HasValue || deputado.Id == recorte.DeputadoId.Value) &&
                (recorte.Partido.Length == 0 || deputado.Partido == recorte.Partido) && recorte.AceitaUf(deputado.UF))
            .SelectMany(deputado => deputado.Despesas
                .Where(despesa => despesa.Ano == recorte.Ano && (recorte.Mes == 0 || despesa.Mes == recorte.Mes))
                .Select(despesa => (Despesa: despesa, Rubrica: NormalizarRubrica(despesa.TipoDespesa)))
                .Where(item => recorte.Categoria.Aceita(item.Rubrica))
                .Select(item => new LancamentoDetalhado(deputado.Id, deputado.Nome, deputado.Partido, deputado.UF,
                    _categoriasPorRubrica[item.Rubrica], item.Despesa)))
            .OrderByDescending(item => item.Despesa.Mes)
            .ThenByDescending(item => item.Despesa.DataDocumento, StringComparer.Ordinal).ToArray();
        return new DetalhamentoDespesas(nome, recorte, lancamentos);
    }

    public ResultadoGraficoDespesas Executar(ConsultaGraficoDespesas consulta)
    {
        ArgumentNullException.ThrowIfNull(consulta);
        var limite = consulta.Limite.GetValueOrDefault();
        ArgumentOutOfRangeException.ThrowIfNegative(limite, nameof(consulta));
        var porDeputado = consulta.Agrupamento == AgrupamentoGraficoDespesas.Deputado;
        var limiteMensal = consulta.Tipo == TipoGraficoDespesas.AcimaDoLimite;
        var mostraMeses = limiteMensal || consulta.Tipo == TipoGraficoDespesas.Mensal;
        var usaMedia = consulta.Tipo == TipoGraficoDespesas.Ranking && !porDeputado && consulta.MediaPorDeputado;
        var menoresPrimeiro = consulta.Tipo == TipoGraficoDespesas.Ranking && consulta.MenoresPrimeiro;
        var recorte = _competencias.Where(item =>
            item.Ano == consulta.Ano &&
            (consulta.Mes == 0 || item.Mes == consulta.Mes) &&
            (consulta.Partido.Length == 0 || item.Partido == consulta.Partido) &&
            consulta.Categoria.Aceita(item.Rubrica));
        if (consulta.Tipo == TipoGraficoDespesas.Mapa)
        {
            return MontarMapa(recorte, consulta, consulta.Mapa ?? new());
        }

        var grupos = recorte.GroupBy(item => porDeputado
                ? new ChaveGrupo(item.DeputadoId, null) : new ChaveGrupo(null, item.Partido))
            .Select(grupo => MontarGrupo(grupo, consulta, mostraMeses, limiteMensal, usaMedia)).ToArray();
        var ordenados = (menoresPrimeiro ? grupos.OrderBy(grupo => grupo.ValorCorte) : grupos.OrderByDescending(grupo => grupo.ValorCorte))
            .ThenBy(grupo => grupo.NomeOrdenacao, StringComparer.OrdinalIgnoreCase).ThenBy(grupo => grupo.DeputadoId).ToArray();
        var automatico = consulta.Limite is null;
        decimal? corteSugerido = automatico && ordenados.Length > GruposPorPagina ? ordenados[GruposPorPagina - 1].ValorCorte : null;
        var selecionados = automatico
            ? ordenados.Take(GruposPorPagina).ToArray()
            : ordenados.Where(grupo => limite == 0 || PassaCorte(grupo.ValorCorte, limite, limiteMensal)).ToArray();
        var paginaTotal = consulta.Tipo is TipoGraficoDespesas.Ranking or TipoGraficoDespesas.Mensal
            ? (selecionados.Length + GruposPorPagina - 1) / GruposPorPagina : 0;
        var pagina = Math.Clamp(consulta.PaginaGrafico, 0, Math.Max(0, paginaTotal - 1));
        var meses = grupos.SelectMany(grupo => grupo.Meses).Select(item => item.Mes).Distinct().Order().ToArray();
        var resultado = consulta.Tipo switch
        {
            TipoGraficoDespesas.Ranking => MontarRanking(selecionados, pagina, usaMedia),
            TipoGraficoDespesas.Composicao => ComporPizza(selecionados, consulta.FatiasPorCategoria),
            TipoGraficoDespesas.Mensal => MontarEvolucao(selecionados, pagina),
            TipoGraficoDespesas.AcimaDoLimite => MontarLimiteMensal(selecionados, meses, porDeputado, consulta.Limite, corteSugerido),
            _ => throw new ArgumentOutOfRangeException(nameof(consulta), consulta.Tipo, "Tipo de gráfico inválido.")
        };

        return resultado with
        {
            RotuloValor = usaMedia ? RotuloMedia : RotuloTotal,
            TotalGrupos = grupos.Length,
            GruposSelecionados = selecionados.Length,
            CorteSugerido = corteSugerido,
            EmpateNoCorte = corteSugerido.HasValue && corteSugerido.Value == ordenados[GruposPorPagina].ValorCorte,
            PaginaGrafico = pagina,
            TotalPaginasGrafico = paginaTotal,
            MesesEixo = mostraMeses ? meses.Select(MesAbreviado).ToArray() : null
        };
    }

    private GrupoDespesa MontarGrupo(
        IGrouping<ChaveGrupo, Competencia> grupo, ConsultaGraficoDespesas consulta, bool mostraMeses, bool limiteMensal, bool usaMedia)
    {
        var id = grupo.Key.DeputadoId;
        var nomeOrdenacao = id.HasValue ? grupo.First().Nome : grupo.Key.Partido!;
        var nome = id.HasValue ? _rotulosParlamentares[id.Value] : nomeOrdenacao;
        var recorte = new RecorteDetalhamentoDespesas(consulta.Ano, consulta.Mes, consulta.Categoria, id,
            grupo.Key.Partido ?? consulta.Partido);
        var linha = SomarGrupo(nome, grupo) with { Recorte = recorte };
        if (id.HasValue)
        {
            linha = linha with { Detalhe = string.Create(Brasil, $"{RotuloId} {id.Value}") };
        }
        else if (usaMedia)
        {
            var bancada = _tamanhoBancada[nome];
            linha = linha with
            {
                Detalhe = string.Create(Brasil, $"{linha.Detalhe} · {bancada:N0} na bancada · {linha.Total:C2} no recorte"),
                MediaPorDeputado = decimal.Round(linha.Total / bancada, 2, MidpointRounding.AwayFromZero)
            };
        }

        var meses = mostraMeses ? grupo.GroupBy(item => item.Mes).OrderBy(mes => mes.Key).Select(mes =>
        {
            var mensal = SomarGrupo(nome, mes);
            var detalhe = id.HasValue ? linha.Detalhe : mensal.Detalhe;
            return new GrupoMes(mes.Key, mensal with
            {
                Detalhe = $"{Brasil.DateTimeFormat.GetMonthName(mes.Key)} · {detalhe}",
                Recorte = recorte with { Mes = mes.Key }
            });
        }).ToArray() : [];
        var valor = limiteMensal ? meses.Max(mes => mes.Linha.Total) : linha.ValorExibido;
        return new GrupoDespesa(id, nomeOrdenacao, linha, meses, grupo, valor);
    }

    private static bool PassaCorte(decimal valor, decimal limite, bool estrito) => estrito ? valor > limite : valor >= limite;

    private ResultadoGraficoDespesas MontarRanking(GrupoDespesa[] grupos, int pagina, bool usaMedia)
    {
        var linhas = grupos.Select(grupo => grupo.Linha).ToArray();
        var pontos = linhas.Skip(pagina * GruposPorPagina).Take(GruposPorPagina)
            .Select(linha => new PontoGraficoDespesas(linha.Nome, linha.ValorExibido)).ToArray();
        var cadastro = Senado ? "cadastro do ano-base" : "cadastro atual";
        var legenda = usaMedia
            ? $"Total líquido do período dividido pelo tamanho da bancada no {cadastro}."
            : "Totais líquidos no período selecionado.";
        return new ResultadoGraficoDespesas(TipoGraficoDespesas.Ranking, linhas, pontos, legenda);
    }

    private ResultadoGraficoDespesas ComporPizza(GrupoDespesa[] grupos, bool fatiasPorCategoria)
    {
        var linhas = fatiasPorCategoria
            ? grupos.SelectMany(grupo => grupo.Competencias).GroupBy(item => item.Rubrica, StringComparer.Ordinal)
                .Select(grupo => SomarGrupo(_categoriasPorRubrica[grupo.Key].Nome, grupo))
                .OrderByDescending(linha => linha.Total).ThenBy(linha => linha.Nome, StringComparer.Ordinal).ToArray()
            : grupos.Select(grupo => grupo.Linha).ToArray();
        var positivos = linhas.Where(item => item.Total > 0).ToArray();
        var fatiasIndividuais = positivos.Length > GruposPorPagina ? GruposPorPagina - 1 : GruposPorPagina;
        var pontos = positivos.Take(fatiasIndividuais)
            .Select(item => new PontoGraficoDespesas(item.Nome, item.Total)).ToList();
        if (positivos.Length > GruposPorPagina)
        {
            pontos.Add(new PontoGraficoDespesas("Demais", positivos.Skip(fatiasIndividuais).Sum(item => item.Total)));
        }

        var legenda = "Percentuais sobre os totais líquidos positivos do recorte filtrado.";
        if (positivos.Length != linhas.Length)
        {
            legenda += " A tabela inclui os totais zerados e negativos que passaram no corte.";
        }

        return new ResultadoGraficoDespesas(TipoGraficoDespesas.Composicao, linhas, pontos, legenda,
            linhas.Length == 0 ? "Nenhum registro para os filtros selecionados." : "Nenhum total líquido positivo para compor a pizza.");
    }

    private static ResultadoGraficoDespesas MontarEvolucao(GrupoDespesa[] grupos, int pagina)
    {
        var linhas = grupos.SelectMany(grupo => grupo.Meses).OrderBy(mes => mes.Mes).Select(mes => mes.Linha).ToArray();
        var pontos = grupos.Skip(pagina * GruposPorPagina).Take(GruposPorPagina).SelectMany(grupo => grupo.Meses)
            .Select(mes => new PontoGraficoDespesas(MesAbreviado(mes.Mes), mes.Linha.Total, mes.Linha.Nome)).ToArray();
        return new ResultadoGraficoDespesas(TipoGraficoDespesas.Mensal, linhas, pontos,
            "Totais líquidos mensais dos grupos selecionados pelo total no período.");
    }

    private ResultadoGraficoDespesas MontarLimiteMensal(
        GrupoDespesa[] grupos, int[] meses, bool porDeputado, decimal? limiteManual, decimal? corteSugerido)
    {
        var corte = limiteManual > 0 ? limiteManual : corteSugerido;
        var selecionados = grupos.SelectMany(grupo => grupo.Meses)
            .Where(mes => !corte.HasValue || PassaCorte(mes.Linha.Total, corte.Value, limiteManual.HasValue))
            .OrderBy(mes => mes.Mes).ThenByDescending(mes => mes.Linha.Total).ToArray();
        var linhas = selecionados.Select(mes => mes.Linha).ToArray();
        var porMes = selecionados.CountBy(mes => mes.Mes).ToDictionary();
        var pontos = linhas.Length == 0 ? [] : meses
            .Select(mes => new PontoGraficoDespesas(MesAbreviado(mes), porMes.GetValueOrDefault(mes))).ToArray();
        var unidade = porDeputado ? Parlamentares : "Partidos";
        var rotulo = corte.HasValue ? $"{unidade} que passaram no corte" : $"{unidade} com registros";
        return new ResultadoGraficoDespesas(TipoGraficoDespesas.AcimaDoLimite, linhas, pontos,
            $"{rotulo} por mês. A tabela detalha os totais líquidos.",
            "Nenhum grupo passou no corte mensal para os filtros selecionados.")
        {
            RotuloSerie = rotulo
        };
    }

    private static LinhaGraficoDespesas SomarGrupo(string nome, IEnumerable<Competencia> grupo)
    {
        var deputados = new HashSet<int>();
        var total = 0m;
        var registros = 0;
        foreach (var item in grupo)
        {
            deputados.Add(item.DeputadoId);
            total += item.Total;
            registros += item.Registros;
        }

        return new LinhaGraficoDespesas(nome, string.Create(Brasil, $"{deputados.Count:N0} com registros"), registros, total);
    }

    private static DespesasDeputado[] PrepararDeputados(IEnumerable<Deputado> deputados)
    {
        ArgumentNullException.ThrowIfNull(deputados);
        return deputados.Select(deputado => new DespesasDeputado(
            deputado.Id, deputado.Nome, NormalizarPartido(deputado.SiglaPartido), deputado.SiglaUF,
            deputado.Despesas.Where(despesa => despesa.Ano > 0 && despesa.Mes is >= 1 and <= 12).ToArray())).ToArray();
    }

    internal CategoriaGraficoDespesas CategoriaDaRubrica(string rubrica) => _categoriasPorRubrica[NormalizarRubrica(rubrica)];

    private CategoriaGraficoDespesas CriarCategoria(string original, string chave)
    {
        var nome = Senado
            ? (chave == "SEM CATEGORIA" ? "Sem categoria" : original.Trim())
            : NomeRubrica(chave);
        return new CategoriaGraficoDespesas(nome, chave);
    }

    internal static string NormalizarPartido(string? partido) =>
        string.IsNullOrWhiteSpace(partido) ? "Sem partido informado" : partido.Trim().ToUpperInvariant();

    private static string NormalizarRubrica(string? rubrica) =>
        string.IsNullOrWhiteSpace(rubrica) ? "SEM CATEGORIA" : rubrica.Trim().TrimEnd('.').ToUpperInvariant();

    private static string NomeRubrica(string rubrica) =>
        Brasil.TextInfo.ToTitleCase(rubrica.ToLower(Brasil).Replace(" ,", ",", StringComparison.Ordinal));

    private static string MesAbreviado(int mes) => Brasil.DateTimeFormat.GetAbbreviatedMonthName(mes).TrimEnd('.');

    private readonly record struct ChaveGrupo(int? DeputadoId, string? Partido);

    private sealed record GrupoMes(int Mes, LinhaGraficoDespesas Linha);

    private sealed record GrupoDespesa(
        int? DeputadoId, string NomeOrdenacao, LinhaGraficoDespesas Linha, GrupoMes[] Meses,
        IEnumerable<Competencia> Competencias, decimal ValorCorte);

    private sealed record Competencia(
        int DeputadoId, string Nome, string Partido, UnidadeFederativa? Uf, int Ano, int Mes, string Rubrica, decimal Total, int Registros);

    private sealed record DespesasDeputado(int Id, string Nome, string Partido, string UF, Despesa[] Despesas);

    internal sealed record ParlamentarGrafico(int Id, string Nome, string Partido, string Uf);

    internal readonly record struct LancamentoGrafico(int Id, int Ano, int Mes, string Rubrica, decimal Valor);
}

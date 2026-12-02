using System.Globalization;

using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public sealed class AnaliseDespesasSenado
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private readonly LancamentoDetalhadoSenado[] _lancamentos;

    public AnaliseDespesasSenado(int ano, RecorteSenado recorte)
    {
        ArgumentNullException.ThrowIfNull(recorte);
        Ano = ano;
        var senadores = recorte.Senadores.DistinctBy(senador => senador.Codigo).ToDictionary(senador => senador.Codigo);
        var despesas = recorte.Despesas.Where(despesa => despesa.Ano == ano && despesa.Mes is >= 1 and <= 12).ToArray();
        var comCadastro = despesas.Where(despesa => senadores.ContainsKey(despesa.CodigoSenador)).ToArray();
        var semCadastro = despesas.Where(despesa => !senadores.ContainsKey(despesa.CodigoSenador)).ToArray();

        Graficos = new AnaliseDespesas(
            senadores.Values.Select(senador => new AnaliseDespesas.ParlamentarGrafico(senador.Codigo, senador.Nome,
                AnaliseDespesas.NormalizarPartido(senador.Partido), senador.Uf)),
            comCadastro.Select(despesa => new AnaliseDespesas.LancamentoGrafico(despesa.CodigoSenador, despesa.Ano,
                despesa.Mes, despesa.Categoria, despesa.ValorReembolsado)),
            senado: true, rubricasDoAno: despesas.Select(despesa => despesa.Categoria).Distinct(StringComparer.Ordinal));

        _lancamentos = comCadastro.Select(despesa =>
        {
            var senador = senadores[despesa.CodigoSenador];
            return new LancamentoDetalhadoSenado(senador.Codigo, senador.Nome, AnaliseDespesas.NormalizarPartido(senador.Partido),
                senador.Uf, Graficos.CategoriaDaRubrica(despesa.Categoria), despesa);
        }).OrderByDescending(item => item.Despesa.Mes).ThenByDescending(item => item.Despesa.Emissao)
            .ThenByDescending(item => item.Despesa.Id).ToArray();

        var vinculados = comCadastro.Select(despesa => despesa.CodigoSenador).Distinct().Count();
        var totalVinculado = comCadastro.Sum(despesa => despesa.ValorReembolsado);
        var totalSemCadastro = semCadastro.Sum(despesa => despesa.ValorReembolsado);
        var codigosSemCadastro = semCadastro.Select(despesa => despesa.CodigoSenador).Distinct().Count();
        Cobertura = string.Create(Brasil,
            $"{ano} · {vinculados:N0}/{senadores.Count:N0} senadores do cadastro com registros · {comCadastro.Length:N0} lançamentos vinculados ({totalVinculado:C2}).");
        if (semCadastro.Length != 0)
        {
            var lancamentos = semCadastro.Length == 1 ? "lançamento" : "lançamentos";
            var codigos = codigosSemCadastro == 1 ? "código" : "códigos";
            Cobertura += string.Create(Brasil,
                $" Fora do cadastro anual: {semCadastro.Length:N0} {lancamentos}, {codigosSemCadastro:N0} {codigos} ({totalSemCadastro:C2}).");
        }

        Fonte = recorte.ImportadoEm is { } importacao
            ? string.Create(Brasil, $"API oficial da CEAPS · Importada em {importacao.ToLocalTime():dd/MM/yyyy HH:mm} · Partido conforme o cadastro do ano-base")
            : "API oficial da CEAPS · Partido conforme o cadastro do ano-base";
    }

    public int Ano { get; }
    public AnaliseDespesas Graficos { get; }
    public string Fonte { get; }
    public string Cobertura { get; }

    public DetalhamentoDespesasSenado Detalhar(string nome, RecorteDetalhamentoDespesas recorte)
    {
        ArgumentNullException.ThrowIfNull(recorte);
        var lancamentos = _lancamentos.Where(item => item.Despesa.Ano == recorte.Ano &&
            (recorte.DeputadoId is null || item.CodigoSenador == recorte.DeputadoId) &&
            (recorte.Partido.Length == 0 || item.Partido == recorte.Partido) &&
            recorte.AceitaUf(item.UF) &&
            (recorte.Mes == 0 || item.Despesa.Mes == recorte.Mes) &&
            recorte.Categoria.Aceita(item.Categoria.Rubrica!)).ToArray();
        return new DetalhamentoDespesasSenado(nome, recorte, lancamentos);
    }
}

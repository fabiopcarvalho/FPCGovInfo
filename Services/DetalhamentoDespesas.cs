using System.Globalization;

using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public sealed record RecorteDetalhamentoDespesas(
    int Ano, int Mes, CategoriaGraficoDespesas Categoria, int? DeputadoId, string Partido)
{
    public IReadOnlySet<string>? Ufs { get; init; }

    internal bool AceitaUf(string? uf) => Ufs is null ||
        (GeografiaBrasil.Buscar(uf) is { } unidade && Ufs.Contains(unidade.Sigla));
}

public abstract record LinhaDetalhamentoDespesas(
    int ParlamentarId, string NomeParlamentar, string Partido, string UF, CategoriaGraficoDespesas Categoria)
{
    public abstract int Mes { get; }
    public abstract string Fornecedor { get; }
    public abstract string IdentificacaoFornecedor { get; }
    public abstract string Documento { get; }
    public abstract string DataDocumento { get; }
    public virtual string OrdemDataDocumento => DataDocumento;
    public abstract decimal Valor { get; }
    public bool Negativo => Valor < 0;
}

public sealed record LancamentoDetalhado(
    int DeputadoId, string NomeDeputado, string Partido, string UF,
    CategoriaGraficoDespesas Categoria, Despesa Despesa)
    : LinhaDetalhamentoDespesas(DeputadoId, NomeDeputado, Partido, UF, Categoria)
{
    public override int Mes => Despesa.Mes;
    public override string Fornecedor => Despesa.NomeFornecedor;
    public override string IdentificacaoFornecedor => Despesa.CnpjCpfFornecedor;
    public override string Documento => Despesa.NumDocumento;
    public override string DataDocumento => Despesa.DataDocumento;
    public override decimal Valor => Despesa.ValorLiquido;
    public string UrlDocumento => Despesa.UrlDocumento;
}

public sealed record LancamentoDetalhadoSenado(
    int CodigoSenador, string NomeSenador, string Partido, string UF,
    CategoriaGraficoDespesas Categoria, DespesaSenado Despesa)
    : LinhaDetalhamentoDespesas(CodigoSenador, NomeSenador, Partido, UF, Categoria)
{
    public override int Mes => Despesa.Mes;
    public override string Fornecedor => Despesa.Fornecedor;
    public override string IdentificacaoFornecedor => Despesa.CpfCnpj;
    public override string Documento => Despesa.Documento;
    public override string DataDocumento => Despesa.Emissao?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty;
    public override string OrdemDataDocumento => Despesa.Emissao?.ToString("O", CultureInfo.InvariantCulture) ?? string.Empty;
    public override decimal Valor => Despesa.ValorReembolsado;
}

public sealed record DetalhamentoDespesas(
    string Nome, RecorteDetalhamentoDespesas Recorte, IReadOnlyList<LancamentoDetalhado> Lancamentos);

public sealed record DetalhamentoDespesasSenado(
    string Nome, RecorteDetalhamentoDespesas Recorte, IReadOnlyList<LancamentoDetalhadoSenado> Lancamentos);

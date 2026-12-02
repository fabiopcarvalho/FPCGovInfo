namespace FPCGovInfo.Models;

public sealed record DespesaSenado(
    long Id, int CodigoSenador, int Ano, int Mes, string Categoria,
    DateOnly? Emissao, string Fornecedor, string CpfCnpj, string Documento,
    string Detalhamento, decimal ValorReembolsado)
{
    public bool TemValorReembolsadoNegativo => ValorReembolsado < 0;
}

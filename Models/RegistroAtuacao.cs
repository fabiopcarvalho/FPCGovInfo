namespace FPCGovInfo.Models;

public enum IndicadorAtuacao
{
    Relatorias = 1,
    Pareceres,
    Comissoes,
    Votos,
    Presenca,
    Aprovados,
    Rejeitados,
    Leis
}

public sealed record RegistroAtuacao(
    int Parlamentar, string Chave, DateOnly? Data, string Referencia, string Orgao,
    string Papel, string Descricao, Uri? Fonte, DateOnly? Fim = null);

public sealed record DadosAtuacao(RegistroAtuacao[] Registros, string Aviso = "", bool Disponivel = true, int[]? CadastroCoberto = null);

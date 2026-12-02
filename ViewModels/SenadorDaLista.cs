using FPCGovInfo.Models;

namespace FPCGovInfo.ViewModels;

public sealed record SenadorDaLista(Senador Cadastro, decimal? MediaMensal, decimal TotalNegativo)
{
    public int Codigo => Cadastro.Codigo;
    public string Nome => Cadastro.Nome;
    public string Partido => Cadastro.Partido;
    public string Uf => Cadastro.Uf;
    public string Email => Cadastro.Email;
    public string Foto => Cadastro.Foto;
    public decimal? CotaBaseMensal => CotaBaseCeaps.ObterValor(Uf);

    public static SenadorDaLista Criar(Senador senador, IEnumerable<DespesaSenado> despesas)
    {
        var meses = new HashSet<(int Ano, int Mes)>();
        var totalDoPeriodo = 0m;
        var totalNegativo = 0m;
        foreach (var despesa in despesas)
        {
            if (despesa.Ano > 0 && despesa.Mes is >= 1 and <= 12)
            {
                meses.Add((despesa.Ano, despesa.Mes));
                totalDoPeriodo += despesa.ValorReembolsado;
            }

            if (despesa.TemValorReembolsadoNegativo)
            {
                totalNegativo += despesa.ValorReembolsado;
            }
        }

        return new SenadorDaLista(senador, meses.Count > 0 ? totalDoPeriodo / meses.Count : null, totalNegativo);
    }
}

using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public interface IAtuacaoCache
{
    IReadOnlyDictionary<int, ProposicoesImportadas<DadosAtuacao>> LerAtuacao(
        bool senado, int ano, IndicadorAtuacao indicador);

    void SalvarAtuacao(bool senado, int ano, IndicadorAtuacao indicador, int parlamentar,
        ProposicoesImportadas<DadosAtuacao> dados, CancellationToken cancellationToken);
}

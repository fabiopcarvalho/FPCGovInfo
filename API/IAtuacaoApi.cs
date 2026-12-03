using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

public interface IAtuacaoApi
{
    Task<DadosAtuacao> ConsultarAtuacaoAsync(IndicadorAtuacao indicador, int ano, int parlamentar,
        CancellationToken cancellationToken);
}

public interface IAtuacaoCamaraApi : ICamaraApiClient, IAtuacaoApi;

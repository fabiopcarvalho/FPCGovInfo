using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

public interface ISenadoApiClient
{
    Task<IReadOnlyList<Senador>> GetSenadoresAsync(int ano, CancellationToken cancellationToken);

    Task<IReadOnlyList<DespesaSenado>> GetDespesasAsync(int ano, CancellationToken cancellationToken);

    Task<Uri?> LocalizarComprovanteAsync(DespesaSenado despesa, CancellationToken cancellationToken);
}

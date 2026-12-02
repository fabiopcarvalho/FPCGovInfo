using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public interface ISenadoCache
{
    RecorteSenado LerSenado(int ano);

    void SalvarSenadores(int ano, IReadOnlyList<Senador> senadores, CancellationToken cancellationToken);

    void SalvarDespesasSenado(int ano, IReadOnlyList<DespesaSenado> despesas, CancellationToken cancellationToken);
}

public sealed record RecorteSenado(
    IReadOnlyList<Senador> Senadores, IReadOnlyList<DespesaSenado> Despesas, DateTimeOffset? ImportadoEm);

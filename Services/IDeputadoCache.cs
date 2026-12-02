using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public interface IDeputadoCache
{
    IReadOnlyList<Deputado> Load();

    void Save(IReadOnlyCollection<Deputado> deputados);
}

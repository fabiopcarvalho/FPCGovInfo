using System.IO;

using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public sealed class JsonDeputadoCache : IDeputadoCache
{
    public static readonly string DefaultFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FPCGovInfo",
        "deputados-cache.json");

    private readonly string _filePath;

    public JsonDeputadoCache(string? filePath = null)
    {
        _filePath = filePath ?? DefaultFilePath;
    }

    public IReadOnlyList<Deputado> Load()
    {
        return FileService.LoadFromFile<List<Deputado>>(_filePath) ?? [];
    }

    public void Save(IReadOnlyCollection<Deputado> deputados)
    {
        FileService.SaveToFile(_filePath, deputados);
    }
}

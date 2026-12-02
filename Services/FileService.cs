using System.IO;
using System.Text.Json;

namespace FPCGovInfo.Services;

public static class FileService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static void SaveToFile<T>(string filePath, T data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var absolutePath = Path.GetFullPath(filePath);
        var directory = Path.GetDirectoryName(absolutePath)
            ?? throw new ArgumentException("O caminho precisa conter um diretório.", nameof(filePath));
        var temporaryPath = absolutePath + ".tmp";

        Directory.CreateDirectory(directory);

        try
        {
            var json = JsonSerializer.Serialize(data, JsonOptions);
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, absolutePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    public static T? LoadFromFile<T>(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        if (!File.Exists(filePath))
        {
            return default;
        }

        var json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<T>(json, JsonOptions);
    }
}

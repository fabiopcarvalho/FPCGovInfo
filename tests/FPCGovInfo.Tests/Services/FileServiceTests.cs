using System.IO;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.Tests.Services;

[TestClass]
public sealed class FileServiceTests
{
    [TestMethod]
    public void SaveELoadPreservamOsDados()
    {
        var testDirectory = Path.Combine(Path.GetTempPath(), $"FPCGovInfo-{Guid.NewGuid():N}");
        var filePath = Path.Combine(testDirectory, "cache", "deputados.json");

        try
        {
            var expected = new List<Deputado>
            {
                new() { Id = 42, Nome = "Deputada Teste", SiglaUF = "SP" }
            };

            FileService.SaveToFile(filePath, expected);
            var actual = FileService.LoadFromFile<List<Deputado>>(filePath);

            Assert.IsNotNull(actual);
            Assert.HasCount(1, actual);
            Assert.AreEqual(expected[0].Id, actual[0].Id);
            Assert.AreEqual(expected[0].Nome, actual[0].Nome);
            Assert.IsFalse(File.Exists(filePath + ".tmp"));
        }
        finally
        {
            if (Directory.Exists(testDirectory))
            {
                Directory.Delete(testDirectory, recursive: true);
            }
        }
    }

    [TestMethod]
    public void LoadRetornaNullQuandoArquivoNaoExiste()
    {
        var missingPath = Path.Combine(Path.GetTempPath(), $"FPCGovInfo-{Guid.NewGuid():N}.json");

        var actual = FileService.LoadFromFile<List<Deputado>>(missingPath);

        Assert.IsNull(actual);
    }
}

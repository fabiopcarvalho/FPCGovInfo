using System.IO;
using System.Net.Http;

namespace FPCGovInfo.Services;

public sealed class CeapExpenseImporter(HttpClient httpClient, SqliteDeputadoCache cache) : ICeapExpenseImporter
{
    private readonly HttpClient _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    private readonly SqliteDeputadoCache _cache = cache ?? throw new ArgumentNullException(nameof(cache));

    public RecorteCeap LoadYear(int ano) => _cache.LoadCeapYear(ano);

    public static Uri FonteCsv(int ano) => new($"https://www.camara.leg.br/cotas/Ano-{ano}.csv.zip");

    public async Task<CeapImportacao> ImportAsync(
        int ano,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(ano, 2008);
        var source = FonteCsv(ano);
        progress?.Report($"Baixando CEAP {ano}…");
        var bytes = await _httpClient.GetByteArrayAsync(source, cancellationToken);

        progress?.Report($"Importando CEAP {ano}…");
        return await Task.Run(() =>
        {
            using var zip = new MemoryStream(bytes, writable: false);
            return _cache.ImportCeapYear(ano, source, zip, cancellationToken);
        }, cancellationToken);
    }
}

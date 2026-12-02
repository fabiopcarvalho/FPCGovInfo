using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

using FPCGovInfo.Models;

using Microsoft.VisualBasic.FileIO;

namespace FPCGovInfo.Services;

internal static class CeapCsvReader
{
    private const int MaximumCsvBytes = 256 * 1024 * 1024;
    private static readonly string[] RequiredColumns =
    [
        "ideCadastro", "txNomeParlamentar", "sgUF", "sgPartido", "codLegislatura",
        "numAno", "numMes", "txtDescricao", "ideDocumento", "indTipoDocumento",
        "datEmissao", "txtNumero", "vlrDocumento", "urlDocumento", "txtFornecedor",
        "txtCNPJCPF", "vlrLiquido", "vlrGlosa", "numRessarcimento", "numLote",
        "numParcela", "vlrRestituicao", "datPagamentoRestituicao"
    ];

    internal sealed record Registro(int? DeputadoId, string Nome, string Uf, string Partido, int Legislatura, Despesa Despesa);

    public static IEnumerable<Registro> Read(Stream stream, int ano, CancellationToken cancellationToken)
    {
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        var entry = zip.GetEntry($"Ano-{ano}.csv");
        if (entry is null || entry.Length is <= 0 or > MaximumCsvBytes)
        {
            throw new InvalidDataException($"O ZIP não contém um CSV válido para {ano}.");
        }

        using var csv = new TextFieldParser(entry.Open(), Encoding.UTF8);
        csv.SetDelimiters(";");
        var header = ReadFields(csv, 1) ?? [];
        var positions = RequiredColumns.Select(name => Array.IndexOf(header, name)).ToArray();
        if (positions.Contains(-1))
        {
            throw new InvalidDataException("O CSV da Câmara não contém todas as colunas esperadas.");
        }

        while (!csv.EndOfData)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var line = csv.LineNumber;
            var fields = ReadFields(csv, line);
            if (fields is null || fields.Length != header.Length)
            {
                throw new InvalidDataException($"Quantidade de campos inesperada na linha {line} do CSV.");
            }

            yield return Map(fields, positions, ano, line);
        }
    }

    private static string[]? ReadFields(TextFieldParser csv, long line)
    {
        try
        {
            return csv.ReadFields();
        }
        catch (MalformedLineException)
        {
            throw new InvalidDataException($"Linha {line} malformada no CSV da Câmara.");
        }
    }

    private static Registro Map(string[] fields, int[] positions, int ano, long line)
    {
        string Field(int index) => fields[positions[index]];
        int Number(int index) => string.IsNullOrEmpty(Field(index)) ? 0
            : int.TryParse(Field(index), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : throw InvalidField(index);
        decimal Money(int index) => decimal.TryParse(
            Field(index), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var amount)
            ? amount
            : throw InvalidField(index);
        InvalidDataException InvalidField(int index) =>
            new($"Campo {RequiredColumns[index]} inválido na linha {line} do CSV.");

        var id = Number(0);
        var year = Number(5);
        var month = Number(6);
        if (year != ano || month is < 1 or > 12)
        {
            throw new InvalidDataException($"Período inválido na linha {line} do CSV.");
        }

        var documentType = Field(9);
        return new Registro(id > 0 ? id : null, Field(1), Field(2), Field(3), Number(4), new Despesa
        {
            Ano = year,
            Mes = month,
            TipoDespesa = Field(7),
            CodDocumento = Field(8),
            TipoDocumento = documentType switch
            {
                "0" => "Nota fiscal",
                "1" => "Recibo ou outros",
                "2" => "Despesa no exterior",
                "3" => "Despesa do Parlasul",
                "4" or "5" => "Nota fiscal eletrônica",
                _ => string.Empty
            },
            CodTipoDocumento = Number(9),
            DataDocumento = Field(10),
            NumDocumento = Field(11),
            ValorDocumento = Money(12),
            UrlDocumento = Field(13),
            NomeFornecedor = Field(14),
            CnpjCpfFornecedor = Field(15),
            ValorLiquido = Money(16),
            ValorGlosa = string.IsNullOrEmpty(Field(17)) ? 0m : Money(17),
            NumRessarcimento = Field(18),
            CodLote = Number(19),
            Parcela = Number(20),
            ValorRestituicao = string.IsNullOrEmpty(Field(21)) ? null : Money(21),
            DataPagamentoRestituicao = Field(22)
        });
    }
}

using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

internal static partial class ComprovanteSenado
{
    private const string Portal = "https://www6g.senado.leg.br";
    private const string CaminhoPdf = "/transparencia/sen/download/ceaps/documento/";
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");

    public static Uri PaginaAnual(DespesaSenado despesa) => new(string.Create(CultureInfo.InvariantCulture,
        $"{Portal}/transparencia/sen/{despesa.CodigoSenador}/?ano={despesa.Ano}"));

    public static Uri? PaginaMensal(DespesaSenado despesa)
    {
        var categoria = despesa.Categoria.ToUpperInvariant() switch
        {
            var texto when texto.StartsWith("ALUGUEL DE IMÓVEIS", StringComparison.Ordinal) => 1,
            var texto when texto.StartsWith("AQUISIÇÃO DE MATERIAL DE CONSUMO", StringComparison.Ordinal) => 2,
            var texto when texto.StartsWith("LOCOMOÇÃO, HOSPEDAGEM", StringComparison.Ordinal) => 3,
            var texto when texto.StartsWith("CONTRATAÇÃO DE CONSULTORIAS", StringComparison.Ordinal) => 4,
            var texto when texto.StartsWith("DIVULGAÇÃO DA ATIVIDADE PARLAMENTAR", StringComparison.Ordinal) => 5,
            var texto when texto.StartsWith("PASSAGENS AÉREAS, AQUÁTICAS", StringComparison.Ordinal) => 8,
            var texto when texto.StartsWith("SERVIÇOS DE SEGURANÇA PRIVADA", StringComparison.Ordinal) => 9,
            _ => 0
        };
        return categoria == 0 ? null : new Uri(string.Create(CultureInfo.InvariantCulture,
            $"{Portal}/transparencia/sen/{despesa.CodigoSenador}/ceaps/{categoria}/detalhe/?mesAno={despesa.Mes:D2}%2F{despesa.Ano}"));
    }

    public static Uri? ValidarPdf(string? endereco) =>
        Uri.TryCreate(endereco, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && uri.UserInfo.Length == 0 &&
        uri.IdnHost == "www6g.senado.leg.br" && uri.Query.Length == 0 &&
        uri.AbsolutePath.StartsWith(CaminhoPdf, StringComparison.Ordinal) &&
        long.TryParse(uri.AbsolutePath.AsSpan(CaminhoPdf.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? uri
            : null;

    public static Uri PaginaDocumento(Uri paginaMensal, Uri pdf) =>
        new UriBuilder(paginaMensal) { Path = paginaMensal.AbsolutePath + pdf.Segments[^1] }.Uri;

    public static bool ConfereNumero(string html, string numero) => !string.IsNullOrWhiteSpace(numero) &&
        string.Equals(Texto(TituloDocumento().Match(html)), numero.Trim(), StringComparison.OrdinalIgnoreCase);

    public static Uri? Localizar(string html, DespesaSenado despesa)
    {
        var cpfCnpj = Digitos(despesa.CpfCnpj);
        var fornecedor = despesa.Fornecedor.Trim();
        if (despesa.Emissao is not { } emissao || cpfCnpj.Length == 0 || fornecedor.Length == 0)
        {
            return null;
        }

        Uri? encontrado = null;
        var coincidencias = 0;
        foreach (Match linha in Linhas().Matches(html))
        {
            var celulas = Celulas().Matches(linha.Value);
            if (celulas.Count < 6 || Digitos(Texto(celulas[0])) != cpfCnpj ||
                !string.Equals(Texto(celulas[1]), fornecedor, StringComparison.OrdinalIgnoreCase) ||
                !DateOnly.TryParseExact(Texto(celulas[3]), "dd/MM/yyyy", Brasil, DateTimeStyles.None, out var data) ||
                data != emissao || !decimal.TryParse(Texto(celulas[5]).Replace('\u00A0', ' '), NumberStyles.Currency,
                    Brasil, out var valor) || valor != despesa.ValorReembolsado)
            {
                continue;
            }

            if (++coincidencias > 1)
            {
                return null;
            }

            var link = LinkPdf().Match(celulas[4].Value);
            if (link.Success)
            {
                encontrado = ValidarPdf(Portal + link.Groups[1].Value);
            }
        }

        return encontrado;
    }

    private static string Texto(Match celula) => WebUtility.HtmlDecode(Tags().Replace(celula.Groups[1].Value, string.Empty)).Trim();

    private static string Digitos(string texto) => string.Concat(texto.Where(char.IsAsciiDigit));

    [GeneratedRegex("<tr\\b[^>]*>[\\s\\S]*?</tr>", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex Linhas();

    [GeneratedRegex("<td\\b[^>]*>([\\s\\S]*?)</td>", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex Celulas();

    [GeneratedRegex("<[^>]+>", RegexOptions.None, 1000)]
    private static partial Regex Tags();

    [GeneratedRegex("\\bhref\\s*=\\s*[\"'](/transparencia/sen/download/ceaps/documento/[0-9]+)[\"']", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex LinkPdf();

    [GeneratedRegex("<title\\b[^>]*>\\s*Detalhes de Documento Fiscal\\s+n\\.\\s*(.*?)\\s+-\\s+Transpar", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex TituloDocumento();
}

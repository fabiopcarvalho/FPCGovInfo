namespace FPCGovInfo.Services;

public static class ComprovanteCamara
{
    public static Uri? ValidarUrl(string? endereco) =>
        Uri.TryCreate(endereco, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps &&
        uri.IsDefaultPort &&
        uri.UserInfo.Length == 0 &&
        uri.IdnHost is "www.camara.leg.br" or "camara.leg.br" &&
        uri.AbsolutePath.StartsWith("/cota-parlamentar/", StringComparison.Ordinal)
            ? uri
            : null;
}

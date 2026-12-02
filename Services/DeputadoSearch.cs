using System.Globalization;

using FPCGovInfo.Models;

namespace FPCGovInfo.Services;

public static class DeputadoSearch
{
    public static bool Matches(Deputado deputado, string searchText)
    {
        ArgumentNullException.ThrowIfNull(deputado);

        return deputado.Id.ToString(CultureInfo.InvariantCulture).Contains(
                   searchText,
                   StringComparison.OrdinalIgnoreCase) ||
               deputado.Nome.Contains(searchText, StringComparison.CurrentCultureIgnoreCase) ||
               deputado.SiglaPartido.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
               deputado.SiglaUF.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
               deputado.Email.Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }
}

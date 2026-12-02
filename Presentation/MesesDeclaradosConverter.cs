using System.Globalization;
using System.Windows.Data;

using FPCGovInfo.Models;

namespace FPCGovInfo.Presentation;

public sealed class MesesDeclaradosConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values is not [IEnumerable<Despesa> despesas, PeriodoDeclaracaoDespesas periodo] ||
            periodo.MesesDecorridos == 0)
        {
            return "—";
        }

        return string.Create(culture, $"{periodo.ContarMesesDeclarados(despesas)}/{periodo.MesesDecorridos}");
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

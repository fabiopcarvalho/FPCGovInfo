using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace FPCGovInfo.Presentation;

public sealed class ImagemTemaProposicaoConverter : IValueConverter
{
    private static readonly Lazy<BitmapSource[]> Imagens = new(Carregar);

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is int id and >= 0 and < 9 ? Imagens.Value[id] : null;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static BitmapSource[] Carregar()
    {
        var agenda = new BitmapImage(new Uri("pack://application:,,,/FPCGovInfo;component/Images/TemasProposicoes.png"));
        agenda.Freeze();
        var largura = agenda.PixelWidth / 3;
        var altura = agenda.PixelHeight / 3;
        return Enumerable.Range(0, 9).Select(id =>
        {
            var imagem = new CroppedBitmap(agenda, new Int32Rect(id % 3 * largura, id / 3 * altura, largura, altura));
            imagem.Freeze();
            return (BitmapSource)imagem;
        }).ToArray();
    }
}

using System.Text.Json;
using System.Windows;
using System.Windows.Media;

using FPCGovInfo.Models;

namespace FPCGovInfo.Presentation;

internal sealed class MalhaBrasil
{
    public static Lazy<MalhaBrasil> Instancia { get; } = new(Carregar);

    private MalhaBrasil(IReadOnlyList<Area> areas)
    {
        Areas = areas;
        Limites = areas.Aggregate(Rect.Empty, (limites, area) => Rect.Union(limites, area.Forma.Bounds));
    }

    public IReadOnlyList<Area> Areas { get; }
    public Rect Limites { get; }

    public static Point Projetar(double longitude, double latitude) => new(0.97 * longitude, -latitude);

    private static MalhaBrasil Carregar()
    {
        var uri = new Uri("pack://application:,,,/FPCGovInfo;component/Images/BrasilUfsIbge.geojson");
        using var stream = Application.GetResourceStream(uri)?.Stream
            ?? throw new InvalidOperationException("A malha do Brasil não foi incluída no aplicativo.");
        using var documento = JsonDocument.Parse(stream);
        var unidades = GeografiaBrasil.Unidades.ToDictionary(uf => uf.CodigoIbge, StringComparer.Ordinal);
        var areas = new List<Area>(unidades.Count);
        foreach (var item in documento.RootElement.GetProperty("features").EnumerateArray())
        {
            var codigo = item.GetProperty("properties").GetProperty("codarea").GetString()!;
            var geometria = item.GetProperty("geometry");
            var coordenadas = geometria.GetProperty("coordinates");
            var poligonos = geometria.GetProperty("type").GetString() switch
            {
                "Polygon" => new[] { coordenadas },
                "MultiPolygon" => coordenadas.EnumerateArray().ToArray(),
                _ => throw new InvalidOperationException("Tipo de geometria inesperado na malha do Brasil.")
            };
            var contorno = poligonos.Select(poligono => poligono[0].EnumerateArray().Select(LerPonto).ToArray())
                .MaxBy(pontos => pontos.Length)!;
            var forma = new StreamGeometry { FillRule = FillRule.EvenOdd };
            using (var desenho = forma.Open())
            {
                foreach (var poligono in poligonos)
                {
                    foreach (var anel in poligono.EnumerateArray())
                    {
                        var pontos = anel.EnumerateArray().Select(LerPonto).ToArray();
                        desenho.BeginFigure(pontos[0], true, true);
                        desenho.PolyLineTo(pontos.Skip(1).ToArray(), true, false);
                    }
                }
            }

            forma.Freeze();
            var caixa = contorno.Aggregate(Rect.Empty, (retangulo, ponto) => Rect.Union(retangulo, ponto));
            areas.Add(new Area(unidades[codigo], forma, LocalizarCentro(forma, caixa, contorno[0])));
        }

        if (areas.Select(area => area.Uf.Sigla).Distinct(StringComparer.Ordinal).Count() != unidades.Count)
        {
            throw new InvalidOperationException("A malha do Brasil deve conter todas as unidades federativas.");
        }

        return new MalhaBrasil(areas);
    }

    private static Point LerPonto(JsonElement coordenada) => Projetar(coordenada[0].GetDouble(), coordenada[1].GetDouble());

    private static Point LocalizarCentro(StreamGeometry forma, Rect caixa, Point alternativa)
    {
        var centro = new Point(caixa.Left + caixa.Width / 2, caixa.Top + caixa.Height / 2);
        if (forma.FillContains(centro))
        {
            return centro;
        }

        var candidatos = from x in Enumerable.Range(1, 7)
                         from y in Enumerable.Range(1, 7)
                         let ponto = new Point(caixa.Left + caixa.Width * x / 8, caixa.Top + caixa.Height * y / 8)
                         where forma.FillContains(ponto)
                         orderby (ponto - centro).LengthSquared
                         select ponto;
        return candidatos.FirstOrDefault(alternativa);
    }

    internal sealed record Area(UnidadeFederativa Uf, StreamGeometry Forma, Point Centro);
}

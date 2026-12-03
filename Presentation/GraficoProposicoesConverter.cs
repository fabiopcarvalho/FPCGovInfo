using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

using LiveChartsCore;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;

using SkiaSharp;

namespace FPCGovInfo.Presentation;

public sealed class GraficoProposicoesConverter : IValueConverter
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly SKColor[] Cores =
    [
        SKColor.Parse("#64DEBF"), SKColor.Parse("#88A9FA"), SKColor.Parse("#F5CD85"), SKColor.Parse("#C7ABF4"),
        SKColor.Parse("#F896A4"), SKColor.Parse("#AFCF7E"), SKColor.Parse("#77CDDF"), SKColor.Parse("#F49B65"),
        SKColor.Parse("#A8B9C7")
    ];

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not ResultadoParticipacao { Total: > 0 } resultado)
        {
            return null;
        }

        var pontos = resultado.Linhas.Take(8).Select((item, i) => new FatiaProposicoes(item.Nome, item.Participacoes,
            CorLegenda(Cores[i]), item)).ToList();
        var demais = resultado.Total - pontos.Sum(item => item.Total);
        if (demais > 0)
        {
            pontos.Add(new FatiaProposicoes("Demais participantes", demais, CorLegenda(Cores[8]), null));
        }

        var series = pontos.Select((item, indice) => (ISeries)new PieSeries<double>
        {
            Name = item.Nome,
            Values = [item.Total],
            InnerRadius = 46,
            Fill = new SolidColorPaint(Cores[indice]),
            Stroke = new SolidColorPaint(SKColor.Parse("#17222C"), 2),
            DataLabelsPaint = new SolidColorPaint(SKColor.Parse("#10171E")),
            DataLabelsSize = 12,
            DataLabelsPosition = PolarLabelsPosition.Middle,
            DataLabelsFormatter = _ => (double)item.Total / resultado.Total >= 0.08
                ? ((double)item.Total / resultado.Total).ToString("P0", Brasil) : string.Empty,
            ToolTipLabelFormatter = _ => string.Create(Brasil, $"{item.Nome} · {item.Total:N0}")
        }).ToArray();
        return new GraficoPizzaProposicoes(series, pontos);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static SolidColorBrush CorLegenda(SKColor cor) => new(Color.FromRgb(cor.Red, cor.Green, cor.Blue));
}

public sealed record GraficoPizzaProposicoes(ISeries[] Series, IReadOnlyList<FatiaProposicoes> Legenda) : GraficoVisualDespesas(Series);

public sealed record FatiaProposicoes(string Nome, int Total, Brush Cor, TotalParticipacaoParlamentar? Participante);

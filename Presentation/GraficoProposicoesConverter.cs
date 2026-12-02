using System.Globalization;
using System.Windows.Data;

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

        if (parameter as string == "Pizza")
        {
            var pontos = resultado.Linhas.Take(8).Select(item => (item.Nome, item.Participacoes)).ToList();
            var demais = resultado.Total - pontos.Sum(item => item.Participacoes);
            if (demais > 0)
            {
                pontos.Add(("Demais participantes", demais));
            }

            return new GraficoPizzaDespesas(pontos.Select((item, indice) => (ISeries)new PieSeries<double>
            {
                Name = Resumir(item.Nome),
                Values = [item.Participacoes],
                InnerRadius = 46,
                Fill = new SolidColorPaint(Cores[indice]),
                Stroke = new SolidColorPaint(SKColor.Parse("#17222C"), 2),
                DataLabelsPaint = new SolidColorPaint(SKColor.Parse("#10171E")),
                DataLabelsSize = 12,
                DataLabelsPosition = PolarLabelsPosition.Middle,
                DataLabelsFormatter = _ => (double)item.Participacoes / resultado.Total >= 0.08
                    ? ((double)item.Participacoes / resultado.Total).ToString("P0", Brasil) : string.Empty,
                ToolTipLabelFormatter = _ => string.Create(Brasil, $"{item.Nome} · {item.Participacoes:N0} participações")
            }).ToArray());
        }

        var ordenadas = resultado.Linhas.Take(10).Reverse().ToArray();
        return new GraficoCartesianoDespesas([new RowSeries<double>
        {
            Name = "Participações", Values = ordenadas.Select(item => (double)item.Participacoes).ToArray(),
            MaxBarWidth = 31, Fill = new SolidColorPaint(Cores[0]),
            XToolTipLabelFormatter = point => ordenadas[point.Index].Participacoes.ToString("N0", Brasil),
            YToolTipLabelFormatter = point => ordenadas[point.Index].Nome
        }],
        [new Axis
        {
            MinLimit = 0, MinStep = 1, Labeler = valor => valor.ToString("N0", Brasil), TextSize = 12,
            LabelsPaint = new SolidColorPaint(SKColor.Parse("#B0C0CD")),
            SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#344754"), 1)
        }],
        [new Axis
        {
            Labels = ordenadas.Select(item => Resumir(item.Nome)).ToArray(), TextSize = 12,
            LabelsPaint = new SolidColorPaint(SKColor.Parse("#B0C0CD")), ShowSeparatorLines = false,
            MinStep = 1, ForceStepToMin = true
        }]);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static string Resumir(string nome) => nome.Length > 22 ? $"{nome[..21]}…" : nome;
}

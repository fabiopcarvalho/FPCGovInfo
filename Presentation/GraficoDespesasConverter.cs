using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

using FPCGovInfo.Services;

using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;

using SkiaSharp;

namespace FPCGovInfo.Presentation;

public sealed class GraficoDespesasConverter : IValueConverter
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly SKColor[] Cores =
    [
        SKColor.Parse("#64DEBF"), SKColor.Parse("#88A9FA"), SKColor.Parse("#F5CD85"), SKColor.Parse("#C7ABF4"),
        SKColor.Parse("#F896A4"), SKColor.Parse("#AFCF7E"), SKColor.Parse("#77CDDF"), SKColor.Parse("#B4C1CE"),
        SKColor.Parse("#F49B65"), SKColor.Parse("#E78BDB")
    ];

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not ResultadoGraficoDespesas resultado || resultado.Pontos.Count == 0)
        {
            return null;
        }

        if (resultado.Tipo == TipoGraficoDespesas.Composicao)
        {
            var totalPositivo = resultado.Pontos.Sum(ponto => ponto.Valor);
            var series = resultado.Pontos.Select((ponto, indice) => (ISeries)new PieSeries<double>
            {
                Name = ResumirNome(ponto.Nome),
                Values = [(double)ponto.Valor],
                Fill = new SolidColorPaint(Cores[indice % Cores.Length]),
                Stroke = new SolidColorPaint(SKColor.Parse("#131D26"), 2),
                DataLabelsPaint = new SolidColorPaint(SKColor.Parse("#102822")),
                DataLabelsPosition = PolarLabelsPosition.Middle,
                DataLabelsSize = 12,
                DataLabelsFormatter = _ => ponto.Valor / totalPositivo >= 0.07m
                    ? (ponto.Valor / totalPositivo).ToString("P0", Brasil) : string.Empty,
                ToolTipLabelFormatter = _ => string.Create(Brasil, $"{ponto.Nome} · {ponto.Valor:C2} · {ponto.Valor / totalPositivo:P1}")
            }).ToArray();
            return new GraficoPizzaDespesas(series);
        }

        var horizontal = resultado.Tipo == TipoGraficoDespesas.Ranking;
        var quantidade = resultado.Tipo == TipoGraficoDespesas.AcimaDoLimite;
        var pontos = horizontal ? resultado.Pontos.Reverse().ToArray() : resultado.Pontos;
        var valores = pontos.Select(item => (double)item.Valor).ToArray();
        var minimo = Math.Min(0, valores.Min());
        var maximo = Math.Max(0, valores.Max());
        var amplitude = Math.Max(maximo - minimo, 1);
        var agrupado = resultado.Tipo == TipoGraficoDespesas.Mensal;
        var rotulos = resultado.MesesEixo?.ToArray() ?? pontos.Select(item => ResumirNome(item.Nome)).ToArray();
        var categorias = new Axis
        {
            Labels = rotulos,
            LabelsPaint = new SolidColorPaint(SKColor.Parse("#B0C0CD")),
            TextSize = 12,
            ShowSeparatorLines = false,
            MinLimit = agrupado ? -0.5 : null,
            MaxLimit = agrupado ? rotulos.Length - 0.5 : null,
            MinStep = 1,
            ForceStepToMin = true
        };
        var numerico = new Axis
        {
            LabelsPaint = new SolidColorPaint(SKColor.Parse("#B0C0CD")),
            SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#344754"), 1),
            TextSize = 12,
            Labeler = quantidade ? Numero : ReaisResumidos,
            MinLimit = minimo < 0 ? minimo - amplitude * 0.05 : 0,
            MaxLimit = maximo > 0 ? maximo + amplitude * 0.05 : minimo < 0 ? 0 : 1,
            MinStep = quantidade ? Math.Max(1, Math.Ceiling(amplitude / 7)) : amplitude / 7
        };
        if (agrupado)
        {
            return CriarBarrasAgrupadas(pontos, rotulos, categorias, numerico);
        }

        ISeries[] cartesianas = horizontal
            ? [new RowSeries<double>
                {
                    Name = resultado.RotuloValor, Values = valores, MaxBarWidth = 25, Fill = new SolidColorPaint(Cores[0]),
                    XToolTipLabelFormatter = point => Reais(valores[point.Index]),
                    YToolTipLabelFormatter = point => pontos[point.Index].Nome
                }]
            : [new ColumnSeries<double>
                {
                    Name = resultado.RotuloSerie ?? resultado.RotuloValor,
                    Values = valores, MaxBarWidth = 45, Fill = new SolidColorPaint(Cores[0]),
                    XToolTipLabelFormatter = point => pontos[point.Index].Nome,
                    YToolTipLabelFormatter = point => quantidade ? Numero(valores[point.Index]) : Reais(valores[point.Index])
                }];
        return new GraficoCartesianoDespesas(cartesianas, [horizontal ? numerico : categorias], [horizontal ? categorias : numerico]);
    }

    private static GraficoCartesianoDespesas CriarBarrasAgrupadas(
        IReadOnlyList<PontoGraficoDespesas> pontos, string[] meses, Axis categorias, Axis numerico)
    {
        var grupos = pontos.GroupBy(ponto => ponto.Serie!, StringComparer.Ordinal).ToArray();
        var legenda = new LegendaSerieGraficoDespesas[grupos.Length];
        var series = new ISeries[grupos.Length];
        for (var indice = 0; indice < grupos.Length; indice++)
        {
            var grupo = grupos[indice];
            var cor = Cores[indice % Cores.Length];
            legenda[indice] = new LegendaSerieGraficoDespesas(grupo.Key, ResumirNome(grupo.Key),
                new SolidColorBrush(Color.FromRgb(cor.Red, cor.Green, cor.Blue)));
            var totais = grupo.ToDictionary(ponto => ponto.Nome, ponto => (double)ponto.Valor, StringComparer.Ordinal);
            var valores = meses.Select(mes =>
                new ObservableValue(totais.TryGetValue(mes, out var total) ? total : null)).ToArray();
            series[indice] = new ColumnSeries<ObservableValue>
            {
                Name = grupo.Key,
                Values = valores,
                MaxBarWidth = 36,
                Padding = 1,
                Rx = 1,
                Ry = 1,
                Fill = new SolidColorPaint(cor),
                XToolTipLabelFormatter = point => meses[point.Index],
                YToolTipLabelFormatter = point => Reais(point.Coordinate.PrimaryValue)
            };
        }

        return new GraficoCartesianoDespesas(series, [categorias], [numerico])
        {
            LegendaSeries = legenda,
            LarguraMinima = 90 + meses.Length * Math.Max(46, grupos.Length * 6),
            EstrategiaTooltip = FindingStrategy.ExactMatch
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static string ResumirNome(string nome) => nome.Length > 28 ? $"{nome[..27]}…" : nome;

    private static string Reais(double valor) => valor.ToString("C2", Brasil);

    private static string ReaisResumidos(double valor)
    {
        var magnitude = Math.Abs(valor);
        if (magnitude >= 1_000_000)
        {
            return string.Create(Brasil, $"R$ {valor / 1_000_000:0.#} mi");
        }

        return magnitude >= 1_000
            ? string.Create(Brasil, $"R$ {valor / 1_000:0.#} mil")
            : valor.ToString("C2", Brasil);
    }

    private static string Numero(double valor) => valor.ToString("N0", Brasil);
}

public abstract record GraficoVisualDespesas(ISeries[] Series)
{
    public SolidColorPaint Texto { get; } = new(SKColor.Parse("#EFF5F8"));

    public SolidColorPaint FundoTooltip { get; } = new(SKColor.Parse("#1F2D38"));
}

public sealed record GraficoCartesianoDespesas(ISeries[] Series, Axis[] XAxes, Axis[] YAxes) : GraficoVisualDespesas(Series)
{
    public IReadOnlyList<LegendaSerieGraficoDespesas> LegendaSeries { get; init; } = [];

    public double LarguraMinima { get; init; }

    public FindingStrategy EstrategiaTooltip { get; init; } = FindingStrategy.Automatic;
}

public sealed record LegendaSerieGraficoDespesas(string Nome, string Rotulo, Brush Cor);

public sealed record GraficoPizzaDespesas(ISeries[] Series) : GraficoVisualDespesas(Series);

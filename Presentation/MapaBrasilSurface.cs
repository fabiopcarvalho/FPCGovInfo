using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

using FPCGovInfo.Services;

namespace FPCGovInfo.Presentation;

public sealed class MapaBrasilSurface : FrameworkElement
{
    public static readonly DependencyProperty ResultadoProperty = DependencyProperty.Register(nameof(Resultado),
        typeof(ResultadoMapaDespesas), typeof(MapaBrasilSurface), new FrameworkPropertyMetadata(null,
            FrameworkPropertyMetadataOptions.AffectsRender, (alvo, _) => ((MapaBrasilSurface)alvo).LimparHover()));

    public static readonly DependencyProperty ChaveSelecionadaProperty = DependencyProperty.Register(nameof(ChaveSelecionada),
        typeof(string), typeof(MapaBrasilSurface), new FrameworkPropertyMetadata(null,
            FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly Typeface Fonte = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Brush Fundo = Cor(19, 29, 38);
    private static readonly Brush Vazio = Cor(33, 48, 61);
    private static readonly Brush Zero = Cor(60, 88, 92);
    private static readonly Brush Negativo = Cor(197, 132, 68);
    private static readonly Brush Texto = Cor(224, 240, 240);
    private static readonly Brush TextoEscuro = Cor(14, 37, 36);
    private static readonly Brush Marcador = Cor(100, 222, 191);
    private static readonly Brush Selecao = Cor(206, 239, 245);
    private static readonly Brush Divisa = Cor(16, 27, 35);
    private static readonly Vector[] Deslocamentos =
    [new(0, 0), new(0, -1), new(1, 0), new(0, 1), new(-1, 0), new(1, -1), new(1, 1), new(-1, -1), new(-1, 1)];
    private static readonly int[] Distancias = [18, 33, 48, 63];

    private readonly List<MarcadorRenderizado> _marcadores = [];
    private Matrix _projecao = Matrix.Identity;
    private string? _hover;

    public ResultadoMapaDespesas? Resultado { get => (ResultadoMapaDespesas?)GetValue(ResultadoProperty); set => SetValue(ResultadoProperty, value); }

    public string? ChaveSelecionada { get => (string?)GetValue(ChaveSelecionadaProperty); set => SetValue(ChaveSelecionadaProperty, value); }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        _marcadores.Clear();
        var fundo = new Rect(RenderSize);
        drawingContext.DrawRoundedRectangle(Fundo, null, fundo, 6, 6);
        if (Resultado is not { } resultado || ActualWidth <= 20 || ActualHeight <= 20)
        {
            return;
        }

        var malha = MalhaBrasil.Instancia.Value;
        var limites = malha.Limites;
        var escala = Math.Min((ActualWidth - 28) / limites.Width, (ActualHeight - 24) / limites.Height);
        if (escala <= 0)
        {
            return;
        }

        _projecao = new Matrix(escala, 0, 0, escala,
            (ActualWidth - limites.Width * escala) / 2 - limites.Left * escala,
            (ActualHeight - limites.Height * escala) / 2 - limites.Top * escala);
        var areas = resultado.Areas.ToDictionary(area => area.Chave, StringComparer.Ordinal);
        var realce = ChaveSelecionada ?? _hover;
        var contorno = new Pen(Divisa, 0.9 / escala);
        var contornoRealce = new Pen(Selecao, 1.35 / escala);

        drawingContext.PushTransform(new MatrixTransform(_projecao));
        foreach (var estado in malha.Areas)
        {
            var chave = Chave(estado, resultado);
            areas.TryGetValue(chave, out var dados);
            var preenchimento = resultado.MostraMarcadores ? Vazio : Preenchimento(dados, resultado.MaximoPositivo);
            drawingContext.DrawGeometry(preenchimento, contorno, estado.Forma);
        }

        foreach (var estado in malha.Areas.Where(estado => Chave(estado, resultado) == realce))
        {
            drawingContext.DrawGeometry(null, contornoRealce, estado.Forma);
        }

        drawingContext.Pop();
        if (resultado.MostraMarcadores)
        {
            DesenharMarcadores(drawingContext, malha.Areas, areas, fundo);
        }
        else
        {
            DesenharRotulos(drawingContext, malha.Areas, resultado, areas, escala);
        }
    }

    private void DesenharRotulos(DrawingContext dc, IReadOnlyList<MalhaBrasil.Area> malha,
        ResultadoMapaDespesas resultado, Dictionary<string, AreaMapaDespesas> areas, double escala)
    {
        if (resultado.Escala == EscalaMapaDespesas.Regiao)
        {
            DesenharRegiao(dc, "Norte", -60, -5);
            DesenharRegiao(dc, "Nordeste", -42, -9);
            DesenharRegiao(dc, "Centro-Oeste", -54, -16);
            DesenharRegiao(dc, "Sudeste", -45, -20);
            DesenharRegiao(dc, "Sul", -52, -27);
            return;
        }

        foreach (var estado in malha)
        {
            var centro = _projecao.Transform(estado.Centro);
            var dados = areas.GetValueOrDefault(estado.Uf.Sigla);
            if (estado.Uf.Sigla == "DF")
            {
                dc.DrawEllipse(Preenchimento(dados, resultado.MaximoPositivo), new Pen(Texto, 0.7), centro, 2.1, 2.1);
            }
            else if (estado.Forma.Bounds.Width * escala >= 27 && estado.Forma.Bounds.Height * escala >= 16)
            {
                var cor = dados is { Valor: > 0 } && dados.Valor >= resultado.MaximoPositivo * 0.55m || dados is { Valor: < 0 }
                    ? TextoEscuro : Texto;
                Escrever(dc, estado.Uf.Sigla, centro, cor, 9.5);
            }
        }
    }

    private void DesenharRegiao(DrawingContext dc, string nome, double longitude, double latitude)
    {
        var texto = CriarTexto(nome, Texto, 10.5);
        var centro = _projecao.Transform(MalhaBrasil.Projetar(longitude, latitude));
        var caixa = new Rect(centro.X - texto.Width / 2 - 4, centro.Y - texto.Height / 2 - 2, texto.Width + 8, texto.Height + 4);
        dc.DrawRoundedRectangle(Fundo, null, caixa, 4, 4);
        dc.DrawText(texto, new Point(caixa.Left + 4, caixa.Top + 2));
    }

    private void DesenharMarcadores(DrawingContext dc, IReadOnlyList<MalhaBrasil.Area> malha,
        Dictionary<string, AreaMapaDespesas> areas, Rect quadro)
    {
        var estados = malha.Where(estado => areas.ContainsKey(estado.Uf.Sigla))
            .OrderByDescending(estado => areas[estado.Uf.Sigla].Parlamentares);
        foreach (var estado in estados)
        {
            var dados = areas[estado.Uf.Sigla];
            var ancora = _projecao.Transform(estado.Centro);
            var raio = Math.Min(16, 8 + Math.Sqrt(dados.Parlamentares) * 1.5);
            var centro = PosicionarMarcador(ancora, raio, quadro);
            if (centro != ancora)
            {
                dc.DrawLine(new Pen(Marcador, 1), ancora, centro);
            }

            var cor = ChaveSelecionada == dados.Chave ? Selecao : Marcador;
            dc.DrawEllipse(cor, new Pen(Fundo, 2), centro, raio, raio);
            Escrever(dc, dados.Parlamentares.ToString(Brasil), centro, TextoEscuro, 10);
            _marcadores.Add(new MarcadorRenderizado(dados.Chave, centro, raio));
        }
    }

    private Point PosicionarMarcador(Point ancora, double raio, Rect quadro)
    {
        foreach (var distancia in Distancias)
        {
            foreach (var deslocamento in Deslocamentos)
            {
                var centro = ancora + deslocamento * distancia;
                var caixa = new Rect(centro.X - raio, centro.Y - raio, 2 * raio, 2 * raio);
                if (quadro.Contains(caixa) && _marcadores.All(m => (m.Centro - centro).Length >= m.Raio + raio + 2))
                {
                    return centro;
                }
            }
        }

        return ancora;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (Resultado is not { } resultado || Localizar(e.GetPosition(this), resultado) is not { } chave)
        {
            LimparHover();
            return;
        }

        if (_hover == chave)
        {
            return;
        }

        _hover = chave;
        var area = resultado.Areas.FirstOrDefault(item => item.Chave == chave);
        Cursor = area is null ? Cursors.Arrow : Cursors.Hand;
        ToolTip = area is null ? $"{chave} · Sem registros exibidos"
            : string.Create(Brasil, $"{area.Nome} · {area.Valor:C2}\n{area.Parlamentares:N0} parlamentar(es) · {area.Registros:N0} lançamento(s)\nClique para filtrar a tabela.");
        InvalidateVisual();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        LimparHover();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (Resultado is { } resultado && Localizar(e.GetPosition(this), resultado) is { } chave &&
            resultado.Areas.Any(area => area.Chave == chave))
        {
            SetCurrentValue(ChaveSelecionadaProperty, ChaveSelecionada == chave ? null : chave);
            e.Handled = true;
        }
    }

    private void LimparHover()
    {
        _hover = null;
        ToolTip = null;
        Cursor = Cursors.Arrow;
        InvalidateVisual();
    }

    private string? Localizar(Point mouse, ResultadoMapaDespesas resultado)
    {
        var marcador = _marcadores.FirstOrDefault(item => (item.Centro - mouse).Length <= item.Raio);
        if (marcador is not null)
        {
            return marcador.Chave;
        }

        var inversa = _projecao;
        inversa.Invert();
        var ponto = inversa.Transform(mouse);
        var estados = MalhaBrasil.Instancia.Value.Areas;
        if (resultado.Escala == EscalaMapaDespesas.Uf && !resultado.MostraMarcadores)
        {
            var df = estados.Single(area => area.Uf.Sigla == "DF");
            if ((_projecao.Transform(df.Centro) - mouse).Length <= 3.5)
            {
                return "DF";
            }
        }

        var estado = estados.FirstOrDefault(area => area.Forma.FillContains(ponto));
        return estado is null ? null : Chave(estado, resultado);
    }

    private static string Chave(MalhaBrasil.Area estado, ResultadoMapaDespesas resultado) =>
        resultado.Escala == EscalaMapaDespesas.Regiao ? estado.Uf.Regiao : estado.Uf.Sigla;

    private static Brush Preenchimento(AreaMapaDespesas? area, decimal maximo) => area?.Valor switch
    {
        null => Vazio,
        < 0 => Negativo,
        0 => Zero,
        var valor => CorInterpolada(Math.Sqrt((double)(valor.Value / maximo)))
    };

    private static SolidColorBrush CorInterpolada(double t) => Cor((byte)(40 + 60 * t), (byte)(93 + 129 * t), (byte)(103 + 88 * t));

    private static SolidColorBrush Cor(byte r, byte g, byte b)
    {
        var pincel = new SolidColorBrush(Color.FromRgb(r, g, b));
        pincel.Freeze();
        return pincel;
    }

    private void Escrever(DrawingContext dc, string texto, Point centro, Brush cor, double tamanho)
    {
        var desenho = CriarTexto(texto, cor, tamanho);
        dc.DrawText(desenho, new Point(centro.X - desenho.Width / 2, centro.Y - desenho.Height / 2));
    }

    private FormattedText CriarTexto(string texto, Brush cor, double tamanho) =>
        new(texto, Brasil, FlowDirection.LeftToRight, Fonte, tamanho, cor, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    private sealed record MarcadorRenderizado(string Chave, Point Centro, double Raio);
}

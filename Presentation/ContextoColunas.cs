using System.Windows;

namespace FPCGovInfo.Presentation;

public sealed class ContextoColunas : Freezable
{
    public static readonly DependencyProperty ValorProperty = DependencyProperty.Register(
        nameof(Valor), typeof(object), typeof(ContextoColunas));

    public object? Valor
    {
        get => GetValue(ValorProperty);
        set => SetValue(ValorProperty, value);
    }

    protected override Freezable CreateInstanceCore() => new ContextoColunas();
}

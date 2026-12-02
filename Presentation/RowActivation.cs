using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FPCGovInfo.Presentation;

public static class RowActivation
{
    public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
        "Command", typeof(ICommand), typeof(RowActivation), new PropertyMetadata(null, OnCommandChanged));

    public static ICommand? GetCommand(DependencyObject element) => (ICommand?)element.GetValue(CommandProperty);

    public static void SetCommand(DependencyObject element, ICommand? value) => element.SetValue(CommandProperty, value);

    private static void OnCommandChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
    {
        if (element is not DataGrid grid)
        {
            return;
        }

        if (args.OldValue is ICommand)
        {
            grid.MouseDoubleClick -= OnDoubleClick;
            grid.PreviewKeyDown -= OnKeyDown;
        }

        if (args.NewValue is ICommand)
        {
            grid.MouseDoubleClick += OnDoubleClick;
            grid.PreviewKeyDown += OnKeyDown;
        }
    }

    private static void OnDoubleClick(object sender, MouseButtonEventArgs args)
    {
        if (args.ChangedButton == MouseButton.Left)
        {
            ActivateRow((DataGrid)sender, args);
        }
    }

    private static void OnKeyDown(object sender, KeyEventArgs args)
    {
        if (args.Key == Key.Enter)
        {
            ActivateRow((DataGrid)sender, args);
        }
    }

    private static void ActivateRow(DataGrid grid, RoutedEventArgs args)
    {
        if (args.OriginalSource is DependencyObject source &&
            ItemsControl.ContainerFromElement(grid, source) is DataGridRow row &&
            GetCommand(grid) is { } command && command.CanExecute(row.Item))
        {
            args.Handled = true;
            command.Execute(row.Item);
        }
    }
}

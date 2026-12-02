using System.Windows.Controls;

namespace FPCGovInfo.Presentation;

public sealed class TopicoScrollViewer : ScrollViewer
{
    public TopicoScrollViewer()
    {
        DataContextChanged += (_, _) => ScrollToTop();
    }
}

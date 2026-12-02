using System.Windows;

namespace FPCGovInfo.Presentation;

public sealed class WpfUserNotificationService : IUserNotificationService
{
    public void ShowWarning(string title, string message)
    {
        MessageBox.Show(
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }
}

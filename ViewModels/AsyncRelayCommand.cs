using System.Windows.Input;

namespace FPCGovInfo.ViewModels;

public sealed class AsyncRelayCommand(
    Func<CancellationToken, Task> execute,
    Func<bool>? canExecute = null) : ICommand, IDisposable
{
    private CancellationTokenSource? _executionCancellation;
    private bool _isRunning;
    private bool _disposed;

    public event EventHandler? CanExecuteChanged;

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (_isRunning == value)
            {
                return;
            }

            _isRunning = value;
            NotifyCanExecuteChanged();
        }
    }

    public bool CanExecute(object? parameter)
    {
        return !_disposed && !IsRunning && (canExecute?.Invoke() ?? true);
    }

    public async void Execute(object? parameter)
    {
        await ExecuteAsync();
    }

    public async Task ExecuteAsync()
    {
        if (!CanExecute(null))
        {
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _executionCancellation = cancellation;
        IsRunning = true;

        try
        {
            await execute(cancellation.Token);
        }
        finally
        {
            _executionCancellation = null;
            IsRunning = false;
        }
    }

    public void Cancel() => _executionCancellation?.Cancel();

    public void NotifyCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _executionCancellation?.Cancel();
        NotifyCanExecuteChanged();
    }
}

using System.Diagnostics;
using System.Windows.Input;

namespace Presentation.Utils
{
    /// <summary>
    /// Command for async work. Can't run again while it is still running.
    /// Exceptions are logged rather than crashing the app from an async void handler.
    /// </summary>
    public class AsyncRelayCommand : ICommand
    {
        private readonly Func<object?, Task> _execute;
        private readonly Func<object?, bool>? _canExecute;
        private bool _isRunning;

        public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
            : this(_ => execute(), canExecute == null ? null : _ => canExecute())
        {
        }

        public AsyncRelayCommand(Func<object?, Task> execute, Func<object?, bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) =>
            !_isRunning && (_canExecute?.Invoke(parameter) ?? true);

        /// <summary>From the UI: failures are logged, never thrown into an async void handler.</summary>
        public async void Execute(object? parameter)
        {
            try
            {
                await ExecuteAsync(parameter);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Command failed: {ex}");
            }
        }

        /// <summary>Runs the command and completes when it has finished; exceptions propagate (used by tests).</summary>
        public async Task ExecuteAsync(object? parameter = null)
        {
            if (!CanExecute(parameter)) return;

            try
            {
                _isRunning = true;
                RaiseCanExecuteChanged();
                await _execute(parameter);
            }
            finally
            {
                _isRunning = false;
                RaiseCanExecuteChanged();
            }
        }

        public void RaiseCanExecuteChanged() =>
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>A command that is never available: for designed actions that have no backend yet.</summary>
    public sealed class UnavailableCommand : ICommand
    {
        public static readonly UnavailableCommand Instance = new();

        private UnavailableCommand() { }

        public event EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => false;

        public void Execute(object? parameter) { }
    }
}

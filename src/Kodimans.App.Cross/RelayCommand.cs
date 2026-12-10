using System.Windows.Input;

namespace Kodimans.App.Cross;

/// <summary>
/// Kleinstes eigenes Kommandogerüst – wie in der Windows-Fassung bewusst ohne zusätzliche
/// Bibliothek, aber ohne WPF-Abhängigkeit: Avalonia ruft <see cref="CanExecute"/> selbst ab, ein
/// <c>CommandManager</c> existiert hier nicht, deshalb meldet das Kommando Änderungen ausdrücklich.
/// </summary>
public sealed class RelayCommand(Action action, Func<bool>? canExecute = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter)) action();
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

using System.Windows.Input;

namespace ModbusMonitor.App.Help;

/// <summary>
/// Help markdown links call this instead of Markdown.Avalonia's default
/// <c>Process.Start</c>, which crashes on in-document heading fragments.
/// </summary>
internal sealed class HelpHyperlinkCommand : ICommand
{
    private readonly Action<string> _onNavigate;

    public HelpHyperlinkCommand(Action<string> onNavigate)
    {
        _onNavigate = onNavigate ?? throw new ArgumentNullException(nameof(onNavigate));
    }

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => parameter is string;

    public void Execute(object? parameter)
    {
        if (parameter is not string url)
        {
            return;
        }

        try
        {
            _onNavigate(url);
        }
        catch (Exception)
        {
            // A bad help link must not take down the process.
        }
    }
}

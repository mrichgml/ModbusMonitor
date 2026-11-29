using Avalonia.Controls;
using Avalonia.Input;
using ModbusMonitor.App.Simulator.ViewModels;
using ModbusMonitor.App.Views;

namespace ModbusMonitor.App.Simulator.Views;

public partial class SimulatorWindow : Window
{
    private readonly Dictionary<SimulatorViewModel, SimulatorDocumentWindow> _floatingWindows = new();
    private SimulatorWorkspaceViewModel? _workspace;

    public SimulatorWindow()
    {
        InitializeComponent();
        Opened += (_, _) => WindowScreenFit.Fit(this, preferredWidth: 1240, preferredHeight: 980);
        Closed += async (_, _) =>
        {
            foreach (var window in _floatingWindows.Values.ToList())
            {
                window.CloseWithoutCallback();
            }

            _floatingWindows.Clear();
            if (_workspace is not null)
            {
                await _workspace.DisposeAsync();
            }
        };
    }

    public SimulatorWindow(SimulatorWorkspaceViewModel workspace) : this()
    {
        AttachWorkspace(workspace);
    }

    private void AttachWorkspace(SimulatorWorkspaceViewModel workspace)
    {
        _workspace = workspace;
        DataContext = workspace;
        workspace.UndockRequested += OnUndockRequested;
        workspace.FloatingWindowCloseRequested += OnFloatingWindowCloseRequested;
    }

    private void OnDocTabDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: SimulatorViewModel document })
        {
            _workspace?.UndockDocumentCommand.Execute(document);
        }
    }

    private void OnUndockRequested(object? sender, SimulatorViewModel document)
    {
        if (_floatingWindows.TryGetValue(document, out var existing))
        {
            existing.Activate();
            return;
        }

        var window = new SimulatorDocumentWindow
        {
            DataContext = document,
            Title = document.Title
        };

        window.ActivatedDocument += (_, doc) =>
        {
            if (doc is not null)
            {
                _workspace?.ActivateDocumentCommand.Execute(doc);
            }
        };

        window.RedockRequested += (_, doc) => _workspace?.RedockDocumentCommand.Execute(doc);
        window.CloseDocumentRequested += async (_, doc) =>
        {
            if (_workspace is not null)
            {
                await _workspace.CloseDocumentCommand.ExecuteAsync(doc);
            }
        };

        document.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(SimulatorViewModel.Title) or nameof(SimulatorViewModel.TabTitle)
                or nameof(SimulatorViewModel.TabSubtitle))
            {
                window.Title = document.Title;
            }
        };

        _floatingWindows[document] = window;
        window.Show(this);
    }

    private void OnFloatingWindowCloseRequested(object? sender, SimulatorViewModel document)
    {
        if (!_floatingWindows.Remove(document, out var window))
        {
            return;
        }

        window.CloseWithoutCallback();
    }
}

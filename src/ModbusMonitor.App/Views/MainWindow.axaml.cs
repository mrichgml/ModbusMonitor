using System.Diagnostics;
using System.Reflection;
using System.Text;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ModbusMonitor.App.Simulator.ViewModels;
using ModbusMonitor.App.Simulator.Views;
using ModbusMonitor.App.ViewModels;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Export;

namespace ModbusMonitor.App.Views;

public partial class MainWindow : Window
{
    private readonly Dictionary<PollDocumentViewModel, PollDocumentWindow> _floatingWindows = new();
    private MainViewModel? _subscribedVm;
    private SimulatorWindow? _simulatorWindow;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Closed += (_, _) => Unsubscribe();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        Unsubscribe();
        _subscribedVm = Vm;
        if (_subscribedVm is null)
        {
            return;
        }

        _subscribedVm.UndockRequested += OnUndockRequested;
        _subscribedVm.FloatingWindowCloseRequested += OnFloatingWindowCloseRequested;
    }

    private void Unsubscribe()
    {
        if (_subscribedVm is not null)
        {
            _subscribedVm.UndockRequested -= OnUndockRequested;
            _subscribedVm.FloatingWindowCloseRequested -= OnFloatingWindowCloseRequested;
            _subscribedVm = null;
        }

        foreach (var window in _floatingWindows.Values.ToList())
        {
            window.CloseWithoutCallback();
        }

        _floatingWindows.Clear();
    }

    private void OnUndockRequested(object? sender, PollDocumentViewModel document)
    {
        if (_floatingWindows.ContainsKey(document))
        {
            _floatingWindows[document].Activate();
            return;
        }

        var window = new PollDocumentWindow
        {
            DataContext = document,
            Title = document.Title
        };

        window.ActivatedDocument += (_, doc) =>
        {
            if (doc is not null)
            {
                Vm?.ActivateDocumentCommand.Execute(doc);
            }
        };

        window.RedockRequested += (_, doc) => Vm?.RedockDocumentCommand.Execute(doc);
        window.CloseDocumentRequested += async (_, doc) =>
        {
            if (Vm is not null)
            {
                await Vm.CloseDocumentCommand.ExecuteAsync(doc);
            }
        };

        document.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(PollDocumentViewModel.Title))
            {
                window.Title = document.Title;
            }
        };

        _floatingWindows[document] = window;
        window.Show(this);
    }

    private void OnFloatingWindowCloseRequested(object? sender, PollDocumentViewModel document)
    {
        if (!_floatingWindows.Remove(document, out var window))
        {
            return;
        }

        window.CloseWithoutCallback();
    }

    private void OnDocTabDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: PollDocumentViewModel document })
        {
            Vm?.UndockDocumentCommand.Execute(document);
        }
    }

    private async void OnConnectionSetup(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var editor = new ConnectionEditorViewModel(Vm.ActiveDocument.Connection);
        var window = new ConnectionEditorWindow(editor);
        var result = await window.ShowDialog<bool>(this);
        if (result)
        {
            Vm.ActiveDocument.ApplyConnection(editor.ToSettings());
        }
    }

    private async void OnPollDefinition(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var editor = new PollDefinitionEditorViewModel(Vm.ActiveDocument.Definition);
        var window = new PollDefinitionEditorWindow(editor);
        var result = await window.ShowDialog<bool>(this);
        if (result)
        {
            Vm.ActiveDocument.ApplyDefinition(editor.ToDefinition());
        }
    }

    private async void OnWriteValue(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument?.SelectedCell is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var cell = Vm.ActiveDocument.SelectedCell;
        var window = new WriteValueWindow(
            $"Write address {cell.Address} ({cell.FormatAbbrev})",
            cell.DisplayValue);
        var ok = await window.ShowDialog<bool>(this);
        if (!ok || window.Result is null)
        {
            return;
        }

        try
        {
            await Vm.ActiveDocument.WriteValueAsync(window.Result);
        }
        catch (Exception ex)
        {
            Vm.ActiveDocument.LastError = ex.Message;
        }
    }

    private async void OnAddressScan(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var doc = Vm.ActiveDocument;
        if (doc.ActiveSession is null || !doc.IsConnected)
        {
            doc.LastError = "Connect before running an address scan.";
            return;
        }

        var wasPolling = doc.IsPolling;
        if (wasPolling)
        {
            await doc.StopPollingCommand.ExecuteAsync(null);
        }

        var vm = new AddressScanViewModel(
            doc.ActiveSession,
            (byte)doc.SlaveId,
            doc.Function,
            (ushort)doc.Address);
        var window = new AddressScanWindow(vm);
        await window.ShowDialog(this);

        if (wasPolling)
        {
            doc.StartPollingCommand.Execute(null);
        }
    }

    private async void OnSlaveScan(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var doc = Vm.ActiveDocument;
        if (doc.ActiveSession is null || !doc.IsConnected)
        {
            doc.LastError = "Connect before running a slave scan.";
            return;
        }

        var wasPolling = doc.IsPolling;
        if (wasPolling)
        {
            await doc.StopPollingCommand.ExecuteAsync(null);
        }

        var vm = new SlaveScanViewModel(doc.ActiveSession, doc.Function, (ushort)doc.Address);
        var window = new SlaveScanWindow(vm);
        await window.ShowDialog(this);

        if (wasPolling)
        {
            doc.StartPollingCommand.Execute(null);
        }
    }

    private async void OnOpenChart(object? sender, RoutedEventArgs e)
    {
        if (Vm is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var chart = new ChartViewModel(Vm);
        var window = new ChartWindow(chart);
        await window.ShowDialog(this);
    }

    private void OnOpenSimulator(object? sender, RoutedEventArgs e)
    {
        if (Vm is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        if (_simulatorWindow is not null)
        {
            _simulatorWindow.Activate();
            return;
        }

        var sim = new SimulatorViewModel();
        _simulatorWindow = new SimulatorWindow(sim)
        {
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        _simulatorWindow.Closed += (_, _) => _simulatorWindow = null;
        _simulatorWindow.Show(this);
    }

    private async void OnAdvancedFunctions(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var doc = Vm.ActiveDocument;
        if (doc.ActiveSession is null || !doc.IsConnected)
        {
            doc.LastError = "Connect before using advanced functions.";
            return;
        }

        var vm = new AdvancedFunctionsViewModel(doc.ActiveSession, (byte)doc.SlaveId);
        var window = new AdvancedFunctionsWindow(vm);
        await window.ShowDialog(this);
    }

    private async void OnStartTrafficRecording(object? sender, RoutedEventArgs e)
    {
        if (Vm is null || Vm.IsTrafficRecording)
        {
            return;
        }

        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Start traffic recording",
            SuggestedFileName = $"modbus-traffic-{DateTime.Now:yyyyMMdd-HHmmss}.log",
            DefaultExtension = "log",
            FileTypeChoices =
            [
                new FilePickerFileType("Traffic log") { Patterns = ["*.log", "*.txt"] }
            ]
        });

        if (file is null)
        {
            return;
        }

        Vm.StartTrafficRecording(file.Path.LocalPath);
    }

    private async void OnSaveTrafficSnapshot(object? sender, RoutedEventArgs e)
    {
        if (Vm is null)
        {
            return;
        }

        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save traffic snapshot",
            SuggestedFileName = $"modbus-traffic-snapshot-{DateTime.Now:yyyyMMdd-HHmmss}.log",
            DefaultExtension = "log",
            FileTypeChoices =
            [
                new FilePickerFileType("Traffic log") { Patterns = ["*.log", "*.txt"] }
            ]
        });

        if (file is null)
        {
            return;
        }

        Vm.SaveTrafficSnapshot(file.Path.LocalPath);
    }

    private async void OnStartDataLogging(object? sender, RoutedEventArgs e)
    {
        if (Vm is null || Vm.IsDataLogging)
        {
            return;
        }

        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Start data logging",
            SuggestedFileName = $"modbus-data-{DateTime.Now:yyyyMMdd-HHmmss}.csv",
            DefaultExtension = "csv",
            FileTypeChoices =
            [
                new FilePickerFileType("CSV data log") { Patterns = ["*.csv", "*.txt"] },
                new FilePickerFileType("Excel workbook") { Patterns = ["*.xlsx"] }
            ]
        });

        if (file is null)
        {
            return;
        }

        Vm.StartDataLogging(file.Path.LocalPath);
    }

    private async void OnStartExcelLogging(object? sender, RoutedEventArgs e)
    {
        if (Vm is null || Vm.IsDataLogging)
        {
            return;
        }

        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Start Excel logging",
            SuggestedFileName = $"modbus-data-{DateTime.Now:yyyyMMdd-HHmmss}.xlsx",
            DefaultExtension = "xlsx",
            FileTypeChoices =
            [
                new FilePickerFileType("Excel workbook") { Patterns = ["*.xlsx"] }
            ]
        });

        if (file is null)
        {
            return;
        }

        var path = file.Path.LocalPath;
        if (!path.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            path += ".xlsx";
        }

        Vm.StartDataLogging(path);
    }

    private async void OnSaveWorkspace(object? sender, RoutedEventArgs e)
    {
        if (Vm is null)
        {
            return;
        }

        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save workspace",
            DefaultExtension = "mmws",
            FileTypeChoices =
            [
                new FilePickerFileType("Modbus Monitor Workspace") { Patterns = ["*.mmws"] }
            ]
        });

        if (file is null)
        {
            return;
        }

        await Vm.SaveWorkspaceAsync(file.Path.LocalPath);
    }

    private async void OnOpenWorkspace(object? sender, RoutedEventArgs e)
    {
        if (Vm is null)
        {
            return;
        }

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open workspace",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Modbus Monitor Workspace") { Patterns = ["*.mmws"] }
            ]
        });

        if (files.Count == 0)
        {
            return;
        }

        await Vm.LoadWorkspaceAsync(files[0].Path.LocalPath);
    }

    private void OnExit(object? sender, RoutedEventArgs e) => Close();

    private async void OnDisplayStyles(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var doc = Vm.ActiveDocument;
        var editor = new DisplayStylesViewModel(doc.Definition);
        var window = new DisplayStylesWindow(editor);
        if (await window.ShowDialog<bool>(this) && editor.TryApply(doc.Definition))
        {
            doc.ApplyDefinition(doc.Definition);
        }
    }

    private async void OnExportGrid(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var doc = Vm.ActiveDocument;
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export register grid",
            SuggestedFileName = $"{SanitizeFileName(doc.DocumentName)}-grid.csv",
            DefaultExtension = "csv",
            FileTypeChoices =
            [
                new FilePickerFileType("CSV") { Patterns = ["*.csv"] },
                new FilePickerFileType("Text") { Patterns = ["*.txt"] }
            ]
        });

        if (file is null)
        {
            return;
        }

        var csv = GridExporter.ToCsv(CollectGridRows(doc), doc.DocumentName);
        await File.WriteAllTextAsync(file.Path.LocalPath, csv, Encoding.UTF8);
    }

    private async void OnPrintGrid(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var doc = Vm.ActiveDocument;
        var html = GridExporter.ToHtml(CollectGridRows(doc), doc.DocumentName);
        var path = Path.Combine(Path.GetTempPath(), $"modbusmonitor-print-{Guid.NewGuid():N}.html");
        await File.WriteAllTextAsync(path, html, Encoding.UTF8);
        Process.Start(new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        });
    }

    private async void OnHelp(object? sender, RoutedEventArgs e)
    {
        var window = new HelpWindow();
        await window.ShowDialog(this);
    }

    private async void OnAbout(object? sender, RoutedEventArgs e)
    {
        var version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString()
            ?? "1.0";

        var window = new Window
        {
            Title = "About ModbusMonitor",
            Width = 360,
            Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Content = new StackPanel
            {
                Margin = new Avalonia.Thickness(20),
                Spacing = 8,
                Children =
                {
                    new TextBlock { Text = "ModbusMonitor", FontSize = 18, FontWeight = Avalonia.Media.FontWeight.SemiBold },
                    new TextBlock { Text = $"Version {version}" },
                    new TextBlock { Text = "Modbus master monitor for serial and Ethernet.", TextWrapping = Avalonia.Media.TextWrapping.Wrap }
                }
            }
        };
        await window.ShowDialog(this);
    }

    private static IEnumerable<GridExporter.Row> CollectGridRows(PollDocumentViewModel doc) =>
        doc.Cells.Select(c => new GridExporter.Row(
            c.Address,
            c.Name,
            c.DisplayValue,
            c.FormatAbbrev));

    private static string SanitizeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }

        return string.IsNullOrWhiteSpace(name) ? "poll" : name.Trim();
    }

    private void OnFormatFromTag(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string tag } ||
            !Enum.TryParse<DisplayFormat>(tag, out var format))
        {
            return;
        }

        Vm?.ActiveDocument?.SetCellFormat(format);
    }

    private async void OnCellProperties(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument?.SelectedCell is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var cell = Vm.ActiveDocument.SelectedCell;
        var editor = new CellPropertiesViewModel(cell);
        var window = new CellPropertiesWindow(editor);
        if (await window.ShowDialog<bool>(this))
        {
            editor.Apply(cell);
            Vm.ActiveDocument.RefreshSelectedCell();
        }
    }
}

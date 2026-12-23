using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using ModbusMonitor.App.Simulator.ViewModels;
using ModbusMonitor.App.Simulator.Views;
using ModbusMonitor.App.ViewModels;
using ModbusMonitor.App.Services;
using ModbusMonitor.Core.Appearance;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Export;
using ModbusMonitor.Core.Updates;

namespace ModbusMonitor.App.Views;

public partial class MainWindow : Window
{
    private readonly Dictionary<PollDocumentViewModel, PollDocumentWindow> _floatingWindows = new();
    private MainViewModel? _subscribedVm;
    private SimulatorWindow? _simulatorWindow;
    private LogViewerWindow? _logViewerWindow;
    private double _trafficRowHeight = 160;
    private bool _trafficResizeDragging;
    private double _trafficResizeStartHeight;
    private Point _trafficResizeStartPoint;

    /// <summary>Fallback when the document visual tree is not measured yet.</summary>
    private const double DocumentAreaMinHeightFallback = 520;

    private const double TrafficPaneMinHeight = 60;
    private const double TrafficGripHeight = 6;
    /// <summary>Traffic may use at most this fraction of the main content grid.</summary>
    private const double TrafficMaxFraction = 0.38;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Closed += (_, _) => Unsubscribe();
        Opened += (_, _) =>
        {
            ApplyTrafficPaneVisibility();
            ClampTrafficPaneToAvailableSpace();
            _ = CheckForUpdatesAsync(showDialog: false);
        };
        MainContentGrid.SizeChanged += (_, _) => ClampTrafficPaneToAvailableSpace();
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
        _subscribedVm.PropertyChanged += OnViewModelPropertyChanged;
        ApplyTrafficPaneVisibility();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.ShowTraffic))
        {
            ApplyTrafficPaneVisibility();
        }
    }

    private void ApplyTrafficPaneVisibility()
    {
        if (MainContentGrid is null || TrafficResizeGrip is null || TrafficPane is null)
        {
            return;
        }

        var documentRow = MainContentGrid.RowDefinitions[0];
        var trafficRow = MainContentGrid.RowDefinitions[2];
        documentRow.MinHeight = GetProtectedDocumentHeight();

        var show = Vm?.ShowTraffic != false;
        TrafficResizeGrip.IsVisible = show;
        TrafficPane.IsVisible = show;
        if (show)
        {
            if (trafficRow.Height.IsAbsolute && trafficRow.Height.Value > 0)
            {
                _trafficRowHeight = trafficRow.Height.Value;
            }

            trafficRow.MinHeight = TrafficPaneMinHeight;
            ClampTrafficPaneToAvailableSpace();
        }
        else
        {
            if (trafficRow.Height.IsAbsolute && trafficRow.Height.Value > 0)
            {
                _trafficRowHeight = trafficRow.Height.Value;
            }

            trafficRow.MinHeight = 0;
            trafficRow.MaxHeight = double.PositiveInfinity;
            trafficRow.Height = new GridLength(0);
            _trafficResizeDragging = false;
        }
    }

    private void OnTrafficResizePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (Vm?.ShowTraffic == false || MainContentGrid is null)
        {
            return;
        }

        var point = e.GetCurrentPoint(MainContentGrid);
        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _trafficResizeDragging = true;
        _trafficResizeStartPoint = point.Position;
        _trafficResizeStartHeight = GetTrafficRowHeight();
        e.Pointer.Capture(TrafficResizeGrip);
        e.Handled = true;
    }

    private void OnTrafficResizePointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_trafficResizeDragging || MainContentGrid is null)
        {
            return;
        }

        var point = e.GetCurrentPoint(MainContentGrid);
        // Drag grip upward (smaller Y) → taller traffic pane.
        var delta = _trafficResizeStartPoint.Y - point.Position.Y;
        SetTrafficRowHeight(_trafficResizeStartHeight + delta);
        e.Handled = true;
    }

    private void OnTrafficResizePointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_trafficResizeDragging)
        {
            return;
        }

        _trafficResizeDragging = false;
        e.Pointer.Capture(null);
        ClampTrafficPaneToAvailableSpace();
        e.Handled = true;
    }

    private void OnTrafficResizePointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _trafficResizeDragging = false;
        ClampTrafficPaneToAvailableSpace();
    }

    private double GetTrafficRowHeight()
    {
        var trafficRow = MainContentGrid.RowDefinitions[2];
        if (trafficRow.Height.IsAbsolute && trafficRow.Height.Value > 0)
        {
            return trafficRow.Height.Value;
        }

        return _trafficRowHeight;
    }

    private void SetTrafficRowHeight(double requested)
    {
        var protectedDoc = GetProtectedDocumentHeight();
        MainContentGrid.RowDefinitions[0].MinHeight = protectedDoc;

        var maxTraffic = GetMaxTrafficHeight(protectedDoc);
        var next = Math.Clamp(requested, TrafficPaneMinHeight, maxTraffic);
        var trafficRow = MainContentGrid.RowDefinitions[2];
        trafficRow.MaxHeight = maxTraffic;
        trafficRow.MinHeight = TrafficPaneMinHeight;
        trafficRow.Height = new GridLength(next);
        _trafficRowHeight = next;
    }

    private double GetMaxTrafficHeight(double? protectedDocumentHeight = null)
    {
        var gridHeight = MainContentGrid.Bounds.Height;
        if (gridHeight <= 0)
        {
            return 220;
        }

        var protectedDoc = protectedDocumentHeight ?? GetProtectedDocumentHeight();
        var byDocument = gridHeight - protectedDoc - TrafficGripHeight;
        var byFraction = gridHeight * TrafficMaxFraction;
        return Math.Max(TrafficPaneMinHeight, Math.Min(byDocument, byFraction));
    }

    /// <summary>
    /// Space that must stay for action bar, tabs, poll definition, toolbar, and a table strip.
    /// </summary>
    private double GetProtectedDocumentHeight()
    {
        var actionBar = MeasureHeight(DocumentActionBar, fallback: 36);
        var tabs = MeasureHeight(DocumentTabsBar, fallback: 52);
        const double documentAreaMargin = 4;

        var pollView = FindVisualDescendant<PollDocumentView>(DocumentArea);
        var pollContent = pollView?.GetProtectedContentHeight()
            ?? (320 + 40 + PollDocumentView.RegisterTableMinHeight + 28);

        var total = actionBar + tabs + documentAreaMargin + pollContent;
        return Math.Max(DocumentAreaMinHeightFallback, total);
    }

    private static double MeasureHeight(Control? control, double fallback)
    {
        if (control is null)
        {
            return fallback;
        }

        // Prefer unconstrained desired height so an already-clipped layout cannot shrink the floor.
        var width = control.Bounds.Width > 1 ? control.Bounds.Width : 900;
        control.Measure(new Size(width, double.PositiveInfinity));
        var desired = control.DesiredSize.Height;
        return desired > 1 ? desired : fallback;
    }

    private static T? FindVisualDescendant<T>(Visual? root) where T : Visual
    {
        if (root is null)
        {
            return null;
        }

        var queue = new Queue<Visual>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current is T match)
            {
                return match;
            }

            foreach (var child in current.GetVisualChildren())
            {
                queue.Enqueue(child);
            }
        }

        return null;
    }

    /// <summary>
    /// Caps traffic pane height so poll definition and a usable register table stay visible.
    /// </summary>
    private void ClampTrafficPaneToAvailableSpace()
    {
        if (MainContentGrid is null || Vm?.ShowTraffic == false)
        {
            return;
        }

        if (_trafficResizeDragging)
        {
            // Live drag path already clamps via SetTrafficRowHeight.
            return;
        }

        SetTrafficRowHeight(GetTrafficRowHeight());
    }

    private void Unsubscribe()
    {
        if (_subscribedVm is not null)
        {
            _subscribedVm.UndockRequested -= OnUndockRequested;
            _subscribedVm.FloatingWindowCloseRequested -= OnFloatingWindowCloseRequested;
            _subscribedVm.PropertyChanged -= OnViewModelPropertyChanged;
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
        if (Vm?.ActiveDocument is null)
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
        if (Vm?.ActiveDocument is null)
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
        if (Vm?.ActiveDocument?.SelectedCell is null)
        {
            return;
        }

        var cell = Vm.ActiveDocument.GroupHead(Vm.ActiveDocument.SelectedCell) ?? Vm.ActiveDocument.SelectedCell;
        // Prefer formatted raw (e.g. "0") over value-name labels (e.g. "Off") so submit parses.
        var prefill = !string.IsNullOrWhiteSpace(cell.Cell.FormattedValue) && cell.Cell.FormattedValue is not ("-" or "—")
            ? cell.Cell.FormattedValue
            : cell.DisplayValue;
        var window = new WriteValueWindow(
            $"Write address {cell.Address} ({cell.FormatAbbrev})",
            prefill);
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
        if (Vm?.ActiveDocument is null)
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
        if (Vm?.ActiveDocument is null)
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
        if (Vm is null)
        {
            return;
        }

        var chart = new ChartViewModel(Vm);
        var window = new ChartWindow(chart);
        await window.ShowDialog(this);
    }

    private void OnOpenSimulator(object? sender, RoutedEventArgs e)
    {
        if (Vm is null)
        {
            return;
        }

        if (_simulatorWindow is not null)
        {
            _simulatorWindow.Activate();
            return;
        }

        var workspace = new SimulatorWorkspaceViewModel();
        _simulatorWindow = new SimulatorWindow(workspace)
        {
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        _simulatorWindow.Closed += (_, _) => _simulatorWindow = null;
        _simulatorWindow.Show(this);
    }

    private async void OnAdvancedFunctions(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument is null)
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

    private void OnReviewRecordings(object? sender, RoutedEventArgs e)
    {
        if (Vm is null)
        {
            return;
        }

        if (_logViewerWindow is not null)
        {
            _logViewerWindow.Activate();
            return;
        }

        var viewer = new LogViewerViewModel(Vm);
        _logViewerWindow = new LogViewerWindow(viewer);
        _logViewerWindow.Closed += (_, _) => _logViewerWindow = null;
        _logViewerWindow.Show(this);

        if (!string.IsNullOrWhiteSpace(Vm.LastTrafficFilePath))
        {
            viewer.LoadPath(Vm.LastTrafficFilePath);
        }
        else if (!string.IsNullOrWhiteSpace(Vm.LastDataLogPath))
        {
            viewer.LoadPath(Vm.LastDataLogPath);
        }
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

    private async void OnAppearance(object? sender, RoutedEventArgs e)
    {
        var editor = new AppearanceViewModel(AppearanceStore.Load());
        var window = new AppearanceWindow(editor);
        await window.ShowDialog<bool>(this);
    }

    private async void OnDisplayStyles(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument is null)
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
        if (Vm?.ActiveDocument is null)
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
        if (Vm?.ActiveDocument is null)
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

    private async void OnCheckForUpdates(object? sender, RoutedEventArgs e) =>
        await CheckForUpdatesAsync(showDialog: true);

    private void OnOpenUpdate(object? sender, RoutedEventArgs e) => OpenUpdateLink(Vm?.UpdateUrl);

    private async Task CheckForUpdatesAsync(bool showDialog)
    {
        if (Vm is null)
        {
            return;
        }

        var result = await new ReleaseUpdateChecker().CheckAsync();
        Vm.ApplyUpdateCheck(result);
        if (!showDialog)
        {
            return;
        }

        await ShowUpdateResultAsync(result);
    }

    private async Task ShowUpdateResultAsync(UpdateCheckResult result)
    {
        var panel = new StackPanel
        {
            Margin = new Avalonia.Thickness(20),
            Spacing = 10
        };

        if (!result.Succeeded)
        {
            panel.Children.Add(new TextBlock
            {
                Text = result.Error ?? "The update check failed.",
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            });
        }
        else if (result.UpdateAvailable && result.Release is not null)
        {
            panel.Children.Add(new TextBlock
            {
                Text = $"Version {result.Release.Version} is available. This copy is {result.InstalledVersion}.",
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            });
            var link = new Button
            {
                Content = result.Release.LinkLabel,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left
            };
            var url = result.Release.LinkUrl;
            link.Click += (_, _) => OpenUpdateLink(url.AbsoluteUri);
            panel.Children.Add(link);
        }
        else
        {
            panel.Children.Add(new TextBlock
            {
                Text = $"This copy is up to date ({result.InstalledVersion}).",
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            });
        }

        var close = new Button
        {
            Content = "Close",
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
            MinWidth = 88
        };
        panel.Children.Add(close);

        var window = new Window
        {
            Title = "Check for updates",
            Width = 420,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Content = panel
        };
        close.Click += (_, _) => window.Close();
        await window.ShowDialog(this);
    }

    private static void OpenUpdateLink(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !ReleaseCatalog.IsAllowedLink(uri))
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = uri.AbsoluteUri,
            UseShellExecute = true
        });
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
                    new TextBlock { Text = "Modbus master monitor for serial and Ethernet.", TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                    new TextBlock { Text = "Open source — MIT License.", Opacity = 0.75 }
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

    private void OnLineColorFromTag(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string hex } || Vm?.ActiveDocument?.SelectedCell is null)
        {
            return;
        }

        Vm.ActiveDocument.SetCellBackgrounds([Vm.ActiveDocument.SelectedCell], hex);
    }

    private async void OnCellProperties(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument?.SelectedCell is null)
        {
            return;
        }

        var cell = Vm.ActiveDocument.GroupHead(Vm.ActiveDocument.SelectedCell) ?? Vm.ActiveDocument.SelectedCell;
        var editor = new CellPropertiesViewModel(cell);
        var window = new CellPropertiesWindow(editor);
        if (await window.ShowDialog<bool>(this))
        {
            editor.Apply(cell);
            Vm.ActiveDocument.SetCellFormat(cell.Format);
            Vm.ActiveDocument.RefreshSelectedCell();
        }
    }

    private async void OnWatchValue(object? sender, RoutedEventArgs e)
    {
        if (Vm?.ActiveDocument is not { } document || document.SelectedCell is not { } selected)
        {
            return;
        }

        var address = (document.GroupHead(selected) ?? selected).Address;
        var window = new WatchValueWindow(address, document.CurrentWatchText());
        if (await window.ShowDialog<bool>(this))
        {
            document.SetWatchValue(window.Result);
        }
    }

    private void OnClearWatch(object? sender, RoutedEventArgs e) =>
        Vm?.ActiveDocument?.SetWatchValue(string.Empty);
}

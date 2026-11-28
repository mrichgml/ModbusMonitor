using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.App.Services;
using ModbusMonitor.Core.Logging;
using ModbusMonitor.Core.Workspace;
using ModbusMonitor.Licensing;

namespace ModbusMonitor.App.ViewModels;

public partial class MainViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly AppServices _services;
    private readonly DispatcherTimer _licenseTimer;
    private int _nextDocument = 1;

    public MainViewModel() : this(new AppServices())
    {
    }

    public MainViewModel(AppServices services)
    {
        _services = services;
        Traffic = _services.Traffic;
        Documents = [];
        DockedDocuments = [];
        Documents.CollectionChanged += OnDocumentsChanged;

        _services.License.StatusChanged += (_, _) => Dispatcher.UIThread.Post(RefreshLicense);
        RefreshLicense();

        Traffic.RecordingStateChanged += (_, _) => Dispatcher.UIThread.Post(RefreshTrafficRecording);
        RefreshTrafficRecording();

        DataLogger.StateChanged += (_, _) => Dispatcher.UIThread.Post(RefreshDataLogging);
        RefreshDataLogging();

        _licenseTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _licenseTimer.Tick += (_, _) =>
        {
            _services.License.Tick();
            RefreshLicense();
            if (!_services.License.Current.CanUseApp)
            {
                _ = StopAllPollingAsync();
            }
        };
        _licenseTimer.Start();

        AddDocument();
    }

    /// <summary>All poll documents (docked + floating).</summary>
    public ObservableCollection<PollDocumentViewModel> Documents { get; }

    /// <summary>Documents currently shown as tabs in the main window.</summary>
    public ObservableCollection<PollDocumentViewModel> DockedDocuments { get; }

    public TrafficLog Traffic { get; }

    /// <summary>Document that receives menu / toolbar commands (docked or floating).</summary>
    [ObservableProperty] private PollDocumentViewModel? _activeDocument;

    /// <summary>Selected tab in the main document strip.</summary>
    [ObservableProperty] private PollDocumentViewModel? _selectedDockedDocument;

    [ObservableProperty] private string _licenseBanner = string.Empty;

    [ObservableProperty] private bool _isLicenseBlocking;

    /// <summary>Trial/expired: show key entry. Hidden when a real license is active.</summary>
    [ObservableProperty] private bool _isLicenseStripVisible;

    /// <summary>Key + Activate controls (not shown for licensed states).</summary>
    [ObservableProperty] private bool _showLicenseActivationControls;

    /// <summary>Only for development keys (<c>MM-DEV-…</c>).</summary>
    [ObservableProperty] private bool _showLicenseDeactivate;

    [ObservableProperty] private string _licenseKeyInput = string.Empty;

    [ObservableProperty] private string _licenseFeedback = string.Empty;

    [ObservableProperty] private bool _showTraffic = true;

    [ObservableProperty] private bool _isTrafficRecording;

    [ObservableProperty] private bool _canStartTrafficRecording = true;

    [ObservableProperty] private string _trafficRecordingStatus = "Not recording";

    [ObservableProperty] private bool _isDataLogging;

    [ObservableProperty] private bool _canStartDataLogging = true;

    [ObservableProperty] private string _dataLoggingStatus = "Data log idle";

    public DataLogger DataLogger { get; } = new();

    [ObservableProperty] private string _documentStripHint =
        "Each tab is a separate Modbus session. Use Undock to float a window inside the app.";

    /// <summary>Raised when a document should open as a floating owned window.</summary>
    public event EventHandler<PollDocumentViewModel>? UndockRequested;

    /// <summary>Raised when a floating window should be closed because the document redocked or closed.</summary>
    public event EventHandler<PollDocumentViewModel>? FloatingWindowCloseRequested;

    partial void OnSelectedDockedDocumentChanged(PollDocumentViewModel? value)
    {
        if (value is not null && !value.IsFloating)
        {
            ActiveDocument = value;
        }
    }

    [RelayCommand]
    private void AddDocument()
    {
        // Always keep at least one document so the shell is usable (activate, edit settings).
        // Extra tabs stay gated by the trial/license paywall.
        if (IsLicenseBlocking && Documents.Count > 0)
        {
            LicenseFeedback = "Trial expired — activate a license to open more windows.";
            return;
        }

        try
        {
            var doc = new PollDocumentViewModel(_services.SessionFactory, _nextDocument++);
            AttachDocumentLogging(doc);
            Documents.Add(doc);
            SelectedDockedDocument = doc;
            ActiveDocument = doc;
        }
        catch (Exception ex)
        {
            LicenseFeedback = $"Could not create document: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task CloseDocumentAsync(PollDocumentViewModel? document)
    {
        document ??= ActiveDocument;
        if (document is null)
        {
            return;
        }

        if (document.IsFloating)
        {
            FloatingWindowCloseRequested?.Invoke(this, document);
        }

        var wasSelected = SelectedDockedDocument == document;
        var wasActive = ActiveDocument == document;
        DetachDocumentLogging(document);
        Documents.Remove(document);
        await document.DisposeAsync();

        if (wasSelected)
        {
            SelectedDockedDocument = DockedDocuments.LastOrDefault();
        }

        if (wasActive)
        {
            ActiveDocument = SelectedDockedDocument ?? Documents.LastOrDefault();
        }
    }

    [RelayCommand]
    private void UndockDocument(PollDocumentViewModel? document)
    {
        document ??= SelectedDockedDocument ?? ActiveDocument;
        if (document is null || document.IsFloating)
        {
            return;
        }

        document.IsFloating = true;
        RebuildDockedDocuments();
        if (SelectedDockedDocument == document || SelectedDockedDocument is null)
        {
            SelectedDockedDocument = DockedDocuments.LastOrDefault();
        }

        ActiveDocument = document;
        UndockRequested?.Invoke(this, document);
    }

    [RelayCommand]
    private void RedockDocument(PollDocumentViewModel? document)
    {
        document ??= ActiveDocument;
        if (document is null || !document.IsFloating)
        {
            return;
        }

        FloatingWindowCloseRequested?.Invoke(this, document);
        document.IsFloating = false;
        RebuildDockedDocuments();
        SelectedDockedDocument = document;
        ActiveDocument = document;
    }

    [RelayCommand]
    private void ActivateDocument(PollDocumentViewModel? document)
    {
        if (document is null)
        {
            return;
        }

        ActiveDocument = document;
        if (!document.IsFloating)
        {
            SelectedDockedDocument = document;
        }
    }

    [RelayCommand]
    private async Task ConnectSelectedAsync()
    {
        if (IsLicenseBlocking || ActiveDocument is null)
        {
            return;
        }

        await ActiveDocument.ConnectCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task DisconnectSelectedAsync()
    {
        if (ActiveDocument is null)
        {
            return;
        }

        await ActiveDocument.DisconnectCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task PollOnceSelectedAsync()
    {
        if (IsLicenseBlocking || ActiveDocument is null)
        {
            return;
        }

        await ActiveDocument.PollOnceCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private void ActivateLicense()
    {
        if (_services.License.TryActivate(LicenseKeyInput, out var message))
        {
            LicenseFeedback = message;
            LicenseKeyInput = string.Empty;
        }
        else
        {
            LicenseFeedback = message;
        }

        RefreshLicense();
        if (!IsLicenseBlocking && Documents.Count == 0)
        {
            AddDocument();
        }
    }

    [RelayCommand]
    private void DeactivateLicense()
    {
        _services.License.Deactivate();
        LicenseFeedback = "Development license deactivated.";
        RefreshLicense();
    }

    [RelayCommand]
    private void ClearTraffic() => Traffic.Clear();

    [RelayCommand]
    private void StopTrafficRecording()
    {
        Traffic.StopRecording();
        RefreshTrafficRecording();
    }

    public void StartTrafficRecording(string path)
    {
        Traffic.StartRecording(path);
        RefreshTrafficRecording();
    }

    public void SaveTrafficSnapshot(string path) => Traffic.SaveSnapshot(path);

    public void StartDataLogging(string path)
    {
        DataLogger.Start(path);
        RefreshDataLogging();
    }

    [RelayCommand]
    private void StopDataLogging()
    {
        DataLogger.Stop();
        RefreshDataLogging();
    }

    public async Task SaveWorkspaceAsync(string path)
    {
        var file = new WorkspaceFile
        {
            Documents = Documents.Select(d => d.ToWorkspaceDocument()).ToList()
        };
        await _services.Workspace.SaveAsync(path, file);
    }

    public async Task LoadWorkspaceAsync(string path)
    {
        var file = await _services.Workspace.LoadAsync(path);
        while (Documents.Count > 0)
        {
            await CloseDocumentAsync(Documents[0]);
        }

        foreach (var item in file.Documents)
        {
            var doc = new PollDocumentViewModel(_services.SessionFactory, _nextDocument++);
            doc.LoadFromWorkspace(item);
            AttachDocumentLogging(doc);
            Documents.Add(doc);
        }

        SelectedDockedDocument = DockedDocuments.FirstOrDefault();
        ActiveDocument = SelectedDockedDocument;
    }

    public AppServices Services => _services;

    public async ValueTask DisposeAsync()
    {
        _licenseTimer.Stop();
        Traffic.StopRecording();
        DataLogger.Stop();
        foreach (var doc in Documents.ToList())
        {
            if (doc.IsFloating)
            {
                FloatingWindowCloseRequested?.Invoke(this, doc);
            }

            DetachDocumentLogging(doc);
            await doc.DisposeAsync();
        }

        Documents.Clear();
        DockedDocuments.Clear();
    }

    private void RefreshTrafficRecording()
    {
        IsTrafficRecording = Traffic.IsRecording;
        CanStartTrafficRecording = !Traffic.IsRecording;
        TrafficRecordingStatus = Traffic.IsRecording
            ? $"Recording → {Traffic.RecordingPath}"
            : "Not recording";
    }

    private void RefreshDataLogging()
    {
        IsDataLogging = DataLogger.IsLogging;
        CanStartDataLogging = !DataLogger.IsLogging;
        DataLoggingStatus = DataLogger.IsLogging
            ? $"Data log → {DataLogger.Path} ({DataLogger.RowsWritten} rows)"
            : "Data log idle";
    }

    private void AttachDocumentLogging(PollDocumentViewModel document) =>
        document.SamplesUpdated += OnDocumentSamplesUpdated;

    private void DetachDocumentLogging(PollDocumentViewModel document) =>
        document.SamplesUpdated -= OnDocumentSamplesUpdated;

    private void OnDocumentSamplesUpdated(object? sender, EventArgs e)
    {
        if (!DataLogger.IsLogging || sender is not PollDocumentViewModel document)
        {
            return;
        }

        var samples = document.CaptureSamples();
        if (samples.Count == 0)
        {
            return;
        }

        DataLogger.Append(samples);
        Dispatcher.UIThread.Post(RefreshDataLogging);
    }

    private void OnDocumentsChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        RebuildDockedDocuments();

    private void RebuildDockedDocuments()
    {
        var docked = Documents.Where(d => !d.IsFloating).ToList();
        for (var i = DockedDocuments.Count - 1; i >= 0; i--)
        {
            if (!docked.Contains(DockedDocuments[i]))
            {
                DockedDocuments.RemoveAt(i);
            }
        }

        foreach (var doc in docked)
        {
            if (!DockedDocuments.Contains(doc))
            {
                DockedDocuments.Add(doc);
            }
        }

        // Keep order aligned with Documents.
        for (var i = 0; i < docked.Count; i++)
        {
            var currentIndex = DockedDocuments.IndexOf(docked[i]);
            if (currentIndex >= 0 && currentIndex != i)
            {
                DockedDocuments.Move(currentIndex, i);
            }
        }
    }

    private async Task StopAllPollingAsync()
    {
        foreach (var doc in Documents)
        {
            await doc.StopPollingCommand.ExecuteAsync(null);
            await doc.DisconnectCommand.ExecuteAsync(null);
        }
    }

    private void RefreshLicense()
    {
        var status = _services.License.Current;
        LicenseBanner = status.Message;
        IsLicenseBlocking = !status.CanUseApp;

        var isLicensed = status.Kind == LicenseKind.Licensed;
        ShowLicenseDeactivate = isLicensed && status.IsDevelopmentLicense;
        ShowLicenseActivationControls = !isLicensed;
        // Real licenses hide the strip; trial/expired and development licenses keep it.
        IsLicenseStripVisible = !isLicensed || status.IsDevelopmentLicense;

        if (isLicensed && !status.IsDevelopmentLicense)
        {
            LicenseFeedback = string.Empty;
        }
    }
}

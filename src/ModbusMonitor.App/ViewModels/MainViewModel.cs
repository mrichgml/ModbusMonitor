using System.Collections.ObjectModel;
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
        AddDocument();

        _services.License.StatusChanged += (_, _) => Dispatcher.UIThread.Post(RefreshLicense);
        RefreshLicense();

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
    }

    public ObservableCollection<PollDocumentViewModel> Documents { get; }

    public TrafficLog Traffic { get; }

    [ObservableProperty] private PollDocumentViewModel? _selectedDocument;

    [ObservableProperty] private string _licenseBanner = string.Empty;

    [ObservableProperty] private bool _isLicenseBlocking;

    [ObservableProperty] private string _licenseKeyInput = string.Empty;

    [ObservableProperty] private string _licenseFeedback = string.Empty;

    [ObservableProperty] private bool _showTraffic = true;

    [RelayCommand]
    private void AddDocument()
    {
        if (IsLicenseBlocking)
        {
            LicenseFeedback = "Trial expired — activate a license to open more windows.";
            return;
        }

        var doc = new PollDocumentViewModel(_services.SessionFactory, _nextDocument++);
        Documents.Add(doc);
        SelectedDocument = doc;
    }

    [RelayCommand]
    private async Task CloseDocumentAsync(PollDocumentViewModel? document)
    {
        document ??= SelectedDocument;
        if (document is null)
        {
            return;
        }

        Documents.Remove(document);
        await document.DisposeAsync();
        SelectedDocument = Documents.LastOrDefault();
    }

    [RelayCommand]
    private async Task ConnectSelectedAsync()
    {
        if (IsLicenseBlocking || SelectedDocument is null)
        {
            return;
        }

        await SelectedDocument.ConnectCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task DisconnectSelectedAsync()
    {
        if (SelectedDocument is null)
        {
            return;
        }

        await SelectedDocument.DisconnectCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task PollOnceSelectedAsync()
    {
        if (IsLicenseBlocking || SelectedDocument is null)
        {
            return;
        }

        await SelectedDocument.PollOnceCommand.ExecuteAsync(null);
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
    }

    [RelayCommand]
    private void ClearTraffic() => Traffic.Clear();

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
            Documents.Add(doc);
        }

        SelectedDocument = Documents.FirstOrDefault();
    }

    public AppServices Services => _services;

    public async ValueTask DisposeAsync()
    {
        _licenseTimer.Stop();
        foreach (var doc in Documents.ToList())
        {
            await doc.DisposeAsync();
        }

        Documents.Clear();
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
    }
}

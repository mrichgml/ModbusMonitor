using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Transport;
using ModbusMonitor.Simulator.Core;

namespace ModbusMonitor.App.Simulator.ViewModels;

/// <summary>
/// Tabbed MDI of independent slave simulator instances (docked + floating).
/// </summary>
public sealed partial class SimulatorWorkspaceViewModel : ObservableObject, IAsyncDisposable
{
    private int _nextInstance = 1;

    public SimulatorWorkspaceViewModel()
    {
        Documents = [];
        DockedDocuments = [];
        Documents.CollectionChanged += OnDocumentsChanged;
        AddDocument();
    }

    public ObservableCollection<SimulatorViewModel> Documents { get; }

    public ObservableCollection<SimulatorViewModel> DockedDocuments { get; }

    [ObservableProperty] private SimulatorViewModel? _activeDocument;

    [ObservableProperty] private SimulatorViewModel? _selectedDockedDocument;

    public event EventHandler<SimulatorViewModel>? UndockRequested;

    public event EventHandler<SimulatorViewModel>? FloatingWindowCloseRequested;

    partial void OnSelectedDockedDocumentChanged(SimulatorViewModel? value)
    {
        if (value is not null && !value.IsFloating)
        {
            ActiveDocument = value;
        }
    }

    [RelayCommand]
    public void AddDocument()
    {
        var number = _nextInstance++;
        var usedPorts = Documents.Select(d => d.GetEndpointSnapshot().Port);
        var loadSaved = Documents.Count == 0;
        int? suggestedPort = loadSaved
            ? null
            : SimulatorBindConflict.SuggestListenPort(502, usedPorts);

        var doc = new SimulatorViewModel(number, loadSaved, suggestedPort, DescribeConflict);
        Documents.Add(doc);
        SelectedDockedDocument = doc;
        ActiveDocument = doc;
    }

    [RelayCommand]
    public async Task CloseDocumentAsync(SimulatorViewModel? document)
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
    public void UndockDocument(SimulatorViewModel? document)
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
    public void RedockDocument(SimulatorViewModel? document)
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
    public void ActivateDocument(SimulatorViewModel? document)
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

    public async ValueTask DisposeAsync()
    {
        foreach (var doc in Documents.ToList())
        {
            await doc.DisposeAsync();
        }

        Documents.Clear();
        DockedDocuments.Clear();
    }

    private string? DescribeConflict(SimulatorViewModel requester, SimulatorConfig candidate)
    {
        var occupied = Documents
            .Where(d => d != requester && d.IsRunning)
            .Select(d => d.GetEndpointSnapshot())
            .ToList();

        var amongSims = SimulatorBindConflict.DescribeAgainst(candidate, occupied);
        if (amongSims is not null)
        {
            return $"{requester.TabTitle}: {amongSims}";
        }

        if (candidate.Transport == SimulatorTransport.SerialRtu &&
            !string.IsNullOrWhiteSpace(candidate.SerialPortName) &&
            SerialPortGate.IsHeld(candidate.SerialPortName))
        {
            return $"serial port {candidate.SerialPortName} is already in use by another session";
        }

        return null;
    }

    private void OnDocumentsChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        RebuildDockedDocuments();

    private void RebuildDockedDocuments()
    {
        DockedDocuments.Clear();
        foreach (var doc in Documents.Where(d => !d.IsFloating))
        {
            DockedDocuments.Add(doc);
        }
    }
}

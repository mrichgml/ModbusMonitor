using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ModbusMonitor.App.ViewModels;
using ModbusMonitor.Core.Enums;

namespace ModbusMonitor.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    private async void OnConnectionSetup(object? sender, RoutedEventArgs e)
    {
        if (Vm?.SelectedDocument is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var editor = new ConnectionEditorViewModel(Vm.SelectedDocument.Connection);
        var window = new ConnectionEditorWindow(editor);
        var result = await window.ShowDialog<bool>(this);
        if (result)
        {
            Vm.SelectedDocument.ApplyConnection(editor.ToSettings());
        }
    }

    private async void OnPollDefinition(object? sender, RoutedEventArgs e)
    {
        if (Vm?.SelectedDocument is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var editor = new PollDefinitionEditorViewModel(Vm.SelectedDocument.Definition);
        var window = new PollDefinitionEditorWindow(editor);
        var result = await window.ShowDialog<bool>(this);
        if (result)
        {
            Vm.SelectedDocument.ApplyDefinition(editor.ToDefinition());
        }
    }

    private async void OnWriteValue(object? sender, RoutedEventArgs e)
    {
        if (Vm?.SelectedDocument?.SelectedCell is null || Vm.IsLicenseBlocking)
        {
            return;
        }

        var cell = Vm.SelectedDocument.SelectedCell;
        var window = new WriteValueWindow(
            $"Write address {cell.Address} ({cell.Format})",
            cell.DisplayValue);
        var ok = await window.ShowDialog<bool>(this);
        if (!ok || window.Result is null)
        {
            return;
        }

        try
        {
            await Vm.SelectedDocument.WriteValueAsync(window.Result);
        }
        catch (Exception ex)
        {
            Vm.SelectedDocument.LastError = ex.Message;
        }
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

    private void OnFormatUnsigned(object? sender, RoutedEventArgs e) =>
        Vm?.SelectedDocument?.SetCellFormat(DisplayFormat.Unsigned16);

    private void OnFormatSigned(object? sender, RoutedEventArgs e) =>
        Vm?.SelectedDocument?.SetCellFormat(DisplayFormat.Signed16);

    private void OnFormatHex(object? sender, RoutedEventArgs e) =>
        Vm?.SelectedDocument?.SetCellFormat(DisplayFormat.Hex16);

    private void OnFormatFloat(object? sender, RoutedEventArgs e) =>
        Vm?.SelectedDocument?.SetCellFormat(DisplayFormat.Float32BigEndian);

    private void OnFormatInt32(object? sender, RoutedEventArgs e) =>
        Vm?.SelectedDocument?.SetCellFormat(DisplayFormat.Int32BigEndian);
}

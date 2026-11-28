using System.Collections.ObjectModel;

namespace ModbusMonitor.App.ViewModels;

/// <summary>
/// One horizontal row in the multi-column register grid.
/// </summary>
public sealed class RegisterRowViewModel : ViewModelBase
{
    public RegisterRowViewModel(IEnumerable<RegisterSlotViewModel> slots)
    {
        foreach (var slot in slots)
        {
            Slots.Add(slot);
        }
    }

    public ObservableCollection<RegisterSlotViewModel> Slots { get; } = [];
}

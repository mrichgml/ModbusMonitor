using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace ModbusMonitor.App.Simulator.ViewModels;

/// <summary>Dialog VM for configuring a pattern on one register or a contiguous group.</summary>
public sealed class PatternConfigViewModel : SimulatorViewModelBase
{
    public PatternConfigViewModel(
        PatternRuleViewModel rule,
        Array patternKinds,
        Array jumpPatternKinds)
    {
        Rule = rule;
        PatternKinds = patternKinds;
        JumpPatternKinds = jumpPatternKinds;
        AcceptCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true));
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
    }

    public event EventHandler<bool>? CloseRequested;

    public PatternRuleViewModel Rule { get; }

    public Array PatternKinds { get; }

    public Array JumpPatternKinds { get; }

    public string RangeDescription
    {
        get
        {
            var table = Rule.TableLabel;
            if (Rule.Count <= 1)
            {
                return $"{table} {Rule.StartAddress} (single register)";
            }

            return $"{table} {Rule.StartAddress}–{Rule.StartAddress + Rule.Count - 1} ({Rule.Count} registers)";
        }
    }

    public ICommand AcceptCommand { get; }

    public ICommand CancelCommand { get; }
}

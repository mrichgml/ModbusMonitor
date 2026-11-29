using System.Buffers.Binary;
using System.Text;

namespace ModbusMonitor.Simulator.Core.Patterns;

/// <summary>
/// Generates / advances register and coil pattern values for the simulator.
/// Each pattern rule keeps independent tick / jump / walk state.
/// </summary>
public sealed class RegisterPatternEngine
{
    private readonly Random _random = new();
    private readonly Dictionary<string, ChannelState> _channels = new(StringComparer.Ordinal);

    /// <summary>Tick of the first active register channel (compat for single-pattern callers).</summary>
    public long Tick => _channels.TryGetValue("r:0", out var c) ? c.Tick : 0;

    /// <summary>Whether the first active register channel has jumped.</summary>
    public bool HasJumped => _channels.TryGetValue("r:0", out var c) && c.Jumped;

    public void Reset() => _channels.Clear();

    public void ApplyRegisters(Span<ushort> table, RegisterPatternSettings settings, bool advanceTick) =>
        ApplyRegisters(table, [settings], advanceTick);

    public void ApplyRegisters(
        Span<ushort> table,
        IReadOnlyList<RegisterPatternSettings> patterns,
        bool advanceTick)
    {
        for (var i = 0; i < patterns.Count; i++)
        {
            ApplyOneRegisterPattern(table, patterns[i], $"r:{i}", advanceTick);
        }
    }

    public void ApplyCoils(Span<bool> table, CoilPatternSettings settings, bool advanceTick) =>
        ApplyCoils(table, [settings], advanceTick);

    public void ApplyCoils(
        Span<bool> table,
        IReadOnlyList<CoilPatternSettings> patterns,
        bool advanceTick)
    {
        for (var i = 0; i < patterns.Count; i++)
        {
            ApplyOneCoilPattern(table, patterns[i], $"c:{i}", advanceTick);
        }
    }

    private void ApplyOneRegisterPattern(
        Span<ushort> table,
        RegisterPatternSettings settings,
        string channelKey,
        bool advanceTick)
    {
        if (settings.Kind == RegisterPatternKind.Manual || settings.Count <= 0)
        {
            return;
        }

        var start = Math.Clamp(settings.StartAddress, 0, Math.Max(0, table.Length - 1));
        var count = Math.Min(settings.Count, table.Length - start);
        if (count <= 0)
        {
            return;
        }

        var slice = table.Slice(start, count);
        var channel = GetOrCreate(channelKey);
        EnsureState(channel, count);

        var active = ResolveActiveRegisterKind(settings, channel);
        FillRegisters(slice, settings, active, channel);

        if (advanceTick)
        {
            channel.Tick++;
            if (settings.Kind == RegisterPatternKind.TimedJump &&
                !channel.Jumped &&
                channel.Tick >= Math.Max(1, settings.JumpAfterTicks))
            {
                channel.Jumped = true;
                if (settings.JumpToConstant)
                {
                    slice.Fill(settings.JumpConstantValue);
                    for (var i = 0; i < count; i++)
                    {
                        channel.State![i] = settings.JumpConstantValue;
                    }
                }
                else
                {
                    var after = ResolveActiveRegisterKind(settings, channel);
                    FillRegisters(slice, settings, after, channel);
                }
            }
        }
    }

    private void ApplyOneCoilPattern(
        Span<bool> table,
        CoilPatternSettings settings,
        string channelKey,
        bool advanceTick)
    {
        if (settings.Kind == CoilPatternKind.Manual || settings.Count <= 0)
        {
            return;
        }

        var start = Math.Clamp(settings.StartAddress, 0, Math.Max(0, table.Length - 1));
        var count = Math.Min(settings.Count, table.Length - start);
        if (count <= 0)
        {
            return;
        }

        var slice = table.Slice(start, count);
        var channel = GetOrCreate(channelKey);
        EnsureCoilState(channel, count);

        var active = ResolveActiveCoilKind(settings, channel);
        FillCoils(slice, settings, active, channel);

        if (advanceTick)
        {
            channel.Tick++;
            if (settings.Kind == CoilPatternKind.TimedJump &&
                !channel.Jumped &&
                channel.Tick >= Math.Max(1, settings.JumpAfterTicks))
            {
                channel.Jumped = true;
                if (settings.JumpToConstant)
                {
                    slice.Fill(settings.JumpConstantValue);
                    for (var i = 0; i < count; i++)
                    {
                        channel.CoilState![i] = settings.JumpConstantValue;
                    }
                }
            }
        }
    }

    private ChannelState GetOrCreate(string key)
    {
        if (!_channels.TryGetValue(key, out var channel))
        {
            channel = new ChannelState();
            _channels[key] = channel;
        }

        return channel;
    }

    private static RegisterPatternKind ResolveActiveRegisterKind(
        RegisterPatternSettings settings,
        ChannelState channel)
    {
        if (settings.Kind != RegisterPatternKind.TimedJump)
        {
            return settings.Kind;
        }

        if (!channel.Jumped)
        {
            return settings.PrimaryKind == RegisterPatternKind.TimedJump
                ? RegisterPatternKind.Sine
                : settings.PrimaryKind;
        }

        if (settings.JumpToConstant)
        {
            return RegisterPatternKind.Constant;
        }

        if (!settings.ContinueAfterJump)
        {
            return RegisterPatternKind.Manual;
        }

        return settings.JumpToKind == RegisterPatternKind.TimedJump
            ? RegisterPatternKind.Constant
            : settings.JumpToKind;
    }

    private static CoilPatternKind ResolveActiveCoilKind(
        CoilPatternSettings settings,
        ChannelState channel)
    {
        if (settings.Kind != CoilPatternKind.TimedJump)
        {
            return settings.Kind;
        }

        if (!channel.Jumped)
        {
            return settings.PrimaryKind == CoilPatternKind.TimedJump
                ? CoilPatternKind.Pulse
                : settings.PrimaryKind;
        }

        if (settings.JumpToConstant)
        {
            return CoilPatternKind.Constant;
        }

        if (!settings.ContinueAfterJump)
        {
            return CoilPatternKind.Manual;
        }

        return settings.JumpToKind == CoilPatternKind.TimedJump
            ? CoilPatternKind.Constant
            : settings.JumpToKind;
    }

    private void FillRegisters(
        Span<ushort> slice,
        RegisterPatternSettings s,
        RegisterPatternKind kind,
        ChannelState channel)
    {
        var tick = channel.Tick;
        var period = Math.Max(1.0, s.PeriodTicks);
        var spatial = s.SpatialPeriod <= 0 ? 0 : s.SpatialPeriod;
        var phase = s.PhaseDegrees * Math.PI / 180.0;
        var duty = Math.Clamp(s.DutyPercent, 1, 99) / 100.0;
        var min = (ushort)Math.Clamp(Math.Round(s.Min), 0, 65535);
        var max = (ushort)Math.Clamp(Math.Round(s.Max), 0, 65535);
        if (max < min)
        {
            (min, max) = (max, min);
        }

        switch (kind)
        {
            case RegisterPatternKind.Manual:
                break;

            case RegisterPatternKind.Constant:
                {
                    var v = s.Kind == RegisterPatternKind.TimedJump && channel.Jumped && s.JumpToConstant
                        ? s.JumpConstantValue
                        : min;
                    slice.Fill(v);
                    break;
                }

            case RegisterPatternKind.Random:
                for (var i = 0; i < slice.Length; i++)
                {
                    slice[i] = (ushort)_random.Next(min, max + 1);
                }

                break;

            case RegisterPatternKind.Increment:
                {
                    var step = (int)Math.Max(1, Math.Round(s.Step));
                    for (var i = 0; i < slice.Length; i++)
                    {
                        if (tick == 0)
                        {
                            slice[i] = min;
                        }
                        else
                        {
                            var next = channel.State![i] + step;
                            slice[i] = next > max ? min : (ushort)next;
                        }

                        channel.State![i] = slice[i];
                    }

                    break;
                }

            case RegisterPatternKind.Decrement:
                {
                    var step = (int)Math.Max(1, Math.Round(s.Step));
                    for (var i = 0; i < slice.Length; i++)
                    {
                        if (tick == 0)
                        {
                            slice[i] = max;
                        }
                        else
                        {
                            var next = channel.State![i] - step;
                            slice[i] = next < min ? max : (ushort)next;
                        }

                        channel.State![i] = slice[i];
                    }

                    break;
                }

            case RegisterPatternKind.Ramp:
                for (var i = 0; i < slice.Length; i++)
                {
                    var t = slice.Length <= 1 ? 0 : (double)i / (slice.Length - 1);
                    slice[i] = (ushort)Math.Round(min + (max - min) * t);
                }

                break;

            case RegisterPatternKind.Sine:
                for (var i = 0; i < slice.Length; i++)
                {
                    var spatialPhase = spatial <= 0 ? 0 : 2 * Math.PI * i / spatial;
                    var angle = 2 * Math.PI * (tick / period) + phase + spatialPhase;
                    var value = s.Mid + s.Amplitude * Math.Sin(angle);
                    slice[i] = ClampU16(value);
                }

                break;

            case RegisterPatternKind.Sawtooth:
                for (var i = 0; i < slice.Length; i++)
                {
                    var spatialPhase = spatial <= 0 ? 0 : i / spatial;
                    var frac = Fract((tick / period) + spatialPhase + s.PhaseDegrees / 360.0);
                    var value = s.Mid - s.Amplitude + 2 * s.Amplitude * frac;
                    slice[i] = ClampU16(value);
                }

                break;

            case RegisterPatternKind.Triangle:
                for (var i = 0; i < slice.Length; i++)
                {
                    var spatialPhase = spatial <= 0 ? 0 : i / spatial;
                    var frac = Fract((tick / period) + spatialPhase + s.PhaseDegrees / 360.0);
                    var tri = frac < 0.5 ? frac * 2 : (1 - frac) * 2;
                    var value = s.Mid - s.Amplitude + 2 * s.Amplitude * tri;
                    slice[i] = ClampU16(value);
                }

                break;

            case RegisterPatternKind.Square:
                for (var i = 0; i < slice.Length; i++)
                {
                    var spatialPhase = spatial <= 0 ? 0 : i / spatial;
                    var frac = Fract((tick / period) + spatialPhase + s.PhaseDegrees / 360.0);
                    var value = frac < duty ? s.Mid + s.Amplitude : s.Mid - s.Amplitude;
                    slice[i] = ClampU16(value);
                }

                break;

            case RegisterPatternKind.Ascii:
                {
                    var bytes = Encoding.ASCII.GetBytes(s.AsciiText ?? string.Empty);
                    for (var i = 0; i < slice.Length; i++)
                    {
                        var bi = i * 2;
                        byte hi = bi < bytes.Length ? bytes[bi] : (byte)0;
                        byte lo = bi + 1 < bytes.Length ? bytes[bi + 1] : (byte)0;
                        slice[i] = (ushort)((hi << 8) | lo);
                    }

                    break;
                }

            case RegisterPatternKind.AddressMirror:
                for (var i = 0; i < slice.Length; i++)
                {
                    slice[i] = ClampU16(s.StartAddress + i + s.Offset);
                }

                break;

            case RegisterPatternKind.BitWalk:
                {
                    var bit = (int)(tick % 16);
                    var word = (ushort)(1 << bit);
                    slice.Fill(word);
                    break;
                }

            case RegisterPatternKind.RandomWalk:
                for (var i = 0; i < slice.Length; i++)
                {
                    var cur = tick == 0 ? (int)Math.Round((min + max) / 2.0) : channel.State![i];
                    var delta = _random.Next(0, 2) == 0
                        ? -(int)Math.Max(1, Math.Round(s.Step))
                        : (int)Math.Max(1, Math.Round(s.Step));
                    var next = Math.Clamp(cur + delta, min, max);
                    slice[i] = (ushort)next;
                    channel.State![i] = slice[i];
                }

                break;

            case RegisterPatternKind.Float32Sine:
                {
                    Span<byte> bytes = stackalloc byte[4];
                    for (var i = 0; i + 1 < slice.Length; i += 2)
                    {
                        var spatialPhase = spatial <= 0 ? 0 : 2 * Math.PI * (i / 2.0) / Math.Max(1, spatial / 2);
                        var angle = 2 * Math.PI * (tick / period) + phase + spatialPhase;
                        var f = (float)(s.Mid + s.Amplitude * Math.Sin(angle));
                        BinaryPrimitives.WriteSingleBigEndian(bytes, f);
                        slice[i] = BinaryPrimitives.ReadUInt16BigEndian(bytes);
                        slice[i + 1] = BinaryPrimitives.ReadUInt16BigEndian(bytes[2..]);
                    }

                    break;
                }
        }
    }

    private void FillCoils(
        Span<bool> slice,
        CoilPatternSettings s,
        CoilPatternKind kind,
        ChannelState channel)
    {
        var tick = channel.Tick;
        var period = Math.Max(1.0, s.PeriodTicks);
        var duty = Math.Clamp(s.DutyPercent, 1, 99) / 100.0;

        switch (kind)
        {
            case CoilPatternKind.Manual:
                break;
            case CoilPatternKind.Constant:
                slice.Fill(s.Kind == CoilPatternKind.TimedJump && channel.Jumped && s.JumpToConstant
                    ? s.JumpConstantValue
                    : s.ConstantValue);
                break;
            case CoilPatternKind.Random:
                for (var i = 0; i < slice.Length; i++)
                {
                    slice[i] = _random.Next(0, 2) == 1;
                }

                break;
            case CoilPatternKind.Toggle:
                {
                    var on = (tick % 2) == 0;
                    slice.Fill(on);
                    break;
                }
            case CoilPatternKind.WalkingOne:
                {
                    var idx = (int)(tick % Math.Max(1, slice.Length));
                    slice.Clear();
                    slice[idx] = true;
                    break;
                }
            case CoilPatternKind.Pulse:
                {
                    var frac = Fract(tick / period);
                    slice.Fill(frac < duty);
                    break;
                }
            case CoilPatternKind.SineThreshold:
                for (var i = 0; i < slice.Length; i++)
                {
                    var angle = 2 * Math.PI * (tick / period) + 2 * Math.PI * i / Math.Max(1, slice.Length);
                    var v = s.Mid + s.Amplitude * Math.Sin(angle);
                    slice[i] = v >= 0.5;
                }

                break;
        }
    }

    private static void EnsureState(ChannelState channel, int count)
    {
        if (channel.State is null || channel.State.Length != count)
        {
            channel.State = new ushort[count];
        }
    }

    private static void EnsureCoilState(ChannelState channel, int count)
    {
        if (channel.CoilState is null || channel.CoilState.Length != count)
        {
            channel.CoilState = new bool[count];
        }
    }

    private static ushort ClampU16(double value) =>
        (ushort)Math.Clamp(Math.Round(value), 0, 65535);

    private static double Fract(double x)
    {
        var f = x - Math.Floor(x);
        return f < 0 ? f + 1 : f;
    }

    private sealed class ChannelState
    {
        public long Tick;
        public bool Jumped;
        public ushort[]? State;
        public bool[]? CoilState;
    }
}

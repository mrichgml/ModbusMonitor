using ModbusMonitor.Simulator.Core.Patterns;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class RegisterPatternEngineTests
{
    [TestMethod]
    public void Sine_Produces_Varying_Values()
    {
        var engine = new RegisterPatternEngine();
        var table = new ushort[8];
        var settings = new RegisterPatternSettings
        {
            Kind = RegisterPatternKind.Sine,
            StartAddress = 0,
            Count = 8,
            Mid = 1000,
            Amplitude = 500,
            PeriodTicks = 20,
            SpatialPeriod = 8
        };

        engine.ApplyRegisters(table, settings, advanceTick: true);
        var first = table.ToArray();
        engine.ApplyRegisters(table, settings, advanceTick: true);
        CollectionAssert.AreNotEqual(first, table);
    }

    [TestMethod]
    public void Sawtooth_Rises_Within_Period()
    {
        var engine = new RegisterPatternEngine();
        var table = new ushort[1];
        var settings = new RegisterPatternSettings
        {
            Kind = RegisterPatternKind.Sawtooth,
            Count = 1,
            Mid = 50,
            Amplitude = 50,
            PeriodTicks = 10
        };

        engine.ApplyRegisters(table, settings, advanceTick: true);
        var a = table[0];
        for (var i = 0; i < 3; i++)
        {
            engine.ApplyRegisters(table, settings, advanceTick: true);
        }

        Assert.IsTrue(table[0] >= a, $"Expected sawtooth to rise: {a} -> {table[0]}");
    }

    [TestMethod]
    public void TimedJump_Switches_To_Constant()
    {
        var engine = new RegisterPatternEngine();
        var table = new ushort[4];
        var settings = new RegisterPatternSettings
        {
            Kind = RegisterPatternKind.TimedJump,
            PrimaryKind = RegisterPatternKind.Sine,
            JumpAfterTicks = 3,
            JumpToConstant = true,
            JumpConstantValue = 4242,
            Count = 4,
            Mid = 100,
            Amplitude = 50,
            PeriodTicks = 20
        };

        engine.ApplyRegisters(table, settings, advanceTick: true);
        engine.ApplyRegisters(table, settings, advanceTick: true);
        Assert.IsFalse(engine.HasJumped);

        engine.ApplyRegisters(table, settings, advanceTick: true);
        Assert.IsTrue(engine.HasJumped);
        for (var i = 0; i < table.Length; i++)
        {
            Assert.AreEqual((ushort)4242, table[i]);
        }
    }

    [TestMethod]
    public void TimedJump_Switches_Pattern_Kind()
    {
        var engine = new RegisterPatternEngine();
        var table = new ushort[4];
        var settings = new RegisterPatternSettings
        {
            Kind = RegisterPatternKind.TimedJump,
            PrimaryKind = RegisterPatternKind.Sine,
            JumpAfterTicks = 2,
            JumpToKind = RegisterPatternKind.Constant,
            JumpToConstant = false,
            ContinueAfterJump = true,
            Count = 4,
            Min = 7,
            Mid = 100,
            Amplitude = 40,
            PeriodTicks = 16
        };

        engine.ApplyRegisters(table, settings, advanceTick: true);
        Assert.IsFalse(engine.HasJumped);

        engine.ApplyRegisters(table, settings, advanceTick: true);
        Assert.IsTrue(engine.HasJumped);
        Assert.AreEqual((ushort)7, table[0]);
    }

    [TestMethod]
    public void Ascii_Packs_Two_Chars_Per_Register()
    {
        var engine = new RegisterPatternEngine();
        var table = new ushort[3];
        engine.ApplyRegisters(table, new RegisterPatternSettings
        {
            Kind = RegisterPatternKind.Ascii,
            Count = 3,
            AsciiText = "ABCD"
        }, advanceTick: false);

        Assert.AreEqual((ushort)(('A' << 8) | 'B'), table[0]);
        Assert.AreEqual((ushort)(('C' << 8) | 'D'), table[1]);
        Assert.AreEqual((ushort)0, table[2]);
    }

    [TestMethod]
    public void Increment_Wraps_At_Max()
    {
        var engine = new RegisterPatternEngine();
        var table = new ushort[1];
        var settings = new RegisterPatternSettings
        {
            Kind = RegisterPatternKind.Increment,
            Count = 1,
            Min = 0,
            Max = 2,
            Step = 1
        };

        engine.ApplyRegisters(table, settings, advanceTick: true);
        engine.ApplyRegisters(table, settings, advanceTick: true);
        engine.ApplyRegisters(table, settings, advanceTick: true);
        Assert.AreEqual((ushort)2, table[0]);
        engine.ApplyRegisters(table, settings, advanceTick: true);
        Assert.AreEqual((ushort)0, table[0]);
    }

    [TestMethod]
    public void Multiple_Rules_Animate_Independent_Registers()
    {
        var engine = new RegisterPatternEngine();
        var table = new ushort[4];
        var rules = new[]
        {
            new RegisterPatternSettings
            {
                Kind = RegisterPatternKind.Increment,
                StartAddress = 0,
                Count = 1,
                Min = 0,
                Max = 1000,
                Step = 5
            },
            new RegisterPatternSettings
            {
                Kind = RegisterPatternKind.Constant,
                StartAddress = 1,
                Count = 1,
                Min = 42
            },
            new RegisterPatternSettings
            {
                Kind = RegisterPatternKind.Random,
                StartAddress = 2,
                Count = 1,
                Min = 10,
                Max = 20
            }
        };

        engine.ApplyRegisters(table, rules, advanceTick: true);
        engine.ApplyRegisters(table, rules, advanceTick: true);
        engine.ApplyRegisters(table, rules, advanceTick: true);

        Assert.AreEqual((ushort)10, table[0]); // 0 → 5 → 10
        Assert.AreEqual((ushort)42, table[1]);
        Assert.IsTrue(table[2] is >= 10 and <= 20);
        Assert.AreEqual((ushort)0, table[3]); // untouched
    }
}

using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>Plan 13 Task 6: the standby altimeter's setting stepped from the Standby Instrument panel, as the Fenix's
/// ISIS panel steps its baro. Measured 2026-12-01 in flight: the knob's own input event lowered the setting one step on
/// its _Inc and on its _Dec alike, while the aircraft's <c>INI_ISIS_BARO_PLUS_COMMAND</c> raised it one step and
/// <c>INI_ISIS_BARO_MINUS_COMMAND</c> lowered it one (0.3125 hPa a step, read from <c>KOHLSMAN SETTING MB:3</c>; the
/// captain's and the first officer's settings never moved).</summary>
public class A330PanelStandbyBaroTests
{
    private const string Inc = "A330_ISIS_BARO_INC", Dec = "A330_ISIS_BARO_DEC", ReadOut = "A330_ISIS_BARO";
    private static readonly IniA330Definition Def = new();

    [Fact]
    public void The_steps_follow_the_standby_baro_key_in_the_standby_instrument_panel()
    {
        var rows = Def.GetPanelControls()["Standby Instrument"];
        int std = rows.IndexOf("A330_ISIS_BARO_STD");
        Assert.True(std >= 0);
        Assert.Equal(new[] { Inc, Dec }, rows.Skip(std + 1).Take(2));
        Assert.Equal("ISIS Baro Inc", Def.GetVariables()[Inc].DisplayName);   // the Fenix's names
        Assert.Equal("ISIS Baro Dec", Def.GetVariables()[Dec].DisplayName);
        Assert.True(Def.GetVariables()[Inc].RenderAsButton);
    }

    private sealed class Io
    {
        public readonly List<string> Log = new();
        public A330PanelIo Panel => new()
        {
            CanCalc = () => true,
            TrySetInput = (e, v) => { Log.Add($"set {e} {v}"); return true; },
            Press = (e, ms) => Log.Add($"press {e}"),
            Calc = rpn => Log.Add($"calc {rpn}"),
            Cached = _ => null,
            ReadFresh = (k, ct) => Task.FromResult<double?>(null),
            Request = _ => { },
            Delay = _ => Task.CompletedTask,
        };
    }

    private sealed class BaroDef : IniA330Definition
    {
        public BaroDef(Io io) : base(A330ControlMap.Embedded) => PanelIo = _ => io.Panel;
    }

    [Theory]
    [InlineData(Inc, "calc 1 (>L:INI_ISIS_BARO_PLUS_COMMAND)", "ISIS Baro Inc pressed")]
    [InlineData(Dec, "calc 1 (>L:INI_ISIS_BARO_MINUS_COMMAND)", "ISIS Baro Dec pressed")]
    public void A_step_pulses_the_aircrafts_own_command_and_says_pressed(string key, string write, string sentence)
    {
        var io = new Io();
        var def = new BaroDef(io);
        var said = new A330PanelSetTests.Spoken();
        Assert.True(def.HandleUIVariableSet(key, 1, def.GetVariables()[key], new SimConnectManager(IntPtr.Zero), said));
        Assert.Equal(new[] { write }, io.Log);   // one command: never the knob's own event, whose both steps lower
        Assert.Equal(new[] { sentence }, said.Lines);
    }

    [Fact]
    public void The_setting_is_a_read_out_of_the_standby_altimeter()
    {
        Assert.Contains(ReadOut, Def.GetPanelDisplayVariables()["Standby Instrument"]);
        var v = Def.GetVariables()[ReadOut];
        Assert.Equal(("KOHLSMAN SETTING MB:3", SimVarType.SimVar, "millibars", "ISIS Baro"), (v.Name, v.Type, v.Units, v.DisplayName));
        Assert.True(v.ExcludeFromMonitorManager);   // shown, never spoken by itself: no Ctrl+M row
    }

    [Theory]
    [InlineData(1020.99609375, "1021 hPa, 30.15 inHg")]   // as read in flight on 2026-12-01
    [InlineData(1013.25, "1013 hPa, 29.92 inHg")]
    [InlineData(1020.05859375, "1020 hPa, 30.12 inHg")]
    public void The_read_out_says_both_units_as_the_instrument_draws_them(double mb, string shown)
    {
        foreach (string culture in new[] { "en-US", "de-DE", "sv-SE" })
        {
            Assert.Equal(shown, TestCulture.Run(culture, () => IniA330Definition.FormatStandbyBaro(mb)));
            Assert.Equal(shown, TestCulture.Run(culture, () => Def.TryGetDisplayOverride(ReadOut, mb, out string text) ? text : null));
        }
    }
}

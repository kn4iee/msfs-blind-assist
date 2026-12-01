using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>Plan 13 Task 7a: the clock's Chronometer and Reset keys. Measured 2026-12-01 in flight: their _Push and
/// _Release changed nothing (the owner's press from the panel had started no chronometer), while one set of 1 to
/// <c>AIRLINER_CLOCK_CHR</c> started it (<c>INI_CHRONO_RUNNING</c> and <c>INI_CHRONO_STARTED</c> 0 to 1), a second
/// set stopped it (running 0, started still 1), and one set of 1 to <c>AIRLINER_CLOCK_RST</c> reset it (started 0).</summary>
public class A330PanelClockTests
{
    private const string Chr = "A330_CLOCK_CHR", Rst = "A330_CLOCK_RST", State = "A330_CLOCK_CHR_STATE";
    private static readonly IniA330Definition Def = new();

    [Theory]
    [InlineData(Chr, "AIRLINER_CLOCK_CHR")]
    [InlineData(Rst, "AIRLINER_CLOCK_RST")]
    public void The_clocks_chronometer_keys_are_pressed_by_one_set_of_their_event(string key, string inputEvent)
    {
        var c = A330ControlMap.Embedded.Controls.Single(x => x.Key == key);
        Assert.Equal(new A330InputEventPressCall(inputEvent, 1), Assert.Single(A330Write.Press(c, 1).Calls));
    }

    [Theory]
    [InlineData(1, "Running")]
    [InlineData(0, "Stopped")]
    public void The_chronometer_key_says_what_the_chronometer_reads_after_its_press(double read, string sentence)
    {
        var io = new A330PanelSetTests.FakeIo { Fresh = read };
        var def = new A330PanelSetTests.Def(io, A330ControlMap.Embedded);
        var said = new A330PanelSetTests.Spoken();
        Assert.True(def.HandleUIVariableSet(Chr, 1, def.GetVariables()[Chr], new SimConnectManager(IntPtr.Zero), said));
        Assert.Equal(new[] { "set AIRLINER_CLOCK_CHR 1" }, io.Sent);   // one set: no _Push, no release
        Assert.Equal(new[] { State }, io.FreshKeys);                    // read back from the chronometer's own row
        Assert.Equal(new[] { sentence }, said.Lines);                   // said once, never "pressed" too
    }

    [Fact]
    public void The_reset_key_is_one_set_and_says_pressed()
    {
        var io = new A330PanelSetTests.FakeIo();
        var def = new A330PanelSetTests.Def(io, A330ControlMap.Embedded);
        var said = new A330PanelSetTests.Spoken();
        Assert.True(def.HandleUIVariableSet(Rst, 1, def.GetVariables()[Rst], new SimConnectManager(IntPtr.Zero), said));
        Assert.Equal(new[] { "set AIRLINER_CLOCK_RST 1" }, io.Sent);
        Assert.Equal(new[] { $"{def.GetVariables()[Rst].DisplayName} pressed" }, said.Lines);
    }

    [Fact]
    public void The_chronometers_state_shows_in_the_clocks_panel()
    {
        Assert.Contains(State, Def.GetPanelDisplayVariables()["Clocks"]);
        var v = Def.GetVariables()[State];
        Assert.Equal(("INI_CHRONO_RUNNING", SimVarType.LVar, "Chronometer State"), (v.Name, v.Type, v.DisplayName));
        Assert.Equal("Stopped", v.ValueDescriptions[0]);
        Assert.Equal("Running", v.ValueDescriptions[1]);
    }
}

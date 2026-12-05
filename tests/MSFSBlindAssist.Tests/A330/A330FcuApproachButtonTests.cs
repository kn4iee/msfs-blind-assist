using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>The A330 FCU's APPR button: what a press sends. A send cannot run here, so these pin the button's press
/// and that it takes the calculator path's gate, as every other calculator press of the FCU does.</summary>
public class A330FcuApproachButtonTests
{
    [Fact]
    public void APPR_presses_the_stock_approach_hold()
    {
        // 2026-12-04, in flight: six pulses of INI_APPROACH_BUTTON armed nothing, and the pilot's own Ctrl+A, the stock
        // approach hold, armed LOC and G/S at once (fma.log 22:51:50)
        var appr = IniA330Definition.AutopilotButtons.Single(b => b.key == "A330_APPR");
        Assert.Null(appr.pulse);
        Assert.Null(appr.inputEvent);
        Assert.Equal("AP_APR_HOLD", appr.keyEvent);
        Assert.Equal("(>K:AP_APR_HOLD)", IniA330Definition.KeyEventPress(appr.keyEvent!));
    }

    [Fact]
    public void Every_FCU_button_has_exactly_one_press()
    {
        foreach (var b in IniA330Definition.AutopilotButtons)
            Assert.True(new[] { b.pulse, b.inputEvent, b.keyEvent }.Count(p => p != null) == 1, $"{b.key} has not exactly one press");
    }

    [Fact]
    public void An_APPR_press_without_the_calculator_path_is_refused_aloud()
    {
        // no MobiFlight module here: the press is refused and says so, as the L:var pulses are (CanCalc)
        var def = new IniA330Definition();
        var vars = def.GetVariables();
        var sim = new SimConnectManager(IntPtr.Zero);
        var said = new SpeechCapture();
        Assert.True(def.HandleUIVariableSet("A330_APPR", 1, vars["A330_APPR"], sim, said));
        Assert.Equal(new[] { "APPR unavailable: the MobiFlight module is not responding." }, said.All);
    }
}

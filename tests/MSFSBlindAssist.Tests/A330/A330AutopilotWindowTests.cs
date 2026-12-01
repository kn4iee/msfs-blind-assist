using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.Tests.FirstOfficer;

namespace MSFSBlindAssist.Tests;

/// <summary>The Ctrl+P autopilot window shows each button's state; built on in-memory rows and a seeded cache.</summary>
public class A330AutopilotWindowTests
{
    private static Dictionary<string, string> States(params (string Key, double Value)[] cache)
    {
        var sim = SeededSimConnectCache.With(cache);
        var def = new IniA330Definition();
        def.GetVariables();
        def.OnDisplayPanelShown("test", sim);   // hands the definition its cache, as MainForm does
        return def.AutopilotRows(sim, new SpeechCapture()).ToDictionary(r => r.Label, r => r.State());
    }

    [Fact]
    public void AP1_AP2_and_ATHR_say_off_or_engaged()
    {
        var on = States(("A330_AP1_ON", 1), ("A330_AP2_ON", 0), ("A330_ATHR_ON", 1));
        Assert.Equal("engaged", on["AP1"]);
        Assert.Equal("off", on["AP2"]);
        Assert.Equal("engaged", on["ATHR"]);
        var off = States(("A330_AP1_ON", 0), ("A330_AP2_ON", 1), ("A330_ATHR_ON", 0));
        Assert.Equal("off", off["AP1"]);
        Assert.Equal("engaged", off["AP2"]);
        Assert.Equal("off", off["ATHR"]);
        // never read: the label alone, never "off"
        var unread = States();
        Assert.Equal("", unread["AP1"]);
        Assert.Equal("", unread["AP2"]);
        Assert.Equal("", unread["ATHR"]);
    }

    [Fact]
    public void LOC_and_APPR_say_armed_or_active_from_the_flight_modes()
    {
        static A330FmaText Fma(string vertical = "", string lateral = "", string armed = "")
            => new("", vertical, lateral, armed, "");
        Func<string, double?> none = _ => null;
        string Loc(A330FmaText f) => A330FcuAutopilotRows.State("A330_LOC", none, f);
        string Appr(A330FmaText f) => A330FcuAutopilotRows.State("A330_APPR", none, f);

        Assert.Equal("armed", Loc(Fma(armed: "LOC")));
        Assert.Equal("armed", Loc(Fma(armed: "ALT LOC")));
        Assert.Equal("active", Loc(Fma(lateral: "LOC")));
        Assert.Equal("active", Loc(Fma(lateral: "LOC star")));
        Assert.Equal("", Loc(Fma(lateral: "HDG", armed: "NAV")));

        Assert.Equal("armed", Appr(Fma(armed: "G S")));
        Assert.Equal("active", Appr(Fma(vertical: "G S")));
        Assert.Equal("active", Appr(Fma(vertical: "G S star")));
        Assert.Equal("active", Appr(Fma(vertical: "LAND")));
        Assert.Equal("active", Appr(Fma(vertical: "FLARE")));
        Assert.Equal("active", Appr(Fma(vertical: "ROLL OUT")));
        Assert.Equal("", Appr(Fma(vertical: "ALT", armed: "DES")));

        // through the real rows: roll arm 5 = LOC armed; pitch 7 = G S active
        var armedLoc = States(("A330_M_ROLL_ARM", 5));
        Assert.Equal("armed", armedLoc["LOC"]);
        var gs = States(("A330_M_PITCH", 7));
        Assert.Equal("active", gs["APPR"]);
    }

    [Fact]
    public void A_row_with_no_readable_state_shows_its_label_alone()
    {
        var states = States(("A330_FCU_SPD_DOT", 1), ("A330_FCU_HDG_DOT", 0), ("A330_FCU_ALT_DOT", 1), ("A330_FCU_VS_DASHED", 0));
        Assert.Equal("", states["ALT (hold this altitude)"]);
        Assert.Equal("", states["Read flight modes"]);
        Assert.Equal("", states["V/S Push"]);
        Assert.Equal("", states["V/S Pull"]);
        // the knob rows say the window's mode; both rows of a knob say the same word
        Assert.Equal("managed", states["Speed Push"]);
        Assert.Equal("managed", states["Speed Pull"]);
        Assert.Equal("selected", states["Heading Push"]);
        Assert.Equal("selected", states["Heading Pull"]);
        Assert.Equal("managed", states["Altitude Push"]);
        Assert.Equal("managed", states["Altitude Pull"]);
        // a dot not yet read: the label alone
        var unread = States();
        foreach (var label in new[] { "Speed Push", "Speed Pull", "Heading Push", "Heading Pull", "Altitude Push", "Altitude Pull" })
            Assert.Equal("", unread[label]);
        // V/S says dashes only while the window is dashed
        var dashed = States(("A330_FCU_VS_DASHED", 1));
        Assert.Equal("dashes", dashed["V/S Push"]);
        Assert.Equal("dashes", dashed["V/S Pull"]);
    }

    [Fact]
    public void A_press_is_not_spoken_again()
    {
        // a never-connected sim cannot take a write, so a press that reaches the calculator path can only refuse
        // ("unavailable"); a press that lands (the A/THR input event, unconnected here) says nothing at all.
        // Either way no row's press reads its own state back: the screen reader reads the button's new text.
        var sim = SeededSimConnectCache.With(("A330_AP1_ON", 1));
        var def = new IniA330Definition();
        def.GetVariables();
        def.OnDisplayPanelShown("test", sim);
        var speech = new SpeechCapture();
        foreach (var row in def.AutopilotRows(sim, speech).Where(r => r.Label != "Read flight modes"))
        {
            // a row pressed by input event reaches the SimConnect SDK, whose native library the test run lacks;
            // that happens before anything could be spoken, so it is no speech either way
            try { row.Press(); } catch (FileNotFoundException) { }
            Assert.All(speech.All, line => Assert.EndsWith("unavailable: the MobiFlight module is not responding.", line));
            speech.All.Clear();
        }
        // the window takes no announcer at all
        Assert.DoesNotContain(typeof(MSFSBlindAssist.Forms.IniA330.IniA330AutopilotWindow).GetConstructors().Single().GetParameters(),
            p => p.ParameterType.Name.Contains("Announcer"));
        // the one row that speaks on purpose
        var summary = def.AutopilotRows(sim, speech).Single(r => r.Label == "Read flight modes");
        summary.Press();
        Assert.Equal("No flight modes", Assert.Single(speech.All));
    }
}

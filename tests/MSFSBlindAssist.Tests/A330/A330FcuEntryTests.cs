using System.Text.RegularExpressions;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.SimConnect;
using static MSFSBlindAssist.Aircraft.A330.A330FcuWindow;

namespace MSFSBlindAssist.Tests;

/// <summary>What a value typed in the A330's FCU windows (Ctrl+H, Ctrl+S, Ctrl+A, Ctrl+V) writes, and what is
/// said after the fresh read-back.</summary>
public class A330FcuEntryTests
{
    private static readonly IniA330Definition Def = new();
    private static readonly SimConnectManager Sim = new(IntPtr.Zero);

    private static A330FcuPlan Plan(A330FcuWindow window, string typed, bool mach = false, bool trkFpa = false)
    {
        var plan = A330FcuEntry.Plan(window, typed, mach, trkFpa, out string? error);
        Assert.True(plan != null, $"\"{typed}\" refused: {error}");
        Assert.Null(error);
        return plan!;
    }

    private static string Confirm(A330FcuWindow window, double readBack, A330FcuPlan plan) => A330FcuEntry.Confirm(window, readBack, plan);

    private static (string, double, string, string) Write(A330FcuPlan p) => (p.WriteVariable, p.WriteValue, p.ReadBackKey, p.Spoken);

    /// <summary>The window the pilot types in, its mode fixed as given.</summary>
    private static A330FcuWindowSpec Spec(A330FcuWindow window, bool trkFpa) => window switch
    {
        Heading => Def.HeadingWindowSpec(Sim, null!, trkFpa, () => trkFpa),
        Speed => Def.SpeedWindowSpec(Sim, null!),
        Altitude => Def.AltitudeWindowSpec(Sim, null!),
        _ => Def.VsWindowSpec(Sim, null!, trkFpa, () => trkFpa),
    };

    [Fact]
    public void Heading_360_is_written_as_0()
    {
        var hdg = Plan(Heading, "360");
        Assert.Equal(("INI_HEADING_DIAL", 0.0, "A330_FCU_HDG", "Heading 000"), Write(hdg));
        Assert.Empty(hdg.PressesFirst);
        Assert.Equal("0 (>L:INI_HEADING_DIAL)", A330FcuEntry.Rpn(hdg));
        var trk = Plan(Heading, "360", trkFpa: true);
        Assert.Equal(("INI_TRK_DIAL", 0.0, "A330_FCU_TRK", "Track 000"), Write(trk));
        Assert.Empty(trk.PressesFirst);
        // a fraction rounds with plain Math.Round, as the Fenix's window (half to even), and 359.6 is 000 too
        Assert.Equal(270, Plan(Heading, "270.4").WriteValue);
        Assert.Equal(271, Plan(Heading, "270.6").WriteValue);
        Assert.Equal(270, Plan(Heading, "270.5").WriteValue);
        Assert.Equal(272, Plan(Heading, "271.5").WriteValue);
        Assert.Equal(0, Plan(Heading, "359.6").WriteValue);
        Assert.Equal(0, Plan(Heading, "0").WriteValue);
        // read back as 0 or as 360, it is the 000 typed, said in three digits
        Assert.Equal("Heading 000", Confirm(Heading, 0, hdg));
        Assert.Equal("Heading 000", Confirm(Heading, 360, hdg));
        Assert.Equal("Track 000", Confirm(Heading, 360, trk));
        Assert.Equal("Heading 090", Confirm(Heading, 90, Plan(Heading, "90")));
    }

    [Fact]
    public void Mach_is_recognised_by_its_value_and_swaps_the_unit_first()
    {
        // Mach typed while the window shows knots: the unit is swapped to Mach first, then the Mach written
        var mach = Plan(Speed, "0.82", mach: false);
        Assert.Equal(new[] { new A330FcuPress("AIRLINER_SPDMACH", 1, "Speed/Mach") }, mach.PressesFirst);
        Assert.Equal(("INI_AIRSPEED_DIAL", 0.82, "A330_FCU_SPD", "Mach 0.82"), Write(mach));
        Assert.Empty(Plan(Speed, "0.82", mach: true).PressesFirst);
        // knots typed while the window shows Mach: swapped back to knots first
        var knots = Plan(Speed, "250", mach: true);
        Assert.Equal(new[] { new A330FcuPress("AIRLINER_SPDMACH", 0, "Speed/Mach") }, knots.PressesFirst);
        Assert.Equal(("INI_AIRSPEED_DIAL", 250.0, "A330_FCU_SPD", "Speed 250 knots"), Write(knots));
        Assert.Empty(Plan(Speed, "250", mach: false).PressesFirst);
        // the edges: 0.10 and 0.89 are Mach, 100 and 399 knots; Mach in hundredths, knots whole
        Assert.Equal(1, Plan(Speed, "0.10").PressesFirst.Single().Value);
        Assert.Equal(1, Plan(Speed, "0.89").PressesFirst.Single().Value);
        Assert.Equal(0, Plan(Speed, "100", mach: true).PressesFirst.Single().Value);
        Assert.Equal(0, Plan(Speed, "399", mach: true).PressesFirst.Single().Value);
        Assert.Equal(0.79, Plan(Speed, "0.786").WriteValue);
        Assert.Equal(251, Plan(Speed, "250.6").WriteValue);
        // read back in the unit typed
        Assert.Equal("Mach 0.82", Confirm(Speed, 0.82, mach));
        Assert.Equal("Speed 250 knots", Confirm(Speed, 250, knots));
        // the swap did not take: the window still holds the other unit, and that is said
        Assert.Equal("Speed set to 250, not 0.82.", Confirm(Speed, 250, mach));
        Assert.Equal("Speed set to 0.82, not 250.", Confirm(Speed, 0.82, knots));
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    public void A_comma_decimal_Mach_parses_under_de_DE_and_sv_SE(string culture) => _ = TestCulture.Run(culture, () =>
    {
        foreach (string typed in new[] { "0,82", "0.82" })
        {
            var plan = Plan(Speed, typed);
            Assert.Equal(0.82, plan.WriteValue);   // Mach 0.82, never 82
            Assert.Equal(1, plan.PressesFirst.Single().Value);   // a Mach, so the window is swapped to Mach
            Assert.Equal("0.82 (>L:INI_AIRSPEED_DIAL)", A330FcuEntry.Rpn(plan));
            Assert.Equal("Mach 0.82", plan.Spoken);
            Assert.Equal("Mach 0.82", Confirm(Speed, 0.82, plan));
            Assert.Equal("Speed set to 0.80, not 0.82.", Confirm(Speed, 0.80, plan));
        }
        // a comma FPA is tenths of a degree as well, never -5
        var fpa = Plan(VerticalSpeed, "-0,5", trkFpa: true);
        Assert.Equal(-0.5, fpa.WriteValue);
        Assert.Equal("-0.5 (>L:INI_FPA_DIAL)", A330FcuEntry.Rpn(fpa));
        Assert.Equal("Flight path angle -0.5 degrees", fpa.Spoken);
        Assert.Equal("Vertical speed -700 feet per minute", Confirm(VerticalSpeed, -700, Plan(VerticalSpeed, "-700")));
        return 0;
    });

    [Fact]
    public void An_FPA_is_written_to_the_FPA_dial_when_TRK_FPA_is_shown()
    {
        var fpa = Plan(VerticalSpeed, "-2.5", trkFpa: true);
        Assert.Equal(("INI_FPA_DIAL", -2.5, "A330_FCU_FPA", "Flight path angle -2.5 degrees"), Write(fpa));
        Assert.Empty(fpa.PressesFirst);   // the dial follows the mode shown; nothing is swapped
        Assert.Equal(-2.4, Plan(VerticalSpeed, "-2.44", trkFpa: true).WriteValue);   // tenths
        var vs = Plan(VerticalSpeed, "-1500");
        Assert.Equal(("INI_VVI_DIAL", -1500.0, "A330_FCU_VS", "Vertical speed -1500 feet per minute"), Write(vs));
        Assert.Empty(vs.PressesFirst);
        Assert.Equal(-700, Plan(VerticalSpeed, "-680").WriteValue);   // hundreds
        Assert.Equal(0, Plan(VerticalSpeed, "-20").WriteValue);   // a plain 0, never "-0"
        Assert.Equal("0 (>L:INI_VVI_DIAL)", A330FcuEntry.Rpn(Plan(VerticalSpeed, "-20")));
        // the same number is a V/S in HDG-V/S and out of range as an FPA
        Assert.Null(A330FcuEntry.Plan(VerticalSpeed, "-1500", false, true, out string? error));
        Assert.Equal("Flight path angle must be between -9.9 and 9.9 degrees", error);
        // the heading window's dial follows the mode the same way
        Assert.Equal("INI_HEADING_DIAL", Plan(Heading, "270").WriteVariable);
        Assert.Equal(("INI_TRK_DIAL", 270.0, "A330_FCU_TRK", "Track 270"), Write(Plan(Heading, "270", trkFpa: true)));
        // read back on a comma-decimal PC: a point and an ASCII minus
        TestCulture.Run("sv-SE", () =>
        {
            Assert.Equal("Flight path angle -2.5 degrees", Confirm(VerticalSpeed, -2.5, fpa));
            Assert.Equal("Vertical speed -1500 feet per minute", Confirm(VerticalSpeed, -1500, vs));
            return 0;
        });
    }

    /// <summary>A window by name: a theory's parameters must be public types, and the window enum is internal.</summary>
    private static A330FcuWindow ByName(string name) => Enum.Parse<A330FcuWindow>(name);

    [Theory]
    [InlineData("Heading", false, "", "Please enter a heading value")]
    [InlineData("Heading", false, "abc", "Invalid number format")]
    [InlineData("Heading", false, "361", "Heading must be between 0 and 360 degrees")]
    [InlineData("Heading", false, "-1", "Heading must be between 0 and 360 degrees")]
    [InlineData("Heading", true, "", "Please enter a track value")]
    [InlineData("Heading", true, "361", "Track must be between 0 and 360 degrees")]
    [InlineData("Speed", false, "", "Please enter a speed value")]
    [InlineData("Speed", false, "NaN", "Invalid number format")]
    [InlineData("Speed", false, "50", "Speed must be 100-399 knots or 0.10-0.89 Mach")]
    [InlineData("Speed", false, "0.09", "Speed must be 100-399 knots or 0.10-0.89 Mach")]
    [InlineData("Speed", false, "0.95", "Speed must be 100-399 knots or 0.10-0.89 Mach")]
    [InlineData("Speed", false, "1", "Speed must be 100-399 knots or 0.10-0.89 Mach")]
    [InlineData("Speed", false, "99.4", "Speed must be 100-399 knots or 0.10-0.89 Mach")]
    [InlineData("Speed", false, "400", "Speed must be 100-399 knots or 0.10-0.89 Mach")]
    [InlineData("Altitude", false, "", "Please enter an altitude value")]
    [InlineData("Altitude", false, "x", "Invalid number format")]
    [InlineData("Altitude", false, "99", "Altitude must be between 100 and 49000 feet")]
    [InlineData("Altitude", false, "49001", "Altitude must be between 100 and 49000 feet")]
    [InlineData("VerticalSpeed", false, "", "Please enter a vertical speed value")]
    [InlineData("VerticalSpeed", false, "6,001", "Invalid number format")]
    [InlineData("VerticalSpeed", false, "6001", "Vertical speed must be between -6000 and 6000 feet per minute")]
    [InlineData("VerticalSpeed", false, "-6001", "Vertical speed must be between -6000 and 6000 feet per minute")]
    [InlineData("VerticalSpeed", true, "  ", "Please enter a flight path angle value")]
    [InlineData("VerticalSpeed", true, "10", "Flight path angle must be between -9.9 and 9.9 degrees")]
    [InlineData("VerticalSpeed", true, "-10", "Flight path angle must be between -9.9 and 9.9 degrees")]
    [InlineData("VerticalSpeed", true, "9.95", "Flight path angle must be between -9.9 and 9.9 degrees")]
    public void Out_of_range_is_refused_with_the_windows_words(string windowName, bool trkFpa, string typed, string words)
    {
        var window = ByName(windowName);
        foreach (bool mach in new[] { false, true })
        {
            Assert.Null(A330FcuEntry.Plan(window, typed, mach, trkFpa, out string? error));
            Assert.Equal(words, error);
        }
        // the very words the window speaks for it
        Assert.Equal(words, Spec(window, trkFpa).Commit(typed).Error);
    }

    [Theory]
    [InlineData("Heading", false, "0")]
    [InlineData("Heading", false, "360")]
    [InlineData("Heading", true, "0")]
    [InlineData("Speed", false, "100")]
    [InlineData("Speed", false, "399")]
    [InlineData("Speed", false, "0.10")]
    [InlineData("Speed", false, "0.89")]
    [InlineData("Altitude", false, "100")]
    [InlineData("Altitude", false, "49000")]
    [InlineData("VerticalSpeed", false, "-6000")]
    [InlineData("VerticalSpeed", false, "6000")]
    [InlineData("VerticalSpeed", true, "-9.9")]
    [InlineData("VerticalSpeed", true, "9.9")]
    public void The_range_edges_are_taken(string windowName, bool trkFpa, string typed)
    {
        var window = ByName(windowName);
        Assert.NotNull(A330FcuEntry.Plan(window, typed, false, trkFpa, out string? error));
        Assert.Null(error);
        var commit = Spec(window, trkFpa).Commit(typed);
        Assert.Null(commit.Error);
        Assert.NotNull(commit.Set);
    }

    [Fact]
    public void Altitude_is_written_in_hundreds()
    {
        var alt = Plan(Altitude, "35000");
        Assert.Equal(("INI_ALTITUDE_DIAL", 35000.0, "A330_FCU_ALT", "Altitude 35000 feet"), Write(alt));
        Assert.Empty(alt.PressesFirst);
        Assert.Equal(5000, Plan(Altitude, "5049").WriteValue);
        Assert.Equal(5100, Plan(Altitude, "5051").WriteValue);
        Assert.Equal("35000 (>L:INI_ALTITUDE_DIAL)", A330FcuEntry.Rpn(alt));
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    public void A_read_back_that_differs_is_said(string culture) => _ = TestCulture.Run(culture, () =>
    {
        // the Fenix's miss sentence, from the Fenix's own builder
        static string Fenix(FenixFcuKnob knob, double value, double target)
            => FenixA320FcuKnobSet.Spoken(knob, new FenixFcuSetResult(FenixFcuSetEnd.Missed, value, 1, 0), target)!;

        Assert.Equal("Heading set to 270, not 090.", Confirm(Heading, 270, Plan(Heading, "90")));
        Assert.Equal(Fenix(FenixFcuKnob.Heading, 270, 90), Confirm(Heading, 270, Plan(Heading, "90")));
        Assert.Equal("Altitude set to 7100, not 7000.", Confirm(Altitude, 7100, Plan(Altitude, "7000")));
        Assert.Equal(Fenix(FenixFcuKnob.Altitude, 7100, 7000), Confirm(Altitude, 7100, Plan(Altitude, "7000")));
        Assert.Equal(Fenix(FenixFcuKnob.Speed, 250, 260), Confirm(Speed, 250, Plan(Speed, "260")));
        // the Fenix's speed window keeps Mach times 100; the sentence is the same
        Assert.Equal(Fenix(FenixFcuKnob.Speed, 80, 82), Confirm(Speed, 0.80, Plan(Speed, "0.82")));
        Assert.Equal(Fenix(FenixFcuKnob.VerticalSpeed, -700, -1000), Confirm(VerticalSpeed, -700, Plan(VerticalSpeed, "-1000")));
        Assert.Equal(Fenix(FenixFcuKnob.VerticalSpeed, 300, 500), Confirm(VerticalSpeed, 300, Plan(VerticalSpeed, "500")));
        // the A330's own track and flight path angle, in the same sentence
        Assert.Equal("Track set to 270, not 090.", Confirm(Heading, 270, Plan(Heading, "90", trkFpa: true)));
        Assert.Equal("Flight path angle set to -2.0, not -2.5.", Confirm(VerticalSpeed, -2.0, Plan(VerticalSpeed, "-2.5", trkFpa: true)));
        // within the window's tolerance the read-back is said, not what was written
        Assert.Equal("Altitude 7000 feet", Confirm(Altitude, 7000.4, Plan(Altitude, "7000")));
        Assert.Equal("Vertical speed -1020 feet per minute", Confirm(VerticalSpeed, -1020, Plan(VerticalSpeed, "-1000")));
        Assert.Equal("Speed 250 knots", Confirm(Speed, 250.3, Plan(Speed, "250")));
        return 0;
    });

    [Fact]
    public void No_read_back_says_what_was_sent()
    {
        Assert.Equal("Heading 090 sent, the FCU did not report back", A330FcuEntry.NotReported(Plan(Heading, "90")));
        Assert.Equal("Mach 0.82 sent, the FCU did not report back", A330FcuEntry.NotReported(Plan(Speed, "0.82")));
        Assert.Equal("Altitude 5000 feet sent, the FCU did not report back", A330FcuEntry.NotReported(Plan(Altitude, "5000")));
    }

    [Fact]
    public void SetAndConfirm_writes_and_reads_back_on_the_calling_thread()
    {
        string src = File.ReadAllText(Path.Combine(ClaudeContextBudgetTests.RepoRoot(),
            "MSFSBlindAssist", "Aircraft", "IniA330Definition.Fcu.cs"));
        var body = Regex.Match(src, @"async Task SetAndConfirm\(.*?\r?\n    \}\r?\n", RegexOptions.Singleline);
        Assert.True(body.Success, "SetAndConfirm is an async Task the window's Enter starts on the UI thread");
        // [SIM-20]: the swap, the write and the read-back stay on the window's (UI) thread
        Assert.DoesNotContain("Task.Run", body.Value);
        Assert.DoesNotContain("ConfigureAwait", body.Value);
        Assert.DoesNotContain(".Post(", body.Value);
        Assert.Contains("Write(sim, A330FcuEntry.Rpn(plan))", body.Value);
        Assert.Contains("await sim.ReadFreshAsync(plan.ReadBackKey", body.Value);
        Assert.Contains("A330FcuEntry.Confirm(window", body.Value);
    }
}

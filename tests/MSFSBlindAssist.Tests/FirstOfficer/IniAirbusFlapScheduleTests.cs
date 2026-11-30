using System.IO;
using System.Runtime.CompilerServices;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using P = IniAirbusFlapSchedule.Phase;

/// <summary>
/// The iniBuilds A330's flap schedule as a pure step (plan 06, Task 3; spec D6): which handle position the First
/// Officer selects for a phase, the airspeed, the F, S and green dot speeds and the flap handle, or none. Every
/// transition and threshold is the FlyByWire A32NX's and A380's (<c>FbwA320FOAutoManager</c>,
/// <c>FbwA380FOAutoManager</c>, CheckFlaps), one test a transition. One deliberate difference: a speed that reads 0
/// is unread here, as on this aircraft a speed it has none for reads 0; the FlyByWire step would take a 0 F as a
/// speed passed and retract at once. The speeds: green dot 210, S 190, F 150, VFE next 215 kt, as the FlyByWire
/// managers' own rig.
/// </summary>
public class IniAirbusFlapScheduleTests
{
    private const double Gd = 210, S = 190, F = 150, Vfe = 215;

    private static int? Retract(double ias, double handle, double f = F, double s = S, double gd = Gd) =>
        IniAirbusFlapSchedule.Decide(P.Retraction, ias, f, s, gd, handle);

    private static int? Extend(double ias, double handle, bool gearDown = false, bool conf3 = false,
        double vfe = Vfe, double f = F, double s = S, double gd = Gd) =>
        IniAirbusFlapSchedule.Decide(P.Extension, ias, f, s, gd, handle, vfe, gearDown, conf3);

    private static int? GoAround(double ias, double handle) =>
        IniAirbusFlapSchedule.Decide(P.GoAround, ias, F, S, Gd, handle);

    // ------------------------------------------------------------ retraction (after a takeoff or a go-around)

    [Fact]
    public void Retraction_selects_flaps_1_from_flaps_2_at_F()
    {
        Assert.Equal(1, Retract(ias: F, handle: 2));
        Assert.Null(Retract(ias: F - 1, handle: 2));
    }

    [Fact]
    public void Retraction_selects_flaps_1_from_flaps_3_at_F()
    {
        Assert.Equal(1, Retract(ias: F + 5, handle: 3));
        Assert.Null(Retract(ias: F - 1, handle: 3));
    }

    [Fact]
    public void Retraction_selects_flaps_up_from_flaps_1_at_S()
    {
        Assert.Equal(0, Retract(ias: S, handle: 1));
        Assert.Null(Retract(ias: S - 1, handle: 1));
    }

    [Fact]
    public void Retraction_leaves_flaps_up_alone()
    {
        Assert.Null(Retract(ias: 300, handle: 0));
    }

    // ------------------------------------------------------------ extension (the approach)

    [Fact]
    public void Extension_selects_flaps_1_below_green_dot()
    {
        Assert.Equal(1, Extend(ias: Gd - 1, handle: 0));
        Assert.Null(Extend(ias: Gd, handle: 0));
    }

    [Fact]
    public void Extension_selects_flaps_2_below_S()
    {
        Assert.Equal(2, Extend(ias: S - 1, handle: 1));
        Assert.Null(Extend(ias: S, handle: 1));
    }

    [Fact]
    public void Extension_selects_flaps_3_below_F()
    {
        Assert.Equal(3, Extend(ias: F - 1, handle: 2));
        Assert.Null(Extend(ias: F, handle: 2));
    }

    [Fact]
    public void Extension_selects_flaps_full_below_F_only_with_the_gear_down()
    {
        Assert.Equal(4, Extend(ias: F - 1, handle: 3, gearDown: true));
        Assert.Null(Extend(ias: F - 1, handle: 3, gearDown: false));
        Assert.Null(Extend(ias: F, handle: 3, gearDown: true));
    }

    [Fact]
    public void Extension_for_a_conf_3_landing_selects_flaps_3_only_with_the_gear_down()
    {
        Assert.Equal(3, Extend(ias: F - 1, handle: 2, gearDown: true, conf3: true));
        Assert.Null(Extend(ias: F - 1, handle: 2, gearDown: false, conf3: true));
    }

    [Fact]
    public void Extension_for_a_conf_3_landing_never_selects_full()
    {
        Assert.Null(Extend(ias: F - 20, handle: 3, gearDown: true, conf3: true));
    }

    [Fact]
    public void Extension_holds_within_5_kt_of_VFE_next()
    {
        // below green dot (210), but VFE next 200: flaps 1 is held at 195 and selected at 194
        Assert.Null(Extend(ias: 195, handle: 0, vfe: 200));
        Assert.Equal(1, Extend(ias: 194, handle: 0, vfe: 200));
    }

    [Fact]
    public void Extension_holds_while_VFE_next_is_unread()
    {
        Assert.Null(Extend(ias: 140, handle: 0, vfe: double.NaN));
        Assert.Null(Extend(ias: 140, handle: 0, vfe: 0));
        // and what the step takes for an unread VFE next, the gear and CONF 3, when none is given: hold
        Assert.Null(IniAirbusFlapSchedule.Decide(P.Extension, 140, F, S, Gd, 0));
    }

    // ------------------------------------------------------------ the go-around step (speed independent)

    [Fact]
    public void Go_around_steps_flaps_full_to_3()
    {
        Assert.Equal(3, GoAround(ias: 140, handle: 4));
    }

    [Fact]
    public void Go_around_steps_flaps_3_to_2()
    {
        Assert.Equal(2, GoAround(ias: 140, handle: 3));
    }

    [Fact]
    public void Go_around_leaves_flaps_2_and_less_to_the_retraction()
    {
        Assert.Null(GoAround(ias: 140, handle: 2));
        Assert.Null(GoAround(ias: 140, handle: 1));
        Assert.Null(GoAround(ias: 140, handle: 0));
    }

    // ------------------------------------------------------------ nothing on a speed that reads 0, or an unread handle

    [Theory]
    [InlineData(P.Retraction, 2.0)]
    [InlineData(P.Extension, 0.0)]
    [InlineData(P.GoAround, 4.0)]
    public void Nothing_when_the_airspeed_reads_0_or_is_unread(P phase, double handle)
    {
        Assert.Null(IniAirbusFlapSchedule.Decide(phase, 0, F, S, Gd, handle, Vfe, true));
        Assert.Null(IniAirbusFlapSchedule.Decide(phase, double.NaN, F, S, Gd, handle, Vfe, true));
        // the FlyByWire managers' floor: no schedule below 30 kt
        Assert.Null(IniAirbusFlapSchedule.Decide(phase, 29, F, S, Gd, handle, Vfe, true));
    }

    [Fact]
    public void Nothing_when_F_reads_0()
    {
        Assert.Null(Retract(ias: 250, handle: 2, f: 0));
        Assert.Null(Extend(ias: 140, handle: 2, f: 0));
        Assert.Null(Extend(ias: 120, handle: 3, gearDown: true, f: 0));
    }

    [Fact]
    public void Nothing_when_S_reads_0()
    {
        Assert.Null(Retract(ias: 250, handle: 1, s: 0));
        Assert.Null(Extend(ias: 140, handle: 1, s: 0));
    }

    [Fact]
    public void Nothing_when_green_dot_reads_0()
    {
        Assert.Null(Extend(ias: 140, handle: 0, gd: 0));
    }

    [Fact]
    public void Nothing_when_a_speed_is_unread()
    {
        Assert.Null(Retract(ias: 250, handle: 2, f: double.NaN));
        Assert.Null(Retract(ias: 250, handle: 1, s: double.NaN));
        Assert.Null(Extend(ias: 140, handle: 0, gd: double.NaN));
        Assert.Null(Extend(ias: 140, handle: 1, s: double.NaN));
        Assert.Null(Extend(ias: 140, handle: 2, f: double.NaN));
    }

    [Theory]
    [InlineData(P.Retraction)]
    [InlineData(P.Extension)]
    [InlineData(P.GoAround)]
    public void Nothing_when_the_handle_is_unread(P phase)
    {
        Assert.Null(IniAirbusFlapSchedule.Decide(phase, 140, F, S, Gd, double.NaN, Vfe, true));
        Assert.Null(IniAirbusFlapSchedule.Decide(phase, 250, F, S, Gd, double.NaN, Vfe, true));
    }

    // ------------------------------------------------------------ what is said, and the FlyByWire managers' own

    [Fact]
    public void Each_call_is_the_flybywire_managers_sentence()
    {
        Assert.Equal("Flaps 1.", IniAirbusFlapSchedule.Sentence(P.Retraction, 1));
        Assert.Equal("Flaps up.", IniAirbusFlapSchedule.Sentence(P.Retraction, 0));
        Assert.Equal("Speed checked. Flaps 1.", IniAirbusFlapSchedule.Sentence(P.Extension, 1));
        Assert.Equal("Speed checked. Flaps 2.", IniAirbusFlapSchedule.Sentence(P.Extension, 2));
        Assert.Equal("Speed checked. Flaps 3.", IniAirbusFlapSchedule.Sentence(P.Extension, 3));
        Assert.Equal("Speed checked. Flaps full.", IniAirbusFlapSchedule.Sentence(P.Extension, 4));
        Assert.Equal("Go-around. Flaps 3.", IniAirbusFlapSchedule.Sentence(P.GoAround, 3));
        Assert.Equal("Go-around. Flaps 2.", IniAirbusFlapSchedule.Sentence(P.GoAround, 2));

        // the A32NX's and the A380's own sentences, so the two cannot drift apart (no shared builder exists)
        foreach (var (folder, file) in new[] { ("FBWA320", "FbwA320FOAutoManager.cs"), ("FBWA380", "FbwA380FOAutoManager.cs") })
        {
            string fbw = Source(folder, file);
            Assert.Contains("TryRetract(1, \"Flaps 1.\");", fbw);
            Assert.Contains("TryRetract(0, \"Flaps up.\");", fbw);
            Assert.Contains("TryExtend(1, \"Speed checked. Flaps 1.\");", fbw);
            Assert.Contains("TryExtend(2, \"Speed checked. Flaps 2.\");", fbw);
            Assert.Contains("TryExtend(3, \"Speed checked. Flaps 3.\");", fbw);
            Assert.Contains("TryExtend(4, \"Speed checked. Flaps full.\");", fbw);
            Assert.Contains("CommandFlaps(target, $\"Go-around. Flaps {FlapName(target)}.\");", fbw);
        }
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    public void The_calls_are_the_same_on_a_comma_decimal_pc(string culture)
    {
        Assert.Equal("Speed checked. Flaps 2.", TestCulture.Run(culture, () => IniAirbusFlapSchedule.Sentence(P.Extension, 2)));
        Assert.Equal("Go-around. Flaps 3.", TestCulture.Run(culture, () => IniAirbusFlapSchedule.Sentence(P.GoAround, 3)));
        Assert.Equal("Flaps 1.", TestCulture.Run(culture, () => IniAirbusFlapSchedule.Sentence(P.Retraction, 1)));
    }

    /// <summary>The step's thresholds are the FlyByWire A32NX's and A380's, declaration for declaration.</summary>
    [Fact]
    public void The_thresholds_are_the_flybywire_managers()
    {
        Assert.Equal(30, IniAirbusFlapSchedule.MinActionIasKts);
        Assert.Equal(5, IniAirbusFlapSchedule.VfeNextMarginKts);
        foreach (var (folder, file) in new[] { ("FBWA320", "FbwA320FOAutoManager.cs"), ("FBWA380", "FbwA380FOAutoManager.cs") })
        {
            string fbw = Source(folder, file);
            Assert.Contains("private const double MinActionIasKts = 30;", fbw);
            Assert.Contains("private const double VfeNextMarginKts = 5;", fbw);
            Assert.Contains("if (double.IsNaN(vfeNext) || ias >= vfeNext - VfeNextMarginKts)", fbw);
            Assert.Contains("if (flaps >= 2 && !double.IsNaN(f) && ias >= f)", fbw);
            Assert.Contains("if (flaps == 1 && !double.IsNaN(s) && ias >= s)", fbw);
            Assert.Contains("case 0 when !double.IsNaN(gd) && ias < gd:", fbw);
            Assert.Contains("case 1 when !double.IsNaN(s) && ias < s:", fbw);
            Assert.Contains("case 2 when !double.IsNaN(f) && ias < f:", fbw);
            Assert.Contains("if (!conf3 || gearDown)", fbw);
            Assert.Contains("case 3 when !conf3 && !double.IsNaN(f) && ias < f && gearDown:", fbw);
            Assert.Contains("if (gaPrimary && flaps >= 3)", fbw);
        }
    }

    private static string Source(string folder, string fileName, [CallerFilePath] string thisTestFilePath = "")
        => File.ReadAllText(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisTestFilePath)!,
            "..", "..", "..", "MSFSBlindAssist", "FirstOfficer", folder, fileName)));
}

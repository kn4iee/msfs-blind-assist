using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.Services;
using MSFSBlindAssist.Settings;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>What the FCU's windows show, in the pilot's words (A330FcuState.Describe): the value with managed or
/// selected, or the dashes, read from the cache as the definition keeps it.</summary>
public class A330FcuStateTests
{
    public static TheoryData<string> Cultures() => new() { "de-DE", "sv-SE", "en-US" };

    private static Func<string, double?> Cache(params (string Key, double Value)[] values)
    {
        var map = values.ToDictionary(v => v.Key, v => v.Value);
        return key => map.TryGetValue(key, out double v) ? v : null;
    }

    private static string Say(A330FcuWindow window, params (string Key, double Value)[] values)
        => A330FcuState.Describe(window, Cache(values));

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Each_window_says_value_and_managed_or_selected(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            Assert.Equal("Heading 270, selected", Say(A330FcuWindow.Heading, (A330SharedKeys.FcuHdg, 270), (A330FcuState.HeadingDot, 0), (A330FcuState.HeadingDashed, 0)));
            Assert.Equal("Heading 090, managed", Say(A330FcuWindow.Heading, (A330SharedKeys.FcuHdg, 90), (A330FcuState.HeadingDot, 1), (A330FcuState.HeadingDashed, 0)));
            Assert.Equal("Speed 250 knots, selected", Say(A330FcuWindow.Speed, (A330SharedKeys.FcuSpd, 250), (A330FcuState.SpeedDot, 0), (A330FcuState.SpeedDashed, 0)));
            Assert.Equal("Speed 250 knots, managed", Say(A330FcuWindow.Speed, (A330SharedKeys.FcuSpd, 250), (A330FcuState.SpeedDot, 1), (A330FcuState.SpeedDashed, 0)));
            Assert.Equal("Mach 0.82, selected", Say(A330FcuWindow.Speed, (A330SharedKeys.FcuSpd, 0.82), (A330SharedKeys.MMach, 1), (A330FcuState.SpeedDot, 0), (A330FcuState.SpeedDashed, 0)));
            Assert.Equal("Altitude 5000 feet, managed", Say(A330FcuWindow.Altitude, (A330SharedKeys.FcuAlt, 5000), (A330FcuState.AltitudeDot, 1)));
            Assert.Equal("Altitude 35000 feet, selected", Say(A330FcuWindow.Altitude, (A330SharedKeys.FcuAlt, 35000), (A330FcuState.AltitudeDot, 0)));
            // the V/S window has no managed dot: a value shown is said alone
            Assert.Equal("Vertical speed -700 feet per minute", Say(A330FcuWindow.VerticalSpeed, (A330SharedKeys.FcuVs, -700), (A330FcuState.VerticalSpeedDashed, 0)));
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void A_dashed_window_says_dashes_and_no_number(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            Assert.Equal("Speed managed", Say(A330FcuWindow.Speed, (A330SharedKeys.FcuSpd, 250), (A330FcuState.SpeedDashed, 1), (A330FcuState.SpeedDot, 1)));
            Assert.Equal("Speed dashes", Say(A330FcuWindow.Speed, (A330SharedKeys.FcuSpd, 250), (A330FcuState.SpeedDashed, 1), (A330FcuState.SpeedDot, 0)));
            Assert.Equal("Heading managed", Say(A330FcuWindow.Heading, (A330SharedKeys.FcuHdg, 270), (A330FcuState.HeadingDashed, 1), (A330FcuState.HeadingDot, 1)));
            Assert.Equal("Heading dashes", Say(A330FcuWindow.Heading, (A330SharedKeys.FcuHdg, 270), (A330FcuState.HeadingDashed, 1), (A330FcuState.HeadingDot, 0)));
            Assert.Equal("V/S dashes", Say(A330FcuWindow.VerticalSpeed, (A330SharedKeys.FcuVs, -700), (A330FcuState.VerticalSpeedDashed, 1)));
            // dashed and the dot unread: dashes
            Assert.Equal("Speed dashes", Say(A330FcuWindow.Speed, (A330SharedKeys.FcuSpd, 250), (A330FcuState.SpeedDashed, 1)));
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Track_and_FPA_are_named_when_shown(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            Assert.Equal("Track 270, selected", Say(A330FcuWindow.Heading, (A330SharedKeys.MTrkfpa, 1), (A330SharedKeys.FcuHdg, 90), (A330SharedKeys.FcuTrk, 270), (A330FcuState.HeadingDot, 0), (A330FcuState.HeadingDashed, 0)));
            Assert.Equal("Track managed", Say(A330FcuWindow.Heading, (A330SharedKeys.MTrkfpa, 1), (A330FcuState.HeadingDashed, 1), (A330FcuState.HeadingDot, 1)));
            Assert.Equal("Track dashes", Say(A330FcuWindow.Heading, (A330SharedKeys.MTrkfpa, 1), (A330FcuState.HeadingDashed, 1), (A330FcuState.HeadingDot, 0)));
            Assert.Equal("Flight path angle -2.5 degrees", Say(A330FcuWindow.VerticalSpeed, (A330SharedKeys.MTrkfpa, 1), (A330SharedKeys.FcuVs, 0), (A330SharedKeys.FcuFpa, -2.5), (A330FcuState.VerticalSpeedDashed, 0)));
            Assert.Equal("FPA dashes", Say(A330FcuWindow.VerticalSpeed, (A330SharedKeys.MTrkfpa, 1), (A330FcuState.VerticalSpeedDashed, 1)));
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Unread_state_says_the_value_alone(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            Assert.Equal("Heading 270", Say(A330FcuWindow.Heading, (A330SharedKeys.FcuHdg, 270)));
            Assert.Equal("Speed 250 knots", Say(A330FcuWindow.Speed, (A330SharedKeys.FcuSpd, 250)));
            Assert.Equal("Mach 0.82", Say(A330FcuWindow.Speed, (A330SharedKeys.MMach, 1), (A330SharedKeys.FcuSpd, 0.82)));
            Assert.Equal("Altitude 5000 feet", Say(A330FcuWindow.Altitude, (A330SharedKeys.FcuAlt, 5000)));
            Assert.Equal("Vertical speed 1500 feet per minute", Say(A330FcuWindow.VerticalSpeed, (A330SharedKeys.FcuVs, 1500)));
            // dash read as not dashed, the dot unread: still the value alone
            Assert.Equal("Heading 270", Say(A330FcuWindow.Heading, (A330SharedKeys.FcuHdg, 270), (A330FcuState.HeadingDashed, 0)));
            return 0;
        });

    [Fact]
    public void The_FCU_panel_rows_use_Describe()
    {
        var def = new IniA330Definition();
        def.GetVariables();
        var sim = Tests.FirstOfficer.SeededSimConnectCache.With(
            (A330FcuState.SpeedDot, 1), (A330FcuState.SpeedDashed, 0), (A330FcuState.HeadingDot, 0), (A330FcuState.HeadingDashed, 1),
            (A330SharedKeys.FcuAlt, 5000), (A330FcuState.AltitudeDot, 0), (A330FcuState.VerticalSpeedDashed, 1));
        def.OnDisplayPanelShown("test", sim);
        Assert.True(def.TryGetDisplayOverride(A330SharedKeys.FcuSpd, 250, out var spd));
        Assert.Equal("Speed 250 knots, managed", spd);
        Assert.True(def.TryGetDisplayOverride(A330SharedKeys.FcuHdg, 270, out var hdg));
        Assert.Equal("Heading dashes", hdg);
        Assert.True(def.TryGetDisplayOverride(A330SharedKeys.FcuAlt, 5000, out var alt));
        Assert.Equal("Altitude 5000 feet, selected", alt);
        Assert.True(def.TryGetDisplayOverride(A330SharedKeys.FcuVs, -700, out var vs));
        Assert.Equal("V/S dashes", vs);
    }

    [Fact]
    public void The_dot_and_dashed_variables_are_registered_by_their_measured_names()
    {
        var vars = new IniA330Definition().GetVariables();
        Assert.Equal("INI_FCU_SPD_DOT", vars[A330FcuState.SpeedDot].Name);
        Assert.Equal("INI_FCU_SPD_DASHED", vars[A330FcuState.SpeedDashed].Name);
        Assert.Equal("INI_FCU_HDG_DOT", vars[A330FcuState.HeadingDot].Name);
        Assert.Equal("INI_FCU_HDG_DASHED", vars[A330FcuState.HeadingDashed].Name);
        Assert.Equal("INI_FCU_ALT_DOT", vars[A330FcuState.AltitudeDot].Name);
        Assert.Equal("INI_FCU_VS_DASHED", vars[A330FcuState.VerticalSpeedDashed].Name);
        foreach (string dashed in new[] { A330FcuState.SpeedDashed, A330FcuState.HeadingDashed, A330FcuState.VerticalSpeedDashed })
            Assert.True(vars[dashed].ExcludeFromMonitorManager, dashed + " is a silent cache ([VAR-9])");
    }
}

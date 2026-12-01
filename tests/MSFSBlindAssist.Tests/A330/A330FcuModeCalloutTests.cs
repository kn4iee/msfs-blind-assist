using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.Services;
using MSFSBlindAssist.Settings;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>The A330's FCU says managed or selected in the Fenix's sentence ("FCU SPEED Mode: Managed"), with its
/// own Ctrl+M row, the first reading silent. The generic announce path is MainForm's Step 6; Deliver below mirrors
/// it (the definition first, the Ctrl+M mute, the description from the variable, the monitor's first-reading rule).</summary>
[Collection("SettingsManagerGlobalState")]
public class A330FcuModeCalloutTests : A330FcuAnnounceTestBase
{
    private static readonly (string A330Key, string FenixKey)[] Pairs =
    {
        (A330FcuState.SpeedDot, "I_FCU_SPEED_MANAGED"),
        (A330FcuState.HeadingDot, "I_FCU_HEADING_MANAGED"),
        (A330FcuState.AltitudeDot, "I_FCU_ALTITUDE_MANAGED"),
    };

    [Fact]
    public void The_sentences_are_the_Fenixs_own()
    {
        var fenix = new FenixA320Definition().GetVariables();
        var a330 = new IniA330Definition().GetVariables();
        foreach (var (a330Key, fenixKey) in Pairs)
        {
            Assert.Equal(fenix[fenixKey].DisplayName, a330[a330Key].DisplayName);
            Assert.Equal(fenix[fenixKey].ValueDescriptions, a330[a330Key].ValueDescriptions);
            Assert.True(a330[a330Key].IsAnnounced);
            Assert.Equal(UpdateFrequency.Continuous, a330[a330Key].UpdateFrequency);
        }
    }

    [Fact]
    public void Each_dot_has_its_own_Ctrl_M_row_and_the_dashes_have_none()
    {
        var vars = new IniA330Definition().GetVariables();
        var rows = MonitorRowBuilder.Build(vars).Select(r => r.Key).ToHashSet();
        foreach (var (a330Key, _) in Pairs) Assert.Contains(a330Key, rows);
        foreach (string dashed in new[] { A330FcuState.SpeedDashed, A330FcuState.HeadingDashed, A330FcuState.VerticalSpeedDashed })
            Assert.DoesNotContain(dashed, rows);
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void A_speed_knob_push_says_managed(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            var s = new Session();
            var fenix = new FenixA320Definition().GetVariables()["I_FCU_SPEED_MANAGED"];
            s.Deliver(A330FcuState.SpeedDot, 0);   // the first reading: selected
            s.Deliver(A330FcuState.SpeedDot, 1);   // the push
            s.Deliver(A330FcuState.SpeedDot, 1);   // the same reading again says nothing more
            Assert.Equal(new[] { $"{fenix.DisplayName}: {fenix.ValueDescriptions[1]}" }, s.Speech.All);
            Assert.Equal("FCU SPEED Mode: Managed", s.Speech.All[0]);
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void A_heading_knob_pull_says_selected(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            var s = new Session();
            var fenix = new FenixA320Definition().GetVariables()["I_FCU_HEADING_MANAGED"];
            s.Deliver(A330FcuState.HeadingDot, 1);
            s.Deliver(A330FcuState.HeadingDot, 0);   // the pull
            Assert.Equal(new[] { $"{fenix.DisplayName}: {fenix.ValueDescriptions[0]}" }, s.Speech.All);
            Assert.Equal("FCU HEADING Mode: Selected", s.Speech.All[0]);
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void The_altitude_dot_says_the_Fenix_altitude_sentence(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            var s = new Session();
            s.Deliver(A330FcuState.AltitudeDot, 0);
            s.Deliver(A330FcuState.AltitudeDot, 1);
            Assert.Equal(new[] { "FCU ALTITUDE MODE: Managed" }, s.Speech.All);
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void The_first_reading_is_silent(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            var s = new Session();
            foreach (var (a330Key, _) in Pairs) s.Deliver(a330Key, 1);
            s.Deliver(A330FcuState.SpeedDashed, 1);
            Assert.Empty(s.Speech.All);
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void A_muted_row_says_nothing(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            Mute(A330FcuState.SpeedDot);
            var s = new Session();
            s.Deliver(A330FcuState.SpeedDot, 0);
            s.Deliver(A330FcuState.SpeedDot, 1);
            Assert.Empty(s.Speech.All);
            // the other rows still speak
            s.Deliver(A330FcuState.HeadingDot, 0);
            s.Deliver(A330FcuState.HeadingDot, 1);
            Assert.Equal(new[] { "FCU HEADING Mode: Managed" }, s.Speech.All);
            return 0;
        });
}

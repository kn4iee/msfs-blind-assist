using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>The A330's autopilot and autothrust announcements take the Fenix's sentences ("FCU AUTOPILOT 1: Activated"),
/// the FCU following the Fenix (owner, 2026-11-21), with their own Ctrl+M rows and the first reading silent.</summary>
[Collection("SettingsManagerGlobalState")]
public class A330AutopilotCalloutTests : A330FcuAnnounceTestBase
{
    private static readonly (string A330Key, string FenixKey)[] Pairs =
    {
        ("A330_AP1_ON", "I_FCU_AP1"),
        ("A330_AP2_ON", "I_FCU_AP2"),
        ("A330_ATHR_ON", "I_FCU_ATHR"),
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
            Assert.False(a330[a330Key].ExcludeFromMonitorManager);   // its Ctrl+M row
        }
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Autopilot_1_on_is_said_as_the_Fenix_says_it(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            var s = new Session();
            var fenix = new FenixA320Definition().GetVariables()["I_FCU_AP1"];
            s.Deliver("A330_AP1_ON", 0);   // the first reading is silent
            Assert.Empty(s.Speech.All);
            s.Deliver("A330_AP1_ON", 1);
            s.Deliver("A330_AP1_ON", 1);   // the same reading again says nothing more
            Assert.Equal(new[] { $"{fenix.DisplayName}: {fenix.ValueDescriptions[1]}" }, s.Speech.All);
            Assert.Equal("FCU AUTOPILOT 1: Activated", s.Speech.All[0]);
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Autothrust_off_is_said_as_the_Fenix_says_it(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            var s = new Session();
            var fenix = new FenixA320Definition().GetVariables()["I_FCU_ATHR"];
            s.Deliver("A330_ATHR_ON", 1);
            Assert.Empty(s.Speech.All);
            s.Deliver("A330_ATHR_ON", 0);
            Assert.Equal(new[] { $"{fenix.DisplayName}: {fenix.ValueDescriptions[0]}" }, s.Speech.All);
            Assert.Equal("FCU ATHR: Off", s.Speech.All[0]);
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void An_autopilot_disconnect_is_said_as_the_Fenix_says_it(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            var s = new Session();
            s.Deliver("A330_AP2_ON", 1);
            s.Deliver("A330_AP2_ON", 0);
            Assert.Equal(new[] { "FCU AUTOPILOT 2: Off" }, s.Speech.All);
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void A_muted_row_says_nothing(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            Mute("A330_AP1_ON");
            var s = new Session();
            s.Deliver("A330_AP1_ON", 0);
            s.Deliver("A330_AP1_ON", 1);
            Assert.Empty(s.Speech.All);
            // the other rows still speak
            s.Deliver("A330_ATHR_ON", 0);
            s.Deliver("A330_ATHR_ON", 1);
            Assert.Equal(new[] { "FCU ATHR: Activated" }, s.Speech.All);
            return 0;
        });
}

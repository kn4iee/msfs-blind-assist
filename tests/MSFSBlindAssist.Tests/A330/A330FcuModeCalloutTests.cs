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
public class A330FcuModeCalloutTests : IDisposable
{
    private static readonly (string A330Key, string FenixKey)[] Pairs =
    {
        (A330FcuState.SpeedDot, "I_FCU_SPEED_MANAGED"),
        (A330FcuState.HeadingDot, "I_FCU_HEADING_MANAGED"),
        (A330FcuState.AltitudeDot, "I_FCU_ALTITUDE_MANAGED"),
    };

    private readonly List<string> _savedMutes;

    public A330FcuModeCalloutTests()
    {
        _savedMutes = SettingsManager.Current.A330DisabledMonitorVariables;
        SettingsManager.Current.A330DisabledMonitorVariables = new List<string>();
        SettingsManager.Current.RebuildDisabledMonitorVariableCaches();
    }

    public void Dispose()
    {
        SettingsManager.Current.A330DisabledMonitorVariables = _savedMutes;
        SettingsManager.Current.RebuildDisabledMonitorVariableCaches();
    }

    public static TheoryData<string> Cultures() => new() { "de-DE", "sv-SE", "en-US" };

    private sealed class Session
    {
        public readonly IniA330Definition Def = new();
        public readonly SpeechCapture Speech = new();
        private readonly SimVarMonitor _monitor = new();
        private readonly Dictionary<string, SimVarDefinition> _vars;

        public Session()
        {
            _vars = Def.GetVariables();
            _monitor.EnableAnnouncements();
            _monitor.ValueChanged += (_, e) => { if (!e.IsInitialValue && e.Description.Length > 0) Speech.Announce(e.Description); };
        }

        /// <summary>One delivery as MainForm's Step 6 handles it for a Continuous announced variable.</summary>
        public void Deliver(string key, double value)
        {
            if (Def.ProcessSimVarUpdate(key, value, Speech)) return;
            var d = _vars[key];
            if (!d.IsAnnounced || d.UpdateFrequency != UpdateFrequency.Continuous) return;
            if (IniA330Definition.DisabledMonitorSet.Contains(key)) return;
            string description = d.ValueDescriptions.TryGetValue(value, out string? text)
                ? $"{d.DisplayName}: {text}"
                : FormattableString.Invariant($"{d.DisplayName}: {value}");
            _monitor.ProcessUpdate(key, value, description);
        }
    }

    private static void Mute(string key)
    {
        SettingsManager.Current.A330DisabledMonitorVariables.Add(key);
        SettingsManager.Current.RebuildDisabledMonitorVariableCaches();
    }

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

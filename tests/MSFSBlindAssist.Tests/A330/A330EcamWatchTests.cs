// The E/WD call-outs on the definition: the background watch, with no simulator. Its timer is left to the test, which runs the
// work (WatchEcam) once a reading, on a clock the test moves.

using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.Aircraft.A330.Display;
using MSFSBlindAssist.Hotkeys;
using MSFSBlindAssist.Settings;
using Xunit;

namespace MSFSBlindAssist.Tests;

[Collection("SettingsManagerGlobalState")]
public sealed class A330EcamWatchTests : IDisposable
{
    private readonly List<string> _savedMutes;

    public A330EcamWatchTests()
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

    private static void Mute(string key, bool muted)
    {
        var list = SettingsManager.Current.A330DisabledMonitorVariables;
        list.Remove(key);
        if (muted) list.Add(key);
        SettingsManager.Current.RebuildDisabledMonitorVariableCaches();
    }

    private static readonly string[] Rows = { A330CalloutRows.EwdWarningsKey, A330CalloutRows.EwdCautionsKey, A330CalloutRows.EwdMemosKey };

    private static A330Frame Fixture(string name) =>
        A330ReplayDisplays.FromFixtures(name + ".json").Latest(A330Gauge.Ewd)!;

    private sealed class Rig : IDisposable
    {
        private long _readTicks = 5_000_000;
        public long Now = 100_000;

        public Rig()
        {
            Def = new IniA330Definition { Displays = Displays, RunEcamWatchTimer = false, NowMs = () => Now, SaveSettings = () => Saves++ };
        }

        public A330ReplayDisplays Displays { get; } = new();
        public IniA330Definition Def { get; }
        public SpeechCapture Speech { get; } = new();
        public int Saves;

        public void Start() => Assert.True(Def.ProcessSimVarUpdate(IniA330Definition.EcamPhaseKey, 2, Speech));

        /// <summary>A master lamp update, by the panel's own key, as the simulator's updates reach the definition.</summary>
        public void Lamp(string key, double value) => Def.ProcessSimVarUpdate(key, value, Speech);

        public void Show(string fixture) => Displays.Show(Fixture(fixture) with { ReadTicks = ++_readTicks });

        public void Read(string fixture, long advanceMs = 1000)
        {
            Now += advanceMs;
            Show(fixture);
            Def.WatchEcam();
        }

        public int Wants => Displays.Wants.Count(w => w.Gauge == A330Gauge.Ewd);
        public int Releases => Displays.Releases.Count(w => w.Gauge == A330Gauge.Ewd);

        public void Dispose() => Def.OnSwitchedAway();
    }

    [Fact]
    public void The_watch_wants_the_EWD_while_a_row_is_unmuted()
    {
        using var rig = new Rig();
        Assert.Empty(rig.Displays.Wants);
        rig.Start();
        var want = Assert.Single(rig.Displays.Wants);
        Assert.Equal(A330Gauge.Ewd, want.Gauge);
        Assert.Equal(1000, want.RefreshMs);
        // later phase updates start no second watch, and say nothing
        rig.Start();
        Assert.Single(rig.Displays.Wants);
        Assert.Empty(rig.Speech.All);
        // one row muted: still wanted
        Mute(A330CalloutRows.EwdWarningsKey, true);
        rig.Read("p08_ewd_idle_rr");
        Assert.Equal(0, rig.Releases);
    }

    [Fact]
    public void All_three_rows_muted_lets_the_EWD_go()
    {
        using var rig = new Rig();
        rig.Start();
        rig.Read("p08_ewd_idle_rr");
        foreach (string row in Rows) Mute(row, true);
        rig.Read("p08_ewd_apu_fire_rr");
        rig.Read("p08_ewd_apu_fire_rr");
        Assert.Equal(1, rig.Releases);
        Assert.Null(rig.Displays.RefreshWanted(A330Gauge.Ewd, rig.Displays.Wants[0].Owner));
        Assert.Empty(rig.Speech.All);

        // unmuted again: wanted again, and the next page is silent
        foreach (string row in Rows) Mute(row, false);
        rig.Lamp("A330_MASTER_WARN_LT", 1);
        rig.Read("p08_ewd_apu_fire_rr");
        rig.Read("p08_ewd_apu_fire_rr");
        Assert.Equal(2, rig.Wants);
        Assert.Empty(rig.Speech.All);
    }

    [Fact]
    public void A_frame_is_fed_only_when_two_frames_agree()
    {
        using var rig = new Rig();
        rig.Start();
        rig.Lamp("A330_MASTER_WARN_LT", 0);
        rig.Read("p08_ewd_idle_rr");
        rig.Read("p08_ewd_idle_rr");
        rig.Lamp("A330_MASTER_WARN_LT", 1);   // the master warning lights
        rig.Read("p08_ewd_apu_fire_rr");
        Assert.Empty(rig.Speech.All);   // one frame of the new page: not yet
        rig.Read("p08_ewd_apu_fire_rr");
        Assert.Equal(new[] { "APU FIRE" }, rig.Speech.All);
        Assert.Equal(new[] { "APU FIRE" }, rig.Speech.Interrupts);   // a warning interrupts
        // a frame already taken is not a new reading
        rig.Def.WatchEcam();
        rig.Read("p08_ewd_apu_fire_rr");
        Assert.Single(rig.Speech.All);

        // gone for the hold: cleared, non-interrupting
        rig.Lamp("A330_MASTER_WARN_LT", 0);
        rig.Read("p08_ewd_idle_rr");
        rig.Read("p08_ewd_idle_rr");   // two agreeing frames: absent from here
        rig.Read("p08_ewd_idle_rr", 5000);
        // the panel says its own master lamp changes; only the E/WD's call-outs are in question here
        Assert.Equal(new[] { "APU FIRE", "APU FIRE cleared" }, rig.Speech.All.Where(s => !s.StartsWith("Master")));
        Assert.Single(rig.Speech.Interrupts);
    }

    [Fact]
    public void The_lamps_state_is_the_one_sampled_at_each_of_the_two_readings()
    {
        using var rig = new Rig();
        rig.Start();
        rig.Read("p08_ewd_idle_rr");
        rig.Read("p08_ewd_idle_rr");
        rig.Lamp("A330_MASTER_CAUT_LT", 1);
        rig.Read("p08_ewd_apu_fire_rr");
        rig.Lamp("A330_MASTER_CAUT_LT", 0);   // gone again by the second reading: lit at the first still counts
        rig.Read("p08_ewd_apu_fire_rr");
        Assert.Equal(new[] { "APU FIRE" }, rig.Speech.All);
        Assert.Empty(rig.Speech.Interrupts);   // a caution
    }

    [Fact]
    public void A_flight_reload_starts_silent_again()
    {
        using var rig = new Rig();
        rig.Start();
        rig.Read("p08_ewd_idle_rr");
        rig.Read("p08_ewd_idle_rr");
        rig.Def.OnSimContextReset();
        rig.Lamp("A330_MASTER_WARN_LT", 1);
        rig.Read("p08_ewd_apu_fire_rr");
        rig.Read("p08_ewd_apu_fire_rr");
        Assert.Empty(rig.Speech.All);
        // and the reset that follows a reconnect
        rig.Def.ResetAnnouncementBaselines();
        rig.Read("p08_ewd_idle_rr");
        rig.Read("p08_ewd_idle_rr");
        Assert.Empty(rig.Speech.All);
    }

    [Fact]
    public void A_switch_away_stops_the_watch()
    {
        using var rig = new Rig();
        rig.Start();
        rig.Read("p08_ewd_idle_rr");
        rig.Def.OnSwitchedAway();
        Assert.Equal(1, rig.Releases);
        int wants = rig.Wants;
        rig.Lamp("A330_MASTER_WARN_LT", 1);
        rig.Read("p08_ewd_apu_fire_rr");
        rig.Read("p08_ewd_apu_fire_rr");
        Assert.Empty(rig.Speech.All);
        Assert.Equal(wants, rig.Wants);
    }

    [Fact]
    public void The_phase_variable_says_nothing_and_has_no_row_of_its_own()
    {
        var def = new IniA330Definition();
        var variable = def.GetVariables()[IniA330Definition.EcamPhaseKey];
        Assert.Equal("INI_ECAM_PHASE", variable.Name);
        Assert.True(variable.ExcludeFromMonitorManager);
        var speech = new SpeechCapture();
        Assert.True(def.ProcessSimVarUpdate(IniA330Definition.EcamPhaseKey, 3, speech));
        Assert.Empty(speech.All);
        def.OnSwitchedAway();
    }

    [Fact]
    public void The_ECAM_call_out_key_mutes_and_unmutes_the_three_rows()
    {
        using var rig = new Rig();
        var sim = Tests.FirstOfficer.SeededSimConnectCache.With();

        // some unmuted: mutes all three, says so once
        Mute(A330CalloutRows.EwdMemosKey, true);
        Assert.True(rig.Def.HandleHotkeyAction(HotkeyAction.ToggleECAMMonitoring, sim, rig.Speech, null!, null!));
        Assert.All(Rows, row => Assert.True(rig.Def.IsCalloutMuted(row)));
        Assert.Equal(new[] { "E W D monitoring disabled" }, rig.Speech.All);
        Assert.Equal(new[] { "E W D monitoring disabled" }, rig.Speech.Interrupts);
        Assert.Equal(1, rig.Saves);

        // all muted: unmutes all three
        Assert.True(rig.Def.HandleHotkeyAction(HotkeyAction.ToggleECAMMonitoring, sim, rig.Speech, null!, null!));
        Assert.All(Rows, row => Assert.False(rig.Def.IsCalloutMuted(row)));
        Assert.Equal(new[] { "E W D monitoring disabled", "E W D monitoring enabled" }, rig.Speech.All);
        Assert.Equal(2, rig.Saves);
    }
}

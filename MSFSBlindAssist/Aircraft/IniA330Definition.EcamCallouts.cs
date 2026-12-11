// Plan 08 owns this file: the E/WD call-outs.

using MSFSBlindAssist.Accessibility;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.Aircraft.A330.Display;
using MSFSBlindAssist.Aircraft.A330.Ecam;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Aircraft;

/// <summary>
/// The E/WD's warnings, cautions and memos called out (the three "E/WD ..." rows in Ctrl+M), and the ECAM call-out key.
/// </summary>
/// <remarks>
/// <para>The A330's variable updates flow only while it is the active aircraft, so the first update of the ECAM phase
/// (<c>INI_ECAM_PHASE</c>, consumed here, never spoken) starts the watch: a UI timer at the background refresh and, while a
/// row is not muted, the E/WD wanted from the display reader at that refresh. Each reading takes the latest complete frame
/// not already taken; a page is given to <see cref="A330EcamAnnouncer"/> only when the page before it had the same lines
/// (two agreeing frames), with the master lamps as they were at either reading. All three rows muted lets the display go
/// and says nothing; unmuted, it is wanted again and the next page is silent. The E/WD window being shown does not pause
/// the call-outs: the window never speaks. A switch away stops the timer and lets the display go; a flight reload or a
/// reconnect makes the next page silent.</para>
/// <para>Everything here runs on the UI thread: the variable updates and the timer's ticks.</para>
/// </remarks>
public partial class IniA330Definition
{
    internal const string EcamPhaseKey = "A330_ECAM_PHASE";

    private const string MasterWarningLampKey = "A330_MASTER_WARN_LT", MasterCautionLampKey = "A330_MASTER_CAUT_LT";

    private static readonly string[] EwdRows =
        { A330CalloutRows.EwdWarningsKey, A330CalloutRows.EwdCautionsKey, A330CalloutRows.EwdMemosKey };

    private readonly object _ecamWatchOwner = new();
    private bool _ecamWatchOn;
    private System.Windows.Forms.Timer? _ecamWatchTimer;
    private ScreenReaderAnnouncer? _ecamWatchAnnouncer;
    private A330EcamAnnouncer? _ecamAnnouncer;   // set while the E/WD is wanted
    private long? _ecamLastReadTicks;            // the read time of the last frame the watch took
    private A330EwdPage? _ecamPreviousPage;      // the page of the reading before
    private (bool Warning, bool Caution) _ecamPreviousLamps;

    /// <summary>Test seams: whether the watch runs its own timer (a test runs <see cref="WatchEcam"/> itself), and the save
    /// the call-out key makes of the settings.</summary>
    internal bool RunEcamWatchTimer { get; set; } = true;
    internal Action SaveSettings { get; set; } = () => Settings.SettingsManager.Save();

    partial void AddEcamVariables(Dictionary<string, SimVarDefinition> vars)
    {
        // Consumed by ProcessEcamUpdate, never spoken by the generic monitor, no row of its own ([VAR-9]). Measured
        // 2026-12-11: 2 on the ground before taxi, 3 at the start of the takeoff run, 5, 6, then 7 in the climb.
        Watched(vars, EcamPhaseKey, "INI_ECAM_PHASE", "ECAM phase", silent: true);
    }

    partial void ProcessEcamUpdate(string varName, double value, ScreenReaderAnnouncer announcer, ref bool handled)
    {
        if (varName != EcamPhaseKey) return;
        handled = true;
        StartEcamWatch(announcer);
    }

    partial void ResetEcamBaselines(bool contextReset)
    {
        if (_ecamAnnouncer is not null) FreshEcam();
    }

    /// <summary>A master lamp as the panel last saw it. The panel's state-row branch consumes the lamps' updates before
    /// this file's update handler, so this reads its baseline, read only: it moves on every delivery and is cleared on a
    /// reset, so a lamp lit through a flight reload or a reconnect reads unlit until it changes.</summary>
    private bool MasterLampLit(string key) => _stateBaseline.TryGetValue(key, out double value) && value != 0;

    private void StartEcamWatch(ScreenReaderAnnouncer announcer)
    {
        _ecamWatchAnnouncer = announcer;
        if (_ecamWatchOn) return;
        _ecamWatchOn = true;
        if (!AllEwdRowsMuted) WantEwd();
        if (!RunEcamWatchTimer) return;
        _ecamWatchTimer = new System.Windows.Forms.Timer { Interval = McduWatchRefreshMs };
        _ecamWatchTimer.Tick += (_, _) => WatchEcam();
        _ecamWatchTimer.Start();
    }

    private bool AllEwdRowsMuted => EwdRows.All(IsCalloutMuted);

    /// <summary>One reading of the watch (its timer's work). UI thread.</summary>
    internal void WatchEcam()
    {
        if (!_ecamWatchOn) return;
        if (AllEwdRowsMuted)
        {
            ReleaseEwd();
            return;
        }
        if (_ecamAnnouncer is null) WantEwd();
        if (Displays.Latest(A330Gauge.Ewd) is not { } frame) return;
        // the timer and the reader's refresh are not in step: a frame already taken is not a new reading
        if (frame.ReadTicks == _ecamLastReadTicks) return;
        _ecamLastReadTicks = frame.ReadTicks;
        if (A330EwdPage.From(frame) is not { } page) return;

        var lamps = (Warning: MasterLampLit(MasterWarningLampKey), Caution: MasterLampLit(MasterCautionLampKey));
        var before = _ecamPreviousPage;
        var beforeLamps = _ecamPreviousLamps;
        _ecamPreviousPage = page;
        _ecamPreviousLamps = lamps;
        if (before is null || !SameMessageLines(before, page)) return;

        var said = _ecamAnnouncer!.Next(page, NowMs(), lamps.Warning || beforeLamps.Warning, lamps.Caution || beforeLamps.Caution, IsCalloutMuted);
        foreach (var line in said)
        {
            if (line.Interrupt) _ecamWatchAnnouncer?.AnnounceImmediate(line.Text);
            else _ecamWatchAnnouncer?.Announce(line.Text);
        }
    }

    private static bool SameMessageLines(A330EwdPage a, A330EwdPage b) =>
        a.Left.SequenceEqual(b.Left) && a.Right.SequenceEqual(b.Right);

    private void WantEwd()
    {
        FreshEcam();
        Displays.Want(A330Gauge.Ewd, _ecamWatchOwner, McduWatchRefreshMs);
    }

    /// <summary>A fresh watch: its first page is silent.</summary>
    private void FreshEcam()
    {
        _ecamAnnouncer = new A330EcamAnnouncer();
        _ecamLastReadTicks = null;
        _ecamPreviousPage = null;
        _ecamPreviousLamps = default;
    }

    private void ReleaseEwd()
    {
        if (_ecamAnnouncer is null) return;
        _ecamAnnouncer = null;
        Displays.Release(A330Gauge.Ewd, _ecamWatchOwner);
    }

    private void StopEcamWatch()
    {
        _ecamWatchTimer?.Stop();
        _ecamWatchTimer?.Dispose();
        _ecamWatchTimer = null;
        ReleaseEwd();
        _ecamWatchOn = false;
        _ecamWatchAnnouncer = null;
    }

    /// <summary>The ECAM call-out key: mutes the three rows together when any is unmuted, else unmutes them, saves, and says
    /// the new state once (the A320's and A380's words).</summary>
    private void ToggleEcamCallouts(ScreenReaderAnnouncer announcer)
    {
        var muted = Settings.SettingsManager.Current.A330DisabledMonitorVariables;
        bool mute = !AllEwdRowsMuted;
        foreach (string row in EwdRows)
        {
            muted.Remove(row);
            if (mute) muted.Add(row);
        }
        Settings.SettingsManager.Current.RebuildDisabledMonitorVariableCaches();
        SaveSettings();
        announcer.AnnounceImmediate(mute ? "E W D monitoring disabled" : "E W D monitoring enabled");
    }
}

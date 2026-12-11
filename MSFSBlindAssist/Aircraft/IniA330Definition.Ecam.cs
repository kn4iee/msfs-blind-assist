// Plan 08 owns this file: the ECAM.

using MSFSBlindAssist.Accessibility;
using MSFSBlindAssist.Aircraft.A330.Display;
using MSFSBlindAssist.Hotkeys;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Aircraft;

public partial class IniA330Definition
{
    /// <summary>Instrument camera view (0-based), found by sweeping all 38 on 2026-10-16: view 3 frames
    /// both ECAM screens.</summary>
    internal const int EcamView = 3;

    /// <summary>The E/WD window this definition opened (also a tracked window), closed on a switch away.</summary>
    private Forms.IniA330.A330EwdWindow? _ewdWindow;

    /// <summary>The system display window this definition opened (also a tracked window), closed on a switch away.</summary>
    private Forms.IniA330.A330SdWindow? _sdWindow;

    /// <summary>The map's status control reading L:INI_ECAM_ACTIVE_PAGE: the lower ECAM page shown.</summary>
    private const string EcamPageKey = "A330_ECAM_PAGE";

    /// <summary>True when the display reader can read, so an ECAM display key opens its window; false in the four states
    /// where it cannot (not installed, no access, not recognised, out of date), where the key reads the screen with the AI
    /// instead and says nothing of its own. Failed opens the window too: a newly wanted display gives the reader a new run.</summary>
    internal static bool EcamWindowOpens(A330ReaderState state) =>
        state is not (A330ReaderState.NotInstalled or A330ReaderState.NoAccess
            or A330ReaderState.NotRecognised or A330ReaderState.OutOfDate);

    /// <summary>Opens the E/WD window, or brings the open one forward. <paramref name="inactive"/>: without taking the
    /// focus (a test).</summary>
    internal Forms.IniA330.A330EwdWindow OpenEwdWindow(SimConnectManager sim, ScreenReaderAnnouncer announcer, bool inactive = false)
    {
        ShowTrackedWindow(
            () => _ewdWindow = new Forms.IniA330.A330EwdWindow(this, sim, announcer) { ShowInactive = inactive },
            w => { if (inactive) w.Show(); else w.ShowForm(); });
        return _ewdWindow!;
    }

    /// <summary>The E/WD window while it is open (a test).</summary>
    internal Forms.IniA330.A330EwdWindow? EwdWindow => _ewdWindow is { IsDisposed: false } ? _ewdWindow : null;

    /// <summary>Opens the system display window, or brings the open one forward. <paramref name="inactive"/>: without
    /// taking the focus (a test).</summary>
    internal Forms.IniA330.A330SdWindow OpenSdWindow(SimConnectManager sim, ScreenReaderAnnouncer announcer, bool inactive = false)
    {
        ShowTrackedWindow(
            () => _sdWindow = new Forms.IniA330.A330SdWindow(this, sim, announcer, () => EcamPage(sim)) { ShowInactive = inactive },
            w => { if (inactive) w.Show(); else w.ShowForm(); });
        return _sdWindow!;
    }

    /// <summary>The system display window while it is open (a test).</summary>
    internal Forms.IniA330.A330SdWindow? SdWindow => _sdWindow is { IsDisposed: false } ? _sdWindow : null;

    /// <summary>The lower ECAM page number the simulator last sent, rounded; null while unread.</summary>
    private static int? EcamPage(SimConnectManager sim) =>
        sim.GetCachedVariableValue(EcamPageKey) is double page && double.IsFinite(page)
            ? (int)Math.Round(page, MidpointRounding.AwayFromZero) : null;

    /// <summary>The aircraft was switched away from: the E/WD and system display windows are disposed, which lets their
    /// displays go.</summary>
    partial void CloseEcamWindows()
    {
        StopEcamWatch();
        var ewd = _ewdWindow;
        _ewdWindow = null;
        if (ewd is { IsDisposed: false }) ewd.Dispose();
        var sd = _sdWindow;
        _sdWindow = null;
        if (sd is { IsDisposed: false }) sd.Dispose();
    }

    partial void HandleEcamHotkey(HotkeyAction action, SimConnectManager sim, ScreenReaderAnnouncer announcer, Form parentForm, HotkeyManager hotkeys, ref bool handled)
    {
        switch (action)
        {
            case HotkeyAction.ReadDisplayUpperECAM:
                if (EcamWindowOpens(Displays.State))
                {
                    hotkeys.ExitOutputHotkeyMode();
                    OpenEwdWindow(sim, announcer);
                }
                else
                    ReadDisplay(Services.GeminiService.DisplayType.UpperECAM, "Upper ECAM", announcer, parentForm,
                        new Services.InstrumentViewRequest(sim, EcamView));
                handled = true; return;
            case HotkeyAction.ToggleECAMMonitoring:
                ToggleEcamCallouts(announcer);
                handled = true; return;
            case HotkeyAction.ReadDisplayLowerECAM:
                if (EcamWindowOpens(Displays.State))
                {
                    hotkeys.ExitOutputHotkeyMode();
                    OpenSdWindow(sim, announcer);
                }
                else
                    ReadDisplay(Services.GeminiService.DisplayType.LowerECAM, "System display", announcer, parentForm,
                        new Services.InstrumentViewRequest(sim, EcamView));
                handled = true; return;
        }
    }
}

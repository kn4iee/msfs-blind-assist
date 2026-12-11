// The E/WD window on the replay source: opened as Alt+E opens it, its list, its keys, its close. The window is shown
// far off the screen and without taking the focus, as the base's tests do.

using System.Drawing;
using System.Windows.Forms;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330.Display;
using MSFSBlindAssist.Forms.IniA330;
using MSFSBlindAssist.SimConnect;
using MSFSBlindAssist.Tests.FirstOfficer;
using Xunit;

namespace MSFSBlindAssist.Tests;

public class A330EwdWindowTests : IDisposable
{
    private readonly IniA330Definition _def = new();
    private readonly SimConnectManager _sim = SeededSimConnectCache.With();
    private readonly SpeechCapture _speech = new();

    public void Dispose() => _def.OnSwitchedAway();

    private A330EwdWindow Open(A330ReplayDisplays displays)
    {
        _def.Displays = displays;
        var w = _def.OpenEwdWindow(_sim, _speech, inactive: true);
        w.StartPosition = FormStartPosition.Manual;
        w.Location = new Point(-32000, -32000);
        return w;
    }

    private static string[] Items(A330EwdWindow w) =>
        w.Controls.Find("E/WD display", true).OfType<ListBox>().Single().Items.Cast<string>().ToArray();

    [Fact]
    public void Alt_E_opens_the_window_while_the_reader_runs()
    {
        var displays = A330ReplayDisplays.FromFixtures("p08_ewd_ground_rr.json");
        var w = Open(displays);

        Assert.Same(w, _def.EwdWindow);
        Assert.True(w.Visible);
        Assert.Equal("A330 E/WD", w.Text);
        Assert.Equal(250, displays.RefreshWanted(A330Gauge.Ewd, w));
        Assert.Empty(_speech.All);
        // a second open brings the same window forward
        Assert.Same(w, _def.OpenEwdWindow(_sim, _speech, inactive: true));
    }

    [Fact]
    public void Alt_E_falls_back_to_the_AI_read_silently_when_it_cannot_read()
    {
        var cannot = new[] { A330ReaderState.NotInstalled, A330ReaderState.NoAccess, A330ReaderState.NotRecognised, A330ReaderState.OutOfDate };
        foreach (var state in Enum.GetValues<A330ReaderState>())
            Assert.Equal(!cannot.Contains(state), IniA330Definition.EcamWindowOpens(state));
    }

    [Fact]
    public void The_window_lists_the_fixture_and_says_colours_not_read()
    {
        var w = Open(A330ReplayDisplays.FromFixtures("p08_ewd_ground_rr.json"));
        var items = Items(w);
        Assert.Equal("Colours not read yet", items[0]);
        Assert.Equal("Thrust limit: XX, XX", items[1]);
        Assert.Contains("FOB: 141260 LBS", items);
        Assert.Equal("Right: APU BLEED", items[^1]);
    }

    [Fact]
    public void The_window_lists_a_coloured_fixture_without_the_waiting_row()
    {
        var w = Open(A330ReplayDisplays.FromFixtures("p08_ewd_caution_ge.json"));
        var items = Items(w);
        Assert.Equal("Thrust limit: XX amber, XX amber", items[0]);
        Assert.Contains("Left: FUEL ZFW ZFCG DISAGREE, amber", items);
    }

    [Fact]
    public void The_window_carries_the_ECAM_keys()
    {
        var w = Open(A330ReplayDisplays.FromFixtures("p08_ewd_ground_rr.json"));
        var keys = w.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<Button>().ToArray();
        Assert.Equal(new[] { "A330_TO_CONFIG", "A330_ECAM_CLR", "A330_ECAM_RCL", "A330_ECAM_STS", "A330_ECAM_EMER_CANC", "A330_ECAM_ALL" },
            keys.Select(k => k.Name));
        Assert.Equal(new[] { "T.O. CONFIG", "ECAM CLR", "ECAM RCL", "ECAM STS", "Emergency Cancel", "ECAM All" },
            keys.Select(k => k.Text));
    }

    [Fact]
    public void Escape_returns_to_the_window_before()
    {
        // The window before is brought back by the base on close (it needs the real desktop, so a test checks the close and
        // the release the same close does).
        var displays = A330ReplayDisplays.FromFixtures("p08_ewd_ground_rr.json");
        var w = Open(displays);
        var method = typeof(Form).GetMethod("ProcessCmdKey", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var msg = Message.Create(IntPtr.Zero, 0x0100, (IntPtr)(int)Keys.Escape, (IntPtr)1);
        object?[] args = [msg, Keys.Escape];
        Assert.True((bool)method.Invoke(w, args)!);

        Assert.True(w.IsDisposed);
        Assert.Null(displays.RefreshWanted(A330Gauge.Ewd, w));
        Assert.Null(_def.EwdWindow);
        Assert.Empty(_speech.All);
    }

    [Fact]
    public void A_switch_away_closes_the_window()
    {
        var displays = A330ReplayDisplays.FromFixtures("p08_ewd_ground_rr.json");
        var w = Open(displays);

        _def.OnSwitchedAway();

        Assert.True(w.IsDisposed);
        Assert.Null(displays.RefreshWanted(A330Gauge.Ewd, w));
        Assert.Null(_def.EwdWindow);
    }
}

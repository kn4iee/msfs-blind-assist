// The system display window (lower ECAM) on the replay source: opened as Alt+S opens it, its list following the page
// shown, its keys, its close. The window is shown far off the screen and without taking the focus, as the base's tests
// do. The page variable is given as a lambda, or through the definition's own reading of the cached page variable.

using System.Drawing;
using System.Windows.Forms;
using MSFSBlindAssist.Accessibility;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330.Display;
using MSFSBlindAssist.Forms.IniA330;
using MSFSBlindAssist.SimConnect;
using MSFSBlindAssist.Tests.FirstOfficer;
using Xunit;

namespace MSFSBlindAssist.Tests;

public class A330SdWindowTests : IDisposable
{
    private readonly Recording _def = new();
    private readonly SimConnectManager _sim = SeededSimConnectCache.With();
    private readonly SpeechCapture _speech = new();
    private readonly List<Form> _windows = new();

    public void Dispose()
    {
        foreach (var w in _windows) w.Dispose();
        _def.OnSwitchedAway();
    }

    /// <summary>The A330 with every panel write recorded and answered: the real write needs the SimConnect SDK's native
    /// library, which the test run does not have, and a key press only has to reach it.</summary>
    private sealed class Recording : IniA330Definition
    {
        public List<(string Key, double Value)> Presses { get; } = new();

        public override bool HandleUIVariableSet(string varKey, double value, SimVarDefinition varDef,
            SimConnectManager simConnect, ScreenReaderAnnouncer announcer)
        {
            Presses.Add((varKey, value));
            return true;
        }
    }

    private static A330Frame Frame(string name)
    {
        string json = File.ReadAllText(Path.Combine(
            ClaudeContextBudgetTests.RepoRoot(), "tests", "MSFSBlindAssist.Tests", "A330", "Fixtures", name + ".json"));
        return A330ReaderProtocol.ParseFrame(json, 0) ?? throw new InvalidOperationException(name);
    }

    /// <summary>The window over <paramref name="displays"/>, the page variable read through <paramref name="page"/>.</summary>
    private A330SdWindow Window(A330ReplayDisplays displays, Func<int?> page)
    {
        _def.Displays = displays;
        var w = new A330SdWindow(_def, _sim, _speech, page)
        {
            ShowInactive = true, StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000),
        };
        _windows.Add(w);
        w.Show();
        return w;
    }

    /// <summary>The window as Alt+S opens it.</summary>
    private A330SdWindow Open(A330ReplayDisplays displays)
    {
        _def.Displays = displays;
        var w = _def.OpenSdWindow(_sim, _speech, inactive: true);
        w.StartPosition = FormStartPosition.Manual;
        w.Location = new Point(-32000, -32000);
        return w;
    }

    private static string[] Items(A330SdWindow w) =>
        w.Controls.Find("System display", true).OfType<ListBox>().Single().Items.Cast<string>().ToArray();

    // The fixtures of 2026-12-11 have no colour: the window says so above the page.
    private const string ColoursNotRead = "Colours not read yet";

    [Fact]
    public void The_window_follows_the_page_shown()
    {
        int page = 9;
        var displays = A330ReplayDisplays.FromFixtures("p08_sd_apu.json");
        var w = Window(displays, () => page);
        Assert.Equal(new[]
        {
            ColoursNotRead, "APU",
            "APU generator load: 34", "APU generator voltage: 116", "APU generator frequency: 400", "APU bleed pressure: 35",
            "APU N: 100", "Centre: FLAP OPEN", "APU EGT: 450", "Not read: values shown as symbols",
            "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7",
        }, Items(w));

        page = 1;
        displays.Show(Frame("p08_sd_eng_running"));
        w.RefreshNow();
        var eng = Items(w);
        Assert.Equal("ENGINE", eng[1]);
        Assert.Contains("N2: 94.5, 94.5", eng);
        Assert.Contains("Fuel used: 610, 560 LBS", eng);

        page = 13;
        displays.Show(Frame("p08_sd_cruise"));
        w.RefreshNow();
        Assert.Equal("CRUISE", Items(w)[1]);
        Assert.Contains("Cabin altitude: 1180", Items(w));

        // a coloured frame: no waiting row
        page = 9;
        displays.Show(Frame("p08_sd_apu_ge"));
        w.RefreshNow();
        Assert.Equal(new[] { "APU", "APU bleed pressure: XX amber", "APU N: XX amber", "APU EGT: XX amber" }, Items(w).Take(4));
        Assert.Empty(_speech.All);
    }

    [Fact]
    public void A_page_key_press_changes_the_list_without_a_word()
    {
        int page = 9;
        var displays = A330ReplayDisplays.FromFixtures("p08_sd_apu.json");
        var w = Window(displays, () => page);
        Assert.Equal("APU", Items(w)[1]);

        w.Controls.Find("A330_ECAM_BLEED", true).OfType<Button>().Single().PerformClick();
        Assert.Equal(new[] { ("A330_ECAM_BLEED", 1.0) }, _def.Presses);

        // the simulator answers: the page variable, then the display
        page = 5;
        displays.Show(Frame("p08_sd_bleed"));
        w.RefreshNow();
        Assert.Equal(new[]
        {
            ColoursNotRead, "BLEED",
            "Upper left: 17", "Upper right: 17", "Pack temperature: 179, 181", "Centre: GND",
            "Middle left: 16", "Middle right: 14", "Middle left: 155", "Middle right: 160", "Centre: APU",
            "Not read: values shown as symbols",
            "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7",
        }, Items(w));
        Assert.Empty(_speech.All);
    }

    [Fact]
    public void A_frame_of_the_page_before_is_not_listed_under_the_new_title()
    {
        int page = 9;
        var displays = A330ReplayDisplays.FromFixtures("p08_sd_apu.json");
        var w = Window(displays, () => page);

        // the page variable moves first; the display still draws the APU page
        page = 5;
        w.RefreshNow();
        Assert.Equal(new[] { ColoursNotRead, "BLEED" }, Items(w));

        displays.Show(Frame("p08_sd_bleed"));
        w.RefreshNow();
        Assert.Contains("Pack temperature: 179, 181", Items(w));
        Assert.DoesNotContain(Items(w), r => r.StartsWith("APU ", StringComparison.Ordinal));
        Assert.Empty(_speech.All);
    }

    [Fact]
    public void The_window_carries_the_page_keys_then_STS_ALL_CLR_RCL()
    {
        var w = Window(A330ReplayDisplays.FromFixtures("p08_sd_apu.json"), () => 9);
        var keys = w.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<Button>().ToArray();
        Assert.Equal(new[]
        {
            "A330_ECAM_ENG", "A330_ECAM_HYD", "A330_ECAM_ELAC", "A330_ECAM_ELDC", "A330_ECAM_BLEED", "A330_ECAM_COND",
            "A330_ECAM_PRESS", "A330_ECAM_FUEL", "A330_ECAM_APU", "A330_ECAM_FCTL", "A330_ECAM_DOOR", "A330_ECAM_WHEEL",
            "A330_ECAM_STS", "A330_ECAM_ALL", "A330_ECAM_CLR", "A330_ECAM_RCL",
        }, keys.Select(k => k.Name));
        Assert.Equal(new[]
        {
            "ECAM Engine", "ECAM HYD", "ECAM ELAC", "ECAM ELDC", "ECAM Bleed", "ECAM COND", "ECAM PRESS", "ECAM Fuel",
            "ECAM APU", "ECAM FCTL", "ECAM Door", "ECAM Wheel", "ECAM STS", "ECAM All", "ECAM CLR", "ECAM RCL",
        }, keys.Select(k => k.Text));
        // the C/B key is no key of the window: measured, it leaves the page as it was
        Assert.DoesNotContain(keys, k => k.Name == "A330_ECAM_CB");

        foreach (var key in keys) key.PerformClick();
        Assert.Equal(keys.Select(k => (k.Name, 1.0)), _def.Presses);
        Assert.Empty(_speech.All);
    }

    [Fact]
    public void Alt_S_opens_the_window_while_the_reader_runs()
    {
        var displays = A330ReplayDisplays.FromFixtures("p08_sd_apu.json");
        var cache = SeededSimConnectCache.Cache(_sim);
        cache["A330_ECAM_PAGE"] = 9;
        var w = Open(displays);

        Assert.Same(w, _def.SdWindow);
        Assert.True(w.Visible);
        Assert.Equal("A330 system display", w.Text);
        Assert.Equal(250, displays.RefreshWanted(A330Gauge.Sd, w));
        Assert.Equal(new[] { ColoursNotRead, "APU", "APU generator load: 34" }, Items(w).Take(3));
        Assert.Empty(_speech.All);
        // a second open brings the same window forward
        Assert.Same(w, _def.OpenSdWindow(_sim, _speech, inactive: true));

        // the definition gives the window the page variable as the simulator last sent it
        cache["A330_ECAM_PAGE"] = 5;
        w.RefreshNow();
        Assert.Equal(new[] { ColoursNotRead, "BLEED" }, Items(w));
        // unread: no page, so no names
        cache.TryRemove("A330_ECAM_PAGE", out _);
        w.RefreshNow();
        Assert.Equal(new[] { ColoursNotRead, "APU", "Upper left: 34" }, Items(w).Take(3));
    }

    [Fact]
    public void A_switch_away_closes_the_window()
    {
        var displays = A330ReplayDisplays.FromFixtures("p08_sd_apu.json", "p08_ewd_ground_rr.json");
        var sd = Open(displays);
        var ewd = _def.OpenEwdWindow(_sim, _speech, inactive: true);

        _def.OnSwitchedAway();

        Assert.True(sd.IsDisposed);
        Assert.True(ewd.IsDisposed);
        Assert.Null(displays.RefreshWanted(A330Gauge.Sd, sd));
        Assert.Null(displays.RefreshWanted(A330Gauge.Ewd, ewd));
        Assert.Null(_def.SdWindow);
        Assert.Null(_def.EwdWindow);
    }
}

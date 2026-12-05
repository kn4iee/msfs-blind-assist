using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.SimConnect;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

/// <summary>
/// A switch an A330 flow step moves is said once, by the First Officer in its own words ("Dome light: bright"): the
/// panel's announcement of the same change, in the panel's words ("CTL Toggle: On"), is that write's echo and is
/// silenced (the owner's ruling of 2026-12-04, plan 06's record). A row MainForm announces is marked in MainForm's echo
/// gate through <see cref="IniA330Definition.FoEchoSink"/>; a row the definition announces itself (a key's state row,
/// the first row of a shared variable) takes the definition's own press-echo window, as a pilot's press arms it. A
/// change made anywhere else still speaks, and so does a write no spoken line says (a hand tick, an automation). In-memory
/// rows and a fake sim access, as the panel's own tests.
/// </summary>
public class IniAirbusPanelEchoTests
{
    private const string Selector = "TEST_SELECTOR";   // A330PanelSetTests.Map()'s selector: Off 0, On 1
    private const string PageRow = "TEST_PAGE", PageKey = "TEST_PAGE_KEY";
    private const string First = "TEST_FIRST", Copy = "TEST_COPY";

    private static List<A330ControlMap.Position> OffOn() => new()
    {
        new A330ControlMap.Position { Value = 0, Input = 0, Label = "Off" },
        new A330ControlMap.Position { Value = 1, Input = 1, Label = "On" },
    };

    /// <summary>A key whose state is read on a row of its own (as the ECAM page keys are), and a variable two rows read
    /// (the first row and its copy, as the map's shared reads are).</summary>
    private static A330ControlMap Map() => new()
    {
        Controls =
        {
            new A330ControlMap.Control
            {
                Key = PageRow, Section = "S", Panel = "P", Label = "Test page", Kind = "status", Read = "L:INI_TEST_PAGE",
                Positions = new()
                {
                    new A330ControlMap.Position { Value = 0, Label = "SYS A" },
                    new A330ControlMap.Position { Value = 1, Label = "SYS B" },
                },
            },
            new A330ControlMap.Control
            {
                Key = PageKey, Section = "S", Panel = "P", Label = "Test page key", Kind = "button", Event = "AIRLINER_TEST_PAGE",
                Mode = "push", State = "L:INI_TEST_PAGE", HoldMs = 300,
            },
            new A330ControlMap.Control
            {
                Key = First, Section = "S", Panel = "P", Label = "Test first", Kind = "select", Event = "AIRLINER_TEST_FIRST",
                Mode = "toggle", Press = 1, Read = "INI_TEST_SHARED", Positions = OffOn(),
            },
            new A330ControlMap.Control
            {
                Key = Copy, Section = "S", Panel = "P", Label = "Test copy", Kind = "select", Event = "AIRLINER_TEST_COPY",
                Mode = "toggle", Press = 1, Read = "L:INI_TEST_SHARED", Positions = OffOn(),
            },
        },
    };

    private sealed class Clock { public long Now = 100_000; }

    private static (A330PanelSetTests.Def def, Clock clock, List<(string Key, double Value)> marked) NewDef(
        A330PanelSetTests.FakeIo io, A330ControlMap map)
    {
        var clock = new Clock();
        var def = new A330PanelSetTests.Def(io, map, () => clock.Now);
        var marked = new List<(string, double)>();
        def.FoEchoSink = (key, value) => marked.Add((key, value));
        return (def, clock, marked);
    }

    /// <summary>The First Officer's write, as its executor makes it: the announcer suppressed around it. A flow step's
    /// whose line is spoken marks its echo (<paramref name="markEcho"/>); a hand tick's and an automation's do not.</summary>
    private static bool FoWrite(IniA330Definition def, string key, double value, A330PanelSetTests.Spoken said, bool markEcho = true)
    {
        bool prior = said.Suppressed;
        said.Suppressed = true;
        try { return def.FoSet(key, value, def.GetVariables()[key], new SimConnectManager(IntPtr.Zero), said, markEcho); }
        finally { said.Suppressed = prior; }
    }

    private static bool Deliver(IniA330Definition def, string key, double value, A330PanelSetTests.Spoken said) =>
        def.ProcessSimVarUpdate(key, value, said);

    /// <summary>The first reading of each row (silent), then the start's quiet time passes.</summary>
    private static void Seed(IniA330Definition def, Clock clock, double value, A330PanelSetTests.Spoken said, params string[] keys)
    {
        foreach (string k in keys) Deliver(def, k, value, said);
        clock.Now += IniA330Definition.StartGraceMs;
    }

    [Fact]
    public void The_first_officers_write_marks_the_rows_echo_with_the_value_it_leaves()
    {
        var io = new A330PanelSetTests.FakeIo();
        io.Cache[Selector] = 0;
        var (def, _, marked) = NewDef(io, A330PanelSetTests.Map());
        Assert.True(FoWrite(def, Selector, 1, new A330PanelSetTests.Spoken()));
        Assert.NotEmpty(io.Sent);   // the write went out
        // the row MainForm announces ("Test selector: On") is that write's echo, matched on the value it leaves
        Assert.Equal(new[] { (Selector, 1.0) }, marked);
    }

    [Fact]
    public void A_refused_first_officer_write_marks_no_echo()
    {
        // nothing was sent, so nothing can come back: a change made elsewhere in the window must still speak
        var io = new A330PanelSetTests.FakeIo { TrySetResult = false };
        io.Cache[Selector] = 0;
        var (def, _, marked) = NewDef(io, A330PanelSetTests.Map());
        Assert.False(FoWrite(def, Selector, 1, new A330PanelSetTests.Spoken()));
        Assert.Empty(marked);
    }

    [Fact]
    public void The_first_officers_press_silences_the_state_row_it_changes_for_the_echo_window()
    {
        using var ui = new A330PanelSetTests.UiQueue();
        var io = new A330PanelSetTests.FakeIo { Gate = new TaskCompletionSource(), Fresh = 1 };
        var (def, clock, _) = NewDef(io, Map());
        var said = new A330PanelSetTests.Spoken();
        Seed(def, clock, 0, said, PageRow);
        Assert.True(FoWrite(def, PageKey, 1, said));
        // the row's change is the press's echo: the First Officer said its step, the panel says nothing
        Assert.True(Deliver(def, PageRow, 1, said));
        Assert.Empty(said.Lines);
        // once the window is over, a change made elsewhere speaks again
        clock.Now += IniA330Definition.FoEchoWindowMs;
        Assert.True(Deliver(def, PageRow, 0, said));
        Assert.Equal(new[] { "Test page: SYS A" }, said.Lines);
    }

    [Fact]
    public void A_row_a_press_changes_without_naming_it_is_silenced_when_the_first_officer_marks_it()
    {
        // the ECAM status key names no state row, but its press moves the page read, a state row of the other page keys
        var io = new A330PanelSetTests.FakeIo();
        var (def, clock, marked) = NewDef(io, Map());
        var said = new A330PanelSetTests.Spoken();
        Seed(def, clock, 0, said, PageRow);
        def.MarkFoReadEcho(PageRow, 1);
        Assert.Equal(new[] { (PageRow, 1.0) }, marked);
        Assert.True(Deliver(def, PageRow, 1, said));
        Assert.Empty(said.Lines);
        clock.Now += IniA330Definition.FoEchoWindowMs;
        Assert.True(Deliver(def, PageRow, 0, said));
        Assert.Equal(new[] { "Test page: SYS A" }, said.Lines);
    }

    [Fact]
    public void A_write_no_spoken_line_says_marks_nothing_and_the_panel_still_speaks()
    {
        // a hand tick or an automation: the panel's announcement is the move's only confirmation
        using var ui = new A330PanelSetTests.UiQueue();
        var io = new A330PanelSetTests.FakeIo { Gate = new TaskCompletionSource(), Fresh = 1 };
        var (def, clock, marked) = NewDef(io, Map());
        var said = new A330PanelSetTests.Spoken();
        Seed(def, clock, 0, said, PageRow);
        Assert.True(FoWrite(def, PageKey, 1, said, markEcho: false));
        Assert.Empty(marked);
        Assert.True(Deliver(def, PageRow, 1, said));
        Assert.Equal(new[] { "Test page: SYS B" }, said.Lines);
    }

    [Fact]
    public void The_first_officers_pick_of_a_copy_silences_the_first_rows_change()
    {
        var io = new A330PanelSetTests.FakeIo();
        io.Cache[Copy] = 0;
        var (def, clock, _) = NewDef(io, Map());
        var said = new A330PanelSetTests.Spoken();
        Seed(def, clock, 0, said, First, Copy);
        Assert.True(FoWrite(def, Copy, 1, said));
        Assert.True(Deliver(def, First, 1, said));
        Assert.Empty(said.Lines);
        clock.Now += IniA330Definition.FoEchoWindowMs;
        Assert.True(Deliver(def, First, 0, said));
        Assert.Equal(new[] { "Test first: Off" }, said.Lines);
    }

    [Fact]
    public void The_first_officers_pick_of_a_first_row_silences_that_rows_change()
    {
        // the first row of a shared variable is announced by the definition itself, so MainForm's gate never sees it
        var io = new A330PanelSetTests.FakeIo();
        io.Cache[First] = 0;
        var (def, clock, _) = NewDef(io, Map());
        var said = new A330PanelSetTests.Spoken();
        Seed(def, clock, 0, said, First, Copy);
        Assert.True(FoWrite(def, First, 1, said));
        Assert.True(Deliver(def, First, 1, said));
        Assert.Empty(said.Lines);
        clock.Now += IniA330Definition.FoEchoWindowMs;
        Assert.True(Deliver(def, First, 0, said));
        Assert.Equal(new[] { "Test first: Off" }, said.Lines);
    }

    [Fact]
    public void Without_a_main_window_the_live_echo_mark_does_nothing()
    {
        // a test run, or a moment with no main window open: the mark finds no gate and is dropped, never a throw
        var def = new IniA330Definition();
        var ex = Record.Exception(() => def.FoEchoSink("A330_DOME", 0));
        Assert.Null(ex);
    }
}

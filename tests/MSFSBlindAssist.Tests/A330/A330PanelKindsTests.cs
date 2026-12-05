using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>Plan 04, Task 5 Step 4: the shapes the A330's remaining events needed that the panel code could not express.
/// Two selectors reading one variable (both EFB power keys toggle <c>INI_EFB_STATE</c>, both EFB brightness rockers set
/// <c>INI_EFB_BRIGHTNESS_SWITCH</c>, both autoland keys toggle <c>INI_AUTOLAND_LIGHT_TEST</c>, measured 2026-11-29): the
/// first is the variable's row, the others silent copies with their own subscription, so the batch never holds the name
/// twice ([VAR-7]) and a change is said once ([CORE-7]). In-memory rows, a fake sim access, a clock the test moves.</summary>
public class A330PanelKindsTests
{
    private const string First = "TEST_FIRST";
    private const string Copy = "TEST_COPY";
    private const string RockerA = "TEST_ROCKER_A";
    private const string RockerB = "TEST_ROCKER_B";
    private const string Alone = "TEST_ALONE";

    private static List<A330ControlMap.Position> OffOn() => new()
    {
        new A330ControlMap.Position { Value = 0, Input = 0, Label = "Off" },
        new A330ControlMap.Position { Value = 1, Input = 1, Label = "On" },
    };

    private static A330ControlMap Map() => new()
    {
        Controls =
        {
            // two push-buttons the aircraft toggles, one variable between them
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
            // two rockers set by value, one variable between them
            new A330ControlMap.Control
            {
                Key = RockerA, Section = "S", Panel = "P", Label = "Test rocker A", Kind = "select", Event = "AIRLINER_TEST_RA",
                Mode = "set", Read = "INI_TEST_ROCKER",
                Positions = new()
                {
                    new A330ControlMap.Position { Value = 0, Input = 0, Label = "Dim" },
                    new A330ControlMap.Position { Value = 1, Input = 1, Label = "Neutral" },
                    new A330ControlMap.Position { Value = 2, Input = 2, Label = "Bright" },
                },
            },
            new A330ControlMap.Control
            {
                Key = RockerB, Section = "S", Panel = "P", Label = "Test rocker B", Kind = "select", Event = "AIRLINER_TEST_RB",
                Mode = "set", Read = "INI_TEST_ROCKER",
                Positions = new()
                {
                    new A330ControlMap.Position { Value = 0, Input = 0, Label = "Dim" },
                    new A330ControlMap.Position { Value = 1, Input = 1, Label = "Neutral" },
                    new A330ControlMap.Position { Value = 2, Input = 2, Label = "Bright" },
                },
            },
            // a selector with a variable of its own: unchanged
            new A330ControlMap.Control
            {
                Key = Alone, Section = "S", Panel = "P", Label = "Test alone", Kind = "select", Event = "AIRLINER_TEST_ALONE",
                Mode = "set", Read = "INI_TEST_ALONE", Positions = OffOn(),
            },
        },
    };

    private sealed class Clock { public long Now = 100_000; }

    private static (A330PanelSetTests.Def def, Clock clock) NewDef(A330PanelSetTests.FakeIo io)
    {
        var clock = new Clock();
        var def = new A330PanelSetTests.Def(io, Map(), () => clock.Now);
        def.GetVariables();   // built before the first delivery, as the app builds them on load
        return (def, clock);
    }

    private static bool Pick(IniA330Definition def, string key, double value, A330PanelSetTests.Spoken said) =>
        def.HandleUIVariableSet(key, value, def.GetVariables()[key], new SimConnectManager(IntPtr.Zero), said);

    private static bool Deliver(IniA330Definition def, string key, double value, A330PanelSetTests.Spoken said) =>
        def.ProcessSimVarUpdate(key, value, said);

    /// <summary>The first reading of each row (silent), then the start's quiet time passes.</summary>
    private static void Seed(IniA330Definition def, Clock clock, double value, A330PanelSetTests.Spoken said, params string[] keys)
    {
        foreach (string k in keys) Deliver(def, k, value, said);
        clock.Now += IniA330Definition.StartGraceMs;
    }

    [Fact]
    public void Two_selectors_reading_one_variable_take_one_batch_slot_and_one_ctrl_m_row()
    {
        var vars = new IniA330Definition(Map()).GetVariables();
        foreach (var (first, copy) in new[] { (First, Copy), (RockerA, RockerB) })
        {
            var f = vars[first];
            var c = vars[copy];
            Assert.Equal(f.Name, c.Name);
            Assert.Equal(f.ValueDescriptions, c.ValueDescriptions);
            // the first: batched, spoken, in Ctrl+M
            Assert.False(f.ExcludeFromBatch, first);
            Assert.False(f.ExcludeFromMonitorManager, first);
            Assert.True(f.IsAnnounced, first);
            // the copy: its own subscription, out of Ctrl+M (one row a variable)
            Assert.True(c.ExcludeFromBatch, copy);
            Assert.True(c.ExcludeFromMonitorManager, copy);
            Assert.Equal(UpdateFrequency.Continuous, c.UpdateFrequency);
        }
        // the batch never holds a name twice ([VAR-7], VarNameCollisionTests)
        var batched = vars.Values.Where(v => v.Type != SimVarType.Event && v.UpdateFrequency == UpdateFrequency.Continuous && !v.ExcludeFromBatch)
            .GroupBy(v => v.Name).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Assert.Empty(batched);
        // a selector with a variable of its own is as before
        Assert.False(vars[Alone].ExcludeFromBatch);
        Assert.False(vars[Alone].ExcludeFromMonitorManager);
    }

    [Fact]
    public void The_copy_is_silent_and_its_combo_follows()
    {
        var (def, clock) = NewDef(new A330PanelSetTests.FakeIo());
        var said = new A330PanelSetTests.Spoken();
        Seed(def, clock, 0, said, First, Copy);
        // consumed silently: the first row says the change
        Assert.True(Deliver(def, Copy, 1, said));
        Assert.Empty(said.Lines);
        var copy = def.GetVariables()[Copy];
        Assert.True(copy.RefreshesControlWhenDefHandled(1));   // the open combo still follows
        Assert.True(copy.RefreshesControlWhenDefHandled(0));
        Assert.False(copy.RefreshesControlWhenDefHandled(double.NaN));
    }

    [Fact]
    public void A_change_of_the_variable_is_said_once_by_the_first_row()
    {
        var (def, clock) = NewDef(new A330PanelSetTests.FakeIo());
        var said = new A330PanelSetTests.Spoken();
        Seed(def, clock, 0, said, First, Copy);
        Assert.Empty(said.Lines);   // the first reading is silent
        // a change made elsewhere (the cockpit's own switch): both rows hear it, one says it
        Assert.True(Deliver(def, First, 1, said));
        Assert.True(Deliver(def, Copy, 1, said));
        Assert.Equal(new[] { "Test first: On" }, said.Lines);
        // the definition said it, so MainForm refreshes the first row's open combo itself
        Assert.True(def.GetVariables()[First].RefreshesControlWhenDefHandled(1));
        // a change back is a change
        Assert.True(Deliver(def, First, 0, said));
        Assert.Equal(new[] { "Test first: On", "Test first: Off" }, said.Lines);
    }

    [Fact]
    public void A_pick_of_the_copy_is_not_said_again_by_the_first_row()
    {
        var io = new A330PanelSetTests.FakeIo();
        io.Cache[Copy] = 0;
        var (def, clock) = NewDef(io);
        var said = new A330PanelSetTests.Spoken();
        Seed(def, clock, 0, said, First, Copy);
        // the screen reader said the copy's combo; the press is one set
        Assert.True(Pick(def, Copy, 1, said));
        Assert.Equal(new[] { "set AIRLINER_TEST_COPY 1" }, io.Sent);
        // the first row's change is that pick's echo: never a second voice
        Assert.True(Deliver(def, First, 1, said));
        Assert.True(Deliver(def, Copy, 1, said));
        Assert.Empty(said.Lines);
        // once the echo's time is over, a change made elsewhere speaks again
        clock.Now += 2L * IniA330Definition.ReadBackDelayMs;
        Assert.True(Deliver(def, First, 0, said));
        Assert.Equal(new[] { "Test first: Off" }, said.Lines);
    }

    [Fact]
    public void A_pick_of_a_rocker_set_by_value_is_not_said_again_either()
    {
        var io = new A330PanelSetTests.FakeIo();
        io.Cache[RockerB] = 1;
        var (def, clock) = NewDef(io);
        var said = new A330PanelSetTests.Spoken();
        Seed(def, clock, 1, said, RockerA, RockerB);
        Assert.True(Pick(def, RockerB, 2, said));
        Assert.Equal(new[] { "set AIRLINER_TEST_RB 2" }, io.Sent);
        Assert.True(Deliver(def, RockerA, 2, said));
        Assert.Empty(said.Lines);
    }

    [Fact]
    public void A_pick_of_the_first_row_leaves_its_echo_to_MainForm()
    {
        var io = new A330PanelSetTests.FakeIo();
        io.Cache[First] = 0;
        var (def, clock) = NewDef(io);
        var said = new A330PanelSetTests.Spoken();
        Seed(def, clock, 0, said, First, Copy);
        Assert.True(Pick(def, First, 1, said));
        Assert.Equal(new[] { "set AIRLINER_TEST_FIRST 1" }, io.Sent);
        // MainForm's own echo wrap mutes the announcer around the first row's change (its combo was the one set)
        said.Suppressed = true;
        Assert.True(Deliver(def, First, 1, said));
        said.Suppressed = false;
        Assert.Empty(said.Lines);
        // no echo of its own is left behind: the next change made elsewhere speaks
        Assert.True(Deliver(def, First, 0, said));
        Assert.Equal(new[] { "Test first: Off" }, said.Lines);
    }

    [Fact]
    public void An_automated_pick_of_the_copy_arms_no_echo()
    {
        // an automated write straight through the panel (announcer suppressed) is not the pilot's: nothing was said, so the
        // panel mutes nothing; the First Officer's own writes arm their echo in FoSet (IniAirbusPanelEchoTests)
        var io = new A330PanelSetTests.FakeIo();
        io.Cache[Copy] = 0;
        var (def, clock) = NewDef(io);
        var said = new A330PanelSetTests.Spoken();
        Seed(def, clock, 0, said, First, Copy);
        said.Suppressed = true;
        Assert.True(Pick(def, Copy, 1, said));
        said.Suppressed = false;
        Assert.Equal(new[] { "set AIRLINER_TEST_COPY 1" }, io.Sent);
        Assert.True(Deliver(def, First, 1, said));
        Assert.Equal(new[] { "Test first: On" }, said.Lines);
    }

    [Fact]
    public void Each_variable_the_embedded_map_reads_twice_is_one_row_and_its_copies()
    {
        // the map by key and read only: the first selector reading a variable is its row, every later one a copy
        var map = A330ControlMap.Embedded;
        var vars = new IniA330Definition().GetVariables();
        var covers = map.Controls.Where(c => c.Guard != null).Select(c => c.Guard!).ToHashSet(StringComparer.Ordinal);
        var shared = map.Controls.Where(c => c.Kind == "select" && c.Read != null && !covers.Contains(c.Key))
            .GroupBy(c => A330ControlMap.ParseReadKind(c.Read!).name, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).ToList();
        Assert.NotEmpty(shared);
        foreach (var g in shared)
        {
            var first = vars[g.First().Key];
            Assert.False(first.ExcludeFromBatch, g.Key);
            Assert.False(first.ExcludeFromMonitorManager, g.Key);
            foreach (var copy in g.Skip(1))
            {
                Assert.True(vars[copy.Key].ExcludeFromBatch, copy.Key);
                Assert.True(vars[copy.Key].ExcludeFromMonitorManager, copy.Key);
            }
        }
    }

    [Fact]
    public void A_pick_that_sent_nothing_mutes_nothing()
    {
        var io = new A330PanelSetTests.FakeIo();
        io.Cache[Copy] = 1;
        var (def, clock) = NewDef(io);
        var said = new A330PanelSetTests.Spoken();
        Seed(def, clock, 1, said, First, Copy);
        Assert.True(Pick(def, Copy, 1, said));   // already there: nothing sent
        Assert.Empty(io.Sent);
        Assert.True(Deliver(def, First, 0, said));
        Assert.Equal(new[] { "Test first: Off" }, said.Lines);
    }
}

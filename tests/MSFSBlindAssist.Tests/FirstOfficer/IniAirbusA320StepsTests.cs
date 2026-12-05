using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.FirstOfficer.Models;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// The A32NX First Officer steps the iniBuilds A330 lacked (the owner's ruling of 2026-12-03, plan 06's record): the
/// cockpit door locked before start and unlocked at shutdown, the standby compass light on again in After Start and
/// Shutdown, the annunciator lights bright at Securing, and the four cockpit lighting scenes. Each step and line is
/// held to the A32NX's own words and order by IniAirbusA320ParityTests; this class pins what the A330 does for each:
/// the writes, the reads, the skips and the links. Pure logic.
/// </summary>
public class IniAirbusA320StepsTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    private const string DoorLock = "A330_CKPT_DOOR_LOCK", DoorOpen = "A330_CKPT_DOOR_OPEN";
    private const string Compass = "A330_STBY_COMPASS_LT", Ann = "A330_ANN_LT";

    private static FlowDefinition<S> Flow(string id) => IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == id);
    private static FlowStep<S> Step(string flowId, string id) => Flow(flowId).Steps.Single(s => s.Id == id);

    private static ChecklistItem<IniAirbusActionExecutor, S> Line(string groupId, string id) =>
        IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == groupId).Items.Single(i => i.Id == id);

    private static S Reading(params (string Key, double Value)[] values)
    {
        var s = new S(Keys);
        s.SetSimConnect(SeededSimConnectCache.With(values));
        return s;
    }

    private static (string Key, int Value)[] Writes(FlowStep<S> step) =>
        step.ActionType == FlowStepActionType.SetSwitchMultiple
            ? step.MultiActions.Select(a => (a.EventName, a.TargetValue ?? 1)).ToArray()
            : new[] { (step.EventName!, step.TargetValue ?? 1) };

    private static async Task<(string Key, int Value)[]> ActionWrites(ChecklistItem<IniAirbusActionExecutor, S> line)
    {
        var writes = new List<(string, int)>();
        var exec = new IniAirbusActionExecutor(Keys) { WriteAsked = (k, v) => { lock (writes) writes.Add((k, v)); } };
        await line.CheckAction!(exec, new S(Keys));
        lock (writes) return writes.ToArray();
    }

    private static bool Done(ChecklistItem<IniAirbusActionExecutor, S> line, S s) =>
        line.StateCondition!(s.GetValue(line.StateFieldName!));

    private static void AssertRightAfter(string flowId, string id, string after)
    {
        var ids = Flow(flowId).Steps.Select(s => s.Id).ToList();
        Assert.True(ids.Contains(after), $"{after} is not in {flowId}");
        Assert.Equal(ids.IndexOf(after) + 1, ids.IndexOf(id));
    }

    private static void AssertLineRightAfter(string groupId, string id, string after)
    {
        var ids = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == groupId).Items.Select(i => i.Id).ToList();
        Assert.True(ids.Contains(after), $"{after} is not in {groupId}");
        Assert.Equal(ids.IndexOf(after) + 1, ids.IndexOf(id));
    }

    // ---------------------------------------------------------------- the cockpit door

    /// <summary>Before Start locks the door after the altitude push, as the A32NX's BS_COCKPITDOOR, and goes straight on to
    /// the Captain's items, as the A32NX does: the lock step's own read-back waits for the door to read Closed, up to 10 s
    /// (IniAirbusReadBackTests), and is the door's one confirmation, so no step of any flow waits on the door's read. The
    /// flow's description says so.</summary>
    [Fact]
    public void Before_Start_locks_the_door_after_the_altitude_push_and_no_step_waits_on_the_door()
    {
        AssertRightAfter("BEFORE_START", "BS_COCKPITDOOR", "BS_FCUALT");
        var step = Step("BEFORE_START", "BS_COCKPITDOOR");
        Assert.Equal("Cockpit door: closed and locked", step.Label);
        Assert.Equal(FlowStepActionType.SetSwitch, step.ActionType);
        Assert.Equal(new[] { (DoorLock, 2) }, Writes(step));
        Assert.Equal("BS_COCKPITDOOR", step.CompletesChecklistItemId);

        AssertRightAfter("BEFORE_START", "BS_DOORS", "BS_COCKPITDOOR");
        Assert.DoesNotContain(IniAirbusFlowDefinitions.Build(Keys).SelectMany(f => f.Steps),
            s => s.ActionType == FlowStepActionType.WaitForCondition && s.ConditionFieldName == DoorOpen);
        Assert.Contains("up to 10 s for the door to read closed", Flow("BEFORE_START").Description);
    }

    [Fact]
    public void Shutdown_unlocks_the_door_after_the_runway_turn_off_lights()
    {
        AssertRightAfter("SHUTDOWN", "SD_COCKPITDOOR", "SD_TURNOFF_OFF");
        var step = Step("SHUTDOWN", "SD_COCKPITDOOR");
        Assert.Equal("Cockpit door: unlocked", step.Label);
        Assert.Equal(new[] { (DoorLock, 0) }, Writes(step));
        Assert.Equal("SD_COCKPITDOOR", step.CompletesChecklistItemId);
        AssertRightAfter("SHUTDOWN", "SD_COCKPITLT", "SD_COCKPITDOOR");
    }

    /// <summary>The lines read the DOOR, not the switch, whether or not the switch springs back to NORM by itself (only the
    /// owner's sim check can tell): Closed for LOCKED, Open for UNLOCKED, unread for neither. Each tick writes its step's
    /// position, and sets no NORM.</summary>
    [Fact]
    public async Task The_door_lines_read_the_door_and_write_what_their_steps_write()
    {
        var locked = Line("BEFORE_START", "BS_COCKPITDOOR");
        AssertLineRightAfter("BEFORE_START", "BS_COCKPITDOOR", "BS_FCUALT");
        Assert.Equal("Cockpit door: LOCKED", locked.Label);
        Assert.Equal(DoorOpen, locked.StateFieldName);
        Assert.True(Done(locked, Reading((DoorOpen, 0))));
        Assert.False(Done(locked, Reading((DoorOpen, 1))));
        Assert.False(Done(locked, new S(Keys)), "an unread door is not locked");
        Assert.Equal(new[] { (DoorLock, 2) }, await ActionWrites(locked));

        var unlocked = Line("SHUTDOWN", "SD_COCKPITDOOR");
        AssertLineRightAfter("SHUTDOWN", "SD_COCKPITDOOR", "SD_TURNOFF_OFF");
        Assert.Equal("Cockpit door: UNLOCKED", unlocked.Label);
        Assert.Equal(DoorOpen, unlocked.StateFieldName);
        Assert.True(Done(unlocked, Reading((DoorOpen, 1))));
        Assert.False(Done(unlocked, Reading((DoorOpen, 0))));
        Assert.False(Done(unlocked, new S(Keys)), "an unread door is not unlocked");
        Assert.Equal(new[] { (DoorLock, 0) }, await ActionWrites(unlocked));
    }

    /// <summary>A door write is read back on the door, never on the lock switch, which may spring back to NORM by itself:
    /// a Lock (2) is done when the door reads Closed (0), an Unlock (0) when it reads Open (1). Every other key reads back
    /// where it always did.</summary>
    [Fact]
    public void A_door_write_is_read_back_on_the_door()
    {
        Assert.Equal((DoorOpen, 0.0), Keys.ReadBackOf(DoorLock, 2));
        Assert.Equal((DoorOpen, 1.0), Keys.ReadBackOf(DoorLock, 0));
        Assert.Equal((Compass, 1.0), Keys.ReadBackOf(Compass, 1));
        Assert.Equal((IniAirbusKeys.GndCtlRead, 1.0), Keys.ReadBackOf("A330_CVR_GND_CTL", 1));
    }

    [Fact]
    public void The_door_controls_are_the_maps_and_both_positions_the_first_officer_writes_are_proven()
    {
        var def = new IniA330Definition();
        Assert.Contains(DoorLock, Keys.WriteKeys());
        Assert.True(def.GetVariables().ContainsKey(DoorLock));
        Assert.True(def.GetVariables().ContainsKey(DoorOpen), "the door's state is a registered read");
        Assert.NotNull(def.FoWriteRoute(DoorLock));
        var map = A330ControlMap.Embedded.Controls.First(c => c.Key == DoorLock);
        Assert.True(map.Positions!.Single(p => Math.Abs(p.Value - 2) < 0.01).Proven);
        Assert.True(map.Positions!.Single(p => Math.Abs(p.Value) < 0.01).Proven);
        Assert.Equal(2, IniAirbusKeys.DoorLockPosition);
        Assert.Equal(0, IniAirbusKeys.DoorUnlockPosition);
    }

    // ---------------------------------------------------------------- the standby compass light

    public static TheoryData<string, string, string> CompassSteps => new()
    {
        { "AFTER_START", "AS_STBYCOMPASS", "AS_DOME" },
        { "SHUTDOWN", "SD_STBYCOMPASS", "SD_DOME" },
    };

    /// <summary>The A330's own EPU_STBYCOMPASS step and line, copied: ON, skipped when it already reads on.</summary>
    [Theory]
    [MemberData(nameof(CompassSteps))]
    public async Task The_standby_compass_light_is_switched_on_again_as_power_up_does(string flowId, string id, string after)
    {
        AssertRightAfter(flowId, id, after);
        var step = Step(flowId, id);
        var power = Step("ELECTRICAL_POWER_UP", "EPU_STBYCOMPASS");
        Assert.Equal(power.Label, step.Label);
        Assert.Equal("Standby compass light: ON", step.Label);
        Assert.Equal(Writes(power), Writes(step));
        Assert.Equal(new[] { (Compass, 1) }, Writes(step));
        Assert.Equal(id, step.CompletesChecklistItemId);
        Assert.True(step.SkipCondition!(Reading((Compass, 1))));
        Assert.False(step.SkipCondition!(Reading((Compass, 0))));
        Assert.False(step.SkipCondition!(new S(Keys)), "an unread light is not already on");

        string group = flowId;
        var line = Line(group, id);
        AssertLineRightAfter(group, id, after);
        Assert.Equal("Standby compass light: ON", line.Label);
        Assert.True(Done(line, Reading((Compass, 1))));
        Assert.False(Done(line, Reading((Compass, 0))));
        Assert.Equal(new[] { (Compass, 1) }, await ActionWrites(line));
    }

    // ---------------------------------------------------------------- the annunciator lights at Securing

    [Fact]
    public async Task Securing_sets_the_annunciator_lights_bright_after_the_batteries_go_off_as_shutdown_does()
    {
        AssertRightAfter("SECURE", "SC_COCKPITLT", "SC_BATS");
        AssertRightAfter("SECURE", "SC_DOME", "SC_COCKPITLT");
        var step = Step("SECURE", "SC_COCKPITLT");
        var shutdown = Step("SHUTDOWN", "SD_COCKPITLT");
        Assert.Equal("Cockpit lights: annunciator bright", step.Label);
        Assert.Equal(Writes(shutdown), Writes(step));
        Assert.Equal(new[] { (Ann, 1) }, Writes(step));
        Assert.Equal("SC_COCKPITLT", step.CompletesChecklistItemId);
        Assert.True(step.SkipCondition!(Reading((Ann, 1))), "already bright is a no-op");
        Assert.False(step.SkipCondition!(Reading((Ann, 2))));
        Assert.False(step.SkipCondition!(new S(Keys)));

        var line = Line("SECURE", "SC_COCKPITLT");
        AssertLineRightAfter("SECURE", "SC_COCKPITLT", "SC_BATS");
        Assert.Equal("Cockpit lights: annunciator bright", line.Label);
        Assert.True(Done(line, Reading((Ann, 1))));
        Assert.False(Done(line, Reading((Ann, 2))));
        Assert.Equal(new[] { (Ann, 1) }, await ActionWrites(line));
    }

    // ---------------------------------------------------------------- the lighting scenes

    private static readonly string[] Knobs = { "A330_INTEG_LT", "A330_FCU_INTEG_LT", "A330_MAIN_PNL_FLOOD_LT", "A330_PED_FLOOD_LT" };

    /// <summary>Each scene: its flow and step, the step it follows, and the integral and flood levels (the A32NX's, which its
    /// own code calls tunable in-sim).</summary>
    public static TheoryData<string, string, string, int, int> Scenes => new()
    {
        { "ELECTRICAL_POWER_UP", "EPU_LTSCENE", "EPU_STBYCOMPASS", 100, 50 },
        { "AFTER_START", "AS_LTSCENE", "AS_STBYCOMPASS", 50, 30 },
        { "SHUTDOWN", "SD_LTSCENE", "SD_STBYCOMPASS", 100, 50 },
        { "SECURE", "SC_LTSCENE", "SC_STBYCOMPASS", 0, 0 },
    };

    [Theory]
    [MemberData(nameof(Scenes))]
    public async Task A_scene_writes_the_four_knobs_at_its_levels_in_a_step_and_in_its_line(
        string flowId, string id, string after, int integral, int flood)
    {
        AssertRightAfter(flowId, id, after);
        var step = Step(flowId, id);
        Assert.Equal("Panel and integral brightness: SET", step.Label);
        Assert.Equal(FlowStepActionType.SetSwitchMultiple, step.ActionType);
        var expected = new[] { (Knobs[0], integral), (Knobs[1], integral), (Knobs[2], flood), (Knobs[3], flood) };
        Assert.Equal(expected, Writes(step));
        Assert.Equal(id, step.CompletesChecklistItemId);
        Assert.Null(step.SkipCondition);

        string group = flowId == "ELECTRICAL_POWER_UP" ? "ELEC_POWER_UP" : flowId;
        var line = Line(group, id);
        AssertLineRightAfter(group, id, after);
        Assert.Equal("Panel and integral brightness: SET", line.Label);
        Assert.Equal(ChecklistItemType.Actionable, line.Type);
        Assert.Equal(expected, await ActionWrites(line));
    }

    /// <summary>The First Officer's write path takes a continuous row: the definition routes each knob by its own input event,
    /// as a plain set, with no toggle and no calculator.</summary>
    [Fact]
    public void Each_knob_is_a_continuous_write_by_its_input_event()
    {
        var def = new IniA330Definition();
        foreach (var knob in Knobs)
        {
            Assert.Contains(knob, Keys.WriteKeys());
            var route = def.FoWriteRoute(knob);
            Assert.NotNull(route);
            Assert.False(route!.Value.Calc);
            Assert.False(route.Value.Toggle);
            Assert.False(string.IsNullOrEmpty(route.Value.InputEvent));
            Assert.Equal("continuous", A330ControlMap.Embedded.Controls.First(c => c.Key == knob).Kind);
        }
    }

    // ---------------------------------------------------------------- the descriptions

    [Theory]
    [InlineData("ELECTRICAL_POWER_UP", "standby compass", "panel and integral brightness")]
    [InlineData("BEFORE_START", "cockpit door", "altitude")]
    [InlineData("AFTER_START", "standby compass", "panel and integral brightness")]
    [InlineData("SHUTDOWN", "cockpit door", "panel and integral brightness")]
    [InlineData("SECURE", "annunciator", "panel and integral brightness")]
    public void Each_description_names_the_new_steps(string flowId, string first, string second)
    {
        string d = Flow(flowId).Description.ToLowerInvariant();
        Assert.Contains(first, d);
        Assert.Contains(second, d);
    }
}

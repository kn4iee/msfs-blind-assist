using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using MSFSBlindAssist.FirstOfficer;
using MSFSBlindAssist.FirstOfficer.Airbus;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.FirstOfficer.Models;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// The iniBuilds A330's Landing flow and its spoiler and flap lines (plan 06, Tasks 3 and 4; FOA-11). The ground-spoiler
/// arm is the First Officer's: measured on 2026-11-30 (Task 4 Step 2) through the First Officer's own route, the definition's
/// calculator SPOILERS_ARM_ON, read back on INI_SPOILERS_ARMED within 2 s. So the Landing flow arms as the Fenix's does
/// (the A320FamilyLandingFlowTests shape), through the shared <see cref="AirbusGroundSpoilers"/>, and leaves an extended
/// speed brake alone with <see cref="AirbusGroundSpoilers.LeaveAloneText"/>. The disarms after take-off and landing are the
/// First Officer's writes too, read back, with the Fenix's step ids and links (SPOILERS_ARM_OFF set INI_SPOILERS_ARMED to 0
/// within 2 s, the same day), and so are After Start's arm, After Start's take-off flaps from the plan and After Landing's
/// flaps UP (FLAPS_SET moved FLAPS HANDLE INDEX to each detent, 1 to 4, and back to 0, the same day). Pure logic and short
/// real runs.
/// </summary>
public class IniAirbusLandingFlowTests
{
    private static readonly IniAirbusKeys K = IniAirbusKeys.A330;

    private const string SpeedBrake = "A330_SPDBRK";   // INI_SPOILERS_HANDLE_POSITION, 0 retracted to 1 full
    private const string Armed = IniAirbusKeys.SpoilersArmed;

    private static FlowDefinition<S> Flow(IniAirbusKeys k, string id) => IniAirbusFlowDefinitions.Build(k).Single(f => f.Id == id);
    private static FlowStep<S> Step(IniAirbusKeys k, string flowId, string stepId) => Flow(k, flowId).Steps.Single(s => s.Id == stepId);

    private static ChecklistItem<IniAirbusActionExecutor, S> Line(IniAirbusKeys k, string groupId, string id) =>
        IniAirbusChecklistDefinitions.Build(k).Single(g => g.Id == groupId).Items.Single(i => i.Id == id);

    private static S Reading(IniAirbusKeys k, params (string Key, double Value)[] values)
    {
        var s = new S(k);
        s.SetSimConnect(SeededSimConnectCache.With(values));
        return s;
    }

    private static readonly double[] Extended = { 0.06, 0.5, 1.0 };
    private static readonly double[] Retracted = { 0.0, 0.04 };

    // ------------------------------------------------------------ the arm is the First Officer's (measured 2026-11-30)

    /// <summary>The arm is a First Officer write since Task 4 measured it (2026-11-30): the definition's calculator
    /// SPOILERS_ARM_ON set INI_SPOILERS_ARMED to 1 within 2 s. The executor reads it back on that same read, in the
    /// switch window, which covers the 2 s.</summary>
    [Fact]
    public void The_arm_is_the_first_officers_and_read_back_in_the_switch_window()
    {
        Assert.Contains(Armed, K.WriteKeys());
        Assert.NotNull(Line(K, "LANDING", "LD_SPOILERS_ARM").CheckAction);
        Assert.Equal(IniAirbusActionExecutor.SwitchReadBackMs, new IniAirbusActionExecutor(K).ReadBackWindowMs(Armed));
        Assert.True(IniAirbusActionExecutor.SwitchReadBackMs > 2000, "the window is shorter than the arm's measured 2 s");
    }

    [Fact]
    public void The_landing_flow_arms_the_ground_spoilers_then_checks_the_memo_and_ends_with_the_gear()
    {
        Assert.Equal(new[] { "LD_SPOILERS_ARM", "LD_MEMO_CHECK", "LD_GEAR_DOWN_CHECK" },
            Flow(K, "LANDING").Steps.Select(s => s.Id).ToArray());
        Assert.Equal("Ground spoilers armed, then a check of the landing memo and the gear.", Flow(K, "LANDING").Description);

        var arm = Step(K, "LANDING", "LD_SPOILERS_ARM");
        Assert.Equal(FlowStepActionType.SetSwitch, arm.ActionType);
        Assert.Equal("Ground spoilers: ARMED", arm.Label);
        Assert.Equal(Armed, arm.EventName);
        Assert.Equal(1, arm.TargetValue);
        Assert.Equal(FlowStepFailurePolicy.Skip, arm.FailurePolicy);
        Assert.Equal(new[] { "LD_SPOILERS_ARM", "LDC_MEMO_SPLRS" }, arm.LinkedChecklistItemIds);

        // the arm completes both lines, and nothing else does
        Assert.Equal(new[] { "LD_SPOILERS_ARM" }, IniAirbusFlowDefinitions.Build(K).SelectMany(f => f.Steps)
            .Where(s => s.LinkedChecklistItemIds.Contains("LDC_MEMO_SPLRS")).Select(s => s.Id));
        Assert.Equal("LD_GEAR_DOWN_CHECK", Flow(K, "LANDING").Steps.Last().Id);
    }

    [Fact]
    public void The_arm_is_already_set_only_when_armed_and_left_alone_over_an_extended_speed_brake()
    {
        var arm = Step(K, "LANDING", "LD_SPOILERS_ARM");
        Assert.True(arm.SkipCondition!(Reading(K, (Armed, 1))));
        Assert.False(arm.SkipCondition!(Reading(K, (Armed, 0))));
        Assert.False(arm.SkipCondition!(Reading(K)));   // unread: not armed

        var line = Line(K, "LANDING", "LD_SPOILERS_ARM");
        Assert.Equal(AirbusGroundSpoilers.LeaveAloneText, arm.LeaveAloneText);
        Assert.Equal(AirbusGroundSpoilers.LeaveAloneText, line.LeaveAloneText);
        foreach (double v in Extended)
        {
            var s = Reading(K, (SpeedBrake, v), (Armed, 0));
            Assert.True(arm.LeaveAloneWhen!(s), $"step armed over a speed brake at {v}");
            Assert.True(line.LeaveAloneWhen!(s), $"line armed over a speed brake at {v}");
        }
        foreach (double v in Retracted)
        {
            var s = Reading(K, (SpeedBrake, v), (Armed, 0));
            Assert.False(arm.LeaveAloneWhen!(s), $"step left a speed brake at {v} alone");
            Assert.False(line.LeaveAloneWhen!(s), $"line left a speed brake at {v} alone");
        }
        Assert.False(arm.LeaveAloneWhen!(Reading(K)), "an unread speed brake is not extended");
        Assert.False(line.LeaveAloneWhen!(Reading(K)), "an unread speed brake is not extended");
    }

    /// <summary>The arm's route is the definition's own calculator write (SPOILERS_ARM_ON), the route Task 4 measured.</summary>
    [Fact]
    public void The_definition_routes_the_arm_through_the_calculator()
    {
        var def = new MSFSBlindAssist.Aircraft.IniA330Definition();
        Assert.True(def.FoWriteRoute(Armed) is { Calc: true, Toggle: false, HoldMs: 0 });
    }

    [Fact]
    public async Task The_checklist_line_writes_the_same_arm()
    {
        var line = Line(K, "LANDING", "LD_SPOILERS_ARM");
        Assert.Equal(ChecklistItemType.AutoDetectable, line.Type);
        Assert.Equal(Armed, line.StateFieldName);
        Assert.Equal(Armed, Line(K, "LANDING_CL", "LDC_MEMO_SPLRS").StateFieldName);
        Assert.True(line.EvaluateState(1));
        Assert.False(line.EvaluateState(0));

        var writes = new List<(string, int)>();
        var exec = new IniAirbusActionExecutor(K) { WriteAsked = (k, v) => writes.Add((k, v)) };
        await line.CheckAction!(exec, new S(K));
        Assert.Equal(new[] { (Armed, 1) }, writes.ToArray());
    }

    [Fact]
    public async Task An_extended_speed_brake_sends_nothing_and_keeps_both_lines_open()
    {
        var state = new S(K);
        state.SetSimConnect(SeededSimConnectCache.ConnectedWith((SpeedBrake, 0.5), (Armed, 0.0)));
        var exec = new IniAirbusActionExecutor(K);
        var writes = new List<(string, int)>();
        exec.WriteAsked = (k, v) => writes.Add((k, v));
        var speech = new GatedSpeechCapture();
        var groups = IniAirbusChecklistDefinitions.Build(K);
        var flow = Flow(K, "LANDING");
        flow.Steps = flow.Steps.Where(s => s.Id == "LD_SPOILERS_ARM").ToList();
        var fm = new FlowManager<IniAirbusActionExecutor, S>(state, exec,
            new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, groups), speech);
        await RunToEnd(fm, flow);

        Assert.Contains(AirbusGroundSpoilers.LeaveAloneText, speech.All);
        Assert.Empty(writes);
        Assert.Equal(new[] { "LDC_MEMO_SPLRS", "LD_SPOILERS_ARM" }, fm.UnfinishedChecklistItemIds.Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public async Task A_retracted_speed_brake_over_disarmed_spoilers_is_armed()
    {
        var arm = Step(K, "LANDING", "LD_SPOILERS_ARM");
        var state = Reading(K, (SpeedBrake, 0.0), (Armed, 0.0));
        Assert.False(arm.SkipCondition!(state));
        Assert.False(arm.LeaveAloneWhen!(state));

        // what the executor is asked: the arm, in the read domain (with no sim it is then refused, which is not asked here)
        var writes = new List<(string, int)>();
        var exec = new IniAirbusActionExecutor(K) { WriteAsked = (k, v) => writes.Add((k, v)) };
        await exec.ExecuteStepAsync(arm);
        Assert.Equal(new[] { (Armed, 1) }, writes.ToArray());
    }

    // ------------------------------------------------------------ the whole Landing flow

    /// <summary>The landing memo and the gear read set (seat belts on, flaps FULL, the lever and every leg down), so the
    /// two checks after the spoilers are "Already set" at once and a run's length is the spoilers' alone.</summary>
    private static readonly (string Key, double Value)[] MemoAndGearDown =
    {
        (IniAirbusKeys.A330.SeatBelts, 1), (IniAirbusKeys.Flaps, 4),
        (IniAirbusKeys.GearLever, 1), (IniAirbusKeys.GearNose, 100), (IniAirbusKeys.GearLeft, 100), (IniAirbusKeys.GearRight, 100),
    };

    /// <summary>The whole Landing flow through a real FlowManager, on an executor with no sim (a write it is asked for is
    /// seen, then refused): every line said, in order, and when each step ended, from the run's start.</summary>
    private static async Task<(List<string> Said, Dictionary<string, TimeSpan> Ended, FlowManager<IniAirbusActionExecutor, S> Flow,
        ChecklistManager<IniAirbusActionExecutor, S> Checklist, List<(string, int)> Writes)> RunLanding(double speedBrake)
    {
        var sc = SeededSimConnectCache.ConnectedWith(MemoAndGearDown.Append((SpeedBrake, speedBrake)).Append((Armed, 0.0)).ToArray());
        var state = new S(K);
        state.SetSimConnect(sc);
        var exec = new IniAirbusActionExecutor(K);
        var writes = new List<(string, int)>();
        exec.WriteAsked = (k, v) => writes.Add((k, v));
        var speech = new GatedSpeechCapture();
        var checklist = new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, IniAirbusChecklistDefinitions.Build(K));
        var fm = new FlowManager<IniAirbusActionExecutor, S>(state, exec, checklist, speech);
        var clock = Stopwatch.StartNew();
        var ended = new Dictionary<string, TimeSpan>();
        fm.StepCompleted += (_, step, _) => ended[step.Id] = clock.Elapsed;
        fm.StepSkipped += (_, step, _) => ended[step.Id] = clock.Elapsed;
        await RunToEnd(fm, Flow(K, "LANDING"));
        return (speech.All, ended, fm, checklist, writes);
    }

    /// <summary>
    /// Over an extended speed brake the whole Landing flow says the shared leave-alone words once, as the Fenix's does:
    /// no reminder, no wait and no second line. The gear check (FO-13) follows the memo check with only the flow's pauses.
    /// Both spoiler lines stay open and out of the latch; the gear line is ticked; nothing is written.
    /// </summary>
    [Fact]
    public async Task Over_an_extended_speed_brake_the_landing_flow_leaves_the_spoilers_alone_once()
    {
        var (said, ended, fm, checklist, writes) = await RunLanding(speedBrake: 0.5);

        Assert.Equal(new[]
        {
            "Landing flow started",
            AirbusGroundSpoilers.LeaveAloneText,
            "Already set: Seat belts and flaps: set for landing",
            "Already set: Landing gear: DOWN",
            "Landing flow complete",
        }, said);
        // the two pauses between the three steps (FO-5), never a wait on the spoilers
        Assert.True(ended["LD_GEAR_DOWN_CHECK"] - ended["LD_SPOILERS_ARM"] < TimeSpan.FromSeconds(8),
            $"the gear check came {ended["LD_GEAR_DOWN_CHECK"] - ended["LD_SPOILERS_ARM"]} after the spoilers were left alone");
        Assert.Equal(new[] { "LDC_MEMO_SPLRS", "LD_SPOILERS_ARM" }, fm.UnfinishedChecklistItemIds.Order(StringComparer.Ordinal).ToArray());
        Assert.True(checklist.FindItem("LANDING_CL", "LDC_MEMO_GEAR")!.IsChecked);
        Assert.Empty(writes);
    }

    /// <summary>With the speed brake retracted the First Officer arms (its write is the one A_retracted_speed_brake_over_
    /// disarmed_spoilers_is_armed sees asked). Here it cannot land, as FlowManager finds no sim and says so, so both spoiler
    /// lines stay open, and the memo and the gear are checked after it; no Captain reminder is heard.</summary>
    [Fact]
    public async Task With_the_speed_brake_retracted_the_landing_flow_arms_and_a_write_that_did_not_land_keeps_both_lines_open()
    {
        var (said, _, fm, checklist, _) = await RunLanding(speedBrake: 0.0);

        Assert.Contains("Sim not connected — cannot perform: Ground spoilers: ARMED", said);
        Assert.DoesNotContain(AirbusGroundSpoilers.LeaveAloneText, said);
        Assert.DoesNotContain(said, l => l.StartsWith("Captain action required", StringComparison.Ordinal));
        Assert.Equal(new[] { "LDC_MEMO_SPLRS", "LD_SPOILERS_ARM" }, fm.UnfinishedChecklistItemIds.Order(StringComparer.Ordinal).ToArray());
        Assert.True(checklist.FindItem("LANDING_CL", "LDC_MEMO_GEAR")!.IsChecked);
        Assert.Equal("Landing flow complete", said[^1]);
    }

    // ------------------------------------------------------------ the First Officer's lines, as the Fenix's

    /// <summary>The lines the First Officer writes after take-off and landing, as the Fenix's and the A32NX's do, with
    /// their step ids and checklist links: flow, step (and line) id, the control, the position written, a position it is
    /// not, the label (the panels' names: "Ground spoilers" at "Disarmed", "Flaps" at "Flaps up"), and the Captain reminder
    /// and read-only check it replaced.</summary>
    public static IEnumerable<object[]> FirstOfficerLines() => new[]
    {
        // the disarm: measured 2026-11-30 (the definition's SPOILERS_ARM_OFF set INI_SPOILERS_ARMED to 0 within 2 s)
        new object[] { "AFTER_TAKEOFF", "AT_SPOILERS_DISARM", Armed, 0, 1.0, "Ground spoilers: DISARMED",
            new[] { "AT_SPOILERS_CAPT", "AT_SPOILERS_CHECK" } },
        new object[] { "AFTER_LANDING", "AL_SPOILERS", Armed, 0, 1.0, "Ground spoilers: DISARMED",
            new[] { "AL_SPOILERS_CAPT", "AL_SPOILERS_CHECK", "AL_SPOILERS_DISARM" } },
        // the flap lever up: measured 2026-11-30 (the definition's FLAPS_SET moved FLAPS HANDLE INDEX 1 to 0 within 2 s)
        new object[] { "AFTER_LANDING", "AL_FLAPS_UP", IniAirbusKeys.Flaps, 0, 4.0, "Flaps: UP",
            new[] { "AL_FLAPS_CAPT", "AL_FLAPS_CHECK" } },
        // After Start's arm, as the Fenix's and the A32NX's AS_SPOILERS_ARM (no leave-alone, as theirs has none): measured
        // 2026-11-30 (the definition's SPOILERS_ARM_ON set INI_SPOILERS_ARMED to 1 within 2 s)
        new object[] { "AFTER_START", "AS_SPOILERS_ARM", Armed, 1, 0.0, "Ground spoilers: ARMED",
            new[] { "AS_SPOILERS_CAPT", "AS_SPOILERS_CHECK" } },
    };

    /// <summary>The flap lever and the spoiler arm are read back in the switch window, which covers the 2 s each took to
    /// read the position written when Task 4 measured them (2026-11-30).</summary>
    [Fact]
    public void The_flap_lever_and_the_spoiler_arm_are_read_back_in_the_switch_window()
    {
        var exec = new IniAirbusActionExecutor(K);
        Assert.Equal(IniAirbusActionExecutor.SwitchReadBackMs, exec.ReadBackWindowMs(IniAirbusKeys.Flaps));
        Assert.Equal(IniAirbusActionExecutor.SwitchReadBackMs, exec.ReadBackWindowMs(Armed));
        Assert.True(IniAirbusActionExecutor.SwitchReadBackMs > 2000);
        Assert.Contains(IniAirbusKeys.Flaps, K.WriteKeys());
    }

    /// <summary>After Start's arm is the Fenix's and the A32NX's shape: no leave-alone over the speed brake (theirs has
    /// none; the Landing arm's is FOA-11's), and it comes before the rudder trim reset, as theirs does. Its line's only
    /// leave-alone is the ground one (an A330 difference, on purpose: A_hand_tick_of_a_ground_only_write_in_the_air_is_left_alone),
    /// so on the ground an extended speed brake does not hold it.</summary>
    [Fact]
    public void After_starts_arm_has_the_fenixs_shape()
    {
        var fenix = MSFSBlindAssist.FirstOfficer.Fenix.FenixFlowDefinitions.Build().Single(f => f.Id == "AFTER_START").Steps
            .Single(s => s.Id == "AS_SPOILERS_ARM");
        var step = Step(K, "AFTER_START", "AS_SPOILERS_ARM");
        Assert.Null(fenix.LeaveAloneWhen);
        Assert.Null(step.LeaveAloneWhen);
        var line = Line(K, "AFTER_START", "AS_SPOILERS_ARM");
        Assert.Equal(IniAirbusChecklistDefinitions.NotOnGroundText, line.LeaveAloneText);
        Assert.False(line.LeaveAloneWhen!(Reading(K, ("SIM_ON_GROUND", 1), (SpeedBrake, 0.5), (Armed, 0))));
        Assert.Null(step.RequiresStepId);
        var ids = Flow(K, "AFTER_START").Steps.Select(s => s.Id).ToList();
        Assert.Equal(ids.IndexOf("AS_SPOILERS_ARM") + 1, ids.IndexOf("AS_RUDDERTRIM"));
    }

    /// <summary>
    /// A First Officer write with its read-back, in the Fenix's shape: one switch step that writes the position, is
    /// "Already set" only when the control reads it (unread is not), and links exactly its own line, which no other step
    /// links; the step id and its link are the Fenix's for the same flow. The line reads the same control and a tick
    /// writes the same position. No Captain reminder or read-only check is left for it.
    /// </summary>
    [Theory]
    [MemberData(nameof(FirstOfficerLines))]
    public async Task A_first_officer_line_writes_and_reads_back_its_control_as_the_fenixs(
        string flowId, string id, string field, int target, double other, string label, string[] replaced)
    {
        var step = Step(K, flowId, id);
        Assert.Equal(FlowStepActionType.SetSwitch, step.ActionType);
        Assert.Equal(label, step.Label);
        Assert.Equal(field, step.EventName);
        Assert.Equal(target, step.TargetValue);
        Assert.Equal(FlowStepFailurePolicy.Skip, step.FailurePolicy);
        Assert.Equal(new[] { id }, step.LinkedChecklistItemIds);
        Assert.True(step.SkipCondition!(Reading(K, (field, target))));
        Assert.False(step.SkipCondition!(Reading(K, (field, other))));
        Assert.False(step.SkipCondition!(Reading(K)));   // unread: not set
        Assert.Equal(new[] { id }, IniAirbusFlowDefinitions.Build(K).SelectMany(f => f.Steps)
            .Where(s => s.LinkedChecklistItemIds.Contains(id)).Select(s => s.Id));
        Assert.DoesNotContain(Flow(K, flowId).Steps, s => replaced.Contains(s.Id));
        Assert.DoesNotContain(IniAirbusChecklistDefinitions.Build(K).SelectMany(g => g.Items), i => replaced.Contains(i.Id));

        // the Fenix's step of the same id, in the same flow, links the same line
        var fenix = MSFSBlindAssist.FirstOfficer.Fenix.FenixFlowDefinitions.Build().Single(f => f.Id == flowId).Steps.Single(s => s.Id == id);
        Assert.Equal(fenix.LinkedChecklistItemIds, step.LinkedChecklistItemIds);

        var line = Line(K, flowId, id);
        Assert.Equal(ChecklistItemType.AutoDetectable, line.Type);
        Assert.Equal(label, line.Label);
        Assert.Equal(field, line.StateFieldName);
        Assert.True(line.EvaluateState(target));
        Assert.False(line.EvaluateState(other));
        Assert.False(line.EvaluateState(double.NaN));
        var writes = new List<(string, int)>();
        var exec = new IniAirbusActionExecutor(K) { WriteAsked = (k, v) => writes.Add((k, v)) };
        await line.CheckAction!(exec, new S(K));
        Assert.Equal(new[] { (field, target) }, writes.ToArray());
    }

    /// <summary>Through a real FlowManager: a disarm already read is "Already set", writes nothing and ticks its line; one
    /// that still reads armed is written (here with no sim, so FlowManager says it cannot) and its line stays open.</summary>
    [Fact]
    public async Task The_disarm_after_takeoff_is_already_set_when_disarmed_and_written_when_armed()
    {
        async Task<(List<string> Said, bool Ticked, IReadOnlyCollection<string> Unfinished)> Run(double armed)
        {
            var state = new S(K);
            state.SetSimConnect(SeededSimConnectCache.ConnectedWith((Armed, armed)));
            var exec = new IniAirbusActionExecutor(K);
            var checklist = new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, IniAirbusChecklistDefinitions.Build(K));
            var speech = new GatedSpeechCapture();
            var flow = Flow(K, "AFTER_TAKEOFF");
            flow.Steps = flow.Steps.Where(s => s.Id == "AT_SPOILERS_DISARM").ToList();
            var fm = new FlowManager<IniAirbusActionExecutor, S>(state, exec, checklist, speech);
            await RunToEnd(fm, flow);
            return (speech.All, checklist.FindItem("AFTER_TAKEOFF", "AT_SPOILERS_DISARM")!.IsChecked, fm.UnfinishedChecklistItemIds);
        }

        var (said, ticked, unfinished) = await Run(armed: 0);
        Assert.Contains("Already set: Ground spoilers: DISARMED", said);
        Assert.True(ticked);
        Assert.Empty(unfinished);

        (said, ticked, unfinished) = await Run(armed: 1);
        Assert.Contains("Sim not connected — cannot perform: Ground spoilers: DISARMED", said);
        Assert.DoesNotContain(said, l => l.StartsWith("Captain action required", StringComparison.Ordinal));
        Assert.False(ticked);
        Assert.Equal(new[] { "AT_SPOILERS_DISARM" }, unfinished.ToArray());
    }

    // ------------------------------------------------------------ the take-off flaps from the plan, as the Fenix's

    /// <summary>
    /// After Start sets the take-off flaps from the SimBrief plan, as the Fenix's and the A32NX's AS_FLAPS do: a switch step
    /// whose target is the plan's take-off flaps (1, 2 or 3, the lever's own numbering), nothing with no plan or a setting
    /// out of range (FO-20's silent skip), read back on the lever; then the Captain reminder "Flaps: set for takeoff",
    /// said unless the lever already reads a take-off position. Every detent was measured on 2026-11-30 (the definition's
    /// FLAPS_SET moved FLAPS HANDLE INDEX to 1, 2, 3 and 4 and back to 0). The old read-only check is gone.
    /// </summary>
    [Fact]
    public void The_takeoff_flaps_come_from_the_plan_as_the_fenixs()
    {
        var steps = Flow(K, "AFTER_START").Steps;
        var ids = steps.Select(s => s.Id).ToList();
        Assert.Equal(ids.IndexOf("AS_FLAPS") + 1, ids.IndexOf("AS_FLAPS_CAPT"));
        Assert.DoesNotContain("AS_FLAPS_CHECK", ids);
        var fenix = MSFSBlindAssist.FirstOfficer.Fenix.FenixFlowDefinitions.Build().Single(f => f.Id == "AFTER_START").Steps;

        var step = Step(K, "AFTER_START", "AS_FLAPS");
        var fenixStep = fenix.Single(s => s.Id == "AS_FLAPS");
        Assert.Equal(FlowStepActionType.SetSwitch, step.ActionType);
        Assert.Equal(fenixStep.Label, step.Label);
        Assert.Equal("Flaps: takeoff setting", step.Label);
        Assert.Equal(IniAirbusKeys.Flaps, step.EventName);
        Assert.Null(step.TargetValue);
        Assert.Equal(FlowStepFailurePolicy.Skip, step.FailurePolicy);
        Assert.Equal(fenixStep.LinkedChecklistItemIds, step.LinkedChecklistItemIds);
        Assert.Equal(new[] { "AS_FLAPS" }, step.LinkedChecklistItemIds);
        Assert.Null(step.SkipCondition);   // as the Fenix's: the plan's setting is written and read back
        Assert.Null(fenixStep.SkipCondition);
        foreach (var (plan, target) in new (int, int?)[] { (1, 1), (2, 2), (3, 3), (0, null), (4, null), (5, null), (-1, null) })
        {
            var s = new S(K);
            s.SetTakeoffFlaps(plan);
            Assert.Equal(target, step.TargetValueProvider!(s));
        }

        var capt = Step(K, "AFTER_START", "AS_FLAPS_CAPT");
        var fenixCapt = fenix.Single(s => s.Id == "AS_FLAPS_CAPT");
        Assert.Equal(FlowStepActionType.CaptainReminder, capt.ActionType);
        Assert.Equal(fenixCapt.ReminderText, capt.ReminderText);
        Assert.Empty(capt.LinkedChecklistItemIds);
        foreach (double lever in new[] { 1.0, 2.0, 3.0 })
            Assert.True(capt.SkipCondition!(Reading(K, (IniAirbusKeys.Flaps, lever))), $"reminded over a take-off lever at {lever}");
        foreach (double lever in new[] { 0.0, 4.0 })
            Assert.False(capt.SkipCondition!(Reading(K, (IniAirbusKeys.Flaps, lever))), $"no reminder over a lever at {lever}");
        Assert.False(capt.SkipCondition!(Reading(K)), "an unread lever is not set");

        // the step's line is the only one it ticks, and nothing else ticks it
        Assert.Equal(new[] { "AS_FLAPS" }, IniAirbusFlowDefinitions.Build(K).SelectMany(f => f.Steps)
            .Where(s => s.LinkedChecklistItemIds.Contains("AS_FLAPS")).Select(s => s.Id));
    }

    /// <summary>The "Flaps: takeoff setting" line reads a take-off lever (1 to 3) and, ticked, sets the plan's flaps, as the
    /// Fenix's does; with no plan the tick writes nothing, so it reverts with "Unable to complete" unless the pilot sets the
    /// lever within the grace (FO-9).</summary>
    [Fact]
    public async Task The_takeoff_flaps_line_sets_the_plans_flaps_as_the_fenixs()
    {
        var line = Line(K, "AFTER_START", "AS_FLAPS");
        Assert.Equal(ChecklistItemType.AutoDetectable, line.Type);
        Assert.Equal(IniAirbusKeys.Flaps, line.StateFieldName);
        foreach (double lever in new[] { 1.0, 2.0, 3.0 }) Assert.True(line.EvaluateState(lever));
        foreach (double lever in new[] { 0.0, 4.0, double.NaN }) Assert.False(line.EvaluateState(lever));

        foreach (var (plan, expected) in new (int, (string, int)[])[]
                 {
                     (2, new[] { (IniAirbusKeys.Flaps, 2) }), (3, new[] { (IniAirbusKeys.Flaps, 3) }), (0, Array.Empty<(string, int)>()),
                 })
        {
            var writes = new List<(string, int)>();
            var exec = new IniAirbusActionExecutor(K) { WriteAsked = (k, v) => writes.Add((k, v)) };
            var s = new S(K);
            s.SetTakeoffFlaps(plan);
            await line.CheckAction!(exec, s);
            Assert.Equal(expected, writes.ToArray());
        }
    }

    // ------------------------------------------------------------ ground only: After Start and After Landing

    // An A330 difference from the Fenix, on purpose: these flows' spoiler and flap writes move real controls, so neither
    // flow writes in the air (an After Landing started in flight would disarm the spoilers and raise the flaps; an After
    // Start in flight would set take-off flaps and arm the spoilers). The A330's own ground guard, as its Electrical Power
    // Up, Engine Start, Shutdown and Securing have: stock SIM ON GROUND, read only, Stop, unread fails.

    [Theory]
    [InlineData("AFTER_START", "AS_ON_GROUND")]
    [InlineData("AFTER_LANDING", "AL_ON_GROUND")]
    public void After_start_and_after_landing_open_with_the_ground_guard(string flowId, string guardId)
    {
        var guard = Flow(K, flowId).Steps[0];
        var shutdownGuard = Flow(K, "SHUTDOWN").Steps[0];
        Assert.Equal(guardId, guard.Id);
        Assert.Equal("SD_ON_GROUND", shutdownGuard.Id);
        Assert.Equal(FlowStepActionType.WaitForCondition, guard.ActionType);
        Assert.Equal((shutdownGuard.Label, shutdownGuard.ConditionFieldName, shutdownGuard.TimeoutSeconds, shutdownGuard.FailurePolicy),
            (guard.Label, guard.ConditionFieldName, guard.TimeoutSeconds, guard.FailurePolicy));
        Assert.Equal("SIM_ON_GROUND", guard.ConditionFieldName);
        Assert.Equal(FlowStepFailurePolicy.Stop, guard.FailurePolicy);
        Assert.True(guard.Condition!(1));
        Assert.False(guard.Condition!(0));
        Assert.False(guard.Condition!(double.NaN));   // unread fails
        Assert.Null(guard.SkipCondition);
        Assert.Empty(guard.LinkedChecklistItemIds);
        Assert.Null(guard.EventName);
        Assert.Empty(guard.MultiActions);
    }

    /// <summary>An executor that can send (a connected sim, the definition, an announcer), so every write a flow dispatches
    /// reaches <c>WriteAsked</c>; the calculator path is down, so nothing is sent.</summary>
    private static IniAirbusActionExecutor SendingExecutor(MSFSBlindAssist.SimConnect.SimConnectManager sc, List<(string, int)> writes)
    {
        var exec = new IniAirbusActionExecutor(K)
        {
            CalcCanLand = _ => false,
            WriteAsked = (k, v) => { lock (writes) writes.Add((k, v)); },
        };
        exec.SetSimConnect(sc);
        exec.SetDefinition(new MSFSBlindAssist.Aircraft.IniA330Definition());
        exec.SetAnnouncer(new GatedSpeechCapture());
        return exec;
    }

    /// <summary>The flow's guard and its spoiler and flap writes, run through a real FlowManager on a cache with
    /// <paramref name="seed"/>: what was said and what the executor was asked to write.</summary>
    private static async Task<(List<string> Said, List<(string, int)> Writes)> RunGroundOnly(string flowId, string[] stepIds,
        int? planFlaps, params (string Key, double Value)[] seed)
    {
        var sc = SeededSimConnectCache.ConnectedWith(seed);
        var state = new S(K);
        state.SetSimConnect(sc);
        if (planFlaps is int f) state.SetTakeoffFlaps(f);
        var writes = new List<(string, int)>();
        var exec = SendingExecutor(sc, writes);
        var speech = new GatedSpeechCapture();
        var flow = Flow(K, flowId);
        flow.Steps = flow.Steps.Where(s => stepIds.Contains(s.Id)).ToList();
        Assert.Equal(stepIds, flow.Steps.Select(s => s.Id).ToArray());
        var fm = new FlowManager<IniAirbusActionExecutor, S>(state, exec,
            new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, IniAirbusChecklistDefinitions.Build(K)), speech);
        await RunToEnd(fm, flow);
        await exec.WaitForDispatchDrainAsync();
        lock (writes) return (speech.All, writes.ToList());
    }

    [Fact]
    public async Task After_landing_stops_in_the_air_before_any_write()
    {
        string[] steps = { "AL_ON_GROUND", "AL_SPOILERS", "AL_FLAPS_UP" };
        (string, double)[] landed = { (Armed, 1), (IniAirbusKeys.Flaps, 4) };

        // in the air, and with the ground unread: stopped at the guard, nothing asked
        foreach (var ground in new (string, double)[][] { new[] { ("SIM_ON_GROUND", 0.0) }, Array.Empty<(string, double)>() })
        {
            var (said, writes) = await RunGroundOnly("AFTER_LANDING", steps, null, landed.Concat(ground).ToArray());
            Assert.Empty(writes);
            Assert.Contains("After Landing flow stopped. Unable to complete: On the ground", said);
        }

        // on the ground the same steps ask for the disarm and the flaps up, so the silence above is the guard's
        var (_, onGround) = await RunGroundOnly("AFTER_LANDING", steps, null, landed.Append(("SIM_ON_GROUND", 1.0)).ToArray());
        Assert.Equal(new[] { (Armed, 0), (IniAirbusKeys.Flaps, 0) }, onGround.ToArray());
    }

    [Fact]
    public async Task After_start_stops_in_the_air_before_any_write()
    {
        string[] steps = { "AS_ON_GROUND", "AS_SPOILERS_ARM", "AS_FLAPS" };
        (string, double)[] parked = { (Armed, 0), (IniAirbusKeys.Flaps, 0) };

        foreach (var ground in new (string, double)[][] { new[] { ("SIM_ON_GROUND", 0.0) }, Array.Empty<(string, double)>() })
        {
            var (said, writes) = await RunGroundOnly("AFTER_START", steps, planFlaps: 2, parked.Concat(ground).ToArray());
            Assert.Empty(writes);
            Assert.Contains("After Start flow stopped. Unable to complete: On the ground", said);
        }

        var (_, onGround) = await RunGroundOnly("AFTER_START", steps, planFlaps: 2, parked.Append(("SIM_ON_GROUND", 1.0)).ToArray());
        Assert.Equal(new[] { (Armed, 1), (IniAirbusKeys.Flaps, 2) }, onGround.ToArray());
    }

    /// <summary>The same writes' checklist lines: a hand tick in the air (or with the ground unread) is left alone in the
    /// words of the A330's other ground leave-alones, never written; on the ground it writes.</summary>
    [Theory]
    [InlineData("AFTER_START", "AS_SPOILERS_ARM")]
    [InlineData("AFTER_START", "AS_FLAPS")]
    [InlineData("AFTER_LANDING", "AL_SPOILERS")]
    [InlineData("AFTER_LANDING", "AL_FLAPS_UP")]
    public async Task A_hand_tick_of_a_ground_only_write_in_the_air_is_left_alone(string groupId, string id)
    {
        var line = Line(K, groupId, id);
        Assert.Equal(IniAirbusChecklistDefinitions.NotOnGroundText, line.LeaveAloneText);
        Assert.Equal(Line(K, "SECURE", "SC_APUMASTER").LeaveAloneText, line.LeaveAloneText);
        Assert.True(line.LeaveAloneWhen!(Reading(K, ("SIM_ON_GROUND", 0))));
        Assert.True(line.LeaveAloneWhen!(Reading(K)), "an unread ground is not the ground");
        Assert.False(line.LeaveAloneWhen!(Reading(K, ("SIM_ON_GROUND", 1))));

        // through a real ChecklistManager: refused in the air, with the leave-alone words, and nothing asked
        // (the spoilers armed and the flaps at full, so each line reads not done)
        var sc = SeededSimConnectCache.ConnectedWith(("SIM_ON_GROUND", 0), (Armed, groupId == "AFTER_START" ? 0 : 1),
            (IniAirbusKeys.Flaps, groupId == "AFTER_START" ? 0 : 4));
        var state = new S(K);
        state.SetSimConnect(sc);
        state.SetTakeoffFlaps(2);
        var writes = new List<(string, int)>();
        var checklist = new ChecklistManager<IniAirbusActionExecutor, S>(state, SendingExecutor(sc, writes), IniAirbusChecklistDefinitions.Build(K));
        Assert.False(checklist.ToggleItem(groupId, id, out var said));
        Assert.Equal(IniAirbusChecklistDefinitions.NotOnGroundText, said);
        Assert.False(checklist.FindItem(groupId, id)!.IsChecked);
        await Task.Delay(50);
        lock (writes) Assert.Empty(writes);
    }

    private static async Task RunToEnd(FlowManager<IniAirbusActionExecutor, S> flowManager, FlowDefinition<S> flow)
    {
        flowManager.StartFlow(flow);
        var sw = Stopwatch.StartNew();
        while (flowManager.IsRunning)
        {
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(30), "flow did not finish");
            await Task.Delay(20);
        }
    }
}

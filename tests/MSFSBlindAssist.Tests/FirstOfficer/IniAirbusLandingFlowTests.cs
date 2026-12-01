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
/// The iniBuilds A330's Landing flow and its Captain spoiler and flap lines (plan 06, Task 3; FOA-11). The
/// ground-spoiler arm is the First Officer's only once Task 4 has measured it through the First Officer's route
/// (<see cref="IniAirbusKeys.SpoilerArmWriteMeasured"/>, false today): until then the Landing flow reminds the
/// Captain and reads the arm back, and says <see cref="AirbusGroundSpoilers.LeaveAloneText"/> over an extended speed
/// brake instead of "ARM" (defect 12). With the flag on the flow arms as the Fenix's does (the
/// A320FamilyLandingFlowTests shape), through the shared <see cref="AirbusGroundSpoilers"/>. The Captain's
/// DISARM and flaps UP lines are ticked only by a read-only check (defect 11). Pure logic and short real runs.
/// </summary>
public class IniAirbusLandingFlowTests
{
    private static readonly IniAirbusKeys Off = IniAirbusKeys.A330;
    private static readonly IniAirbusKeys On = IniAirbusKeys.A330.WithSpoilerArmWriteMeasured(true);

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

    // ------------------------------------------------------------ the arm is the Captain's until it is measured

    [Fact]
    public void The_arm_is_not_the_first_officers_until_task_4_measures_it()
    {
        Assert.False(IniAirbusKeys.A330.SpoilerArmWriteMeasured);
        Assert.DoesNotContain(Armed, Off.WriteKeys());
        Assert.Contains(Armed, On.WriteKeys());

        // while false, the Landing flow writes nothing
        Assert.Equal(new[] { "LD_SPOILERS_CAPT", "LD_SPOILERS_CHECK", "LD_MEMO_CHECK", "LD_GEAR_DOWN_CHECK" },
            Flow(Off, "LANDING").Steps.Select(s => s.Id).ToArray());
        Assert.DoesNotContain(Flow(Off, "LANDING").Steps,
            s => s.ActionType is FlowStepActionType.SetSwitch or FlowStepActionType.SetSwitchMultiple);
        Assert.Null(Line(Off, "LANDING", "LD_SPOILERS_ARM").CheckAction);
    }

    /// <summary>The reminder reads the speed brake lever and, while it reads extended, speaks the shared leave-alone text
    /// instead of saying ARM: arming snaps the handle back on the FlyByWire jets, and the real aircraft does not arm
    /// with the speed brake out.</summary>
    [Fact]
    public async Task The_arm_reminder_warns_over_an_extended_speed_brake()
    {
        var step = Step(Off, "LANDING", "LD_SPOILERS_CAPT");
        Assert.Equal(FlowStepActionType.CaptainReminder, step.ActionType);
        Assert.Equal(AirbusGroundSpoilers.LeaveAloneText, step.LeaveAloneText);
        foreach (double v in Extended)
            Assert.True(step.LeaveAloneWhen!(Reading(Off, (SpeedBrake, v))), $"reminded ARM over a speed brake at {v}");
        foreach (double v in Retracted)
            Assert.False(step.LeaveAloneWhen!(Reading(Off, (SpeedBrake, v))), $"warned over a speed brake at {v}");
        Assert.False(step.LeaveAloneWhen!(Reading(Off)), "an unread speed brake is not extended");

        // run through a real FlowManager: it says the warning, never the ARM reminder
        var state = new S(Off);
        state.SetSimConnect(SeededSimConnectCache.ConnectedWith((SpeedBrake, 0.5), (Armed, 0.0)));
        var exec = new IniAirbusActionExecutor(Off);
        var writes = new List<(string, int)>();
        exec.WriteAsked = (k, v) => writes.Add((k, v));
        var speech = new GatedSpeechCapture();
        var groups = IniAirbusChecklistDefinitions.Build(Off);
        var flow = Flow(Off, "LANDING");
        flow.Steps = flow.Steps.Where(s => s.Id == "LD_SPOILERS_CAPT").ToList();
        var fm = new FlowManager<IniAirbusActionExecutor, S>(state, exec,
            new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, groups), speech);
        await RunToEnd(fm, flow);

        Assert.Contains(AirbusGroundSpoilers.LeaveAloneText, speech.All);
        Assert.DoesNotContain(speech.All, l => l.Contains("Ground spoilers: ARM", StringComparison.Ordinal));
        Assert.Empty(writes);
    }

    // ------------------------------------------------------------ the whole Landing flow, the arm the Captain's

    /// <summary>The landing memo and the gear read set (seat belts on, flaps FULL, the lever and every leg down), so the
    /// two checks after the spoilers are "Already set" at once and a run's length is the spoilers' alone.</summary>
    private static readonly (string Key, double Value)[] MemoAndGearDown =
    {
        (IniAirbusKeys.A330.SeatBelts, 1), (IniAirbusKeys.Flaps, 4),
        (IniAirbusKeys.GearLever, 1), (IniAirbusKeys.GearNose, 100), (IniAirbusKeys.GearLeft, 100), (IniAirbusKeys.GearRight, 100),
    };

    /// <summary>The whole Landing flow (the flag off) through a real FlowManager: every line said, in order, and when each
    /// step ended, from the run's start.</summary>
    private static async Task<(List<string> Said, Dictionary<string, TimeSpan> Ended, FlowManager<IniAirbusActionExecutor, S> Flow,
        ChecklistManager<IniAirbusActionExecutor, S> Checklist, List<(string, int)> Writes)> RunLanding(
        double speedBrake, Action<MSFSBlindAssist.SimConnect.SimConnectManager, FlowStep<S>>? onStepStarted = null)
    {
        var sc = SeededSimConnectCache.ConnectedWith(MemoAndGearDown.Append((SpeedBrake, speedBrake)).Append((Armed, 0.0)).ToArray());
        var state = new S(Off);
        state.SetSimConnect(sc);
        var exec = new IniAirbusActionExecutor(Off);
        var writes = new List<(string, int)>();
        exec.WriteAsked = (k, v) => writes.Add((k, v));
        var speech = new GatedSpeechCapture();
        var checklist = new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, IniAirbusChecklistDefinitions.Build(Off));
        var fm = new FlowManager<IniAirbusActionExecutor, S>(state, exec, checklist, speech);
        var clock = Stopwatch.StartNew();
        var ended = new Dictionary<string, TimeSpan>();
        fm.StepStarted += (_, step, _) => onStepStarted?.Invoke(sc, step);
        fm.StepCompleted += (_, step, _) => ended[step.Id] = clock.Elapsed;
        fm.StepSkipped += (_, step, _) => ended[step.Id] = clock.Elapsed;
        await RunToEnd(fm, Flow(Off, "LANDING"));
        return (speech.All, ended, fm, checklist, writes);
    }

    /// <summary>
    /// Over an extended speed brake the whole Landing flow says the shared leave-alone words once, then one line that
    /// agrees with them, as the Fenix says only its leave-alone: never "Waiting for", "Timed out waiting for" or "Skipping:
    /// Ground spoilers: ARMED" after "Left as it is". The spoilers' check builds on the reminder (its RequiresStepId), so a
    /// reminder left alone skips it at once, and the gear check (FO-13) follows the memo check with no 15 s wait. Both
    /// spoiler lines stay open and out of the latch; the gear line is ticked; nothing is written.
    /// </summary>
    [Fact]
    public async Task Over_an_extended_speed_brake_the_landing_flow_leaves_the_spoilers_alone_once()
    {
        var (said, ended, fm, checklist, writes) = await RunLanding(speedBrake: 0.5);

        Assert.Equal(new[]
        {
            "Landing flow started",
            AirbusGroundSpoilers.LeaveAloneText,
            "Ground spoilers not checked while the speed brake is extended.",
            "Already set: Seat belts and flaps: set for landing",
            "Already set: Landing gear: DOWN",
            "Landing flow complete",
        }, said);
        // the three pauses between the four steps (FO-5), never the check's 15 s timeout
        Assert.True(ended["LD_GEAR_DOWN_CHECK"] - ended["LD_SPOILERS_CAPT"] < TimeSpan.FromSeconds(10),
            $"the gear check came {ended["LD_GEAR_DOWN_CHECK"] - ended["LD_SPOILERS_CAPT"]} after the spoilers were left alone");
        Assert.Equal(new[] { "LDC_MEMO_SPLRS", "LD_SPOILERS_ARM" }, fm.UnfinishedChecklistItemIds.Order(StringComparer.Ordinal).ToArray());
        Assert.True(checklist.FindItem("LANDING_CL", "LDC_MEMO_GEAR")!.IsChecked);
        Assert.Empty(writes);
    }

    /// <summary>With the speed brake retracted the check runs as before: the ARM reminder, then the read-only check waits
    /// for the arm (here the Captain arms as it starts) and ticks both spoiler lines; then the memo and the gear.</summary>
    [Fact]
    public async Task With_the_speed_brake_retracted_the_landing_flow_reminds_then_reads_the_arm_back()
    {
        var (said, _, fm, checklist, writes) = await RunLanding(speedBrake: 0.0, (sc, step) =>
        {
            if (step.Id == "LD_SPOILERS_CHECK") SeededSimConnectCache.Cache(sc)[Armed] = 1;
        });

        Assert.Equal(new[]
        {
            "Landing flow started",
            "Captain action required: Ground spoilers: ARM",
            "Waiting for: Ground spoilers: ARMED",
            "Already set: Seat belts and flaps: set for landing",
            "Already set: Landing gear: DOWN",
            "Landing flow complete",
        }, said);
        Assert.Empty(fm.UnfinishedChecklistItemIds);
        Assert.True(checklist.FindItem("LANDING", "LD_SPOILERS_ARM")!.IsChecked);
        Assert.True(checklist.FindItem("LANDING_CL", "LDC_MEMO_SPLRS")!.IsChecked);
        Assert.Empty(writes);
    }

    /// <summary>The spoilers' check builds on the reminder before it, and says, when that was left alone, a line that
    /// agrees with "Left as it is" and names the panel's control.</summary>
    [Fact]
    public void The_spoilers_check_is_skipped_with_its_reminder()
    {
        var check = Step(Off, "LANDING", "LD_SPOILERS_CHECK");
        Assert.Equal("LD_SPOILERS_CAPT", check.RequiresStepId);
        Assert.Equal("Ground spoilers not checked while the speed brake is extended.", check.RequiresStepSkipText);
        Assert.DoesNotContain("Skipping", check.RequiresStepSkipText!, StringComparison.Ordinal);
        Assert.DoesNotContain("ARMED", check.RequiresStepSkipText!, StringComparison.Ordinal);
    }

    [Fact]
    public void A_retracted_speed_brake_gets_the_arm_reminder_and_the_check_reads_the_arm_back()
    {
        var capt = Step(Off, "LANDING", "LD_SPOILERS_CAPT");
        Assert.Equal("Ground spoilers: ARM", capt.ReminderText);
        Assert.True(capt.SkipCondition!(Reading(Off, (Armed, 1))));
        Assert.False(capt.SkipCondition!(Reading(Off, (Armed, 0))));
        Assert.False(capt.SkipCondition!(Reading(Off)));

        var check = Step(Off, "LANDING", "LD_SPOILERS_CHECK");
        Assert.Equal(FlowStepActionType.WaitForCondition, check.ActionType);
        Assert.Equal(Armed, check.ConditionFieldName);
        Assert.True(check.Condition!(1.0));
        Assert.False(check.Condition!(0.0));
        Assert.False(check.Condition!(double.NaN));
        Assert.Equal(new[] { "LD_SPOILERS_ARM", "LDC_MEMO_SPLRS" }, check.LinkedChecklistItemIds);
        Assert.Null(check.EventName);
        Assert.Empty(check.MultiActions);
    }

    // ------------------------------------------------------------ the flag on: as the Fenix's Landing flow

    [Fact]
    public void With_the_arm_measured_the_landing_flow_arms_the_ground_spoilers_then_checks_the_memo_and_ends_with_the_gear()
    {
        Assert.Equal(new[] { "LD_SPOILERS_ARM", "LD_MEMO_CHECK", "LD_GEAR_DOWN_CHECK" },
            Flow(On, "LANDING").Steps.Select(s => s.Id).ToArray());

        var arm = Step(On, "LANDING", "LD_SPOILERS_ARM");
        Assert.Equal(FlowStepActionType.SetSwitch, arm.ActionType);
        Assert.Equal("Ground spoilers: ARMED", arm.Label);
        Assert.Equal(Armed, arm.EventName);
        Assert.Equal(1, arm.TargetValue);
        Assert.Equal(new[] { "LD_SPOILERS_ARM", "LDC_MEMO_SPLRS" }, arm.LinkedChecklistItemIds);

        // the arm completes both lines, and nothing else does
        Assert.Equal(new[] { "LD_SPOILERS_ARM" }, Flow(On, "LANDING").Steps
            .Where(s => s.LinkedChecklistItemIds.Contains("LDC_MEMO_SPLRS")).Select(s => s.Id));

        // the memo and gear checks are the same with or without the write
        Assert.Equal(Step(Off, "LANDING", "LD_MEMO_CHECK").LinkedChecklistItemIds, Step(On, "LANDING", "LD_MEMO_CHECK").LinkedChecklistItemIds);
        Assert.Equal("LD_GEAR_DOWN_CHECK", Flow(On, "LANDING").Steps.Last().Id);
    }

    [Fact]
    public void With_the_arm_measured_it_is_already_set_only_when_armed_and_left_alone_over_an_extended_speed_brake()
    {
        var arm = Step(On, "LANDING", "LD_SPOILERS_ARM");
        Assert.True(arm.SkipCondition!(Reading(On, (Armed, 1))));
        Assert.False(arm.SkipCondition!(Reading(On, (Armed, 0))));
        Assert.False(arm.SkipCondition!(Reading(On)));   // unread: not armed

        var line = Line(On, "LANDING", "LD_SPOILERS_ARM");
        Assert.Equal(AirbusGroundSpoilers.LeaveAloneText, arm.LeaveAloneText);
        Assert.Equal(AirbusGroundSpoilers.LeaveAloneText, line.LeaveAloneText);
        foreach (double v in Extended)
        {
            var s = Reading(On, (SpeedBrake, v), (Armed, 0));
            Assert.True(arm.LeaveAloneWhen!(s), $"step armed over a speed brake at {v}");
            Assert.True(line.LeaveAloneWhen!(s), $"line armed over a speed brake at {v}");
        }
        foreach (double v in Retracted)
        {
            var s = Reading(On, (SpeedBrake, v), (Armed, 0));
            Assert.False(arm.LeaveAloneWhen!(s), $"step left a speed brake at {v} alone");
            Assert.False(line.LeaveAloneWhen!(s), $"line left a speed brake at {v} alone");
        }
        Assert.False(arm.LeaveAloneWhen!(Reading(On)));
        Assert.False(line.LeaveAloneWhen!(Reading(On)));
    }

    /// <summary>The definition has a write route for the arm, so it can land once the flag is on. (The flap lever has
    /// one too, for the automation manager's schedule behind its own flag: IniAirbusAutoManagerTests.)</summary>
    [Fact]
    public void The_definition_routes_the_arm_through_the_calculator()
    {
        var def = new MSFSBlindAssist.Aircraft.IniA330Definition();
        Assert.True(def.FoWriteRoute(Armed) is { Calc: true, Toggle: false, HoldMs: 0 });
    }

    [Fact]
    public async Task With_the_arm_measured_the_checklist_line_writes_the_same_arm()
    {
        var line = Line(On, "LANDING", "LD_SPOILERS_ARM");
        Assert.Equal(ChecklistItemType.AutoDetectable, line.Type);
        Assert.Equal(Armed, line.StateFieldName);
        Assert.Equal(Armed, Line(On, "LANDING_CL", "LDC_MEMO_SPLRS").StateFieldName);
        Assert.True(line.EvaluateState(1));
        Assert.False(line.EvaluateState(0));

        var writes = new List<(string, int)>();
        var exec = new IniAirbusActionExecutor(On) { WriteAsked = (k, v) => writes.Add((k, v)) };
        await line.CheckAction!(exec, new S(On));
        Assert.Equal(new[] { (Armed, 1) }, writes.ToArray());
    }

    [Fact]
    public async Task With_the_arm_measured_an_extended_speed_brake_sends_nothing_and_keeps_both_lines_open()
    {
        var state = new S(On);
        state.SetSimConnect(SeededSimConnectCache.ConnectedWith((SpeedBrake, 0.5), (Armed, 0.0)));
        var exec = new IniAirbusActionExecutor(On);
        var writes = new List<(string, int)>();
        exec.WriteAsked = (k, v) => writes.Add((k, v));
        var speech = new GatedSpeechCapture();
        var groups = IniAirbusChecklistDefinitions.Build(On);
        var flow = Flow(On, "LANDING");
        flow.Steps = flow.Steps.Where(s => s.Id == "LD_SPOILERS_ARM").ToList();
        var fm = new FlowManager<IniAirbusActionExecutor, S>(state, exec,
            new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, groups), speech);
        await RunToEnd(fm, flow);

        Assert.Contains(AirbusGroundSpoilers.LeaveAloneText, speech.All);
        Assert.Empty(writes);
        Assert.Equal(new[] { "LDC_MEMO_SPLRS", "LD_SPOILERS_ARM" }, fm.UnfinishedChecklistItemIds.Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public async Task With_the_arm_measured_a_retracted_speed_brake_over_disarmed_spoilers_is_armed()
    {
        var arm = Step(On, "LANDING", "LD_SPOILERS_ARM");
        var state = Reading(On, (SpeedBrake, 0.0), (Armed, 0.0));
        Assert.False(arm.SkipCondition!(state));
        Assert.False(arm.LeaveAloneWhen!(state));

        // what the executor is asked: the arm, in the read domain (with no sim it is then refused, which is not asked here)
        var writes = new List<(string, int)>();
        var exec = new IniAirbusActionExecutor(On) { WriteAsked = (k, v) => writes.Add((k, v)) };
        await exec.ExecuteStepAsync(arm);
        Assert.Equal(new[] { (Armed, 1) }, writes.ToArray());
    }

    // ------------------------------------------------------------ the Captain's lines are ticked by their read (defect 11)

    public static IEnumerable<object[]> CaptainLines() => new[]
    {
        new object[] { "AFTER_TAKEOFF", "AFTER_TAKEOFF", "AT_SPOILERS_CAPT", "AT_SPOILERS_CHECK", "AT_SPOILERS_DISARM", Armed, 0.0, 1.0 },
        new object[] { "AFTER_LANDING", "AFTER_LANDING", "AL_SPOILERS_CAPT", "AL_SPOILERS_CHECK", "AL_SPOILERS_DISARM", Armed, 0.0, 1.0 },
        new object[] { "AFTER_LANDING", "AFTER_LANDING", "AL_FLAPS_CAPT", "AL_FLAPS_CHECK", "AL_FLAPS_UP", IniAirbusKeys.Flaps, 0.0, 4.0 },
    };

    /// <summary>The Captain reminder ticks nothing; the read-only check after it ticks its line, and only when the
    /// state reads true (the disarmed spoilers, the flap handle at index 0, Up). An unread state is not true.</summary>
    [Theory]
    [MemberData(nameof(CaptainLines))]
    public void A_captain_line_is_ticked_only_when_its_state_reads_true(
        string flowId, string groupId, string captId, string checkId, string lineId, string field, double trueAt, double falseAt)
    {
        var steps = Flow(Off, flowId).Steps;
        var ids = steps.Select(s => s.Id).ToList();
        var capt = steps[ids.IndexOf(captId)];
        var check = steps[ids.IndexOf(checkId)];
        Assert.Equal(ids.IndexOf(captId) + 1, ids.IndexOf(checkId));

        // the reminder: said, sends nothing, ticks nothing
        Assert.Equal(FlowStepActionType.CaptainReminder, capt.ActionType);
        Assert.Empty(capt.LinkedChecklistItemIds);
        Assert.True(capt.SkipCondition!(Reading(Off, (field, trueAt))));
        Assert.False(capt.SkipCondition!(Reading(Off)));

        // the check: read only, on the line's own field, and nothing else ticks the line
        Assert.Equal(FlowStepActionType.WaitForCondition, check.ActionType);
        Assert.Equal(field, check.ConditionFieldName);
        Assert.True(check.Condition!(trueAt));
        Assert.False(check.Condition!(falseAt));
        Assert.False(check.Condition!(double.NaN));
        Assert.Equal(FlowStepFailurePolicy.Skip, check.FailurePolicy);
        Assert.True(check.SkipCondition!(Reading(Off, (field, trueAt))));
        Assert.False(check.SkipCondition!(Reading(Off, (field, falseAt))));
        Assert.False(check.SkipCondition!(Reading(Off)));
        Assert.Null(check.EventName);
        Assert.Empty(check.MultiActions);
        Assert.Equal(new[] { lineId }, check.LinkedChecklistItemIds);
        Assert.Equal(new[] { checkId }, IniAirbusFlowDefinitions.Build(Off).SelectMany(f => f.Steps)
            .Where(s => s.LinkedChecklistItemIds.Contains(lineId)).Select(s => s.Id));

        // the line reads the same state and is no Captain reminder any more
        var line = Line(Off, groupId, lineId);
        Assert.Equal(ChecklistItemType.AutoDetectable, line.Type);
        Assert.Equal(field, line.StateFieldName);
        Assert.True(line.EvaluateState(trueAt));
        Assert.False(line.EvaluateState(falseAt));
        Assert.False(line.EvaluateState(double.NaN));
        Assert.Null(line.CheckAction);   // the Captain's: nothing for a tick to write
        Assert.DoesNotContain(IniAirbusChecklistDefinitions.Build(Off).SelectMany(g => g.Items), i => i.Id == captId);
    }

    /// <summary>Through a real FlowManager: a state that reads true ticks the line.</summary>
    [Fact]
    public async Task A_captain_line_whose_state_reads_true_is_ticked_by_the_flow()
    {
        var state = new S(Off);
        state.SetSimConnect(SeededSimConnectCache.ConnectedWith((Armed, 0.0)));
        var groups = IniAirbusChecklistDefinitions.Build(Off);
        var exec = new IniAirbusActionExecutor(Off);
        var checklist = new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, groups);
        var flow = Flow(Off, "AFTER_TAKEOFF");
        flow.Steps = flow.Steps.Where(s => s.Id is "AT_SPOILERS_CAPT" or "AT_SPOILERS_CHECK").ToList();
        var fm = new FlowManager<IniAirbusActionExecutor, S>(state, exec, checklist, new GatedSpeechCapture());
        await RunToEnd(fm, flow);

        Assert.DoesNotContain("AT_SPOILERS_DISARM", fm.UnfinishedChecklistItemIds);
        Assert.True(checklist.FindItem("AFTER_TAKEOFF", "AT_SPOILERS_DISARM")!.IsChecked);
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

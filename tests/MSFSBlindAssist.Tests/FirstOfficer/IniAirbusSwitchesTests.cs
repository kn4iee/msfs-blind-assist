using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.FirstOfficer.Models;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// The switches the A330 First Officer used to leave in the wrong place (the owner's ruling of 2026-12-03, plan 06's record):
/// External B at power-up, the runway turn-off lights and the wing anti-ice at the approach, the engine mode selector
/// after landing and the exterior lights at securing. Pure logic: the steps are read as written, and a line's action
/// runs against an executor that sends nothing.
/// </summary>
public class IniAirbusSwitchesTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    private static FlowStep<S> Step(string flowId, string stepId) =>
        IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == flowId).Steps.Single(s => s.Id == stepId);

    private static List<string> StepIds(string flowId) =>
        IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == flowId).Steps.Select(s => s.Id).ToList();

    private static ChecklistItem<IniAirbusActionExecutor, S> Line(string groupId, string itemId) =>
        IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == groupId).Items.Single(i => i.Id == itemId);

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

    private static string Ext(int i) => Keys.ExtPower[i];

    // ---------------------------------------------------------------- 2 to 5. The other new steps

    /// <summary>Each new step: its flow, the step it follows, its words, the one write it makes (read domain), the position at
    /// which it is already set, a position at which it is not, and whether it has a checklist line of its own. The A32NX has
    /// a line for none of them; the approach's two have one since the owner's ruling of 2026-12-04 (plan 06's record), so a
    /// pilot who ticks the Approach checklist instead of running its flow sets them too (the flight of 2026-12-04).</summary>
    public static TheoryData<string, string, string, string, string, int, int, int, bool> NewSteps => new()
    {
        { "APPROACH", "AP_TURNOFF", "AP_ENGMODE", "Runway turn-off lights: ON", "A330_RWY_TURNOFF", 1, 1, 0, true },
        { "APPROACH", "AP_WING_ANTIICE_OFF", "AP_TURNOFF", "Wing anti-ice: OFF", "A330_WING_ANTI_ICE", 0, 0, 1, true },
        { "AFTER_LANDING", "AL_MODE_NORM", "AL_NOSE_TAXI", "Engine mode selector: NORM", "A330_ENG_MODE", 1, 1, 2, false },
        { "SECURE", "SC_STROBE_OFF", "SC_NOSMOKE", "Strobes: OFF", "A330_STROBE", 2, 2, 1, false },
        { "SECURE", "SC_NAVLOGO_OFF", "SC_STROBE_OFF", "Nav and logo lights: OFF", "A330_NAV_LOGO", 2, 2, 1, false },
    };

    [Theory]
    [MemberData(nameof(NewSteps))]
    public void A_new_step_sits_after_its_anchor_says_its_words_and_writes_its_position(
        string flowId, string id, string after, string words, string key, int value, int alreadySet, int notSet, bool ownLine)
    {
        var ids = StepIds(flowId);
        Assert.Equal(ids.IndexOf(after) + 1, ids.IndexOf(id));
        var step = Step(flowId, id);
        Assert.Equal(words, step.Label);
        Assert.Equal(FlowStepActionType.SetSwitch, step.ActionType);
        Assert.Equal(new[] { (key, value) }, Writes(step));
        Assert.Contains(key, Keys.WriteKeys());
        Assert.True(step.SkipCondition!(Reading((key, alreadySet))), "already set");
        Assert.False(step.SkipCondition!(Reading((key, notSet))), "not set");
        Assert.False(step.SkipCondition!(new S(Keys)), "an unread control is not already set");
        // the step ticks its own line where it has one (FO-6), and links none where it has none
        Assert.Equal(ownLine ? new[] { id } : Array.Empty<string>(), step.LinkedChecklistItemIds.ToArray());
        Assert.Null(step.LeaveAloneWhen);
    }

    /// <summary>The approach's two switches each have a line in the Approach checklist (the owner's ruling of 2026-12-04),
    /// right after the engine mode selector's reminder, in the flow's order: its words, the state that ticks it, and the
    /// one write a tick makes.</summary>
    [Theory]
    [InlineData("AP_TURNOFF", "AP_ENGMODE", "Runway turn-off lights: ON", "A330_RWY_TURNOFF", 1, 1, 0)]
    [InlineData("AP_WING_ANTIICE_OFF", "AP_TURNOFF", "Wing anti-ice: OFF", "A330_WING_ANTI_ICE", 0, 0, 1)]
    public async Task The_approach_checklist_has_a_line_for_each_new_switch(
        string id, string after, string words, string key, int value, int done, int notDone)
    {
        var ids = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "APPROACH").Items.Select(i => i.Id).ToList();
        Assert.Equal(ids.IndexOf(after) + 1, ids.IndexOf(id));
        var line = Line("APPROACH", id);
        Assert.Equal(words, line.Label);
        Assert.Equal(key, line.StateFieldName);
        Assert.True(line.StateCondition!(done), "set");
        Assert.False(line.StateCondition!(notDone), "not set");
        Assert.False(line.StateCondition!(double.NaN), "unread");

        var asked = new List<(string, int)>();
        await line.CheckAction!(new IniAirbusActionExecutor(Keys) { WriteAsked = (k, v) => asked.Add((k, v)) }, new S(Keys));
        Assert.Equal(new[] { (key, value) }, asked);
    }

    [Fact]
    public void The_approach_still_leaves_the_engine_mode_selector_to_the_captain()
    {
        var step = Step("APPROACH", "AP_ENGMODE");
        Assert.Equal(FlowStepActionType.CaptainReminder, step.ActionType);
    }

    [Fact]
    public void The_exterior_lights_go_off_at_securing_only_behind_the_guards()
    {
        var ids = StepIds("SECURE");
        Assert.True(ids.IndexOf("SC_ON_GROUND") < ids.IndexOf("SC_STROBE_OFF"));
        Assert.True(ids.IndexOf("SC_ENGINES_STOPPED") < ids.IndexOf("SC_STROBE_OFF"));
        Assert.True(ids.IndexOf("SC_NAVLOGO_OFF") < ids.IndexOf("SC_APUBLEED"));
        // Shutdown leaves them on, for the parking procedure ("other exterior lights as required")
        Assert.DoesNotContain("SD_STROBE_OFF", StepIds("SHUTDOWN"));
        Assert.DoesNotContain("SD_NAVLOGO_OFF", StepIds("SHUTDOWN"));
    }

    [Theory]
    [InlineData("APPROACH", "runway turn-off lights", "wing anti-ice")]
    [InlineData("AFTER_LANDING", "engine mode selector NORM")]
    [InlineData("SECURE", "strobes", "nav and logo lights off")]
    public void A_flows_description_names_its_new_steps(string flowId, params string[] words)
    {
        var description = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == flowId).Description;
        foreach (var w in words) Assert.Contains(w, description, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_power_up_description_says_the_steps_own_word_for_the_batteries()
    {
        var description = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "ELECTRICAL_POWER_UP").Description;
        Assert.Contains("batteries AUTO", description, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("batteries on", description, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("external power A and B", description, StringComparison.OrdinalIgnoreCase);
    }

    // ---------------------------------------------------------------- 1. External B

    [Fact]
    public void External_power_B_comes_on_right_after_A_and_writes_B_alone()
    {
        var ids = StepIds("ELECTRICAL_POWER_UP");
        Assert.Equal(ids.IndexOf("EPU_EXTPWR") + 1, ids.IndexOf("EPU_EXTPWR_B"));
        var b = Step("ELECTRICAL_POWER_UP", "EPU_EXTPWR_B");
        Assert.Equal("External power B: ON", b.Label);
        Assert.Equal(new[] { (Ext(1), 1) }, Writes(b));
        Assert.Equal("A330_EXT_B", Ext(1));
    }

    [Fact]
    public void Each_external_power_step_skips_on_its_own_button()
    {
        var a = Step("ELECTRICAL_POWER_UP", "EPU_EXTPWR");
        var b = Step("ELECTRICAL_POWER_UP", "EPU_EXTPWR_B");
        // B on, A off: A is still switched on, B is already set
        var bOnly = Reading((Ext(0), 0), (Ext(1), 1));
        Assert.False(a.SkipCondition!(bOnly));
        Assert.True(b.SkipCondition!(bOnly));
        // A on, B off
        var aOnly = Reading((Ext(0), 1), (Ext(1), 0));
        Assert.True(a.SkipCondition!(aOnly));
        Assert.False(b.SkipCondition!(aOnly));
        var neither = Reading((Ext(0), 0), (Ext(1), 0));
        Assert.False(a.SkipCondition!(neither));
        Assert.False(b.SkipCondition!(neither));
    }

    [Fact]
    public void Both_external_power_steps_are_left_alone_when_external_power_reads_unavailable()
    {
        foreach (var id in new[] { "EPU_EXTPWR", "EPU_EXTPWR_B" })
        {
            var step = Step("ELECTRICAL_POWER_UP", id);
            Assert.True(step.LeaveAloneWhen!(Reading((Keys.ExtPowerAvailLamp, 0))), id);
            Assert.False(step.LeaveAloneWhen!(Reading((Keys.ExtPowerAvailLamp, 1))), id);
            Assert.False(step.LeaveAloneWhen!(new S(Keys)), $"{id}: unread is not unavailable");
            Assert.Contains("left off", step.LeaveAloneText);
        }
        Assert.Contains("External power B", Step("ELECTRICAL_POWER_UP", "EPU_EXTPWR_B").LeaveAloneText);
    }

    [Fact]
    public void Both_external_power_steps_link_the_one_power_up_line()
    {
        foreach (var id in new[] { "EPU_EXTPWR", "EPU_EXTPWR_B" })
            Assert.Contains("EPU_EXTPWR", Step("ELECTRICAL_POWER_UP", id).LinkedChecklistItemIds);
    }

    [Fact]
    public async Task The_external_power_line_stands_for_both_buttons()
    {
        var line = Line("ELEC_POWER_UP", "EPU_EXTPWR");
        Assert.Equal("External power: ON (if available)", line.Label);
        Assert.Equal(S.ExtPowerBothOn, line.StateFieldName);
        Assert.True(line.StateCondition!(1));
        Assert.False(line.StateCondition!(0));

        Assert.Equal(1, Reading((Ext(0), 1), (Ext(1), 1)).GetValue(S.ExtPowerBothOn));
        Assert.Equal(0, Reading((Ext(0), 1), (Ext(1), 0)).GetValue(S.ExtPowerBothOn));
        Assert.Equal(0, Reading((Ext(0), 0), (Ext(1), 1)).GetValue(S.ExtPowerBothOn));
        // the other uses keep reading A or B
        Assert.Equal(1, Reading((Ext(0), 0), (Ext(1), 1)).GetValue(S.ExtPowerOn));

        var asked = new List<(string, int)>();
        await line.CheckAction!(new IniAirbusActionExecutor(Keys) { WriteAsked = (k, v) => asked.Add((k, v)) }, new S(Keys));
        Assert.Equal(new[] { (Ext(0), 1), (Ext(1), 1) }, asked.OrderBy(a => a.Item1, StringComparer.Ordinal).ToArray());
        Assert.True(line.LeaveAloneWhen!(Reading((Keys.ExtPowerAvailLamp, 0))));
    }
}

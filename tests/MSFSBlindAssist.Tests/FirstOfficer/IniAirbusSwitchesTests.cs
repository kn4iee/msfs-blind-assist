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
/// The switches the A330 First Officer used to leave in the wrong place (the owner's hand-off of 2026-12-03, section 1):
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

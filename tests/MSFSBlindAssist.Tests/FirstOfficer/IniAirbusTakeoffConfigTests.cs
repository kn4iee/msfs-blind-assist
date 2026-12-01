using System.Linq;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.FirstOfficer.FBWA320;
using MSFSBlindAssist.FirstOfficer.Fenix;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.FirstOfficer.Models;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

/// <summary>
/// The take-off configuration test and the emergency exit lights of the iniBuilds A330 First Officer, against the
/// other Airbus profiles (plan 06, Task 3). Neither needed anything built: these tests pin the outcome the record
/// (docs/a330/evidence/06-first-officer.md, "Since the sweep") gives, so a change to it is a decision, not a drift.
/// </summary>
public class IniAirbusTakeoffConfigTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    private static FlowStep<IniAirbusStateEvaluator> Step(string flowId, string stepId) =>
        IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == flowId).Steps.Single(s => s.Id == stepId);

    /// <summary>
    /// The T.O CONFIG test is pressed and ticked as on the FlyByWire A32NX: the last Taxi step presses the ECAM panel's
    /// T.O CONFIG key (held 3 s, the definition's hold), said by its panel name (IniAirbusPanelNamesTests), and completes
    /// its own line and "T.O config: NORMAL", whatever the test found. No verdict is spoken: the Fenix's verdict reads the master lights from a measured press-to-light time,
    /// and the A330's is unmeasured (whether the test lights INI_MASTER_WARNING_ACTIVE or the caution, and when), so a
    /// verdict here could say "normal" over a bad configuration. Task 4 measures it.
    /// </summary>
    [Fact]
    public void The_config_test_is_pressed_and_ticked_as_on_the_a32nx()
    {
        var steps = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "TAXI").Steps;
        var step = steps[^1];
        Assert.Equal(("TX_CONFIG", FlowStepActionType.SetSwitch, Keys.TakeoffConfigTest, 1),
            (step.Id, step.ActionType, step.EventName, step.TargetValue));
        var a32nx = FbwA320FlowDefinitions.Build().Single(f => f.Id == "TAXI").Steps.Single(s => s.Id == "TX_CONFIG");
        Assert.Equal(new IniA330Definition().GetVariables()[Keys.TakeoffConfigTest].DisplayName, step.Label);
        Assert.Equal(a32nx.LinkedChecklistItemIds, step.LinkedChecklistItemIds);
        Assert.Equal(new[] { "TX_CONFIG", "TXC_MEMO_TOCFG" }, step.LinkedChecklistItemIds);
        Assert.Equal(3000, new IniA330Definition().FoWriteRoute(Keys.TakeoffConfigTest)!.Value.HoldMs);
    }

    /// <summary>
    /// The emergency exit lights are switched as the Fenix and the FlyByWire A32NX switch theirs: Preflight sets ARM,
    /// Securing sets OFF and completes the Securing Checklist's line too, in their words. The A330's EMER EXIT LT has no
    /// guard in the map, so no guard sequence is needed (the PMDG 777's EmerExitLightSequence opens and closes a guard);
    /// each write is the switch's map position, read back.
    /// </summary>
    [Fact]
    public void The_exit_lights_are_armed_and_switched_off_as_on_the_fenix_and_the_a32nx()
    {
        var control = A330ControlMap.Embedded.Controls.Single(c => c.Key == Keys.EmerExit);
        Assert.Null(control.Guard);
        var def = new IniA330Definition();

        foreach (var (flowId, stepId, label, lines) in new[]
                 {
                     ("PREFLIGHT", "PF_EMEREXIT", "Arm", new[] { "PF_EMEREXIT" }),
                     ("SECURE", "SC_EMEREXIT", "Off", new[] { "SC_EMEREXIT", "SCC_EMEREXIT" }),
                 })
        {
            var step = Step(flowId, stepId);
            Assert.Equal((FlowStepActionType.SetSwitch, Keys.EmerExit), (step.ActionType, step.EventName));
            Assert.Equal(def.FoPositionValue(Keys.EmerExit, label), step.TargetValue);
            Assert.Equal(lines, step.LinkedChecklistItemIds);
            var fenix = FenixFlowDefinitions.Build().Single(f => f.Id == flowId).Steps.Single(s => s.Id == stepId);
            var a32nx = FbwA320FlowDefinitions.Build().Single(f => f.Id == flowId).Steps.Single(s => s.Id == stepId);
            Assert.Equal(fenix.Label, step.Label);
            Assert.Equal(a32nx.Label, step.Label);
            Assert.Equal(a32nx.LinkedChecklistItemIds, step.LinkedChecklistItemIds);
        }
    }
}

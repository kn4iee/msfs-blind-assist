using System;
using System.Linq;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.FirstOfficer.Airbus;
using MSFSBlindAssist.FirstOfficer.FBWA320;
using MSFSBlindAssist.FirstOfficer.HWA330;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.FirstOfficer.Models;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// The lines the other Airbus profiles have and the iniBuilds A330 lacked (plan 06, Task 3 Step 7; the sweep's defect 14).
/// Pure logic on in-memory state.
/// </summary>
public class IniAirbusParityLinesTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    private static string? LiveOf(string groupId, string itemId, params (string Key, double Value)[] seeds)
    {
        var s = new S(Keys);
        s.SetSimConnect(SeededSimConnectCache.With(seeds));
        return IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == groupId).Items.Single(i => i.Id == itemId)
            .ReadLiveValue(s);
    }

    private static string? A32nxLiveOf(string groupId, string itemId, double selector)
    {
        var s = new FbwA320StateEvaluator();
        s.SetSimConnect(SeededSimConnectCache.With(("ENGINE_MODE_SELECTOR", selector)));
        return FbwA320ChecklistDefinitions.Build().Single(g => g.Id == groupId).Items.Single(i => i.Id == itemId).ReadLiveValue(s);
    }

    /// <summary>
    /// Taxi's and Approach's "Engine mode selector: SET" say where the selector is, as the Fenix's, the FlyByWire A32NX's
    /// and the Headwind A330's lines do, in their words (the shared <see cref="AirbusReadbackFormat.EngineMode"/>, pinned
    /// here against the A32NX's own line). The A330's selector reads 0 Crank, 1 Norm, 2 IGN START, the shared encoding.
    /// An unread selector gives no value, so the line speaks as before.
    /// </summary>
    [Theory]
    [InlineData("TAXI_CL", "TXC_ENGMODE")]
    [InlineData("APPROACH_CL", "APC_ENGMODE")]
    public void Engine_mode_lines_say_the_selector(string groupId, string itemId)
    {
        Assert.Equal("crank", LiveOf(groupId, itemId, (Keys.EngineModeSelector, IniAirbusKeys.ModeCrank)));
        Assert.Equal("normal", LiveOf(groupId, itemId, (Keys.EngineModeSelector, IniAirbusKeys.ModeNorm)));
        Assert.Equal("ignition start", LiveOf(groupId, itemId, (Keys.EngineModeSelector, IniAirbusKeys.ModeIgnStart)));
        foreach (double position in new double[] { 0, 1, 2 })
            Assert.Equal(A32nxLiveOf(groupId, itemId, position), LiveOf(groupId, itemId, (Keys.EngineModeSelector, position)));
        Assert.Null(LiveOf(groupId, itemId));
        Assert.Null(LiveOf(groupId, itemId, (Keys.EngineModeSelector, double.NaN)));
    }

    // ---------------------------------------------------------------- recorder ground control (Step 7b)

    private const string GndCtl = "A330_CVR_GND_CTL";

    private static FlowDefinition<S> Flow(string id) => IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == id);

    private static ChecklistItem<IniAirbusActionExecutor, S> Line(string groupId, string itemId) =>
        IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == groupId).Items.Single(i => i.Id == itemId);

    /// <summary>
    /// Preflight opens with "Recorder ground control: ON", as the Headwind A330's (the simulator's cockpit preparation
    /// presses RCDR GND CTL first too): the map's GND CTL at its On. Its read is its own input event, so it is an echo
    /// (<see cref="IniAirbusKeys.EchoReads"/>): the step hands an echo already at On to the Captain, its write is said
    /// sent (IniAirbusReadBackTests), and the line, in the Headwind A330's words, is never ticked from the echo.
    /// </summary>
    [Fact]
    public void Recorder_ground_control_is_switched_on_first_in_preflight()
    {
        Assert.Contains(GndCtl, Keys.WriteKeys());
        Assert.Contains(GndCtl, Keys.EchoReads);
        Assert.Equal(1.0, new IniA330Definition().FoPositionValue(GndCtl, "On"));

        var step = Flow("PREFLIGHT").Steps[0];
        Assert.Equal(("PF_GNDCTL", "Recorder ground control: ON", FlowStepActionType.SetSwitch, GndCtl, 1),
            (step.Id, step.Label, step.ActionType, step.EventName, step.TargetValue));
        Assert.Equal(new[] { "PF_GNDCTL" }, step.LinkedChecklistItemIds);
        Assert.Equal("Captain action required: Check recorder ground control ON", step.LeaveAloneText);

        var group = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "PREFLIGHT");
        var line = group.Items[0];
        var headwind = HwA330ChecklistDefinitions.Build().Single(g => g.Id == "PREFLIGHT").Items.Single(i => i.Id == "PF_GNDCTL");
        Assert.Equal(("PF_GNDCTL", headwind.Label), (line.Id, line.Label));
        Assert.Equal(GndCtl, line.StateFieldName);
        var echoOn = new S(Keys);
        echoOn.SetSimConnect(SeededSimConnectCache.With((GndCtl, 1)));
        Assert.True(double.IsNaN(echoOn.GetValue(line.StateFieldName!)), "the line reads its echo as the switch");
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    public void Engine_mode_lines_say_the_same_words_in_any_culture(string culture)
    {
        Assert.Equal("ignition start", TestCulture.Run(culture,
            () => LiveOf("TAXI_CL", "TXC_ENGMODE", (Keys.EngineModeSelector, IniAirbusKeys.ModeIgnStart))));
        Assert.Equal("normal", TestCulture.Run(culture,
            () => LiveOf("APPROACH_CL", "APC_ENGMODE", (Keys.EngineModeSelector, 1.0))));
    }
}

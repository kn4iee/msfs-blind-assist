using System;
using System.Linq;
using System.Threading.Tasks;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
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

    /// <summary>The engine mode selector's positions in the generated map: each read value and its label.</summary>
    private static (double Value, string Label)[] EngineModePositions() =>
        A330ControlMap.Embedded.Controls.Single(c => c.Key == Keys.EngineModeSelector).Positions!.Select(p => (p.Value, p.Label)).ToArray();

    /// <summary>Where the selector is, as each position is said on every A320-family line (AirbusReadbackFormat.EngineMode),
    /// by the map's read value: the A330 selector keeps the family's encoding, 0 Crank, 1 Norm, 2 Ign Start.</summary>
    private static readonly (double Value, string MapLabel, string Said)[] EngineModeWords =
    {
        (0, "Crank", "crank"), (1, "Norm", "normal"), (2, "Ign Start", "ignition start"),
    };

    /// <summary>The FlyByWire A32NX's line of the same group and id, read with its selector at <paramref name="value"/>.</summary>
    private static string? A32nxLiveOf(string groupId, string itemId, double value)
    {
        var s = new MSFSBlindAssist.FirstOfficer.FBWA320.FbwA320StateEvaluator();
        s.SetSimConnect(SeededSimConnectCache.With(("ENGINE_MODE_SELECTOR", value)));
        return MSFSBlindAssist.FirstOfficer.FBWA320.FbwA320ChecklistDefinitions.Build().Single(g => g.Id == groupId).Items
            .Single(i => i.Id == itemId).ReadLiveValue(s);
    }

    /// <summary>
    /// Taxi's and Approach's "Engine mode selector: SET" say where the selector is in the FlyByWire A32NX's words, as its
    /// lines (and the Fenix's and the Headwind A330's) say it: "crank", "normal", "ignition start", never the panel's
    /// "Norm" or "Ign Start" (the owner, 2026-12-03: the First Officer's words are the A32NX's, the panels keep theirs).
    /// The selector's read values are the map's, which keep the A320 family's encoding. An unread selector, or a read
    /// between positions, gives no value, so the line speaks as before.
    /// </summary>
    [Theory]
    [InlineData("TAXI_CL", "TXC_ENGMODE")]
    [InlineData("APPROACH_CL", "APC_ENGMODE")]
    public void Engine_mode_lines_say_the_selector_in_the_a320s_words(string groupId, string itemId)
    {
        Assert.Equal(EngineModeWords.Select(w => (w.Value, w.MapLabel)), EngineModePositions());
        foreach (var (value, _, said) in EngineModeWords)
        {
            Assert.Equal(said, LiveOf(groupId, itemId, (Keys.EngineModeSelector, value)));
            Assert.Equal(A32nxLiveOf(groupId, itemId, value), LiveOf(groupId, itemId, (Keys.EngineModeSelector, value)));
        }
        Assert.Null(LiveOf(groupId, itemId));
        Assert.Null(LiveOf(groupId, itemId, (Keys.EngineModeSelector, double.NaN)));
        Assert.Null(LiveOf(groupId, itemId, (Keys.EngineModeSelector, 7)));
    }

    // ---------------------------------------------------------------- recorder ground control (Step 7b)

    private const string GndCtl = "A330_CVR_GND_CTL";

    private static FlowDefinition<S> Flow(string id) => IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == id);

    private static ChecklistItem<IniAirbusActionExecutor, S> Line(string groupId, string itemId) =>
        IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == groupId).Items.Single(i => i.Id == itemId);

    /// <summary>The steps and lines Preflight has before recorder ground control: the simulator's preliminary cockpit
    /// preparation's APU fire test and crossbleed (IniAirbusProcedureOrderTests), in the flow and its action group.</summary>
    private static readonly string[] BeforeGndCtl = { "PF_FIRE_APU", "PF_XBLEED" };

    /// <summary>
    /// Preflight's cockpit preparation opens with recorder ground control ON, as the Headwind A330's Preflight does
    /// and the simulator's cockpit preparation (which presses RCDR GND CTL first), after the preliminary preparation's APU
    /// fire test and crossbleed: the map's GND CTL at its On, said in the A32NX's words, "Recorder ground control: ON"
    /// (IniAirbusA320ParityTests). Its map read is its own input event, but the A330 reads the switch on INI_GND_CTL
    /// (<see cref="IniAirbusKeys.StateReads"/>, measured 2026-11-30): a normal read-back step, already set over On, its
    /// write read back there (IniAirbusReadBackTests), and its line ticked from it, never from the echo.
    /// </summary>
    [Fact]
    public void Recorder_ground_control_opens_the_cockpit_preparation_in_preflight()
    {
        Assert.Contains(GndCtl, Keys.WriteKeys());
        Assert.DoesNotContain(GndCtl, Keys.EchoReads);
        Assert.Equal(IniAirbusKeys.GndCtlRead, Keys.ReadKeyOf(GndCtl));
        Assert.Equal(1.0, new IniA330Definition().FoPositionValue(GndCtl, "On"));

        var steps = Flow("PREFLIGHT").Steps;
        Assert.Equal(BeforeGndCtl, steps.Take(BeforeGndCtl.Length).Select(s => s.Id));
        var step = steps[BeforeGndCtl.Length];
        Assert.Equal(("PF_GNDCTL", "Recorder ground control: ON", FlowStepActionType.SetSwitch, GndCtl, 1),
            (step.Id, step.Label, step.ActionType, step.EventName, step.TargetValue));
        Assert.Equal(new[] { "PF_GNDCTL" }, step.LinkedChecklistItemIds);
        Assert.Null(step.LeaveAloneWhen);
        var on = new S(Keys);
        on.SetSimConnect(SeededSimConnectCache.With((IniAirbusKeys.GndCtlRead, 1)));
        var echoOn = new S(Keys);
        echoOn.SetSimConnect(SeededSimConnectCache.With((GndCtl, 1), (IniAirbusKeys.GndCtlRead, 0)));
        Assert.True(step.SkipCondition!(on), "a recorder reading On is not already set");
        Assert.False(step.SkipCondition!(echoOn), "the step is already set from the switch's echo");

        var group = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "PREFLIGHT");
        Assert.Equal(BeforeGndCtl, group.Items.Take(BeforeGndCtl.Length).Select(i => i.Id));
        var line = group.Items[BeforeGndCtl.Length];
        Assert.Equal(("PF_GNDCTL", "Recorder ground control: ON"), (line.Id, line.Label));
        Assert.Equal(GndCtl, line.StateFieldName);
        Assert.Equal(1, on.GetValue(line.StateFieldName!));
        Assert.Equal(0, echoOn.GetValue(line.StateFieldName!));
        var echoOnly = new S(Keys);
        echoOnly.SetSimConnect(SeededSimConnectCache.With((GndCtl, 1)));
        Assert.True(double.IsNaN(echoOnly.GetValue(line.StateFieldName!)), "the line reads its echo as the switch");
    }

    // ---------------------------------------------------------------- the FCU managed pushes (Step 7b)

    private static readonly (string Id, string? Key)[] FcuSteps =
    {
        ("BS_FCUSPD", "A330_SPD_PUSH"), ("BS_FCUHDG", "A330_HDG_PUSH"), ("BS_ALT", null), ("BS_FCUALT", "A330_ALT_PUSH"),
    };

    /// <summary>
    /// Before Start pushes the FCU knobs as the Headwind A330 (and the Fenix and the FlyByWire A32NX) do: speed managed,
    /// heading managed, the Captain sets the cleared altitude, then the altitude pushed, one after the other where the
    /// single Captain reminder "Set the FCU: ..." was. Each push is the definition's own FCU knob push (plan 05's press
    /// flag, through the calculator), the panel's own write; ids, order and words are the Headwind A330's, flow and
    /// checklist alike, which are the A32NX's ("FCU speed: managed", IniAirbusA320ParityTests). A push nothing reads back
    /// yet is said sent (IniAirbusReadBackTests).
    /// </summary>
    [Fact]
    public async Task Before_start_pushes_the_fcu_knobs_as_the_headwind_a330()
    {
        var def = new IniA330Definition();
        var headwindSteps = HwA330FlowDefinitions.Build().Single(f => f.Id == "BEFORE_START").Steps;
        var headwindLines = HwA330ChecklistDefinitions.Build().Single(g => g.Id == "BEFORE_START").Items;
        var steps = Flow("BEFORE_START").Steps;
        var lines = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "BEFORE_START").Items;
        Assert.DoesNotContain(steps, s => s.Id == "BS_FCU");
        Assert.DoesNotContain(lines, i => i.Id == "BS_FCU");

        var stepIds = steps.Select(s => s.Id).ToList();
        int first = stepIds.IndexOf("BS_FCUSPD");
        Assert.Equal(FcuSteps.Select(f => f.Id), stepIds.Skip(first).Take(FcuSteps.Length));
        var lineIds = lines.Select(i => i.Id).ToList();
        Assert.Equal(FcuSteps.Select(f => f.Id), lineIds.Skip(lineIds.IndexOf("BS_FCUSPD")).Take(FcuSteps.Length));

        foreach (var (id, key) in FcuSteps)
        {
            var step = steps.Single(s => s.Id == id);
            var line = lines.Single(i => i.Id == id);
            Assert.Equal(headwindSteps.Single(s => s.Id == id).Label, step.Label);
            Assert.Equal(headwindLines.Single(i => i.Id == id).Label, line.Label);
            if (key == null)
            {
                Assert.Equal(FlowStepActionType.CaptainReminder, step.ActionType);
                Assert.Equal(ChecklistItemType.CaptainReminder, line.Type);
                continue;
            }
            Assert.Equal((FlowStepActionType.SetSwitch, key, 1), (step.ActionType, step.EventName, step.TargetValue));
            Assert.Equal(new[] { id }, step.LinkedChecklistItemIds);
            Assert.Equal(ChecklistItemType.Actionable, line.Type);
            var asked = new System.Collections.Generic.List<(string, int)>();
            var exec = new IniAirbusActionExecutor(Keys) { WriteAsked = (k, v) => asked.Add((k, v)) };
            await line.CheckAction!(exec, new S(Keys));
            Assert.Equal(new[] { (key, 1) }, asked);
            Assert.Contains(key, Keys.WriteKeys());
            Assert.True(def.FoWriteRoute(key) is { Calc: true, InputEvent: null, Toggle: false, HoldMs: 0 }, $"{key}: {def.FoWriteRoute(key)}");
        }
    }

    // ---------------------------------------------------------------- the rudder trim reset (Step 7c)

    private const string TrimReset = "A330_RUD_TRIM_RESET";

    /// <summary>
    /// After Start resets the rudder trim, as the Headwind A330, the Fenix and the FlyByWire A32NX do (the simulator's
    /// After Engine Start presses the trim's RESET push-button too): plan 04 added the aircraft's Trim Reset key. The
    /// step comes where the Headwind A330's does, after the ground spoilers, in the A32NX's words, "Rudder trim: RESET"
    /// (IniAirbusA320ParityTests); it presses the key once (its press is the step, as APU START's), and completes its own
    /// line and the After Start Checklist's "Rudder trim: NEUTRAL", as theirs do, so a reset that could not be sent leaves
    /// both unticked. "Rudder trim: NEUTRAL" stays a line the pilot confirms. The route is the panel's own press of a key
    /// with a press value: one set through its input event.
    /// </summary>
    [Fact]
    public async Task The_rudder_trim_is_reset_after_start_as_the_headwind_a330()
    {
        const string words = "Rudder trim: RESET";
        var steps = Flow("AFTER_START").Steps;
        var ids = steps.Select(s => s.Id).ToList();
        Assert.Equal(ids.IndexOf("AS_SPOILERS_ARM") + 1, ids.IndexOf("AS_RUDDERTRIM"));
        var step = steps.Single(s => s.Id == "AS_RUDDERTRIM");
        Assert.Equal((words, FlowStepActionType.SetSwitch, TrimReset, 1),
            (step.Label, step.ActionType, step.EventName, step.TargetValue));
        Assert.Equal(new[] { "AS_RUDDERTRIM", "ASC_RUDDER" }, step.LinkedChecklistItemIds);

        var line = Line("AFTER_START", "AS_RUDDERTRIM");
        Assert.Equal((words, ChecklistItemType.Actionable), (line.Label, line.Type));
        var asked = new System.Collections.Generic.List<(string, int)>();
        await line.CheckAction!(new IniAirbusActionExecutor(Keys) { WriteAsked = (k, v) => asked.Add((k, v)) }, new S(Keys));
        Assert.Equal(new[] { (TrimReset, 1) }, asked);
        Assert.Equal(ChecklistItemType.CaptainReminder, Line("AFTER_START_CL", "ASC_RUDDER").Type);

        Assert.Contains(TrimReset, Keys.WriteKeys());
        var route = new IniA330Definition().FoWriteRoute(TrimReset);
        Assert.True(route is { Calc: false, InputEvent: "AIRLINER_TRIM_RESET", Toggle: false, HoldMs: 0 }, $"route {route}");
    }

    // ---------------------------------------------------------------- the read-backs (FOA-8)

    /// <summary>A read-back group (<c>*_CL</c>, FO-3).</summary>
    private static bool IsReadBack(string groupId) => groupId.EndsWith("_CL", StringComparison.Ordinal);

    /// <summary>
    /// The read-back groups keep the Airbus card's words ([FOA-8]: the A320-family read-backs, the A330's included, follow
    /// the Nov 2021 Airbus normal checklist), whatever words the flows and the state checklists say
    /// (IniAirbusA320ParityTests). Each line says what the Headwind A330's line of the same group and id says (the A330's
    /// read-backs are those lines, id for id).
    /// </summary>
    [Fact]
    public void Read_back_lines_keep_the_Airbus_cards_words()
    {
        var headwind = HwA330ChecklistDefinitions.Build().Where(g => IsReadBack(g.Id))
            .SelectMany(g => g.Items.Select(i => (Key: (g.Id, i.Id), i.Label))).ToDictionary(x => x.Key, x => x.Label);
        var groups = IniAirbusChecklistDefinitions.Build(Keys).Where(g => IsReadBack(g.Id)).ToList();
        Assert.NotEmpty(groups);
        var problems = new System.Collections.Generic.List<string>();
        foreach (var g in groups)
            foreach (var i in g.Items)
            {
                if (!headwind.TryGetValue((g.Id, i.Id), out var words))
                    problems.Add($"{g.Id}.{i.Id} \"{i.Label}\": the Headwind A330 has no such line");
                else if (i.Label != words)
                    problems.Add($"{g.Id}.{i.Id} says \"{i.Label}\", the card's words are \"{words}\"");
            }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    public void Engine_mode_lines_say_the_same_words_in_any_culture(string culture)
    {
        // a read a hair off its position (a comma-decimal culture must not change which position it is)
        foreach (var (value, _, said) in EngineModeWords)
        {
            Assert.Equal(said, TestCulture.Run(culture,
                () => LiveOf("TAXI_CL", "TXC_ENGMODE", (Keys.EngineModeSelector, value + 0.01))));
            Assert.Equal(said, TestCulture.Run(culture,
                () => LiveOf("APPROACH_CL", "APC_ENGMODE", (Keys.EngineModeSelector, value - 0.01))));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using MSFSBlindAssist.FirstOfficer.FBWA320;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.FirstOfficer.Models;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// The iniBuilds A330 First Officer is the FlyByWire A32NX First Officer (the owner's ruling of 2026-12-03): the same
/// steps, in the same order, said in the same words, and on top of that the A330's own controls. This class holds the
/// words. Every flow step and every line of a state checklist (not the <c>*_CL</c> read-backs, which keep the Airbus
/// card's words, FOA-8: IniAirbusParityLinesTests) whose id the A32NX also has says the A32NX's words for that id: a
/// flow step its flow step's (<see cref="FbwA320FlowDefinitions"/>), a line its line's
/// (<see cref="FbwA320ChecklistDefinitions"/>), which are not always the same ("Dome light: bright" in the flow,
/// "Cockpit lights: dome bright" in the checklist).
///
/// Some A330 ids stand for A32NX ids (<see cref="StandsFor"/>): one A330 step where the A32NX has two (the batteries,
/// the engine fire test, the flight directors, the LS), or two where it has one (the wing pumps and the centre pumps).
/// A step or line that keeps other words on purpose is on <see cref="WordsKept"/>, with the words it says and why; one
/// with no A32NX id at all is on <see cref="A330Only"/>, the same way. An entry that stops being one fails, so neither
/// list can rot into a blanket suppression. Nothing the First Officer says names a control by the panels' words any
/// more (<see cref="PanelWords"/>): the panels keep the aircraft's labels, and only what the First Officer says changed.
/// </summary>
public class IniAirbusA320ParityTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    private const string Flow = "flow", Checklist = "checklist";

    /// <summary>The A330 ids that stand for A32NX ids, for flow steps and checklist lines alike (the owner's ruling of
    /// 2026-12-03). An A330 id not listed stands for the A32NX id it shares.</summary>
    internal static readonly IReadOnlyDictionary<string, string[]> StandsFor = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        // the A330's three battery buttons in one step, for the A32NX's two batteries
        ["EPU_BATS"] = new[] { "EPU_BAT1", "EPU_BAT2" },
        ["SC_BATS"] = new[] { "SC_BAT1", "SC_BAT2" },
        // one engine fire test key on the A330 (INI_ENG1_FIRE_TEST and INI_ENG2_FIRE_TEST stayed 0, 2026-11-30)
        ["PF_FIRE_ENG"] = new[] { "PF_FIRE_ENG1", "PF_FIRE_ENG2" },
        ["PF_FDS"] = new[] { "PF_FD1", "PF_FD2" },
        ["AP_LS"] = new[] { "AP_LS1", "AP_LS2" },
        ["SD_LS_OFF"] = new[] { "SD_LS1", "SD_LS2" },
        ["SD_ENGINES_OFF"] = new[] { "SD_ENGINES_STOPPED" },
        // the start waits, on the A330's own started read
        ["ES_ENG1_WAIT"] = new[] { "ES_ENG1_N2" },
        ["ES_ENG2_WAIT"] = new[] { "ES_ENG2_N2" },
        // the wing pumps; the centre pumps (BS_FUELPUMPS, SD_FUELPUMPS_OFF) share the A32NX's id
        ["BS_FUELPUMPS_WING"] = new[] { "BS_FUELPUMPS" },
        ["SD_FUELPUMPS_OFF_WING"] = new[] { "SD_FUELPUMPS_OFF" },
    };

    // The reasons, one line each. "The owner" is the owner's ruling of 2026-12-03 (plan 06's record).
    private const string Batteries =
        "the A330's three battery buttons are AUTO buttons, one step for them all; the A32NX's \"Battery 1: ON\" names a different switch (kept by the owner)";
    private const string StartWarning =
        "the A330's start wait keeps its warning, in the A32NX's words: the First Officer never cuts fuel on a start it cannot judge (the owner)";
    private const string DomeWriteFirst =
        "the step still writes the dome OFF, so its words stay until its write becomes the A32NX's dim; then the two change together";
    private const string AutobrakeWhere =
        "FO-14 names where the control is: the A330's panel location (kept by the owner)";
    private const string TwoForOne = "one A330 step for the A32NX's two, in the owner's words";
    private const string WingAndCentrePumps =
        "the A330 writes its wing pumps and its centre pumps in two steps (the centre pumps' read is their own input event: EchoStep), in the owner's words";
    private const string OnTheGround =
        "on the ground only, read only, Stop: this flow moves real controls (the arm, the flaps), an A330 difference from the Fenix on purpose";
    private const string PowerUpCheckLine =
        "a line for a power-up safety check, which the A32NX's checklist has for the gear lever alone: its flow step's words (the owner)";

    /// <summary>The steps and lines with an A32NX id whose words are not the A32NX's, on purpose: the words each says, and
    /// why. Each must still differ from the A32NX's words for its id.</summary>
    private static readonly Dictionary<(string Kind, string Id), (string Words, string Why)> WordsKept = new()
    {
        [(Flow, "EPU_BATS")] = ("Batteries: AUTO", Batteries),
        [(Checklist, "EPU_BATS")] = ("Batteries: AUTO", Batteries),
        [(Flow, "SC_BATS")] = ("Batteries: OFF", Batteries),
        [(Checklist, "SC_BATS")] = ("Batteries: OFF", Batteries),
        // the A330 has two external power buttons (External A and B)
        [(Flow, "EPU_EXTPWR")] = ("External power A: ON", "the A330 has two external power buttons; this step switches A on (the owner's words)"),
        [(Flow, "PF_FIRE_ENG")] = ("Engine fire test", TwoForOne),
        [(Checklist, "PF_FIRE_ENG")] = ("Engine fire test", TwoForOne),
        [(Flow, "PF_FDS")] = ("Flight directors 1 and 2: ON", TwoForOne),
        [(Flow, "BS_FUELPUMPS_WING")] = ("Fuel pumps: ON", WingAndCentrePumps),
        [(Flow, "BS_FUELPUMPS")] = ("Center tank pumps: ON", WingAndCentrePumps),
        [(Flow, "ES_ENG1_WAIT")] = (
            "Engine 1 starting — waiting for the engine to stabilize. If the start fails, engine 1 master stays ON; Captain, set it OFF.",
            StartWarning),
        [(Flow, "ES_ENG2_WAIT")] = (
            "Engine 2 starting — waiting for the engine to stabilize. If the start fails, engine 2 master stays ON; Captain, set it OFF.",
            StartWarning),
        [(Flow, "AS_DOME")] = ("CTL Toggle: OFF", DomeWriteFirst),
        [(Checklist, "AS_DOME")] = ("CTL Toggle: OFF", DomeWriteFirst),
        [(Flow, "DC_AUTOBRAKE")] = ("Set the landing autobrake — Main Instrument Panel section, Brakes panel", AutobrakeWhere),
        [(Checklist, "DC_AUTOBRAKE")] = ("Set the landing autobrake — Main Instrument Panel section, Brakes panel", AutobrakeWhere),
        [(Flow, "AP_LS")] = ("LS captain and first officer: ON", TwoForOne),
        [(Checklist, "AP_LS")] = ("LS captain and first officer: ON", TwoForOne),
        [(Flow, "SD_FUELPUMPS_OFF_WING")] = ("Fuel pumps: OFF", WingAndCentrePumps),
        [(Flow, "SD_FUELPUMPS_OFF")] = ("Center tank pumps: OFF", WingAndCentrePumps),
        [(Flow, "SD_LS_OFF")] = ("LS captain and first officer: OFF", TwoForOne),
        [(Checklist, "SD_LS_OFF")] = ("LS captain and first officer: OFF", TwoForOne),
    };

    /// <summary>The steps and lines with no A32NX id: the words each says (the owner's), and why it is there.</summary>
    private static readonly Dictionary<(string Kind, string Id), (string Words, string Why)> A330Only = new()
    {
        [(Flow, "ES_ON_GROUND")] = ("On the ground", "the First Officer starts engines on the ground only: an airborne relight is the Captain's"),
        [(Flow, "ES_COVERS")] = ("Engine covers: OFF",
            "with the simulator's engine covers on a start holds N2 at 0 for a minute (measured), so the flow stops first (kept by the owner)"),
        [(Flow, "ES_MODE_NORM")] = ("Engine mode selector: NORM",
            "the selector back to NORM after the last engine, which the A32NX sets in After Start (AS_MODE_NORM); the owner drops it with the A32NX's order, and its words are AS_MODE_NORM's"),
        [(Flow, "AS_ON_GROUND")] = ("On the ground", OnTheGround),
        [(Flow, "AL_ON_GROUND")] = ("On the ground", OnTheGround),
        [(Flow, "AP_BARO")] = ("Set the altimeters to the local QNH when cleared",
            "the Captain's altimeters: the A330 cannot set them yet (IniAirbusFlightPhaseMonitor.AltimeterWritesVerified), where the A32NX's phase monitor does"),
        [(Checklist, "AP_BARO")] = ("Set the altimeters to the local QNH when cleared",
            "the Captain's altimeters: the A330 cannot set them yet (IniAirbusFlightPhaseMonitor.AltimeterWritesVerified), where the A32NX's phase monitor does"),
        [(Flow, "SD_PARKBRAKE_CAPT")] = ("Parking brake: SET",
            "the parking brake is the Captain's on the A330 (its write direction is unverified) (kept by the owner)"),
        [(Checklist, "SD_PARKBRAKE_CAPT")] = ("Parking brake: SET",
            "the parking brake is the Captain's on the A330 (its write direction is unverified) (kept by the owner)"),
        [(Flow, "SD_WING_LT_OFF")] = ("Wing lights: OFF",
            "the simulator's parking procedure switches the wing lights off, where the A32NX has no step (kept by the owner)"),
        [(Checklist, "SD_WING_LT_OFF")] = ("Wing lights: OFF",
            "the simulator's parking procedure switches the wing lights off, where the A32NX has no line (kept by the owner)"),
        [(Checklist, "EPU_CHK_MASTER1")] = ("Engine 1 master: OFF", PowerUpCheckLine),
        [(Checklist, "EPU_CHK_MASTER2")] = ("Engine 2 master: OFF", PowerUpCheckLine),
        [(Checklist, "EPU_CHK_MODE")] = ("Engine mode selector: NORM", PowerUpCheckLine),
        [(Checklist, "EPU_CHK_PARK")] = ("Parking brake: ON", PowerUpCheckLine),
        [(Checklist, "EPU_CHK_WIPERS")] = ("Wipers: OFF", PowerUpCheckLine),
        [(Checklist, "EPU_CHK_WXR")] = ("Weather radar: OFF", PowerUpCheckLine),
        [(Checklist, "PF_FDS")] = ("Flight directors 1 and 2: ON",
            "the A32NX's checklist has no flight director line: its flow step's words (the owner)"),
        [(Checklist, "SD_ENGINES_OFF")] = ("Engines stopped",
            "the A32NX's checklist has no engines-stopped line: its flow step's words (the owner)"),
    };

    // ---------------------------------------------------------------- the two profiles' steps and lines

    private static bool IsReadBack(string groupId) => groupId.EndsWith("_CL", StringComparison.Ordinal);

    /// <summary>Every flow step's or state checklist line's words by id, for one profile and kind.</summary>
    private static Dictionary<string, string> A330Words(string kind) => kind == Flow
        ? IniAirbusFlowDefinitions.Build(Keys).SelectMany(f => f.Steps).ToDictionary(s => s.Id, s => s.Label, StringComparer.Ordinal)
        : IniAirbusChecklistDefinitions.Build(Keys).Where(g => !IsReadBack(g.Id)).SelectMany(g => g.Items)
            .ToDictionary(i => i.Id, i => i.Label, StringComparer.Ordinal);

    private static Dictionary<string, string> A320Words(string kind) => kind == Flow
        ? FbwA320FlowDefinitions.Build().SelectMany(f => f.Steps).ToDictionary(s => s.Id, s => s.Label, StringComparer.Ordinal)
        : FbwA320ChecklistDefinitions.Build().Where(g => !IsReadBack(g.Id)).SelectMany(g => g.Items)
            .ToDictionary(i => i.Id, i => i.Label, StringComparer.Ordinal);

    /// <summary>The A32NX ids of <paramref name="kind"/> an A330 id stands for: those of <see cref="StandsFor"/>, or its own.</summary>
    private static List<string> Counterparts(string id, Dictionary<string, string> a320) =>
        (StandsFor.TryGetValue(id, out var ids) ? ids : new[] { id }).Where(a320.ContainsKey).ToList();

    public static TheoryData<string> Kinds => new() { Flow, Checklist };

    // ---------------------------------------------------------------- the words

    /// <summary>Each flow step and state checklist line says the A32NX's words for its id; one kept on purpose says the
    /// words <see cref="WordsKept"/> gives, and one with no A32NX id the words <see cref="A330Only"/> gives.</summary>
    [Theory]
    [MemberData(nameof(Kinds))]
    public void Each_step_and_line_says_the_a320s_words(string kind)
    {
        var a330 = A330Words(kind);
        var a320 = A320Words(kind);
        var problems = new List<string>();
        foreach (var (id, words) in a330)
        {
            var counterparts = Counterparts(id, a320);
            if (counterparts.Count == 0)
            {
                if (!A330Only.TryGetValue((kind, id), out var only))
                    problems.Add($"{kind} {id} \"{words}\": no A32NX {kind} id, and not in A330Only with its words and why");
                else if (words != only.Words)
                    problems.Add($"{kind} {id} says \"{words}\", its words are \"{only.Words}\"");
                continue;
            }
            if (WordsKept.TryGetValue((kind, id), out var kept))
            {
                if (words != kept.Words) problems.Add($"{kind} {id} says \"{words}\", its kept words are \"{kept.Words}\"");
                continue;
            }
            if (counterparts.Count > 1)
            {
                problems.Add($"{kind} {id} \"{words}\" stands for {string.Join(" and ", counterparts)}: give it its words, and why, in WordsKept");
                continue;
            }
            if (words != a320[counterparts[0]])
                problems.Add($"{kind} {id} says \"{words}\", the A32NX says \"{a320[counterparts[0]]}\"");
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>Every entry of <see cref="WordsKept"/> and <see cref="A330Only"/> has its reason and names a step or line
    /// there is; a kept entry still differs from the A32NX's words (else it is stale), and an A330-only entry still has
    /// no A32NX id. Every <see cref="StandsFor"/> entry names an A330 id and A32NX ids there are.</summary>
    [Fact]
    public void Each_allow_list_entry_is_still_needed()
    {
        var problems = new List<string>();
        foreach (var kind in new[] { Flow, Checklist })
        {
            var a330 = A330Words(kind);
            var a320 = A320Words(kind);
            foreach (var ((k, id), (words, why)) in WordsKept.Where(e => e.Key.Kind == kind))
            {
                if (string.IsNullOrWhiteSpace(why)) problems.Add($"WordsKept {k} {id} has no reason");
                if (!a330.ContainsKey(id)) { problems.Add($"WordsKept {k} {id} names no A330 {k} id: drop it"); continue; }
                var counterparts = Counterparts(id, a320);
                if (counterparts.Count == 0) problems.Add($"WordsKept {k} {id} has no A32NX id: move it to A330Only");
                else if (counterparts.Count == 1 && a320[counterparts[0]] == words)
                    problems.Add($"WordsKept {k} {id} says the A32NX's words now, \"{words}\": drop it");
            }
            foreach (var ((k, id), (_, why)) in A330Only.Where(e => e.Key.Kind == kind))
            {
                if (string.IsNullOrWhiteSpace(why)) problems.Add($"A330Only {k} {id} has no reason");
                if (!a330.ContainsKey(id)) problems.Add($"A330Only {k} {id} names no A330 {k} id: drop it");
                else if (Counterparts(id, a320).Count > 0) problems.Add($"A330Only {k} {id} has an A32NX id: compare it, or move it to WordsKept");
            }
        }
        var a330Ids = A330Words(Flow).Keys.Concat(A330Words(Checklist).Keys).ToHashSet(StringComparer.Ordinal);
        var a320Ids = A320Words(Flow).Keys.Concat(A320Words(Checklist).Keys).ToHashSet(StringComparer.Ordinal);
        foreach (var (id, ids) in StandsFor)
        {
            if (!a330Ids.Contains(id)) problems.Add($"StandsFor {id} names no A330 step or line");
            problems.AddRange(ids.Where(a => !a320Ids.Contains(a)).Select(a => $"StandsFor {id}: {a} is no A32NX step or line"));
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>The checklist lines whose ids the A32NX's checklist lacks say their flow step's words (the owner's
    /// list).</summary>
    [Theory]
    [InlineData("EPU_CHK_MASTER1")]
    [InlineData("EPU_CHK_MASTER2")]
    [InlineData("EPU_CHK_MODE")]
    [InlineData("EPU_CHK_PARK")]
    [InlineData("EPU_CHK_WIPERS")]
    [InlineData("EPU_CHK_WXR")]
    [InlineData("EPU_BATS")]
    [InlineData("PF_FIRE_ENG")]
    [InlineData("PF_FDS")]
    [InlineData("AP_LS")]
    [InlineData("SD_ENGINES_OFF")]
    [InlineData("SD_WING_LT_OFF")]
    [InlineData("SD_LS_OFF")]
    [InlineData("SC_BATS")]
    public void A_line_the_a320s_checklist_lacks_says_its_flow_steps_words(string id)
    {
        Assert.False(A320Words(Checklist).ContainsKey(id), $"the A32NX's checklist has {id}");
        Assert.Equal(A330Words(Flow)[id], A330Words(Checklist)[id]);
    }

    /// <summary>The engine start in the owner's words: each master as the A32NX says it, the wait with its warning, and
    /// the dependency's skip line when the selector did not reach IGN START.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void The_engine_start_says_the_owners_words(int n)
    {
        var steps = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "ENGINE_START").Steps;
        var master = steps.Single(s => s.Id == $"ES_ENG{n}");
        Assert.Equal($"Engine {n} master: ON", master.Label);
        Assert.Equal("ES_MODE", master.RequiresStepId);
        Assert.Equal($"Engine mode selector not at IGN START, so engine {n} master stays off.", master.RequiresStepSkipText);
        Assert.Equal($"Engine {n} starting — waiting for the engine to stabilize. If the start fails, engine {n} master stays ON; "
            + "Captain, set it OFF.", steps.Single(s => s.Id == $"ES_ENG{n}_WAIT").Label);
        Assert.Equal($"Engine {n} master: ON",
            IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "ENGINE_START").Items.Single(i => i.Id == $"ES_ENG{n}").Label);
    }

    /// <summary>The engine shutdown in the same words: each master as the A32NX says it, and the dependency's skip line
    /// when the parking brake did not read set, which names "engine n master" as the start's skip line does.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void The_engine_shutdown_says_the_owners_words(int n)
    {
        var master = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "SHUTDOWN").Steps.Single(s => s.Id == $"SD_ENG{n}_OFF");
        Assert.Equal($"Engine {n} master: OFF", master.Label);
        Assert.Equal("SD_PARKBRAKE", master.RequiresStepId);
        Assert.Equal($"Parking brake not read set, so engine {n} master stays on.", master.RequiresStepSkipText);
    }

    // ---------------------------------------------------------------- every line that names a control

    /// <summary>
    /// The panels' words for the controls the First Officer acts on (the words it said before the owner's ruling, each as
    /// the panel says it, letter case and all): nothing the First Officer says, in a flow or a state checklist, says one of them,
    /// whether a label, a leave-alone line, a dependency's skip line or a Captain reminder's words. Only the words kept
    /// on purpose are left out (<see cref="WordsKept"/>).
    /// </summary>
    internal static readonly string[] PanelWords =
    {
        "Engine Start Selector", "Landing gear lever", "Wiper Selector", "WX System", "WX PWS", "External A", "External B",
        "Annunciator Light", "CTL Toggle", "Dome Lights", "Nav Logo Lights", "Ground CTL", "ADIRS", "Oxygen Crew",
        "APU Fire Test", "Engine Fire Test", "ECAM Door", "ECAM APU", "ECAM Engine", "ECAM STS", "X-Bleed Selector",
        "Pack Flow Selector", "Mode Select", "Strobe Lights", "No Smoking Lights", "TCAS Altitude", "Traffic Selector",
        "Captain and First Officer", "flight plan and PERF", "Fuel pumps engine", "Center L", "Center R", "Seatbelt Lights",
        "Beacon Lights", "knob push", "Master Cutoff", "Trim Reset", "Nose Lights", "TCAS Mode", "T.O. CONFIG", "T.O.",
        "Runway Turn Off Lights", "DISARMED", "Call All", "Engine and wing ice",
    };

    /// <summary>Every line the First Officer says for a flow step or a state checklist line: where, and the words.</summary>
    private static IEnumerable<(string Kind, string Id, string What, string? Text)> SpokenLines()
    {
        foreach (var f in IniAirbusFlowDefinitions.Build(Keys))
            foreach (var s in f.Steps)
            {
                yield return (Flow, s.Id, "label", s.Label);
                yield return (Flow, s.Id, "leave-alone", s.LeaveAloneText);
                yield return (Flow, s.Id, "skip", s.RequiresStepSkipText);
                yield return (Flow, s.Id, "reminder", s.ReminderText);
            }
        foreach (var g in IniAirbusChecklistDefinitions.Build(Keys).Where(g => !IsReadBack(g.Id)))
            foreach (var i in g.Items)
            {
                yield return (Checklist, i.Id, "label", i.Label);
                yield return (Checklist, i.Id, "leave-alone", i.LeaveAloneText);
                yield return (Checklist, i.Id, "reminder", i.ReminderText);
            }
    }

    [Fact]
    public void No_First_Officer_line_says_a_panels_word()
    {
        var said = SpokenLines()
            .Where(l => l.Text != null)
            .Where(l => !(WordsKept.TryGetValue((l.Kind, l.Id), out var kept) && l.Text == kept.Words))
            .SelectMany(l => PanelWords.Where(w => l.Text!.Contains(w, StringComparison.Ordinal))
                .Select(w => $"{l.Kind} {l.Id} {l.What} \"{l.Text}\" says the panel's \"{w}\""))
            .ToList();
        Assert.True(said.Count == 0, string.Join("\n", said));
    }

    /// <summary>The lines beside a step or line that name a control name it in the A32NX's words: the leave-alone lines,
    /// the dependencies' skip lines, the Captain checks of the centre pumps and the reminders. Prose, so each must contain
    /// the words (ignoring case) rather than equal them.</summary>
    [Fact]
    public void Leave_alone_skip_and_reminder_lines_name_their_controls_in_the_a320s_words()
    {
        var flows = IniAirbusFlowDefinitions.Build(Keys);
        var groups = IniAirbusChecklistDefinitions.Build(Keys);
        FlowStep<S> Step(string flow, string id) => flows.Single(f => f.Id == flow).Steps.Single(s => s.Id == id);
        ChecklistItem<IniAirbusActionExecutor, S> Line(string group, string id) =>
            groups.Single(g => g.Id == group).Items.Single(i => i.Id == id);

        var lines = new List<(string Where, string? Text, string[] Words)>
        {
            ("flow EPU_EXTPWR leave-alone", Step("ELECTRICAL_POWER_UP", "EPU_EXTPWR").LeaveAloneText, new[] { "External power A" }),
            ("checklist EPU_EXTPWR leave-alone", Line("ELEC_POWER_UP", "EPU_EXTPWR").LeaveAloneText, new[] { "External power" }),
            ("checklist BS_EXTPWR_OFF leave-alone", Line("BEFORE_START", "BS_EXTPWR_OFF").LeaveAloneText, new[] { "External power" }),
            ("flow BS_FUELPUMPS leave-alone", Step("BEFORE_START", "BS_FUELPUMPS").LeaveAloneText, new[] { "Center tank pumps ON" }),
            ("flow BS_FUELPUMPS skip", Step("BEFORE_START", "BS_FUELPUMPS").RequiresStepSkipText, new[] { "Center tank pumps ON" }),
            ("flow SD_FUELPUMPS_OFF leave-alone", Step("SHUTDOWN", "SD_FUELPUMPS_OFF").LeaveAloneText, new[] { "Center tank pumps OFF" }),
            ("flow SD_FUELPUMPS_OFF skip", Step("SHUTDOWN", "SD_FUELPUMPS_OFF").RequiresStepSkipText, new[] { "Center tank pumps OFF" }),
            ("checklist SD_FUELPUMPS_OFF leave-alone", Line("SHUTDOWN", "SD_FUELPUMPS_OFF").LeaveAloneText, new[] { "Fuel pumps" }),
            ("checklist SC_ADIRS leave-alone", Line("SECURE", "SC_ADIRS").LeaveAloneText, new[] { "IRS" }),
            ("flow TX_AUTOBRAKE leave-alone", Step("TAXI", "TX_AUTOBRAKE").LeaveAloneText, new[] { "Autobrake" }),
            ("checklist TX_AUTOBRAKE leave-alone", Line("TAXI", "TX_AUTOBRAKE").LeaveAloneText, new[] { "Autobrake" }),
            ("flow AS_FLAPS_CAPT", Step("AFTER_START", "AS_FLAPS_CAPT").ReminderText, new[] { "Flaps" }),
            ("flow AP_ENGMODE", Step("APPROACH", "AP_ENGMODE").ReminderText, new[] { "engine mode selector" }),
            ("checklist AP_ENGMODE", Line("APPROACH", "AP_ENGMODE").ReminderText, new[] { "engine mode selector" }),
            ("flow SD_PARKBRAKE_CAPT", Step("SHUTDOWN", "SD_PARKBRAKE_CAPT").ReminderText, new[] { "Parking brake" }),
        };
        foreach (int n in new[] { 1, 2 })
        {
            lines.Add(($"flow ES_ENG{n} skip", Step("ENGINE_START", $"ES_ENG{n}").RequiresStepSkipText,
                new[] { "engine mode selector", $"engine {n} master" }));
            lines.Add(($"checklist ES_ENG{n} leave-alone", Line("ENGINE_START", $"ES_ENG{n}").LeaveAloneText,
                new[] { $"engine {n} master", "engine mode selector" }));
            lines.Add(($"flow SD_ENG{n}_OFF skip", Step("SHUTDOWN", $"SD_ENG{n}_OFF").RequiresStepSkipText,
                new[] { "parking brake", $"engine {n} master" }));
            lines.Add(($"checklist SD_ENG{n}_OFF leave-alone", Line("SHUTDOWN", $"SD_ENG{n}_OFF").LeaveAloneText,
                new[] { $"engine {n} master", "parking brake" }));
        }

        var problems = lines.SelectMany(l => l.Words
                .Where(w => l.Text?.Contains(w, StringComparison.OrdinalIgnoreCase) != true)
                .Select(w => $"{l.Where} \"{l.Text}\" does not say \"{w}\""))
            .ToList();
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    // ---------------------------------------------------------------- the executor's own names

    /// <summary>A written key as the executor names it: an ECAM page pseudo-key is its page's key.</summary>
    private static string ControlKey(string key) =>
        key.StartsWith(IniAirbusActionExecutor.EcamPagePrefix, StringComparison.Ordinal)
            ? Keys.EcamKey(key[IniAirbusActionExecutor.EcamPagePrefix.Length..])
            : key;

    /// <summary>
    /// The executor's result sentences ("... not set", "... sent, not confirmed", "... did not light", the Captain checks)
    /// name each control in the First Officer's own words, the A32NX's, never by its panel row
    /// (<see cref="IniAirbusActionExecutor.OwnNames"/>): every control a flow step, a checklist line, the phase monitor
    /// or the flap schedule writes has its name, and the table names nothing else. The owner's examples, and the words
    /// the read-back tests hear, are pinned.
    /// </summary>
    [Fact]
    public async Task The_executor_names_each_control_it_writes_in_the_a320s_words()
    {
        var names = IniAirbusActionExecutor.OwnNames;
        var written = (await IniAirbusReadBackTests.AllWrites()).Select(w => ControlKey(w.Key)).ToHashSet(StringComparer.Ordinal);
        Assert.NotEmpty(written);
        var problems = written.Order(StringComparer.Ordinal).Where(k => !names.ContainsKey(k))
            .Select(k => $"{k} has no name of the First Officer's own, so its panel row's would be said")
            .Concat(names.Keys.Order(StringComparer.Ordinal).Where(k => !written.Contains(k))
                .Select(k => $"OwnNames names {k}, which the First Officer does not write: drop it"))
            .Concat(names.Where(n => string.IsNullOrWhiteSpace(n.Value)).Select(n => $"{n.Key} has an empty name"))
            .ToList();
        Assert.True(problems.Count == 0, string.Join("\n", problems));

        foreach (var (key, words) in new[]
                 {
                     // the owner's examples (2026-12-03), the centre pumps each by its side
                     ("A330_ENG_FIRE_TEST", "Engine fire test"), ("A330_EXT_B", "External power B"),
                     ("A330_FUEL_CTR_L", "Center tank pump L"), ("A330_FUEL_CTR_R", "Center tank pump R"),
                     // the A32NX's words for its own controls
                     ("A330_ENG1_MASTER", "Engine 1 master"), ("A330_ENG_MODE", "Engine mode selector"), ("A330_IRS2_MODE", "IRS 2"),
                     ("A330_EXT_A", "External power A"), ("A330_APU_FIRE_TEST", "APU fire test"), ("A330_CVR_GND_CTL", "Recorder ground control"),
                     ("A330_XPDR_ALT_RPTG", "Altitude reporting"), ("A330_SEAT_BELTS", "Seatbelt signs"), ("A330_TO_CONFIG", "Takeoff config test"),
                     // A330 controls the A32NX has none of, named the same way
                     ("A330_APU_BAT", "APU battery"), ("A330_FO_WIPER", "First officer wiper"), ("A330_FUEL1L1", "Fuel pump L1"),
                     ("A330_SPD_PUSH", "FCU speed push"),
                 })
            Assert.True(names.TryGetValue(key, out var name) && name == words, $"{key} is named \"{name}\", not \"{words}\"");
    }
}

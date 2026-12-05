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
/// words and the order. Every flow step and every line of a state checklist (not the <c>*_CL</c> read-backs, which keep
/// the Airbus card's words, FOA-8: IniAirbusParityLinesTests) whose id the A32NX also has says the A32NX's words for
/// that id: a flow step its flow step's (<see cref="FbwA320FlowDefinitions"/>), a line its line's
/// (<see cref="FbwA320ChecklistDefinitions"/>), which are not always the same ("Dome light: bright" in the flow,
/// "Cockpit lights: dome bright" in the checklist). The same steps and lines keep the order the A32NX's flow or checklist
/// of the same id gives them, but the one order kept on purpose (<see cref="OrderKept"/>); a line the A32NX's checklist
/// lacks sits where its flow step sits (<see cref="LinesOutOfFlowOrder"/>).
///
/// Some A330 ids stand for A32NX ids (<see cref="StandsFor"/>): one A330 step where the A32NX has two (the batteries,
/// the engine fire test, the flight directors, the LS), or two where it has one (the wing pumps and the centre pumps).
/// A step or line that keeps other words on purpose is on <see cref="WordsKept"/>, with the words it says and why; one
/// with no A32NX id at all is on <see cref="A330Only"/>, the same way, and may sit anywhere in the A32NX's order (beside
/// the A32NX step nearest in purpose). An entry that stops being one fails, so no list can rot into a blanket
/// suppression. Nothing the First Officer says names a control by the panels' words any more (<see cref="PanelWords"/>):
/// the panels keep the aircraft's labels, and only what the First Officer says changed.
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
        // the A330's second external power button (EPU_EXTPWR is the first, and shares the A32NX's id)
        ["EPU_EXTPWR_B"] = new[] { "EPU_EXTPWR" },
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
        [(Flow, "EPU_EXTPWR_B")] = ("External power B: ON",
            "the A330 has two external power buttons; this step switches B on, the simulator's \"EXT B: AUTO\" (the owner's words)"),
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
        // switches the First Officer used to leave in the wrong place (the owner's ruling of 2026-12-03); the source of each is the
        // simulator's A330 checklist
        [(Flow, "AP_TURNOFF")] = ("Runway turn-off lights: ON",
            "the simulator's A330 checklist, 27 Intermediate/Final Approach, \"RWY TURN OFF: ON\"; the A32NX has no step (the owner)"),
        [(Flow, "AP_WING_ANTIICE_OFF")] = ("Wing anti-ice: OFF",
            "the simulator's A330 checklist, 27 Intermediate/Final Approach, \"WING ANTI-ICE: OFF\"; a write, where the A32NX has no step (the owner)"),
        // their checklist lines (the owner's ruling of 2026-12-04): ticking the Approach checklist instead of running the flow
        // left the turn-off lights off on the flight of 2026-12-04
        [(Checklist, "AP_TURNOFF")] = ("Runway turn-off lights: ON",
            "the flow step's line, so ticking the Approach checklist sets it too; the A32NX has no line (the owner, 2026-12-04)"),
        [(Checklist, "AP_WING_ANTIICE_OFF")] = ("Wing anti-ice: OFF",
            "the flow step's line, so ticking the Approach checklist sets it too; the A32NX has no line (the owner, 2026-12-04)"),
        [(Flow, "AL_MODE_NORM")] = ("Engine mode selector: NORM",
            "the simulator's A330 checklist, 33 After Landing Procedure, \"ENG START SELECTOR: NORM\"; the A32NX has no step (the owner)"),
        [(Flow, "SC_STROBE_OFF")] = ("Strobes: OFF",
            "the simulator's A330 checklist, 37 Securing Aircraft, \"EXTERIOR LIGHTS: OFF\"; the A32NX has no step (the owner)"),
        [(Flow, "SC_NAVLOGO_OFF")] = ("Nav and logo lights: OFF",
            "the simulator's A330 checklist, 37 Securing Aircraft, \"EXTERIOR LIGHTS: OFF\"; the A32NX has no step (the owner)"),
        // cockpit setup checks (the owner's ruling of 2026-12-03, plan 06's record); the source of each is the simulator's A330
        // checklist, and the A32NX has no step for any of them
        [(Flow, "PF_LDG_ELEV")] = ("Landing elevation: AUTO",
            "the simulator's A330 checklist, 3 Cockpit Preparation, \"LDG ELEV: AUTO\"; the A32NX has no step (the owner)"),
        [(Flow, "PF_FADEC_GND_PWR")] = ("FADEC ground power: OFF",
            "the simulator's A330 checklist, 2 Preliminary Cockpit Prep, \"ENGINE 1, 2 FADEC GROUND POWER: OFF\"; guarded, so a Captain reminder; the A32NX has no step (the owner)"),
        [(Flow, "PF_TRIM_TANK_MODE")] = ("Trim tank mode: AUTO",
            "the simulator's A330 checklist, 3 Cockpit Preparation, \"TRIM TANK MODE: AUTO\"; the A32NX has no step (the owner)"),
        [(Flow, "PF_TRIM_TANK_FEED")] = ("Trim tank feed: AUTO",
            "the simulator's A330 checklist, 3 Cockpit Preparation, \"TRIM TANK FEED: AUTO\"; guarded and interlocked, so a Captain reminder; the A32NX has no step (the owner)"),
        [(Flow, "PF_ANTISKID")] = ("Anti-skid and nose wheel steering: ON",
            "the simulator's A330 checklist, 3 Cockpit Preparation, \"A/SKID & N/W STEERING SWITCH: ON\"; the A32NX has no step (the owner)"),
        [(Flow, "PF_SWITCHING_PANEL")] = ("Switching panel: NORM",
            "the simulator's A330 checklist, 3 Cockpit Preparation, \"SWITCHING PANEL: NORM\", \"DMC SELECTOR: AUTO\", \"ECAM/ND SELECTOR: NORM\"; the A32NX has no step (the owner)"),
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
    /// no A32NX id. Every <see cref="StandsFor"/> entry names an A330 id and A32NX ids there are. Every entry of
    /// <see cref="OrderKept"/> and <see cref="LinesOutOfFlowOrder"/> has its reason, names entries there are, and is still
    /// out of the A32NX's order or its flow's.</summary>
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

        foreach (var ((kind, owner, first, then), why) in OrderKept)
        {
            if (string.IsNullOrWhiteSpace(why)) problems.Add($"OrderKept {kind} {owner} {first} {then} has no reason");
            if (!A330Order(kind).TryGetValue(owner, out var ids) || !ids.Contains(first) || !ids.Contains(then))
            {
                problems.Add($"OrderKept {kind} {owner}: {first} or {then} is not there: drop it");
                continue;
            }
            var (inversions, _) = OutOfA320Order(kind, owner, ids, A320Order(kind), A320Words(kind));
            if (!inversions.Contains((first, then)))
                problems.Add($"OrderKept {kind} {owner}: {first} before {then} is the A32NX's order now: drop it");
        }

        var flows = IniAirbusFlowDefinitions.Build(Keys);
        var groups = IniAirbusChecklistDefinitions.Build(Keys);
        foreach (var ((groupId, lineId), why) in LinesOutOfFlowOrder)
        {
            if (string.IsNullOrWhiteSpace(why)) problems.Add($"LinesOutOfFlowOrder {groupId}.{lineId} has no reason");
            var group = groups.SingleOrDefault(g => g.Id == groupId && !IsReadBack(g.Id));
            var flow = group == null ? null : RelatedFlow.For(flows, groupId);
            var placed = group == null || flow == null ? new List<(string Id, int Place)>()
                : group.Items.Select(i => (i.Id, Place: FlowPlace(flow, i.Id))).Where(p => p.Place >= 0).ToList();
            int at = placed.FindIndex(p => p.Id == lineId);
            if (at < 0)
            {
                problems.Add($"LinesOutOfFlowOrder {groupId}.{lineId} names no line of a state checklist with a step behind it: drop it");
                continue;
            }
            if (!placed.Take(at).Any(p => p.Place > placed[at].Place) && !placed.Skip(at + 1).Any(p => p.Place < placed[at].Place))
                problems.Add($"LinesOutOfFlowOrder {groupId}.{lineId} sits in {flow!.Id}'s order now: drop it");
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

    // ---------------------------------------------------------------- the order

    /// <summary>
    /// The one order kept against the A32NX's, on purpose: in the A330's flow or state checklist <c>Owner</c>,
    /// <c>First</c> comes before <c>Then</c> where the A32NX has their counterparts the other way round, and why. Each
    /// must still be out of the A32NX's order, else it is stale.
    /// </summary>
    private static readonly Dictionary<(string Kind, string Owner, string First, string Then), string> OrderKept = new()
    {
        // the A32NX switches the beacon off, then waits for its engines to stop (SD_BEACON_OFF, SD_ENGINES_STOPPED)
        [(Flow, "SHUTDOWN", "SD_ENGINES_OFF", "SD_BEACON_OFF")] =
            "the beacon stays on until the engines read stopped, as the beacon line's tick already does (left alone until "
            + "then), so the flow and the tick agree; the wait still comes before the fuel pumps (FO-25) (the owner)",
    };

    /// <summary>
    /// The lines of a state checklist out of their flow's order on purpose (<see cref="Each_state_checklist_keeps_its_flows_order"/>),
    /// and why. Each must still be out of its flow's order, else it is stale.
    /// </summary>
    private static readonly Dictionary<(string Group, string Line), string> LinesOutOfFlowOrder = new()
    {
        [("ELEC_POWER_UP", "EPU_CHK_GEAR")] =
            "the A32NX's power-up checklist lists the gear lever after nav and logo, where its flow checks the lever with the other safety checks (the owner)",
    };

    /// <summary>Each flow's step ids, or each state checklist's line ids, in order, by flow or group id.</summary>
    private static Dictionary<string, List<string>> A330Order(string kind) => kind == Flow
        ? IniAirbusFlowDefinitions.Build(Keys).ToDictionary(f => f.Id, f => f.Steps.Select(s => s.Id).ToList(), StringComparer.Ordinal)
        : IniAirbusChecklistDefinitions.Build(Keys).Where(g => !IsReadBack(g.Id))
            .ToDictionary(g => g.Id, g => g.Items.Select(i => i.Id).ToList(), StringComparer.Ordinal);

    private static Dictionary<string, List<string>> A320Order(string kind) => kind == Flow
        ? FbwA320FlowDefinitions.Build().ToDictionary(f => f.Id, f => f.Steps.Select(s => s.Id).ToList(), StringComparer.Ordinal)
        : FbwA320ChecklistDefinitions.Build().Where(g => !IsReadBack(g.Id))
            .ToDictionary(g => g.Id, g => g.Items.Select(i => i.Id).ToList(), StringComparer.Ordinal);

    /// <summary>
    /// Where the A330's flow or state checklist <paramref name="owner"/> (its entries <paramref name="ids"/>) leaves the
    /// A32NX's order: every pair of entries with A32NX counterparts (<see cref="Counterparts"/>), First before Then on the
    /// A330, of which some counterpart of First comes after some counterpart of Then in the A32NX's flow or checklist of
    /// the same id; and what keeps an entry out of the comparison: no A32NX flow or checklist of that id, a counterpart the
    /// A32NX has in another one, an entry with no A32NX id that is not on <see cref="A330Only"/>.
    /// </summary>
    private static (List<(string First, string Then)> Inversions, List<string> Problems) OutOfA320Order(string kind, string owner,
        IReadOnlyList<string> ids, IReadOnlyDictionary<string, List<string>> a320Order, Dictionary<string, string> a320Words)
    {
        var inversions = new List<(string First, string Then)>();
        var problems = new List<string>();
        if (!a320Order.TryGetValue(owner, out var theirs))
        {
            problems.Add($"{kind} {owner}: the A32NX has no {kind} of that id");
            return (inversions, problems);
        }
        var shared = new List<(string Id, int First, int Last)>();
        foreach (var id in ids)
        {
            var counterparts = Counterparts(id, a320Words);
            if (counterparts.Count == 0)
            {
                if (!A330Only.ContainsKey((kind, id)))
                    problems.Add($"{kind} {owner}.{id}: no A32NX {kind} id, and not in A330Only with its words and why");
                continue;
            }
            var elsewhere = counterparts.Where(c => !theirs.Contains(c)).ToList();
            if (elsewhere.Count > 0)
            {
                problems.AddRange(elsewhere.Select(c => $"{kind} {owner}.{id}: the A32NX has {c} in {a320Order.First(o => o.Value.Contains(c)).Key}"));
                continue;
            }
            var places = counterparts.Select(c => theirs.IndexOf(c)).ToList();
            shared.Add((id, places.Min(), places.Max()));
        }
        for (int i = 0; i < shared.Count; i++)
            for (int j = i + 1; j < shared.Count; j++)
                if (shared[i].Last > shared[j].First) inversions.Add((shared[i].Id, shared[j].Id));
        return (inversions, problems);
    }

    /// <summary>
    /// Each flow's steps, and each state checklist's lines, that the A32NX also has keep the A32NX's order (the owner's
    /// ruling of 2026-12-03): no two come the other way round from their counterparts in the A32NX's flow or checklist of
    /// the same id, but <see cref="OrderKept"/>'s. A step or line with no A32NX id is on <see cref="A330Only"/> with why.
    /// </summary>
    [Theory]
    [MemberData(nameof(Kinds))]
    public void Each_flow_and_checklist_keeps_the_a320s_order(string kind)
    {
        var a320Order = A320Order(kind);
        var a320Words = A320Words(kind);
        var problems = new List<string>();
        foreach (var (owner, ids) in A330Order(kind))
        {
            var (inversions, found) = OutOfA320Order(kind, owner, ids, a320Order, a320Words);
            problems.AddRange(found);
            problems.AddRange(inversions.Where(p => !OrderKept.ContainsKey((kind, owner, p.First, p.Then)))
                .GroupBy(p => p.First, p => p.Then)
                .Select(g => $"{kind} {owner}: {g.Key} comes before {string.Join(", ", g)}, which the A32NX has first"));
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>
    /// Where each A330-only flow step, and the second external power step (which stands for the A32NX's one), sits: the id of
    /// the step it must directly follow in its flow, or null for the first step of the flow. Beside the A32NX step nearest in
    /// purpose, as the owner's ruling of 2026-12-03 says (plan 06's record), never anywhere else.
    /// </summary>
    private static readonly Dictionary<string, string?> FlowAnchors = new(StringComparer.Ordinal)
    {
        ["EPU_EXTPWR_B"] = "EPU_EXTPWR",
        ["AP_TURNOFF"] = "AP_ENGMODE",
        ["AP_WING_ANTIICE_OFF"] = "AP_TURNOFF",
        ["AL_MODE_NORM"] = "AL_NOSE_TAXI",
        ["SC_STROBE_OFF"] = "SC_NOSMOKE",
        ["SC_NAVLOGO_OFF"] = "SC_STROBE_OFF",
        ["PF_LDG_ELEV"] = "PF_PRESSMODE",
        ["PF_FADEC_GND_PWR"] = "PF_EMEREXIT",
        ["PF_TRIM_TANK_MODE"] = "PF_FADEC_GND_PWR",
        ["PF_TRIM_TANK_FEED"] = "PF_TRIM_TANK_MODE",
        ["PF_ANTISKID"] = "PF_TRIM_TANK_FEED",
        ["PF_SWITCHING_PANEL"] = "PF_ANTISKID",
        ["ES_ON_GROUND"] = null,
        ["ES_COVERS"] = "ES_ON_GROUND",
        ["AS_ON_GROUND"] = null,
        ["AL_ON_GROUND"] = null,
        ["AP_BARO"] = "AP_CABIN",
        ["SD_PARKBRAKE_CAPT"] = "SD_ON_GROUND",
        ["SD_WING_LT_OFF"] = "SD_BEACON_OFF",
    };

    [Fact]
    public void Each_a330_only_flow_step_sits_right_after_its_anchor()
    {
        var flows = IniAirbusFlowDefinitions.Build(Keys);
        var problems = new List<string>();
        foreach (var id in A330Only.Keys.Where(e => e.Kind == Flow).Select(e => e.Id).Concat(FlowAnchors.Keys).Distinct())
        {
            var flow = flows.SingleOrDefault(f => f.Steps.Any(s => s.Id == id));
            if (flow == null) { problems.Add($"A330Only {id} is in no flow"); continue; }
            if (!FlowAnchors.TryGetValue(id, out var anchor)) { problems.Add($"A330Only flow step {id} has no anchor in FlowAnchors"); continue; }
            int at = flow.Steps.FindIndex(s => s.Id == id);
            int want = anchor == null ? 0 : flow.Steps.FindIndex(s => s.Id == anchor) + 1;
            if (anchor != null && want == 0) problems.Add($"{id}: anchor {anchor} is not in {flow.Id}");
            else if (at != want)
                problems.Add($"{flow.Id}: {id} is at {at}, it must be {(anchor == null ? "the first step" : $"right after {anchor}")} (at {want})");
        }
        foreach (var id in FlowAnchors.Keys.Where(id => !A330Only.ContainsKey((Flow, id)) && !StandsFor.ContainsKey(id)))
            problems.Add($"FlowAnchors {id} is no A330-only flow step and stands for no A32NX step: drop it");
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>Where a checklist line sits in its flow: the place of the step of the same id, else of the first step
    /// that completes the line; -1 when no step is behind it.</summary>
    private static int FlowPlace(FlowDefinition<S> flow, string lineId)
    {
        int same = flow.Steps.FindIndex(s => s.Id == lineId);
        return same >= 0 ? same : flow.Steps.FindIndex(s => s.LinkedChecklistItemIds.Contains(lineId));
    }

    /// <summary>
    /// Each state checklist lists its lines in the order of the flow steps behind them, as the A32NX's checklists follow
    /// its flows (the owner's ruling of 2026-12-03), so a line the A32NX's checklist lacks (the power-up safety checks,
    /// the flight directors, the engines-stopped wait) sits where its flow step sits; but
    /// <see cref="LinesOutOfFlowOrder"/>'s. Every line has a step behind it (FO-7).
    /// </summary>
    [Fact]
    public void Each_state_checklist_keeps_its_flows_order()
    {
        var flows = IniAirbusFlowDefinitions.Build(Keys);
        var problems = new List<string>();
        foreach (var g in IniAirbusChecklistDefinitions.Build(Keys).Where(g => !IsReadBack(g.Id)))
        {
            var flow = RelatedFlow.For(flows, g.Id);
            if (flow == null) { problems.Add($"{g.Id}: no flow runs it"); continue; }
            (string Id, int Place)? latest = null;
            foreach (var line in g.Items)
            {
                int place = FlowPlace(flow, line.Id);
                if (place < 0) { problems.Add($"{g.Id}.{line.Id}: no step of {flow.Id} behind it (FO-7)"); continue; }
                if (LinesOutOfFlowOrder.ContainsKey((g.Id, line.Id))) continue;
                if (latest is { } l && place < l.Place)
                    problems.Add($"{g.Id}: {line.Id} comes after {l.Id}, where {flow.Id} has its step first");
                else latest = (line.Id, place);
            }
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>
    /// The flows and the checklist groups come in the A32NX's order, and each read-back (<c>*_CL</c>) is the A32NX's line
    /// for line, in its order: the Airbus card's (FOA-8), whose words IniAirbusParityLinesTests pins.
    /// </summary>
    [Fact]
    public void The_flows_the_checklists_and_the_read_backs_come_in_the_a320s_order()
    {
        Assert.Equal(FbwA320FlowDefinitions.Build().Select(f => f.Id), IniAirbusFlowDefinitions.Build(Keys).Select(f => f.Id));
        var theirs = FbwA320ChecklistDefinitions.Build();
        var ours = IniAirbusChecklistDefinitions.Build(Keys);
        Assert.Equal(theirs.Select(g => g.Id), ours.Select(g => g.Id));
        foreach (var g in ours.Where(g => IsReadBack(g.Id)))
            Assert.Equal(theirs.Single(t => t.Id == g.Id).Items.Select(i => i.Id), g.Items.Select(i => i.Id));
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
            ("flow EPU_EXTPWR_B leave-alone", Step("ELECTRICAL_POWER_UP", "EPU_EXTPWR_B").LeaveAloneText, new[] { "External power B" }),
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

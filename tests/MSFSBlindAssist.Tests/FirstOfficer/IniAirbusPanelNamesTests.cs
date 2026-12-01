using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.FirstOfficer.HWA330;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.FirstOfficer.Models;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// The iniBuilds A330 First Officer says a control by its name in the panels (plan 06, Task 5 Step 2), so the two always
/// agree: the panel's row name is the definition's <c>DisplayName</c> for the key (plan 04's map label, or the definition's
/// own control's name), and a position's name is that row's <c>ValueDescriptions</c> entry for the value.
///
/// The rule, for every flow step and every action or state checklist item that acts on or reads panel controls. The
/// read-back groups (<c>*_CL</c>) are out of it as a kind: by [FOA-8] the A320-family read-backs, the A330's included, follow
/// the Nov 2021 Airbus normal checklist, so they keep the card's words (<see cref="Read_back_lines_keep_the_Airbus_cards_words"/>).
/// An item's controls: what it writes
/// (a flow step's switch or switches, a checklist line's action walked as <see cref="IniAirbusReadBackTests.ChecklistWrites"/>
/// walks it), else the controls its read-only check or state reads, through a recording cache (a synthetic field's own
/// inputs). A label is "&lt;name&gt;: &lt;position&gt;", or the name alone for a momentary key, which has no position:
/// <list type="bullet">
/// <item>The name is the control's panel name, compared ignoring case (a checklist's capitals stay).</item>
/// <item>Where the item sets or checks one position, the position word is that position's name, ignoring case; a position
/// name that repeats its control's name ("Flaps up" on the Flaps row) may be said without it ("Flaps: UP"). A check that
/// holds at several positions, or a write whose position comes from the plan ("Flaps: takeoff setting"), names no one
/// position, so its name alone is compared. A trailing
/// qualifier in brackets ("ON (if available)") is not part of the position word.</item>
/// <item>An item acting on several controls uses a collective name from <see cref="Collectives"/>, whose members are
/// exactly its controls (a read-only item never reads a control in <see cref="IniAirbusKeys.EchoReads"/>, so those members
/// are left out of a read's comparison); every member's position word must still agree. Several controls at different
/// positions are said one by one, joined by ", " ("CTL Toggle: ON, Dome Lights: BRIGHT").</item>
/// </list>
///
/// Out of the test, by kind: Captain reminders (flow and checklist: the Captain's to do or confirm, the First Officer acts
/// on nothing); timed waits; guards and waits on the aircraft's state, which read something that is no panel control (on
/// the ground, the engines' AVAIL and N2, the engine covers, the APU's AVAIL light and air intake flap, the gear legs beside
/// the lever, the APU or external power on the buses); and a checklist line ticked by the aircraft's state (the APU
/// available, an engine running) even where its action presses controls to get there.
///
/// An item kept with other words is in <see cref="Exempt"/> with its reason, and an exemption the item no longer needs fails.
/// </summary>
public class IniAirbusPanelNamesTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    private static readonly Lazy<IniA330Definition> Def = new(() => new IniA330Definition());

    /// <summary>Every control the panels show (the panels' rows that act, not their displays).</summary>
    private static readonly Lazy<HashSet<string>> PanelControls = new(() =>
        Def.Value.GetPanelControls().Values.SelectMany(keys => keys).ToHashSet(StringComparer.Ordinal));

    private static string NameOf(string key) => Def.Value.GetVariables()[key].DisplayName;

    private static bool IsMomentary(string key) => Def.Value.GetVariables()[key].RenderAsButton;

    private static IReadOnlyDictionary<double, string> PositionsOf(string key) => Def.Value.GetVariables()[key].ValueDescriptions;

    // ---------------------------------------------------------------- the tables

    /// <summary>
    /// The collective names, each with its members. Each is made from its members' panel names: their shared word made
    /// plural or kept ("Packs 1 and 2" for Pack 1 and Pack 2, "Batteries" for Battery 1, Battery 2 and APU Battery, "Fuel
    /// pumps" for the eight pumps of the Fuel panel), or their distinguishing words joined ("Captain and First Officer FD"
    /// for Captain FD and First Officer FD). "ADIRS" is the three IR mode selectors' own panel's name.
    /// </summary>
    private static readonly (string Name, string[] Members)[] Collectives =
    {
        ("Packs 1 and 2", new[] { "A330_PACK1", "A330_PACK2" }),
        ("Hot air", new[] { "A330_HOT_AIR1", "A330_HOT_AIR2" }),
        ("Batteries", new[] { "A330_BAT1", "A330_BAT2", "A330_APU_BAT" }),
        ("External A and B", new[] { "A330_EXT_A", "A330_EXT_B" }),
        // every pump of the Fuel panel: the checklist lines
        ("Fuel pumps", Keys.FuelPumps.Select(p => p.Key).ToArray()),
        // Fuel Pump Engine 1 L 1 to Fuel Pump Engine 2 R Standby: the flows' readable pumps, written before the centre pair
        ("Fuel pumps engine 1 and 2", Keys.FuelPumps.Select(p => p.Key).Where(k => !Keys.EchoReads.Contains(k)).ToArray()),
        ("Center L and R", new[] { "A330_FUEL_CTR_L", "A330_FUEL_CTR_R" }),
        ("Captain and First Officer Wiper Selector", new[] { "A330_CPT_WIPER", "A330_FO_WIPER" }),
        ("Captain and First Officer FD", new[] { "A330_CPT_FD", "A330_FO_FD" }),
        ("Captain and First Officer LS", new[] { "A330_CPT_LS", "A330_FO_LS" }),
        // Engine 1 Ice, Engine 2 Ice and Wing Ice
        ("Engine and wing ice", new[] { "A330_ENG1_ANTI_ICE", "A330_ENG2_ANTI_ICE", "A330_WING_ANTI_ICE" }),
        ("ADIRS", new[] { "A330_IRS1_MODE", "A330_IRS2_MODE", "A330_IRS3_MODE" }),
    };

    // The reasons, one line each.
    private const string CutSweepWords =
        "FoCutGuardSweepTests finds every profile's engine cut by its label (\"engine n master: off\"): the panel's \"Engine n "
        + "Master Cutoff: OFF\" would drop this cut from the FO-25 sweep unseen; the owner rules (Task 5 Step 3)";
    private const string SharedRadarWords =
        "the radar and predictive windshear check in the words every Airbus profile says (A320FamilyReadbackLinkTests' "
        + "RadarLabel and WxrOnLabel): WX System has no ON; the owner rules (Task 5 Step 3)";
    private const string SharedMemoCheckWords =
        "the memo check in the words every Airbus profile says (A320FamilyReadbackLinkTests.MemoLabel, "
        + "A320FamilyLandingFlowTests.MemoLabel): unlike controls, read together; the owner rules (Task 5 Step 3)";
    private const string OneCabinCall =
        "every Airbus profile makes one cabin call at line-up, found by the word \"cabin\" "
        + "(A320FamilyTaxiAndRunwayEntryFlowTests); the owner rules (Task 5 Step 3)";

    /// <summary>The items kept with other words than the panels', by id (a flow step and its action line share one), each
    /// with why: a wording rule every Airbus profile shares, which only the owner changes.</summary>
    private static readonly Dictionary<string, string> Exempt = new(StringComparer.Ordinal)
    {
        // "Engine n master: OFF", flow and checklist: Electrical Power Up's cold-and-dark check and Shutdown's cut
        ["EPU_CHK_MASTER1"] = CutSweepWords,
        ["EPU_CHK_MASTER2"] = CutSweepWords,
        ["SD_ENG1_OFF"] = CutSweepWords,
        ["SD_ENG2_OFF"] = CutSweepWords,
        // "Advise the cabin crew for takeoff (call all)", flow and checklist
        ["LU_CABIN"] = OneCabinCall,
        // "Spoilers, flaps and seat belts: set for takeoff", "Seat belts and flaps: set for landing"
        ["TX_MEMO_CHECK"] = SharedMemoCheckWords,
        ["LD_MEMO_CHECK"] = SharedMemoCheckWords,
        // "Radar and predictive windshear: ON and AUTO" and "...: OFF", the flows' checks
        ["TX_WXR_PWS_CHECK"] = SharedRadarWords,
        ["AL_WXR_PWS_CHECK"] = SharedRadarWords,
    };

    // ---------------------------------------------------------------- an item's controls

    /// <summary>An item in the test: where it is, its id and label, its controls with the value each is set to or checked
    /// at (null: no one value), and whether they come from its reads.</summary>
    private sealed record Entry(string Where, string Id, string Label, IReadOnlyDictionary<string, double?> Controls, bool FromReads);

    /// <summary>A key as the panels name it: an ECAM page pseudo-key is its page key.</summary>
    private static string Control(string key) =>
        key.StartsWith(IniAirbusActionExecutor.EcamPagePrefix, StringComparison.Ordinal)
            ? Keys.EcamKey(key[IniAirbusActionExecutor.EcamPagePrefix.Length..])
            : key;

    /// <summary>The cache keys reading <paramref name="field"/> looks at.</summary>
    private static IReadOnlyList<string> ReadsOf(string field)
    {
        var cache = RecordingSimConnectCache.With();
        var state = new S(Keys);
        state.SetSimConnect(cache.Manager);
        cache.Clear();
        state.GetValue(field);
        return cache.Reads;
    }

    /// <summary>True when <paramref name="field"/> reads the aircraft's state: anything that is no panel control. The system
    /// display page (a status row) is the ECAM keys' own read, the page a press shows, so a page line is checked by the key
    /// it presses; a control's state read elsewhere (<see cref="IniAirbusKeys.StateReads"/>: recorder ground control's
    /// INI_GND_CTL) is that control's own read, so its line is checked by the control.</summary>
    private static bool ReadsAircraftState(string field) =>
        ReadsOf(field).Any(k => !PanelControls.Value.Contains(k) && k != Keys.EcamPageRead && !Keys.StateReads.Values.Contains(k));

    /// <summary>
    /// A read-only check's controls, with the one position it checks: the position name all of them share at which alone
    /// the check holds (null when it holds at several, or at none it can be shown at). Null when it reads nothing, or the
    /// aircraft's state.
    /// </summary>
    private static IReadOnlyDictionary<string, double?>? ReadControls(string field, Func<double, bool> holds)
    {
        var reads = ReadsOf(field);
        if (reads.Count == 0 || reads.Any(k => !PanelControls.Value.Contains(k))) return null;
        var shared = reads.Select(k => PositionsOf(k).Values.AsEnumerable())
            .Aggregate((a, b) => a.Intersect(b, StringComparer.OrdinalIgnoreCase)).ToList();
        var at = shared.Where(name =>
        {
            var state = new S(Keys);
            state.SetSimConnect(SeededSimConnectCache.With(reads.Select(k => (k, ValueOf(k, name))).ToArray()));
            return holds(state.GetValue(field));
        }).ToList();
        return reads.ToDictionary(k => k, k => at.Count == 1 ? ValueOf(k, at[0]) : (double?)null, StringComparer.Ordinal);
    }

    private static double ValueOf(string key, string position) =>
        PositionsOf(key).First(p => string.Equals(p.Value, position, StringComparison.OrdinalIgnoreCase)).Key;

    private static IReadOnlyDictionary<string, double?> Writes(IEnumerable<(string Key, double Value)> writes)
    {
        var controls = new Dictionary<string, double?>(StringComparer.Ordinal);
        foreach (var (key, value) in writes)
            controls[Control(key)] = controls.TryGetValue(Control(key), out var was) && was != value ? double.NaN : value;
        return controls;
    }

    private static IEnumerable<Entry> FlowEntries(string flowId)
    {
        var flow = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == flowId);
        foreach (var s in flow.Steps)
        {
            string where = $"flow {flowId}";
            switch (s.ActionType)
            {
                // a target from the plan (After Start's take-off flaps) has no one position: its name alone is compared
                case FlowStepActionType.SetSwitch when s.EventName != null && s.TargetValueProvider != null:
                    yield return new Entry(where, s.Id, s.Label,
                        new Dictionary<string, double?>(StringComparer.Ordinal) { [Control(s.EventName)] = null }, false);
                    break;
                case FlowStepActionType.SetSwitch when s.EventName != null:
                    yield return new Entry(where, s.Id, s.Label, Writes(new[] { (s.EventName, (double)(s.TargetValue ?? 1)) }), false);
                    break;
                case FlowStepActionType.SetSwitchMultiple:
                    yield return new Entry(where, s.Id, s.Label, Writes(s.MultiActions.Select(a => (a.EventName, (double)(a.TargetValue ?? 1)))), false);
                    break;
                case FlowStepActionType.WaitForCondition when s.ConditionFieldName != null && s.Condition != null:
                    if (ReadControls(s.ConditionFieldName, s.Condition) is { } read)
                        yield return new Entry(where, s.Id, s.Label, read, true);
                    break;
            }
        }
    }

    /// <summary>Each checklist line's writes, by group and item. Walked once for the class: the APU lines' 3 s dwell runs
    /// inside it.</summary>
    private static readonly Lazy<Task<ILookup<(string Group, string Item), (string Key, double Value)>>> LineWrites = new(async () =>
        (await IniAirbusReadBackTests.ChecklistWrites()).ToLookup(w =>
        {
            var at = w.Source["checklist ".Length..].Split('.');
            return (at[0], at[1]);
        }, w => (w.Key, (double)w.Value)));

    private static async Task<List<Entry>> ChecklistEntries(string groupId)
    {
        var group = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == groupId);
        var lineWrites = await LineWrites.Value;
        var entries = new List<Entry>();
        foreach (var item in group.Items)
        {
            if (item.Type == ChecklistItemType.CaptainReminder) continue;
            if (item.StateFieldName != null && ReadsAircraftState(item.StateFieldName)) continue;
            string where = $"checklist {groupId}";
            var writes = lineWrites[(groupId, item.Id)].ToList();
            if (writes.Count > 0)
                entries.Add(new Entry(where, item.Id, item.Label, Writes(writes), false));
            else if (item.StateFieldName != null && item.StateCondition != null
                     && ReadControls(item.StateFieldName, item.StateCondition) is { } read)
                entries.Add(new Entry(where, item.Id, item.Label, read, true));
        }
        return entries;
    }

    // ---------------------------------------------------------------- the rule

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>The label's parts, each a name and its position word (null: none): one part, or several joined by ", "
    /// when each is "name: position".</summary>
    private static (string Name, string? Position)[] Parts(string label)
    {
        var several = label.Split(", ");
        return several.Length > 1 && several.All(p => p.Contains(": ", StringComparison.Ordinal))
            ? several.Select(Part).ToArray()
            : new[] { Part(label) };

        static (string, string?) Part(string text)
        {
            int colon = text.IndexOf(": ", StringComparison.Ordinal);
            if (colon < 0) return (text, null);
            string position = text[(colon + 2)..];
            int qualifier = position.IndexOf(" (", StringComparison.Ordinal);
            if (qualifier > 0 && position.EndsWith(')')) position = position[..qualifier];
            return (text[..colon], position);
        }
    }

    /// <summary>Whether <paramref name="word"/> says position <paramref name="position"/> of the control named
    /// <paramref name="control"/>: the position's name, or the name less its control's name ("Flaps up" said "UP").</summary>
    private static bool Says(string word, string position, string control) =>
        Same(word, position)
        || (position.StartsWith(control + " ", StringComparison.OrdinalIgnoreCase) && Same(word, position[(control.Length + 1)..]));

    /// <summary>What is wrong with an entry's label against its controls' panel names; empty when nothing is.</summary>
    private static List<string> Problems(Entry e)
    {
        var problems = new List<string>();
        string at = $"{e.Where}.{e.Id} \"{e.Label}\"";
        var controls = e.Controls.Keys.ToHashSet(StringComparer.Ordinal);
        foreach (var key in controls.Where(k => !PanelControls.Value.Contains(k)))
            problems.Add($"{at}: {key} is no panel control");
        if (problems.Count > 0) return problems;

        var named = new HashSet<string>(StringComparer.Ordinal);
        bool unknownName = false;
        foreach (var (name, position) in Parts(e.Label))
        {
            string[] members;
            var single = controls.Where(k => Same(NameOf(k), name)).ToArray();
            if (single.Length == 1) members = single;
            else if (Collectives.FirstOrDefault(c => Same(c.Name, name)) is { Name: not null } collective)
                members = collective.Members.Where(m => !e.FromReads || !Keys.EchoReads.Contains(m)).ToArray();
            else
            {
                problems.Add($"{at}: names \"{name}\", which is no panel name of "
                    + string.Join(", ", controls.Select(k => $"{k} (\"{NameOf(k)}\")")) + " and no collective name of them");
                unknownName = true;
                continue;
            }
            foreach (var m in members)
            {
                named.Add(m);
                if (!controls.Contains(m)) { problems.Add($"{at}: \"{name}\" names {m}, which it does not act on"); continue; }
                if (IsMomentary(m))
                {
                    if (position != null) problems.Add($"{at}: {m} (\"{NameOf(m)}\") is a momentary key, with no position to say");
                    continue;
                }
                if (e.Controls[m] is not double value) continue;   // no one position: the name alone
                if (!PositionsOf(m).TryGetValue(value, out var positionName))
                {
                    problems.Add($"{at}: {m}={value} is no position of the panel's");
                    continue;
                }
                if (position == null || !Says(position, positionName, NameOf(m)))
                    problems.Add($"{at}: says \"{position}\" for {m} (\"{NameOf(m)}\"), whose position is \"{positionName}\"");
            }
        }
        if (!unknownName)
            foreach (var key in controls.Where(k => !named.Contains(k)))
                problems.Add($"{at}: acts on {key} (\"{NameOf(key)}\") without naming it");
        return problems;
    }

    // ---------------------------------------------------------------- the tests

    /// <summary>A read-back group (<c>*_CL</c>, FO-3): the Airbus card's lines, out of the rule by [FOA-8].</summary>
    private static bool IsReadBack(string groupId) => groupId.EndsWith("_CL", StringComparison.Ordinal);

    /// <summary>Every flow, and every checklist group but the read-backs.</summary>
    public static TheoryData<string, string> Lists()
    {
        var data = new TheoryData<string, string>();
        foreach (var f in IniAirbusFlowDefinitions.Build(Keys)) data.Add("flow", f.Id);
        foreach (var g in IniAirbusChecklistDefinitions.Build(Keys).Where(g => !IsReadBack(g.Id))) data.Add("checklist", g.Id);
        return data;
    }

    private static async Task<List<Entry>> EntriesOf(string kind, string id) =>
        kind == "flow" ? FlowEntries(id).ToList() : await ChecklistEntries(id);

    /// <summary>Each flow's steps and each checklist's items say their controls by the panels' names (the class summary),
    /// but for an exempt item, which must still need its exemption.</summary>
    [Theory]
    [MemberData(nameof(Lists))]
    public async Task Each_items_name_is_its_controls_panel_name(string kind, string id)
    {
        var entries = await EntriesOf(kind, id);
        // the floor: every list acts on or reads some panel control, so a list whose items were all left out (a walk that
        // silently stopped finding them) fails here instead of passing with nothing checked
        Assert.True(entries.Count > 0, $"{kind} {id}: no item was checked against the panels' names");
        var problems = new List<string>();
        foreach (var e in entries)
        {
            var wrong = Problems(e);
            if (!Exempt.ContainsKey(e.Id)) problems.AddRange(wrong);
            else if (wrong.Count == 0)
                problems.Add($"{e.Where}.{e.Id} \"{e.Label}\" says the panels' names, so its exemption is stale: drop it");
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>Every exemption has its reason and names an item in the test; every collective is used, its members are
    /// panel controls, and its name is no member's own.</summary>
    [Fact]
    public async Task Each_exemption_and_collective_is_live()
    {
        var entries = new List<Entry>();
        foreach (var row in Lists())
            entries.AddRange(await EntriesOf((string)row[0], (string)row[1]));

        foreach (var (id, why) in Exempt)
        {
            Assert.False(string.IsNullOrWhiteSpace(why), $"{id} has no reason");
            Assert.True(entries.Any(e => e.Id == id), $"the exemption {id} names no item in the test: drop it");
        }
        // the ECAM page lines, which read the system display page (a status row, no panel control), are still checked by
        // the key each presses; recorder ground control's line, which reads INI_GND_CTL, by the switch it sets
        foreach (var (where, id) in new[]
                 {
                     ("checklist PREFLIGHT", "PF_ECAMDOOR"), ("checklist BEFORE_START", "BS_ECAMAPU"),
                     ("checklist ENGINE_START", "ES_ECAMENG"), ("checklist SHUTDOWN", "SD_ECAMDOOR"),
                     ("checklist AFTER_START", "AS_ECAMSTS"), ("checklist PREFLIGHT", "PF_GNDCTL"),
                 })
            Assert.True(entries.Any(e => e.Where == where && e.Id == id), $"{where}.{id} is left out of the test");
        foreach (var (name, members) in Collectives)
        {
            Assert.NotEmpty(members);
            Assert.All(members, m => Assert.Contains(m, PanelControls.Value));
            Assert.DoesNotContain(members, m => Same(NameOf(m), name));
            Assert.True(entries.Any(e => Parts(e.Label).Any(p => Same(p.Name, name))), $"no item says the collective \"{name}\": drop it");
        }
    }

    /// <summary>
    /// The other lines spoken for a step or item that name a control name it by its panel name too: a leave-alone text, a
    /// skip text (a step whose earlier step did not complete), a wait's label and a Captain reminder's. Prose, so each must
    /// contain the name (ignoring case) rather than equal it. Not here: lines that name no panel control (the APU's AVAIL
    /// light, the APU flap, the engines, the ground, the gear legs), reminders naming several controls ("Set IRS 1, 2 and 3
    /// to NAV", "Set engine and wing anti-ice as required"), and the texts a cross-profile test pins: "APU flap to close"
    /// (AirbusSecuringPowerOffTests) and the speed brake leave-alone (AirbusGroundSpoilers.LeaveAloneText, FOA-11).
    /// </summary>
    [Fact]
    public void Leave_alone_skip_wait_and_reminder_lines_name_the_panels_controls()
    {
        var flows = IniAirbusFlowDefinitions.Build(Keys);
        var groups = IniAirbusChecklistDefinitions.Build(Keys);
        FlowStep<S> Step(string flow, string id) => flows.Single(f => f.Id == flow).Steps.Single(s => s.Id == id);
        ChecklistItem<IniAirbusActionExecutor, S> Line(string group, string id) =>
            groups.Single(g => g.Id == group).Items.Single(i => i.Id == id);
        string mode = NameOf(Keys.EngineModeSelector), park = NameOf(IniAirbusKeys.ParkingBrake);
        string autobrake = NameOf(IniAirbusKeys.Autobrake);
        string flaps = NameOf(IniAirbusKeys.Flaps), extA = NameOf(Keys.ExtPower[0]);

        var lines = new List<(string Where, string? Text, string[] Names)>
        {
            ("flow EPU_EXTPWR leave-alone", Step("ELECTRICAL_POWER_UP", "EPU_EXTPWR").LeaveAloneText, new[] { extA }),
            ("checklist EPU_EXTPWR leave-alone", Line("ELEC_POWER_UP", "EPU_EXTPWR").LeaveAloneText, new[] { extA }),
            // its label's collective (both external power buttons)
            ("checklist BS_EXTPWR_OFF leave-alone", Line("BEFORE_START", "BS_EXTPWR_OFF").LeaveAloneText, new[] { "External A and B" }),
            ("flow TX_AUTOBRAKE leave-alone", Step("TAXI", "TX_AUTOBRAKE").LeaveAloneText, new[] { autobrake }),
            ("checklist TX_AUTOBRAKE leave-alone", Line("TAXI", "TX_AUTOBRAKE").LeaveAloneText, new[] { autobrake }),
            ("flow PF_FIRE_APU", Step("PREFLIGHT", "PF_FIRE_APU").Label, new[] { NameOf("A330_APU_FIRE_TEST") }),
            ("checklist PF_FIRE_APU", Line("PREFLIGHT", "PF_FIRE_APU").Label, new[] { NameOf("A330_APU_FIRE_TEST") }),
            ("flow PF_FIRE_ENG", Step("PREFLIGHT", "PF_FIRE_ENG").Label, new[] { NameOf("A330_ENG_FIRE_TEST") }),
            ("checklist PF_FIRE_ENG", Line("PREFLIGHT", "PF_FIRE_ENG").Label, new[] { NameOf("A330_ENG_FIRE_TEST") }),
            ("flow AS_FLAPS_CAPT", Step("AFTER_START", "AS_FLAPS_CAPT").Label, new[] { flaps }),
            ("flow DC_AUTOBRAKE", Step("DESCENT", "DC_AUTOBRAKE").Label, new[] { autobrake }),
            ("checklist DC_AUTOBRAKE", Line("DESCENT", "DC_AUTOBRAKE").Label, new[] { autobrake }),
            ("flow AP_ENGMODE", Step("APPROACH", "AP_ENGMODE").Label, new[] { mode }),
            ("checklist AP_ENGMODE", Line("APPROACH", "AP_ENGMODE").Label, new[] { mode }),
            ("flow SD_PARKBRAKE_CAPT", Step("SHUTDOWN", "SD_PARKBRAKE_CAPT").Label, new[] { park }),
            ("checklist SD_PARKBRAKE_CAPT", Line("SHUTDOWN", "SD_PARKBRAKE_CAPT").Label, new[] { park }),
        };
        foreach (int n in new[] { 1, 2 })
        {
            string master = NameOf(Keys.Master(n));
            lines.Add(($"flow ES_ENG{n} skip", Step("ENGINE_START", $"ES_ENG{n}").RequiresStepSkipText, new[] { mode, master }));
            lines.Add(($"flow ES_ENG{n}_WAIT", Step("ENGINE_START", $"ES_ENG{n}_WAIT").Label, new[] { master }));
            lines.Add(($"checklist ES_ENG{n} leave-alone", Line("ENGINE_START", $"ES_ENG{n}").LeaveAloneText, new[] { master, mode }));
            lines.Add(($"flow SD_ENG{n}_OFF skip", Step("SHUTDOWN", $"SD_ENG{n}_OFF").RequiresStepSkipText, new[] { park, master }));
            lines.Add(($"checklist SD_ENG{n}_OFF leave-alone", Line("SHUTDOWN", $"SD_ENG{n}_OFF").LeaveAloneText, new[] { master, park }));
        }

        var problems = lines.SelectMany(l => l.Names
                .Where(name => l.Text?.Contains(name, StringComparison.OrdinalIgnoreCase) != true)
                .Select(name => $"{l.Where} \"{l.Text}\" does not say \"{name}\""))
            .ToList();
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>
    /// The read-back groups keep the Airbus card's words ([FOA-8]: the A320-family read-backs, the A330's included, follow
    /// the Nov 2021 Airbus normal checklist), so they are out of the panel-names rule. Each line says what the Headwind
    /// A330's line of the same group and id says, as it did before plan 06 Task 5 (the A330's read-backs are those lines,
    /// id for id).
    /// </summary>
    [Fact]
    public void Read_back_lines_keep_the_Airbus_cards_words()
    {
        var headwind = HwA330ChecklistDefinitions.Build().Where(g => IsReadBack(g.Id))
            .SelectMany(g => g.Items.Select(i => (Key: (g.Id, i.Id), i.Label))).ToDictionary(x => x.Key, x => x.Label);
        var groups = IniAirbusChecklistDefinitions.Build(Keys).Where(g => IsReadBack(g.Id)).ToList();
        Assert.NotEmpty(groups);
        var problems = new List<string>();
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
}

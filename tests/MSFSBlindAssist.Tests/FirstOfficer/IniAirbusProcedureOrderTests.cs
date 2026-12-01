using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.FirstOfficer.Models;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// The iniBuilds A330's flows and checklists in the simulator's own procedure order (plan 06, Task 5). The order is
/// the simulator's procedures, each as the app's control keys in the order its items act on them: the fixture
/// <c>A330/Fixtures/p06_procedure_order.json</c>, a byte-for-byte copy of plan 04's order file, so no test reads the
/// generator's folder.
///
/// Each flow and checklist group is mapped to the procedures of its phase (<see cref="FlowMap"/>,
/// <see cref="GroupMap"/>); their lists, joined in that order, are the order its steps or items must keep. A step or
/// item takes part when one of its controls is in that list: the controls it writes, else the controls its own reads
/// look at (a read-only check's condition, a Captain reminder's skip, a line's state and live value), else the control
/// a Captain reminder names (<see cref="ReminderControls"/>). Steps of no control in the list may sit anywhere.
///
/// A control the joined list names more than once (a procedure repeats a switch, or two procedures each act on it):
/// the step takes the occurrence that fits, the first one at or after the place of the step before it, so a later
/// procedure's item counts once the flow has moved past the earlier one (the Taxi flow's T.O CONFIG test comes after
/// the take-off memo's signs, the before-take-off checklist's place, not the taxi-out procedure's). A step none of whose
/// controls has an occurrence there is out of order. An exempt step keeps a constraint the simulator's order would
/// break, with the reason in <see cref="FlowExempt"/> and <see cref="GroupExempt"/>.
/// </summary>
public class IniAirbusProcedureOrderTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    // ---------------------------------------------------------------- the simulator's order (the fixture)

    private static readonly Lazy<IReadOnlyDictionary<string, string[]>> Order = new(() =>
    {
        string path = Path.Combine(ClaudeContextBudgetTests.RepoRoot(), "tests", "MSFSBlindAssist.Tests", "A330", "Fixtures",
            "p06_procedure_order.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var procedures = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var p in doc.RootElement.GetProperty("procedures").EnumerateArray())
            procedures.Add(p.GetProperty("id").GetString()!,
                p.GetProperty("controls").EnumerateArray().Select(c => c.GetString()!).ToArray());
        return procedures;
    });

    /// <summary>The joined control list of the given procedures, in the order given.</summary>
    private static string[] Joined(IEnumerable<string> procedures) => procedures.SelectMany(p => Order.Value[p]).ToArray();

    // ---------------------------------------------------------------- which procedures each flow and group follows

    /// <summary>Each flow and the simulator's procedures for its phase, in flying order.</summary>
    private static readonly (string Flow, string[] Procedures)[] FlowMap =
    {
        // the preliminary and the cockpit preparation, for this flow and Preflight: Electrical Power Up's masters,
        // batteries, external power, dome and standby compass are the preliminary's, its nav and logo lights the cockpit's;
        // Preflight's APU fire test and crossbleed are the preliminary's, the rest the cockpit's
        ("ELECTRICAL_POWER_UP", new[] { "PRELIMPREP", "COCKPITPREP" }),
        ("PREFLIGHT", new[] { "PRELIMPREP", "COCKPITPREP" }),
        // before pushback or start, and the three parts of before engines start
        ("BEFORE_START", new[] { "BEFOREPUSHORSTART", "BEFOREENGSTARTTOLINE", "BEFOREENGINESTART", "BEFOREENGSTARTBLWLINE" }),
        // engines start; refined with after engines start, whose first item is the selector back to NORM, the flow's last
        // step (ENGINESTART names the selector once, for IGN START)
        ("ENGINE_START", new[] { "ENGINESTART", "AFTERENGSTART" }),
        // after engines start
        ("AFTER_START", new[] { "AFTERENGSTART" }),
        // taxi out, then before take-off down to the line (the take-off memo's signs, then T.O CONFIG)
        ("TAXI", new[] { "TAXIOUT", "BEFORETAKEOFFTOLINE" }),
        // runway line-up and before take-off below the line; take-off too, whose nose, runway turn-off and landing lights
        // are the ones this flow switches on for take-off
        ("LINEUP", new[] { "RUNWAYLINEUP", "BEFORETAKEOFFBLWLINE", "TAKEOFF" }),
        // after take-off and the climb's procedures. The flow's packs and turn-off lights are take-off's items, which
        // names each control once: one place for the lights' ON at line-up and their OFF after take-off cannot order the
        // OFF, so take-off stays with Line-up. The climb's controls (the altimeters, the 10,000 ft lights and signs, the
        // ND filters) are the Captain's or the phase monitor's: they order nothing here
        ("AFTER_TAKEOFF", new[] { "AFTERTAKEOFF", "CLIMBTOLINE", "CLIMB", "CLIMBBLWLINE", "FL100CLIMB" }),
        // descent preparation and descent
        ("DESCENT", new[] { "DESCENTPREP", "DESCENT" }),
        // refined with the FL100 descent, where the LS go on as this flow does; the ILS, RNAV and non-precision
        // approaches act only on the autopilot disconnects and the flight directors, which no flow touches
        ("APPROACH", new[] { "FL100DESCENT", "APPROACH", "INITIALAPPROACH", "FINALAPPROACH" }),
        // landing (it names no control)
        ("LANDING", new[] { "LANDING" }),
        // the after-landing procedure
        ("AFTER_LANDING", new[] { "AFTERLANDINGPROC" }),
        // the parking procedure
        ("SHUTDOWN", new[] { "PARKINGPROC" }),
        // the securing-the-aircraft procedure
        ("SECURE", new[] { "SECUREAIRCRAFTPROC" }),
    };

    /// <summary>Each checklist group and the simulator's procedures or checklists it follows: an action group its flow's,
    /// a read-back the simulator's checklist for the same phase.</summary>
    private static readonly (string Group, string[] Procedures)[] GroupMap =
    {
        // the action groups mirror their flows
        ("ELEC_POWER_UP", new[] { "PRELIMPREP", "COCKPITPREP" }),
        ("PREFLIGHT", new[] { "PRELIMPREP", "COCKPITPREP" }),
        ("BEFORE_START", new[] { "BEFOREPUSHORSTART", "BEFOREENGSTARTTOLINE", "BEFOREENGINESTART", "BEFOREENGSTARTBLWLINE" }),
        // the simulator's before-start checklist, down to the line and below it
        ("BEFORE_START_CL", new[] { "BEFOREENGSTARTTOLINE", "BEFOREENGSTARTBLWLINE" }),
        ("ENGINE_START", new[] { "ENGINESTART" }),
        ("AFTER_START", new[] { "AFTERENGSTART" }),
        // the simulator's after-start checklist
        ("AFTER_START_CL", new[] { "AFTERSTARTCHKLIST" }),
        ("TAXI", new[] { "TAXIOUT", "BEFORETAKEOFFTOLINE" }),
        // the simulator's before-take-off checklist down to the line
        ("TAXI_CL", new[] { "BEFORETAKEOFFTOLINE" }),
        ("LINEUP", new[] { "RUNWAYLINEUP", "BEFORETAKEOFFBLWLINE", "TAKEOFF" }),
        // the simulator's before-take-off checklist below the line
        ("LINEUP_CL", new[] { "BEFORETAKEOFFBLWLINE" }),
        ("AFTER_TAKEOFF", new[] { "AFTERTAKEOFF", "CLIMBTOLINE", "CLIMB", "CLIMBBLWLINE", "FL100CLIMB" }),
        ("DESCENT", new[] { "DESCENTPREP", "DESCENT" }),
        ("APPROACH", new[] { "FL100DESCENT", "APPROACH", "INITIALAPPROACH", "FINALAPPROACH" }),
        // the approach procedure: its seat belts and engine mode selector are the approach checklist's lines
        ("APPROACH_CL", new[] { "APPROACH" }),
        ("LANDING", new[] { "LANDING" }),
        ("LANDING_CL", new[] { "LANDING" }),
        ("AFTER_LANDING", new[] { "AFTERLANDINGPROC" }),
        // the simulator's after-landing checklist
        ("AFTER_LANDING_CL", new[] { "AFTERLANDINGCHKLIST" }),
        ("SHUTDOWN", new[] { "PARKINGPROC" }),
        // the simulator's parking checklist
        ("PARKING_CL", new[] { "PARKINGCHKLIST" }),
        ("SECURE", new[] { "SECUREAIRCRAFTPROC" }),
        // the simulator's securing checklist
        ("SECURING_CL", new[] { "SECUREAIRCRAFTCHKLIST" }),
    };

    /// <summary>The checklist groups no simulator procedure or checklist matches, each with why.</summary>
    private static readonly (string Group, string Why)[] UnmappedGroups =
    {
        ("COCKPIT_PREP_CL", "the simulator has no cockpit preparation checklist: its two preparations are procedures, which "
            + "Electrical Power Up and Preflight follow; the read-back stays the Airbus card's lines (FOA-8)"),
    };

    /// <summary>The simulator's procedures no flow or group follows, each with why.</summary>
    private static readonly (string Procedure, string Why)[] UnmappedProcedures =
    {
        ("CRUISE", "no cruise flow: it acts only on the weather radar's tilt"),
        ("ILSAPPROACH", "it acts only on the autopilot disconnects, which no flow touches"),
        ("RNAVAPPROACH", "it acts only on the autopilot disconnects and the flight directors, which no approach flow touches"),
        ("NONPRECSNAPPROACH", "it acts only on the autopilot disconnects and the flight directors, which no approach flow touches"),
        ("GOAROUND", "no go-around flow"),
    };

    // ---------------------------------------------------------------- the controls a step or item acts on

    /// <summary>A Captain reminder that names one control of the simulator's procedures and has no read to show it:
    /// the control it names. The same ids in the flows and their action groups.</summary>
    private static readonly Dictionary<string, string[]> ReminderControls = new(StringComparer.Ordinal)
    {
        // the APU fire test, the Captain's (fire tests are never the First Officer's)
        ["PF_FIRE_APU"] = new[] { "A330_APU_FIRE_TEST" },
        // the engine fire tests, the Captain's
        ["PF_FIRE_ENG"] = new[] { "A330_ENG_FIRE_TEST" },
        // engine and wing anti-ice as required, the Captain's
        ["AS_ANTIICE"] = new[] { "A330_ENG1_ANTI_ICE", "A330_ENG2_ANTI_ICE", "A330_WING_ANTI_ICE" },
        // "Rudder trim: NEUTRAL", which the simulator's after-start checklist names by the trim's reset
        ["ASC_RUDDER"] = new[] { "A330_RUD_TRIM_RESET" },
        // "T.O config: NORMAL", the result of the T.O CONFIG test
        ["TXC_MEMO_TOCFG"] = new[] { "A330_TO_CONFIG" },
        // the engine mode selector as required, the Captain's
        ["AP_ENGMODE"] = new[] { "A330_ENG_MODE" },
    };

    /// <summary>A flow step out of the simulator's order to keep a constraint, with the constraint.</summary>
    private static readonly Dictionary<(string Flow, string Step), string> FlowExempt = new()
    {
        // the start order: engine 2 first, one engine at a time (IniAirbusKeys.StartOrder, the owner's A330 checklist);
        // the simulator's engines start names master 1 before master 2
        [("ENGINE_START", "ES_ENG2")] = "engine 2 starts first (IniAirbusKeys.StartOrder)",
        // FOA-10: APU master OFF, the APU flap waited for, then external power OFF (the flap needs APU or external power to
        // close); the simulator's securing procedure switches external power off before the APU master
        [("SECURE", "SC_EXTPWR_OFF")] = "external power goes after the APU flap closes (FOA-10)",
    };

    /// <summary>A checklist item out of the simulator's order to keep a constraint, with the constraint.</summary>
    private static readonly Dictionary<(string Group, string Item), string> GroupExempt = new()
    {
        // the engine start checklist's interleave: master 2, engine 2 running, master 1, engine 1 running (defect 13)
        [("ENGINE_START", "ES_ENG2")] = "engine 2 starts first (IniAirbusKeys.StartOrder)",
        // FOA-10, as the flow: the tick waits for the APU flap before external power goes
        [("SECURE", "SC_EXTPWR_OFF")] = "external power goes after the APU flap closes (FOA-10)",
    };

    /// <summary>A key as the order names it: an ECAM page pseudo-key is its page key.</summary>
    private static string Control(string key) =>
        key.StartsWith(IniAirbusActionExecutor.EcamPagePrefix, StringComparison.Ordinal)
            ? Keys.EcamKey(key[IniAirbusActionExecutor.EcamPagePrefix.Length..])
            : key;

    /// <summary>The controls the given reads look at, through a recording cache (a synthetic field's own inputs).</summary>
    private static IReadOnlyList<string> ReadsOf(Action<S> read)
    {
        var cache = RecordingSimConnectCache.With();
        var state = new S(Keys);
        state.SetSimConnect(cache.Manager);
        cache.Clear();
        read(state);
        return cache.Reads;
    }

    /// <summary>A flow step's controls: what it writes, else what a reminder names, else what its own reads look at.</summary>
    private static IReadOnlyList<string> StepControls(FlowStep<S> s)
    {
        var writes = s.ActionType switch
        {
            FlowStepActionType.SetSwitch when s.EventName != null => new[] { Control(s.EventName) },
            FlowStepActionType.SetSwitchMultiple => s.MultiActions.Select(a => Control(a.EventName)).ToArray(),
            _ => Array.Empty<string>(),
        };
        if (writes.Length > 0) return writes;
        if (ReminderControls.TryGetValue(s.Id, out var named)) return named;
        return ReadsOf(state =>
        {
            if (s.ConditionFieldName != null) state.GetValue(s.ConditionFieldName);
            s.SkipCondition?.Invoke(state);
        });
    }

    /// <summary>Each checklist line's writes (IniAirbusReadBackTests' walk of every line's action), by group and item.
    /// Walked once for the class: the APU lines' 3 s dwell runs inside it.</summary>
    private static Task<ILookup<(string Group, string Item), string>> LineWrites() => LineWriteWalk.Value;

    private static readonly Lazy<Task<ILookup<(string Group, string Item), string>>> LineWriteWalk = new(async () =>
    {
        var writes = await IniAirbusReadBackTests.ChecklistWrites();
        return writes.ToLookup(w =>
        {
            var at = w.Source["checklist ".Length..].Split('.');
            return (at[0], at[1]);
        }, w => Control(w.Key));
    });

    /// <summary>A checklist item's controls: what its action writes, else what a reminder names, else what its state and
    /// live value read.</summary>
    private static IReadOnlyList<string> ItemControls(string group, ChecklistItem<IniAirbusActionExecutor, S> item,
        ILookup<(string Group, string Item), string> lineWrites)
    {
        var writes = lineWrites[(group, item.Id)].Distinct().ToArray();
        if (writes.Length > 0) return writes;
        if (ReminderControls.TryGetValue(item.Id, out var named)) return named;
        return ReadsOf(state =>
        {
            if (item.StateFieldName != null) state.GetValue(item.StateFieldName);
            item.ReadLiveValue(state);
        });
    }

    /// <summary>
    /// The entries out of the simulator's order. Each entry with a control in <paramref name="order"/> takes the first
    /// occurrence of any of its controls at or after the place of the entry before it; one with none there is out of order,
    /// and the next is held to the same place.
    /// </summary>
    private static List<string> OutOfOrder(string owner, IEnumerable<(string Id, IReadOnlyList<string> Controls)> entries,
        string[] order, Func<string, bool> exempt)
    {
        var problems = new List<string>();
        int place = 0;
        string before = "the start";
        foreach (var (id, controls) in entries)
        {
            var occurrences = Enumerable.Range(0, order.Length).Where(i => controls.Contains(order[i])).ToList();
            if (occurrences.Count == 0 || exempt(id)) continue;
            var fitting = occurrences.Where(i => i >= place).ToList();
            if (fitting.Count == 0)
            {
                problems.Add($"{owner}.{id} ({order[occurrences[0]]}, place {occurrences[0]}) comes after {before} "
                    + $"({order[place]}, place {place}), but the simulator acts on it first");
                continue;
            }
            place = fitting[0];
            before = id;
        }
        return problems;
    }

    // ---------------------------------------------------------------- the order

    public static TheoryData<string> Flows => new(FlowMap.Select(m => m.Flow));

    public static TheoryData<string> Groups => new(GroupMap.Select(m => m.Group));

    /// <summary>Each flow's steps that act on a control of its phase's procedures come in the simulator's order.</summary>
    [Theory]
    [MemberData(nameof(Flows))]
    public void Each_flows_steps_follow_the_simulators_order(string flowId)
    {
        var flow = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == flowId);
        var order = Joined(FlowMap.Single(m => m.Flow == flowId).Procedures);
        var problems = OutOfOrder(flowId, flow.Steps.Select(s => (s.Id, StepControls(s))), order,
            id => FlowExempt.ContainsKey((flowId, id)));
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>The same for each checklist group's items that act on or read a control of its procedures or checklist.</summary>
    [Theory]
    [MemberData(nameof(Groups))]
    public async Task Each_checklists_items_follow_the_simulators_order(string groupId)
    {
        var group = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == groupId);
        var order = Joined(GroupMap.Single(m => m.Group == groupId).Procedures);
        var lineWrites = await LineWrites();
        var problems = OutOfOrder(groupId, group.Items.Select(i => (i.Id, ItemControls(groupId, i, lineWrites))), order,
            id => GroupExempt.ContainsKey((groupId, id)));
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    // ---------------------------------------------------------------- the tables themselves

    /// <summary>The fixture is the order file's shape: the simulator's 37 procedures with an id, each a list of keys
    /// once each, every key one the First Officer can name (a control of the generated map or the definition).</summary>
    [Fact]
    public void The_fixture_is_the_simulators_procedures()
    {
        Assert.Equal(37, Order.Value.Count);
        foreach (var (id, controls) in Order.Value)
        {
            Assert.Equal(controls.Length, controls.Distinct(StringComparer.Ordinal).Count());
            Assert.All(controls, c => Assert.StartsWith("A330_", c));
        }
    }

    /// <summary>Every flow and checklist group is mapped once, or named unmapped with its reason; every procedure is
    /// followed by a flow or group, or named unmapped with its reason; nothing is mapped that does not exist.</summary>
    [Fact]
    public void Every_flow_group_and_procedure_is_mapped_or_has_a_reason()
    {
        var flows = IniAirbusFlowDefinitions.Build(Keys).Select(f => f.Id);
        var groups = IniAirbusChecklistDefinitions.Build(Keys).Select(g => g.Id);
        Assert.Equal(flows.OrderBy(x => x, StringComparer.Ordinal), FlowMap.Select(m => m.Flow).OrderBy(x => x, StringComparer.Ordinal));
        Assert.Equal(groups.OrderBy(x => x, StringComparer.Ordinal),
            GroupMap.Select(m => m.Group).Concat(UnmappedGroups.Select(u => u.Group)).OrderBy(x => x, StringComparer.Ordinal));

        var followed = FlowMap.SelectMany(m => m.Procedures).Concat(GroupMap.SelectMany(m => m.Procedures))
            .ToHashSet(StringComparer.Ordinal);
        Assert.DoesNotContain(followed, p => !Order.Value.ContainsKey(p));
        Assert.Equal(Order.Value.Keys.Where(p => !followed.Contains(p)).OrderBy(x => x, StringComparer.Ordinal),
            UnmappedProcedures.Select(u => u.Procedure).OrderBy(x => x, StringComparer.Ordinal));
        Assert.All(UnmappedGroups.Select(u => u.Why).Concat(UnmappedProcedures.Select(u => u.Why)),
            why => Assert.False(string.IsNullOrWhiteSpace(why)));
    }

    /// <summary>Each exemption and each reminder's control names a step or item that exists and that the table applies
    /// to: an exempt entry has a control in its order, and without its exemption its flow or group is out of order (else
    /// the exemption says nothing); a reminder writes nothing and reads nothing of its own, and its control is one the
    /// simulator's procedures act on.</summary>
    [Fact]
    public async Task Each_exemption_and_reminder_control_is_live()
    {
        var flows = IniAirbusFlowDefinitions.Build(Keys).ToDictionary(f => f.Id);
        var groups = IniAirbusChecklistDefinitions.Build(Keys).ToDictionary(g => g.Id);
        var lineWrites = await LineWrites();
        foreach (var ((flowId, stepId), why) in FlowExempt)
        {
            Assert.False(string.IsNullOrWhiteSpace(why));
            var step = flows[flowId].Steps.Single(s => s.Id == stepId);
            var order = Joined(FlowMap.Single(m => m.Flow == flowId).Procedures);
            Assert.Contains(StepControls(step), order.Contains);
            Assert.NotEmpty(OutOfOrder(flowId, flows[flowId].Steps.Select(s => (s.Id, StepControls(s))), order,
                id => id != stepId && FlowExempt.ContainsKey((flowId, id))));
        }
        foreach (var ((groupId, itemId), why) in GroupExempt)
        {
            Assert.False(string.IsNullOrWhiteSpace(why));
            var item = groups[groupId].Items.Single(i => i.Id == itemId);
            var order = Joined(GroupMap.Single(m => m.Group == groupId).Procedures);
            Assert.Contains(ItemControls(groupId, item, lineWrites), order.Contains);
            Assert.NotEmpty(OutOfOrder(groupId, groups[groupId].Items.Select(i => (i.Id, ItemControls(groupId, i, lineWrites))), order,
                id => id != itemId && GroupExempt.ContainsKey((groupId, id))));
        }

        var everyControl = Order.Value.Values.SelectMany(c => c).ToHashSet(StringComparer.Ordinal);
        foreach (var (id, controls) in ReminderControls)
        {
            Assert.All(controls, c => Assert.Contains(c, everyControl));
            var steps = flows.Values.SelectMany(f => f.Steps).Where(s => s.Id == id).ToList();
            var items = groups.Values.SelectMany(g => g.Items.Select(i => (g.Id, Item: i))).Where(x => x.Item.Id == id).ToList();
            Assert.NotEmpty(steps.Cast<object>().Concat(items.Cast<object>()));
            Assert.All(steps, s =>
            {
                Assert.Equal(FlowStepActionType.CaptainReminder, s.ActionType);
                Assert.Null(s.ConditionFieldName);
                Assert.Null(s.SkipCondition);
            });
            Assert.All(items, x =>
            {
                Assert.Equal(ChecklistItemType.CaptainReminder, x.Item.Type);
                Assert.Null(x.Item.StateFieldName);
                Assert.Null(x.Item.LiveValue);
                Assert.Empty(lineWrites[(x.Id, x.Item.Id)]);
            });
        }
    }
}

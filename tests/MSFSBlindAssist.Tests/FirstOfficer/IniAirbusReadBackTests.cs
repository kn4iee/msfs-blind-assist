using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.FirstOfficer;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.FirstOfficer.Models;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// What the iniBuilds A330 First Officer writes, and what it reads back (plan 06, Task 1). The proof gate: every
/// position the First Officer writes is one plan 04 marks proven in the generated map, or it is on
/// <see cref="AwaitingProof"/> with its reason, so a NEW write to an unproven position fails here. Pure logic on
/// in-memory state: the flows' steps are read as written, and every checklist line's action, the phase monitor's and the
/// automation manager's writes are run against an executor that sends nothing, whose <c>WriteAsked</c> sees each write
/// it is asked for.
/// </summary>
public class IniAirbusReadBackTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    // ---------------------------------------------------------------- the proof gate

    // The reasons, one line each.
    private const string ToggleOwnRead =
        "push-button the aircraft toggles; its read is its own state variable, no indication outside it yet: plan 04 Task 4";
    private const string SelectorOwnRead =
        "selector; its read is its own position variable, no indication outside it yet: plan 04 Task 4";
    private const string EngineMeasured =
        "measured 2026-11-19 on the ground (an engine 2 start reached ENGINE_2_AVAIL); never swept, so the map's proof is to come: plan 04 Task 4";
    private const string IrsMeasured =
        "NAV measured 2026-11-19 by calculator; BA's route in the owner's live run (plan 06 Task 4)";
    private const string OwnInputEvent =
        "read is its own input event (a write the aircraft ignored still reads as done): defect 1 / 4, plan 04 Task 4";
    private const string FcuPush =
        "the definition's own FCU knob push, not in the map: a press flag nothing reads back yet, said sent. Only the speed's managed read is "
        + "registered, and the speed push measured 2026-11-30 on the ground before take-off speeds moved nothing readable (INI_SPEED_MANAGED "
        + "and the FCU's speed dot read 0 before and after): a read with take-off speeds in is still to find";

    /// <summary>
    /// The First Officer's writes to a position the map does not mark proven, today: the record. Each (key, value) is
    /// the READ value the First Officer writes (IniAirbusKeys), with why it is not proven yet. Plan 04 has closed with
    /// these open (a ruling of plan 06's record, "Rulings and deviations (2026-11-30)": they stay the First Officer's, listed, never Captain reminders). A pair is
    /// dropped once the map proves it or the First Officer stops writing it; the gate fails on a stale entry.
    /// </summary>
    internal static readonly (string Key, int Value, string Reason)[] AwaitingProof =
    {
        // engines: the masters (0 Off, 1 On) and the mode selector (1 Norm, 2 IGN START)
        ("A330_ENG1_MASTER", 0, EngineMeasured), ("A330_ENG1_MASTER", 1, EngineMeasured),
        ("A330_ENG2_MASTER", 0, EngineMeasured), ("A330_ENG2_MASTER", 1, EngineMeasured),
        ("A330_ENG_MODE", 1, EngineMeasured), ("A330_ENG_MODE", 2, EngineMeasured),
        // electrical (1 Auto or On, 0 Off)
        ("A330_BAT1", 1, ToggleOwnRead), ("A330_BAT1", 0, ToggleOwnRead),
        ("A330_BAT2", 1, ToggleOwnRead), ("A330_BAT2", 0, ToggleOwnRead),
        ("A330_APU_BAT", 1, ToggleOwnRead), ("A330_APU_BAT", 0, ToggleOwnRead),
        ("A330_EXT_A", 1, ToggleOwnRead), ("A330_EXT_A", 0, ToggleOwnRead),
        ("A330_EXT_B", 1, ToggleOwnRead), ("A330_EXT_B", 0, ToggleOwnRead),
        // APU (1 On, 0 Off)
        ("A330_APU_MASTER", 1, ToggleOwnRead), ("A330_APU_MASTER", 0, ToggleOwnRead),
        ("A330_APU_BLEED", 1, ToggleOwnRead), ("A330_APU_BLEED", 0, ToggleOwnRead),
        // fuel: left pump 1 is proven by its own lamp; the other five wing pumps (1 On, 0 Off) are not
        ("A330_FUEL1L2", 1, ToggleOwnRead), ("A330_FUEL1L2", 0, ToggleOwnRead),
        ("A330_FUEL1LSTBY", 1, ToggleOwnRead), ("A330_FUEL1LSTBY", 0, ToggleOwnRead),
        ("A330_FUEL2R1", 1, ToggleOwnRead), ("A330_FUEL2R1", 0, ToggleOwnRead),
        ("A330_FUEL2R2", 1, ToggleOwnRead), ("A330_FUEL2R2", 0, ToggleOwnRead),
        ("A330_FUEL2RSTBY", 1, ToggleOwnRead), ("A330_FUEL2RSTBY", 0, ToggleOwnRead),
        // the centre pumps (0 On, 1 Off)
        ("A330_FUEL_CTR_L", 0, OwnInputEvent), ("A330_FUEL_CTR_L", 1, OwnInputEvent),
        ("A330_FUEL_CTR_R", 0, OwnInputEvent), ("A330_FUEL_CTR_R", 1, OwnInputEvent),
        // ADIRS (1 Nav, 0 Off)
        ("A330_IRS1_MODE", 1, IrsMeasured), ("A330_IRS1_MODE", 0, IrsMeasured),
        ("A330_IRS2_MODE", 1, IrsMeasured), ("A330_IRS2_MODE", 0, IrsMeasured),
        ("A330_IRS3_MODE", 1, IrsMeasured), ("A330_IRS3_MODE", 0, IrsMeasured),
        // air and oxygen
        ("A330_PACK1", 1, ToggleOwnRead), ("A330_PACK2", 1, ToggleOwnRead),
        ("A330_XBLEED", 1, "selector; Auto is not told apart from Open (Shut at 0 proven 2026-11-29): plan 04 Task 4"),
        ("A330_PACK_FLOW", 1, SelectorOwnRead),
        ("A330_HOT_AIR1", 1, ToggleOwnRead), ("A330_HOT_AIR2", 1, ToggleOwnRead),
        ("A330_PRESS_MODE", 0, ToggleOwnRead),
        ("A330_CREW_OXY", 1, ToggleOwnRead), ("A330_CREW_OXY", 0, ToggleOwnRead),
        // lights and signs
        ("A330_STROBE", 1, "selector; Auto and Off both read LIGHT STROBE 0 on the ground (On at 0 proven 2026-11-29): plan 04 Task 4"),
        ("A330_STROBE", 2, SelectorOwnRead),
        ("A330_BEACON", 1, SelectorOwnRead), ("A330_BEACON", 0, SelectorOwnRead),
        ("A330_WING_LT", 0, SelectorOwnRead),
        ("A330_NAV_LOGO", 1, SelectorOwnRead), ("A330_NAV_LOGO", 2, SelectorOwnRead),
        ("A330_RWY_TURNOFF", 1, SelectorOwnRead), ("A330_RWY_TURNOFF", 0, SelectorOwnRead),
        ("A330_NOSE_LT", 1, "selector; LIGHT TAXI reads 1 at T.O. and at Taxi alike (Off at 2 proven 2026-11-29): plan 04 Task 4"),
        ("A330_NOSE_LT", 0, "selector; LIGHT TAXI reads 1 at T.O. and at Taxi alike (Off at 2 proven 2026-11-29): plan 04 Task 4"),
        ("A330_NO_SMOKING", 1, "selector; the NO SMOKING memo proves only On (0), not Auto or Off: plan 04 Task 4"),
        ("A330_NO_SMOKING", 2, "selector; the NO SMOKING memo proves only On (0), not Auto or Off: plan 04 Task 4"),
        ("A330_EMER_EXIT_LT", 1, SelectorOwnRead), ("A330_EMER_EXIT_LT", 2, SelectorOwnRead),
        ("A330_ANN_LT", 1, SelectorOwnRead), ("A330_ANN_LT", 2, SelectorOwnRead),
        ("A330_STBY_COMPASS_LT", 1, SelectorOwnRead), ("A330_STBY_COMPASS_LT", 0, SelectorOwnRead),
        // the Preflight setup checks (the owner's ruling of 2026-12-03): the trim tank mode push-button (0 Auto) and the selectors
        // (anti-skid 1 On; the switching panel's Norm positions; the map proves FM select's Norm alone). Never listed: a
        // continuous row (landing elevation, and the four lighting scene knobs) has no positions, so no position to prove, and
        // the gate passes its writes
        ("A330_FUEL_TRIM_MODE", 0, ToggleOwnRead),
        ("A330_ANTISKID", 1, SelectorOwnRead),
        ("A330_ATT_HDG", 1, SelectorOwnRead), ("A330_AIR_DATA", 1, SelectorOwnRead), ("A330_AUDIO_SW", 1, SelectorOwnRead),
        ("A330_ECAM_ND_XFR", 1, SelectorOwnRead), ("A330_EFIS_DMC", 0, SelectorOwnRead),
        ("A330_FO_EFIS_DMC", 2, SelectorOwnRead), ("A330_ECAM_DMC", 1, SelectorOwnRead),
        // anti-ice (0 Off)
        ("A330_ENG1_ANTI_ICE", 0, ToggleOwnRead), ("A330_ENG2_ANTI_ICE", 0, ToggleOwnRead), ("A330_WING_ANTI_ICE", 0, ToggleOwnRead),
        // EFIS (1 On, 0 Off)
        ("A330_CPT_FD", 1, ToggleOwnRead), ("A330_FO_FD", 1, ToggleOwnRead),
        ("A330_CPT_LS", 1, ToggleOwnRead), ("A330_CPT_LS", 0, ToggleOwnRead),
        ("A330_FO_LS", 1, ToggleOwnRead), ("A330_FO_LS", 0, ToggleOwnRead),
        // transponder and weather
        ("A330_TCAS_TRAFFIC", 1, SelectorOwnRead),
        ("A330_WX_SYS", 0, "selector; the ND shows WX at 0 and at 2 alike, so which system 0 is stays open (Off at 1 proven 2026-11-29): plan 04 Task 4"),
        // the definition's own controls
        ("A330_SPD_PUSH", 1, FcuPush), ("A330_HDG_PUSH", 1, FcuPush), ("A330_ALT_PUSH", 1, FcuPush),
        ("A330_AUTOBRAKE", 3, "the definition's own control, not in the map: INI_AUTOBRAKE_LEVEL 3 = MAX, its HI press never swept (defect 15)"),
    };

    /// <summary>
    /// The definition's own controls (not in the generated map, so no map position can prove them) whose First Officer
    /// writes were measured in the simulator through the First Officer's own route, the definition's calculator line, and
    /// read back: each (key, value) in the read domain, with the measurement. The gate passes these and still fails any
    /// other write to a control the map does not hold, unless AwaitingProof lists it. Every flap detent is measured (full,
    /// 4, is written only by the flap schedule, which is off: IniAirbusAutoManagerTests).
    /// </summary>
    internal static readonly (string Key, int Value, string Measured)[] MeasuredOwnControls =
    {
        ("A330_SPLR_ARM", 1, "measured 2026-11-30 on the ground (plan 06 Task 4): SPOILERS_ARM_ON set INI_SPOILERS_ARMED to 1 within 2 s"),
        ("A330_SPLR_ARM", 0, "measured 2026-11-30 on the ground (plan 06 Task 4): the definition's SPOILERS_ARM_OFF (a 0 before it on the stack) set INI_SPOILERS_ARMED to 0 within 2 s"),
        ("A330_FLAPS", 1, "measured 2026-11-30 on the ground (plan 06 Task 4): FLAPS_SET moved FLAPS HANDLE INDEX to 1 at once"),
        ("A330_FLAPS", 0, "measured 2026-11-30 on the ground (plan 06 Task 4): FLAPS_SET moved FLAPS HANDLE INDEX back to 0 within 2 s"),
        ("A330_FLAPS", 2, "measured 2026-11-30 on the ground (plan 06 Task 4, evening): FLAPS_SET 8192 moved FLAPS HANDLE INDEX to 2 within 2 s"),
        ("A330_FLAPS", 3, "measured 2026-11-30 on the ground (plan 06 Task 4, evening): FLAPS_SET 12287 moved FLAPS HANDLE INDEX to 3 within 2 s"),
        ("A330_FLAPS", 4, "measured 2026-11-30 on the ground (plan 06 Task 4, evening): FLAPS_SET 16383 moved FLAPS HANDLE INDEX to 4 within 2 s"),
    };

    /// <summary>
    /// The generated map's controls whose First Officer writes plan 06 measured in the simulator through BA's own route,
    /// where the map (plan 04's, generated and never edited by hand: INI-2) does not prove them: each (key, value) in the
    /// read domain, with the measurement. The gate passes these as it passes a position the map proves; every other
    /// unproven write still fails unless AwaitingProof lists it. A momentary key has no position to prove, so the gate
    /// passes its press anyway: it is listed here only when it is in the family the generator never probed (the fire
    /// tests), so the write-key lists can tell a measured key from an unprobed one (IniAirbusFoTests).
    /// </summary>
    internal static readonly (string Key, int Value, string Measured)[] MeasuredMapWrites =
    {
        ("A330_CVR_GND_CTL", 1, "measured 2026-11-30 on the ground (plan 06, the owner's run): set by value through AIRLINER_GND_CTL, "
            + "INI_GND_CTL followed the switch both ways within 2 s, and went 0 to 1 when the First Officer's Preflight step sent On"),
        ("A330_FO_WIPER", 0, "measured 2026-12-01 on the ground, powered (plan 06): AIRLINER_FO_WIPER_SWITCH set to Slow took FO_WIPER_SWITCH 0 to 1 "
            + "and started WIPER_ANIMATION_FO; set to Off took it 1 to 0 and stopped the animation: the map's read follows the switch"),
        ("A330_XPDR_ALT_RPTG", 1, "measured 2026-12-01 on the ground, powered (plan 06): with the transponder On, TRANSPONDER STATE:1 read 4 (ALT); "
            + "AIRLINER_TCAS_ALT set to Off changed no L:var at all and TRANSPONDER STATE stayed 4: the aircraft models nothing but the input's own "
            + "value, which is the state the First Officer reads"),
        // the fire tests: push keys, in the fire family the generator never probed
        ("A330_ENG_FIRE_TEST", 1, "measured 2026-11-30 on the ground (plan 06, the owner's run): AIRLINER_ENGINE_FIRE_TEST's _Push held "
            + "set INI_ENG_FIRE_TEST and INI_MASTER_WARNING_ACTIVE to 1 and showed the ECAM ENG page; its _Release cleared them"),
        ("A330_APU_FIRE_TEST", 1, "measured 2026-11-30 on the ground (plan 06, the owner's run): AIRLINER_APU_AGENT_TEST's _Push held "
            + "set INI_APU_FIRE_TEST, INI_APU_SQUIB and INI_MASTER_WARNING_ACTIVE to 1 and showed the ECAM APU page; its _Release cleared them"),
    };

    /// <summary>Each measured map write is a map control the First Officer writes, listed once with its dated measurement,
    /// at a position of the map's that the map does not prove (once it does, the entry goes), or a momentary key's press.</summary>
    [Fact]
    public async Task The_measured_map_writes_are_map_controls_the_first_officer_writes()
    {
        var map = MapControls();
        var written = (await AllWrites()).Select(w => (ControlKey(w.Key), w.Value)).ToHashSet();
        Assert.Equal(MeasuredMapWrites.Length, MeasuredMapWrites.Select(m => (m.Key, m.Value)).Distinct().Count());
        foreach (var (key, value, measured) in MeasuredMapWrites)
        {
            Assert.True(map.TryGetValue(key, out var c), $"{key} is no map control: list it in MeasuredOwnControls");
            Assert.Contains((key, value), written);
            Assert.Contains("measured 2026-", measured, StringComparison.Ordinal);
            if (c!.Positions is { Count: > 0 } positions)
            {
                var p = positions.FirstOrDefault(p => Math.Abs(p.Value - value) < 0.01);
                Assert.True(p != null, $"{key}={value} is no position of the map's");
                Assert.False(p!.Proven, $"the map proves {key}={value} now: drop it from MeasuredMapWrites");
            }
            else Assert.True(c.Mode == "push", $"{key} has no positions and is no momentary key");
        }
    }

    /// <summary>The measured own-control writes are the definition's own registered controls, each listed once with its
    /// measurement: never a map control (the map's own proof governs those), so a listed pair can never pass a map write.</summary>
    [Fact]
    public void The_measured_own_control_writes_are_the_definitions_own_controls()
    {
        var map = MapControls();
        var vars = new IniA330Definition().GetVariables();
        Assert.Equal(MeasuredOwnControls.Length, MeasuredOwnControls.Select(m => (m.Key, m.Value)).Distinct().Count());
        foreach (var (key, value, measured) in MeasuredOwnControls)
        {
            Assert.False(map.ContainsKey(key), $"{key} is a map control: its proof is the map's");
            Assert.True(vars.ContainsKey(key), $"{key} is not registered");
            Assert.NotNull(new IniA330Definition().FoWriteRoute(key));
            Assert.Contains("measured 2026-", measured, StringComparison.Ordinal);
            Assert.True(vars[key].ValueDescriptions?.ContainsKey(value) == true, $"{key}={value} is no position of its row");
        }
    }

    /// <summary>One write the First Officer makes, and where it comes from.</summary>
    internal sealed record Write(string Key, int Value, string Source);

    /// <summary>The plan settings a target provider is asked over (SimBrief's take-off flaps: none, in range and out).</summary>
    private static readonly int[] PlanSettings = { 0, 1, 2, 3, 4, 5 };

    /// <summary>Every flow step's write, as written (a switch step and each key of a multi-switch step); a step whose target
    /// comes from the plan (After Start's take-off flaps) with every value it can take.</summary>
    internal static IEnumerable<Write> FlowWrites()
    {
        foreach (var f in IniAirbusFlowDefinitions.Build(Keys))
            foreach (var s in f.Steps)
            {
                if (s.ActionType == FlowStepActionType.SetSwitch && s.EventName != null && s.TargetValueProvider is { } provider)
                {
                    foreach (int plan in PlanSettings)
                    {
                        var state = new S(Keys);
                        state.SetTakeoffFlaps(plan);
                        if (provider(state) is int value) yield return new Write(s.EventName, value, $"flow {f.Id}.{s.Id}");
                    }
                }
                else if (s.ActionType == FlowStepActionType.SetSwitch && s.EventName != null)
                    yield return new Write(s.EventName, s.TargetValue ?? 1, $"flow {f.Id}.{s.Id}");
                else if (s.ActionType == FlowStepActionType.SetSwitchMultiple)
                    foreach (var (ev, tv) in s.MultiActions)
                        yield return new Write(ev, tv ?? 1, $"flow {f.Id}.{s.Id}");
            }
    }

    /// <summary>Every checklist line's action, run on an executor with no sim (each write it is asked for is seen,
    /// then fails at once). The state reads the APU flap closed, so Securing's external power line does not wait for
    /// it; everything else reads unread, so the APU lines ask for master and START both.</summary>
    internal static async Task<List<Write>> ChecklistWrites()
    {
        var state = new S(Keys);
        state.SetSimConnect(SeededSimConnectCache.With((IniAirbusKeys.ApuFlap, 0)));
        var runs = new List<Task<List<Write>>>();
        foreach (var g in IniAirbusChecklistDefinitions.Build(Keys))
            foreach (var item in g.Items.Where(i => i.CheckAction != null))
                runs.Add(Run(g.Id, item));
        return (await Task.WhenAll(runs)).SelectMany(w => w).ToList();

        async Task<List<Write>> Run(string groupId, ChecklistItem<IniAirbusActionExecutor, S> item)
        {
            var writes = new List<Write>();
            var exec = new IniAirbusActionExecutor(Keys);
            exec.WriteAsked = (k, v) => { lock (writes) writes.Add(new Write(k, v, $"checklist {groupId}.{item.Id}")); };
            await item.CheckAction!(exec, state);
            lock (writes) return writes.ToList();
        }
    }

    /// <summary>The phase monitor's 10,000 ft writes, both ways (the seat belts it writes are the checklists' own).</summary>
    internal static async Task<List<Write>> PhaseMonitorWrites()
    {
        var writes = new List<Write>();
        var exec = new IniAirbusActionExecutor(Keys);
        exec.SetSimConnect(SeededSimConnectCache.ConnectedWith());
        exec.SetDefinition(new IniA330Definition());
        exec.SetAnnouncer(new GatedSpeechCapture());
        exec.WriteAsked = (k, v) => { lock (writes) writes.Add(new Write(k, v, "phase monitor")); };
        var monitor = new IniAirbusFlightPhaseMonitor(exec, new GatedSpeechCapture());
        monitor.Update(9_000, 0, onGround: false);
        monitor.Update(10_500, 1_500, onGround: false);
        monitor.Update(9_500, -1_500, onGround: false);
        await exec.WaitForDispatchDrainAsync();
        lock (writes) return writes.ToList();
    }

    /// <summary>The automation manager's flap writes over a whole flight (IniAirbusAutoManagerTests.FlightWrites): none
    /// while either of the schedule's gates is false (<see cref="IniAirbusKeys.FlapWriteMeasured"/>,
    /// <see cref="IniAirbusKeys.FlapSpeedsMeasured"/>), so once both are set the lever's positions come through this gate
    /// like every other write.</summary>
    internal static async Task<List<Write>> AutoManagerWrites() =>
        (await IniAirbusAutoManagerTests.FlightWrites(Keys)).Select(w => new Write(w.Key, w.Value, "auto manager")).ToList();

    /// <summary>Every write: the flows', the checklist lines', the phase monitor's and the automation manager's. Walked
    /// once for the class (the APU lines' 3 s dwell runs inside it).</summary>
    internal static Task<List<Write>> AllWrites() => Walk.Value;

    private static readonly Lazy<Task<List<Write>>> Walk = new(async () =>
    {
        var all = FlowWrites().ToList();
        all.AddRange(await ChecklistWrites());
        all.AddRange(await PhaseMonitorWrites());
        all.AddRange(await AutoManagerWrites());
        return all;
    });

    /// <summary>The map control a written key is: an ECAM page pseudo-key is its page's key.</summary>
    private static string ControlKey(string key) =>
        key.StartsWith(IniAirbusActionExecutor.EcamPagePrefix, StringComparison.Ordinal)
            ? Keys.EcamKey(key[IniAirbusActionExecutor.EcamPagePrefix.Length..])
            : key;

    private static Dictionary<string, A330ControlMap.Control> MapControls() =>
        A330ControlMap.Embedded.Controls.Where(c => !string.IsNullOrEmpty(c.Key))
            .GroupBy(c => c.Key).ToDictionary(g => g.Key, g => g.First());

    [Fact]
    public async Task An_fo_write_to_an_unproven_position_fails()
    {
        var map = MapControls();
        var listed = AwaitingProof.ToDictionary(a => (a.Key, a.Value), a => a.Reason);
        Assert.Equal(AwaitingProof.Length, listed.Count);   // each pair once
        Assert.All(AwaitingProof, a => Assert.False(string.IsNullOrWhiteSpace(a.Reason), $"{a.Key}={a.Value} has no reason"));

        var writes = await AllWrites();
        Assert.Contains(writes, w => w.Source.StartsWith("checklist", StringComparison.Ordinal));
        Assert.Contains(writes, w => w.Source == "phase monitor");
        // After Start's take-off flaps, from the plan: every setting it can write, each a measured detent
        Assert.Equal(new[] { 1, 2, 3 }, writes.Where(w => w.Source == "flow AFTER_START.AS_FLAPS").Select(w => w.Value).Order().ToArray());

        var measured = MeasuredOwnControls.Select(m => (m.Key, m.Value)).ToHashSet();
        var measuredMap = MeasuredMapWrites.Select(m => (m.Key, m.Value)).ToHashSet();
        var problems = new List<string>();
        var unproven = new HashSet<(string, int)>();
        foreach (var w in writes)
        {
            string key = ControlKey(w.Key);
            if (!map.TryGetValue(key, out var c))
            {
                // the definition's own control: no map position, so no proof but a measurement of its own (the spoiler arm
                // and the flap lever, MeasuredOwnControls); any other (the autobrake, the FCU pushes) is listed or fails
                if (measured.Contains((key, w.Value))) continue;
                unproven.Add((key, w.Value));
                if (!listed.ContainsKey((key, w.Value))) problems.Add($"{w.Source}: {key}={w.Value} is no map control, so nothing proves it");
                continue;
            }
            // a momentary key (an ECAM page, T.O CONFIG, CALL ALL, APU START) or a continuous row (landing elevation, the four
            // lighting scene knobs) has no position whose name could be wrong
            if (c.Positions is not { Count: > 0 }) continue;
            var p = c.Positions.FirstOrDefault(p => Math.Abs(p.Value - w.Value) < 0.01);
            if (p == null) { problems.Add($"{w.Source}: {key}={w.Value} is no position of the map's"); continue; }
            // proven by the map, or measured by plan 06 where the map is silent (MeasuredMapWrites)
            if (p.Proven || measuredMap.Contains((key, w.Value))) continue;
            unproven.Add((key, w.Value));
            if (!listed.ContainsKey((key, w.Value)))
                problems.Add($"{w.Source}: {key}={w.Value} (\"{p.Label}\") is unproven: get it proven, or list it in AwaitingProof with its reason");
        }
        // the list is the record of today: a pair the map now proves, or that nothing writes, leaves it
        foreach (var (key, value, _) in AwaitingProof)
            if (!unproven.Contains((key, value)))
                problems.Add($"AwaitingProof lists {key}={value}, which the First Officer does not write to an unproven position: drop it");

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems.Distinct()));
    }

    // ---------------------------------------------------------------- a step is done by its proof

    /// <summary>
    /// The controls the First Officer writes whose proof is a variable (the map's <c>proof.read</c>), which the
    /// definition does not register, so no step can read it yet; each step reads the control's own variable. Every
    /// other proof of a written control is a display (an E/WD memo, the ND), a one-off measurement, or a simulator
    /// variable named only in the proof's text (no <c>read</c>): nothing the app can read.
    /// </summary>
    internal static readonly (string Key, string Reason)[] ProofNotReadable =
    {
        ("A330_FUEL1L1", "INI_OUTER_TANK_LEFT_PUMP_ON is not registered in the definition (plan 04's variables); BS_FUELPUMPS and SD_FUELPUMPS_OFF read the pump's own INI_OUTER_TANK_LEFT"),
        ("A330_TCAS_MODE", "INI_TCAS_TARA is not registered in the definition (plan 04's variables); LU_TCAS and LUC_TCAS read the selector's own INI_TCAS_MODE_PEDESTAL"),
    };

    [Fact]
    public async Task A_step_is_done_by_its_proof()
    {
        var map = MapControls();
        var registered = new IniA330Definition().GetVariables().Values
            .Select(v => v.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var written = (await AllWrites()).Select(w => ControlKey(w.Key)).ToHashSet();
        var listed = ProofNotReadable.ToDictionary(p => p.Key, p => p.Reason);

        var problems = new List<string>();
        foreach (var key in written.Order())
        {
            if (!map.TryGetValue(key, out var c) || c.Proof is not { } proof || string.IsNullOrWhiteSpace(proof.Read)) continue;
            string variable = A330ControlMap.ParseReadKind(proof.Read).name;
            if (registered.Contains(variable))
                problems.Add($"{key}'s proof {variable} is registered now: its steps must read it, not the control's own variable (then drop it from ProofNotReadable)");
            else if (!listed.ContainsKey(key))
                problems.Add($"{key}'s proof {variable} is a variable the definition does not register: list it in ProofNotReadable with its reason");
        }
        foreach (var (key, _) in ProofNotReadable)
            if (!written.Contains(key) || map[key].Proof?.Read is not { Length: > 0 })
                problems.Add($"ProofNotReadable lists {key}, which the First Officer does not write or whose proof is no variable: drop it");

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    // ---------------------------------------------------------------- helpers for the steps below

    private static FlowStep<S> FlowStep(string flowId, string stepId) =>
        IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == flowId).Steps.Single(s => s.Id == stepId);

    private static ChecklistItem<IniAirbusActionExecutor, S> Line(string groupId, string itemId) =>
        IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == groupId).Items.Single(i => i.Id == itemId);

    private static S Reading(params (string Key, double Value)[] values)
    {
        var s = new S(Keys);
        s.SetSimConnect(SeededSimConnectCache.With(values));
        return s;
    }

    /// <summary>What a checklist line's action asks the executor to write, in order (no sim: each write then fails).</summary>
    private static async Task<(string Key, int Value)[]> ActionWrites(ChecklistItem<IniAirbusActionExecutor, S> line)
    {
        var writes = new List<(string, int)>();
        var exec = new IniAirbusActionExecutor(Keys) { WriteAsked = (k, v) => { lock (writes) writes.Add((k, v)); } };
        await line.CheckAction!(exec, new S(Keys));
        lock (writes) return writes.ToArray();
    }

    /// <summary>The writes of a flow step, in order.</summary>
    private static (string Key, int Value)[] StepWrites(FlowStep<S> step) =>
        step.ActionType == FlowStepActionType.SetSwitchMultiple
            ? step.MultiActions.Select(a => (a.EventName, a.TargetValue ?? 1)).ToArray()
            : new[] { (step.EventName!, step.TargetValue ?? 1) };

    private static bool Done(ChecklistItem<IniAirbusActionExecutor, S> line, S s) =>
        line.StateCondition!(s.GetValue(line.StateFieldName!));

    // ---------------------------------------------------------------- the dome light (defect 2)

    private const string DomeKey = "A330_DOME";        // CTL TOGGLE: 0 On, 1 Off (both proven 2026-11-29)
    private const string DomeLtsKey = "A330_STORM_LT"; // DOME LTS: 1 Bright, 2 Dim (both proven 2026-11-29)

    /// <summary>Securing's "Dome light: off" aims at the aircraft's own Off (1), never the nameless 2, and a dome at its own Off
    /// reads done: it was pressed to 2, and a tick on a switch that was right stayed open. (After Start's dome goes dim, not off:
    /// <see cref="Dome_light_after_start_is_dim"/>.)</summary>
    [Theory]
    [InlineData("SECURE", "SC_DOME")]
    public async Task Dome_light_off_is_the_aircrafts_own_off(string flowId, string id)
    {
        var step = FlowStep(flowId, id);
        Assert.Equal(new[] { (DomeKey, 1) }, StepWrites(step));
        Assert.True(step.SkipCondition!(Reading((DomeKey, 1))), "a dome at its own Off is not already set");
        Assert.False(step.SkipCondition!(Reading((DomeKey, 0))));
        Assert.False(step.SkipCondition!(Reading((DomeKey, 2))));

        var line = Line(flowId, id);
        Assert.True(Done(line, Reading((DomeKey, 1))), "a dome at its own Off does not tick the line");
        Assert.False(Done(line, Reading((DomeKey, 0))));
        Assert.False(Done(line, Reading((DomeKey, 2))));
        Assert.Equal(new[] { (DomeKey, 1) }, await ActionWrites(line));
    }

    /// <summary>After Start's dome light goes dim, not off (the A32NX's AS_DOME): the dome on (CTL TOGGLE 0) and DOME LTS at Dim (2).</summary>
    [Fact]
    public async Task Dome_light_after_start_is_dim()
    {
        var expected = new[] { (DomeKey, 0), (DomeLtsKey, 2) };

        var step = FlowStep("AFTER_START", "AS_DOME");
        Assert.Equal("Dome light: dim", step.Label);
        Assert.Equal(expected, StepWrites(step));
        Assert.True(step.SkipCondition!(Reading((DomeKey, 0), (DomeLtsKey, 2))));
        Assert.False(step.SkipCondition!(Reading((DomeKey, 0), (DomeLtsKey, 1))), "a bright dome is not dim");
        Assert.False(step.SkipCondition!(Reading((DomeKey, 1), (DomeLtsKey, 2))), "a dome that is off is not dim");
        Assert.False(step.SkipCondition!(Reading((DomeKey, 0))), "an unread DOME LTS is not dim");

        var line = Line("AFTER_START", "AS_DOME");
        Assert.Equal("Cockpit lights: dome dim", line.Label);
        Assert.True(Done(line, Reading((DomeKey, 0), (DomeLtsKey, 2))));
        Assert.False(Done(line, Reading((DomeKey, 0), (DomeLtsKey, 1))));
        Assert.False(Done(line, Reading((DomeKey, 1), (DomeLtsKey, 2))));
        Assert.Equal(expected, await ActionWrites(line));
    }

    /// <summary>"Dome light: bright" switches the dome on (CTL TOGGLE 0) AND sets DOME LTS to Bright (1): the dome's brightness is
    /// DOME LTS's, which the First Officer never wrote, so BRIGHT lit it at whatever DOME LTS was.</summary>
    [Theory]
    [InlineData("ELECTRICAL_POWER_UP", "ELEC_POWER_UP", "EPU_DOME")]
    [InlineData("SHUTDOWN", "SHUTDOWN", "SD_DOME")]
    public async Task Dome_light_bright_sets_dome_lts_bright(string flowId, string groupId, string id)
    {
        Assert.Contains(DomeLtsKey, Keys.WriteKeys());
        var expected = new[] { (DomeKey, 0), (DomeLtsKey, 1) };

        var step = FlowStep(flowId, id);
        Assert.Equal(expected, StepWrites(step));
        Assert.True(step.SkipCondition!(Reading((DomeKey, 0), (DomeLtsKey, 1))));
        Assert.False(step.SkipCondition!(Reading((DomeKey, 0), (DomeLtsKey, 2))), "a dim dome is not BRIGHT");
        Assert.False(step.SkipCondition!(Reading((DomeKey, 1), (DomeLtsKey, 1))), "a dome that is off is not BRIGHT");
        Assert.False(step.SkipCondition!(Reading((DomeKey, 0))), "an unread DOME LTS is not BRIGHT");

        var line = Line(groupId, id);
        Assert.True(Done(line, Reading((DomeKey, 0), (DomeLtsKey, 1))));
        Assert.False(Done(line, Reading((DomeKey, 0), (DomeLtsKey, 2))));
        Assert.False(Done(line, Reading((DomeKey, 1), (DomeLtsKey, 1))));
        Assert.Equal(expected, await ActionWrites(line));
    }

    // ---------------------------------------------------------------- writes through the panel, with no sim

    // The input events the aircraft has (SimConnect's enumeration), seeded the way SeededSimConnectCache seeds the
    // variable cache: a direct field access, never reflection.
    [System.Runtime.CompilerServices.UnsafeAccessor(System.Runtime.CompilerServices.UnsafeAccessorKind.Field, Name = "inputEventHashes")]
    private static extern ref Dictionary<string, ulong> InputEvents(MSFSBlindAssist.SimConnect.SimConnectManager manager);

    /// <summary>An executor that writes through a definition on <paramref name="map"/> whose panel sends go to
    /// <paramref name="io"/> (A330PanelSetTests' fake), over a manager that reads as connected, has
    /// <paramref name="events"/> and holds <paramref name="cached"/> (the executor's own reads); the panel plans from
    /// the fake's cache, seeded the same. The aircraft follows every send (<see cref="Aircraft"/>), once the executor's
    /// read-back has waited for it.</summary>
    private static (IniAirbusActionExecutor Exec, S State, GatedSpeechCapture Speech, Aircraft Aircraft) Rig(
        A330PanelSetTests.FakeIo io, A330ControlMap map, string[] events, params (string Key, double Value)[] cached)
    {
        var sc = SeededSimConnectCache.ConnectedWith(cached);
        foreach (var (e, i) in events.Select((e, i) => (e, i))) InputEvents(sc)[e] = (ulong)(i + 1);
        foreach (var (k, v) in cached) io.Cache[k] = v;
        var speech = new GatedSpeechCapture();
        var exec = new IniAirbusActionExecutor(Keys);
        exec.SetSimConnect(sc);
        var def = new A330PanelSetTests.Def(io, map);
        exec.SetDefinition(def);
        exec.SetAnnouncer(speech);
        var aircraft = new Aircraft(io, map, sc);
        def.FoEchoSink = (k, v) => aircraft.EchoMarks.Add((k, v));
        exec.Wait = aircraft.Wait;
        var state = new S(Keys);
        state.SetSimConnect(sc);
        return (exec, state, speech, aircraft);
    }

    /// <summary>The input event a control of the embedded map is written through.</summary>
    private static string EventOf(string key) => MapControls()[key].Event!;

    /// <summary>
    /// The aircraft, in a test. Each panel send the fake recorded moves its control's read the way the map says it
    /// would: a push-button's press flips it, a selector's set takes the position whose input it is, a continuous row's
    /// set (a lighting knob) takes the value set, an ECAM key's press shows its page (the map's, or STS's measured 14), a
    /// calculator line takes the position its value is. It moves in the executor's cache and
    /// the panel's alike, only once the executor's read-back has waited <see cref="LagMs"/> (its waits are counted, no
    /// clock runs), and never for a key in <see cref="Stuck"/>. A read can also move by itself once the read-back has
    /// waited a given time (<see cref="MovesAt"/>: the cockpit door, which moves after its switch).
    /// </summary>
    private sealed class Aircraft(A330PanelSetTests.FakeIo io, A330ControlMap map, MSFSBlindAssist.SimConnect.SimConnectManager sc)
    {
        private int _seen;

        /// <summary>The reads that move by themselves, each once the read-back has waited its time.</summary>
        private readonly List<(int AtMs, string Key, double Value)> _later = new();

        /// <summary>How long the executor's read-back must wait before the aircraft moves.</summary>
        public int LagMs { get; set; }

        /// <summary>The controls that never move, whatever is sent.</summary>
        public HashSet<string> Stuck { get; } = new(StringComparer.Ordinal);

        /// <summary>How long the executor's read-back has waited, in all.</summary>
        public int Waited { get; private set; }

        /// <summary>Whether any send has moved a read yet.</summary>
        public bool Moved { get; private set; }

        /// <summary>The panel echoes a write marked to be silenced (<see cref="IniA330Definition.FoEchoSink"/>), in order.</summary>
        public List<(string Key, double Value)> EchoMarks { get; } = new();

        /// <summary>Moves <paramref name="key"/>'s read to <paramref name="value"/> once the executor's read-back has waited
        /// <paramref name="atMs"/>, whatever is sent (unless stuck).</summary>
        public void MovesAt(int atMs, string key, double value) => _later.Add((atMs, key, value));

        public Task Wait(int ms)
        {
            Waited += ms;
            if (Waited >= LagMs) CatchUp();
            foreach (var later in _later.Where(l => Waited >= l.AtMs).ToList())
            {
                Move(later.Key, later.Value);
                _later.Remove(later);
            }
            return Task.CompletedTask;
        }

        private void CatchUp()
        {
            for (; _seen < io.Sent.Count; _seen++)
            {
                string sent = io.Sent[_seen];
                string[] part = sent.Split(' ', 3);
                var c = map.Controls.FirstOrDefault(c => c.Event == part[1]);
                switch (part[0])
                {
                    case "set" when c != null:
                        double input = double.Parse(part[2], System.Globalization.CultureInfo.InvariantCulture);
                        if (A330Write.PressedByValue(c)) Move(c.Key, Read(c.Key) is > 0.5 ? 0 : 1);
                        else if (c.Positions?.FirstOrDefault(p => Math.Abs(p.Input - input) < 0.01) is { } p) Move(c.Key, p.Value);
                        // a continuous row reads the value set: its input and its read share one scale (A330ControlMap)
                        else if (c.Kind == "continuous") Move(c.Key, input);
                        break;
                    case "press" when c?.Selects is double page:
                        Move(Keys.EcamPageRead, page);
                        break;
                    // a held test key lights its test while held (the fire tests, measured 2026-11-30)
                    case "press" when c?.Key is { } held && Keys.StateReads.TryGetValue(held, out var lit):
                        Move(lit, 1);
                        break;
                    // an ECAM key the map names no page for shows its measured page (STS: 14, measured 2026-11-30)
                    case "press" when c?.Key is { } ecam && ecam.StartsWith(Keys.EcamKeyPrefix, StringComparison.Ordinal)
                                      && IniAirbusKeys.MeasuredEcamPage(ecam[Keys.EcamKeyPrefix.Length..]) is int measured:
                        Move(Keys.EcamPageRead, measured);
                        break;
                    case "calc":
                        string rpn = sent["calc ".Length..];
                        foreach (var rc in map.Controls.Where(rc => rc.Rpn?.Contains("{value}", StringComparison.Ordinal) == true))
                            if (rc.Positions?.FirstOrDefault(p => rc.Rpn!.Replace("{value}", A330Write.Fixed(p.Value)) == rpn) is { } at)
                                Move(rc.Key, at.Value);
                        break;
                }
            }
        }

        private double? Read(string key) => SeededSimConnectCache.Cache(sc).TryGetValue(key, out var v) ? v : null;

        /// <summary>Moves a control's read, and its state read elsewhere with it (<see cref="IniAirbusKeys.StateReads"/>:
        /// recorder ground control's INI_GND_CTL reads the position, measured 2026-11-30), each unless stuck.</summary>
        private void Move(string key, double value)
        {
            if (Keys.StateReads.TryGetValue(key, out var state)) Move(state, value);
            if (Stuck.Contains(key)) return;
            SeededSimConnectCache.Cache(sc)[key] = value;
            io.Cache[key] = value;
            Moved = true;
        }
    }

    private static async Task RunToEnd(FlowManager<IniAirbusActionExecutor, S> flowManager, FlowDefinition<S> flow)
    {
        flowManager.StartFlow(flow);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (flowManager.IsRunning)
        {
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(20), "flow did not finish");
            await Task.Delay(20);
        }
    }

    // ---------------------------------------------------------------- a group step (defect 8)

    /// <summary>
    /// Electrical Power Up's "Batteries: AUTO" with batteries 1 and 2 read Off and the APU battery unread: the APU
    /// battery, a toggle whose state is unknown, is refused, after the other two were pressed. The step still fails, so
    /// its line stays out of the latch (FO-6, FO-7), but the First Officer first names the switch it could not press, so
    /// "Skipping: Batteries: AUTO" is never heard alone over two batteries that moved. The checklist line's action says
    /// the same. The names are the First Officer's own (IniAirbusActionExecutor.OwnNames), never the panel rows'.
    /// </summary>
    [Fact]
    public async Task A_group_step_says_which_switches_it_could_not_press()
    {
        string[] events = { "AIRLINER_ELEC_BAT1", "AIRLINER_ELEC_BAT2", "AIRLINER_ELEC_APU_BAT" };
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, events, ("A330_BAT1", 0), ("A330_BAT2", 0));
        string said = IniAirbusActionExecutor.NotPressedSentence(new[] { Said("A330_APU_BAT") }, groupSize: 3);
        Assert.Equal("APU battery not pressed; the others went through.", said);

        // the flow
        var groups = IniAirbusChecklistDefinitions.Build(Keys);
        var flow = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "ELECTRICAL_POWER_UP");
        flow.Steps = flow.Steps.Where(s => s.Id == "EPU_BATS").ToList();
        var flowManager = new FlowManager<IniAirbusActionExecutor, S>(state, exec,
            new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, groups), speech);
        await RunToEnd(flowManager, flow);

        Assert.Equal(new[] { "set AIRLINER_ELEC_BAT1 1", "set AIRLINER_ELEC_BAT2 1" }, io.Sent);
        int named = speech.All.IndexOf(said), skipped = speech.All.IndexOf("Skipping: Batteries: AUTO");
        Assert.True(named >= 0, "the switch it could not press was never named: " + string.Join(" | ", speech.All));
        Assert.True(skipped > named, "the step's skip was not said after the switch it could not press: " + string.Join(" | ", speech.All));
        Assert.Contains("EPU_BATS", flowManager.UnfinishedChecklistItemIds);   // a failed step stays out of the latch

        // the checklist line's action
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, events, ("A330_BAT1", 0), ("A330_BAT2", 0));
        await Line("ELEC_POWER_UP", "EPU_BATS").CheckAction!(exec, state);
        Assert.Equal(new[] { "set AIRLINER_ELEC_BAT1 1", "set AIRLINER_ELEC_BAT2 1" }, io.Sent);
        Assert.Equal(new[] { said }, speech.All);

        // every switch read: all pressed, nothing more said
        io = new A330PanelSetTests.FakeIo();
        (exec, _, speech, _) = Rig(io, A330ControlMap.Embedded, events, ("A330_BAT1", 0), ("A330_BAT2", 0), ("A330_APU_BAT", 0));
        Assert.True(await exec.ExecuteStepAsync(IniAirbusFlowDefinitions.Build(Keys)
            .Single(f => f.Id == "ELECTRICAL_POWER_UP").Steps.Single(s => s.Id == "EPU_BATS")));
        Assert.Equal(3, io.Sent.Count);
        Assert.Empty(speech.All);
    }

    // ---------------------------------------------------------------- every switch step reads back (defect 3)

    /// <summary>The one step <paramref name="stepId"/> of <paramref name="flowId"/>, run to its end through a real
    /// FlowManager on the rig.</summary>
    private static async Task<FlowManager<IniAirbusActionExecutor, S>> RunStep(
        IniAirbusActionExecutor exec, S state, GatedSpeechCapture speech, string flowId, string stepId) =>
        (await RunSteps(exec, state, speech, flowId, stepId)).Flow;

    /// <summary>Those of <paramref name="stepIds"/> that <paramref name="flowId"/> has, in the flow's order, run to their
    /// end through a real FlowManager on the rig; its checklists come back with it.</summary>
    private static async Task<(FlowManager<IniAirbusActionExecutor, S> Flow, ChecklistManager<IniAirbusActionExecutor, S> Checklist)> RunSteps(
        IniAirbusActionExecutor exec, S state, GatedSpeechCapture speech, string flowId, params string[] stepIds)
    {
        var flow = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == flowId);
        flow.Steps = flow.Steps.Where(s => stepIds.Contains(s.Id)).ToList();
        Assert.NotEmpty(flow.Steps);
        var checklist = new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, IniAirbusChecklistDefinitions.Build(Keys));
        var flowManager = new FlowManager<IniAirbusActionExecutor, S>(state, exec, checklist, speech);
        await RunToEnd(flowManager, flow);
        return (flowManager, checklist);
    }

    /// <summary>A cockpit door write is read back on the DOOR (INI_COCKPIT_DOOR_OPEN), never on the lock switch: a lock
    /// switch that springs back to Norm by itself still leaves a step done once the door reads Closed, and a switch that
    /// reads the position written leaves it failed while the door does not move. Lock is done on Closed, Unlock on Open.</summary>
    [Theory]
    [InlineData("BEFORE_START", "BS_COCKPITDOOR", 1, 0, "set 2")]
    [InlineData("SHUTDOWN", "SD_COCKPITDOOR", 1, 1, "set 0")]
    public async Task A_door_write_is_done_by_the_door_not_the_switch(string flowId, string stepId, double norm, double doorWanted, string sentAs)
    {
        string lockEvent = EventOf("A330_CKPT_DOOR_LOCK");
        string door = "A330_CKPT_DOOR_OPEN";
        double doorNow = 1 - doorWanted;   // the door is where the write will not leave it, until it moves

        // the door reads the wanted state at once, the switch never leaves Norm: done
        var io = new A330PanelSetTests.FakeIo();
        var (exec, _, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { lockEvent }, ("A330_CKPT_DOOR_LOCK", norm), (door, doorWanted));
        aircraft.Stuck.Add("A330_CKPT_DOOR_LOCK");
        Assert.True(await exec.ExecuteStepAsync(FlowStep(flowId, stepId)));
        Assert.Single(io.Sent);
        Assert.Equal($"{sentAs.Split(' ')[0]} {lockEvent} {sentAs.Split(' ')[1]}", io.Sent[0]);
        Assert.DoesNotContain(speech.All, l => l.Contains("not set", StringComparison.Ordinal));

        // the door never reads the wanted state, though the switch reads the position written: failed
        io = new A330PanelSetTests.FakeIo();
        (exec, _, _, _) = Rig(io, A330ControlMap.Embedded, new[] { lockEvent }, ("A330_CKPT_DOOR_LOCK", norm), (door, doorNow));
        Assert.False(await exec.ExecuteStepAsync(FlowStep(flowId, stepId)));
    }

    /// <summary>
    /// A door write is read back on the door in a window of its own, 10 s, as the engine masters are read back in the start
    /// window: the door moves after its switch, so a door slower than a switch's 4 s was a failed step, said "Skipping"
    /// before Before Start's wait for it had passed, and a false skip at Shutdown, which has none. Lock and Unlock alike: a
    /// door that moves 6 s after the write is done, with nothing said, and a door that never moves fails once the 10 s have
    /// passed.
    /// </summary>
    [Theory]
    [InlineData("BEFORE_START", "BS_COCKPITDOOR", 0)]
    [InlineData("SHUTDOWN", "SD_COCKPITDOOR", 1)]
    public async Task A_door_slower_than_a_switch_is_read_back_in_the_door_window(string flowId, string stepId, double doorWanted)
    {
        Assert.Equal(10_000, new IniAirbusActionExecutor(Keys).ReadBackWindowMs(IniAirbusKeys.CockpitDoorOpen));
        Assert.Equal(IniAirbusActionExecutor.DoorReadBackMs, new IniAirbusActionExecutor(Keys).ReadBackWindowMs(IniAirbusKeys.CockpitDoorOpen));
        Assert.True(IniAirbusActionExecutor.DoorReadBackMs > IniAirbusActionExecutor.SwitchReadBackMs);

        string lockEvent = EventOf("A330_CKPT_DOOR_LOCK");
        string door = IniAirbusKeys.CockpitDoorOpen;
        var io = new A330PanelSetTests.FakeIo();
        var (exec, _, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { lockEvent }, ("A330_CKPT_DOOR_LOCK", 1), (door, 1 - doorWanted));
        aircraft.MovesAt(6000, door, doorWanted);
        Assert.True(await exec.ExecuteStepAsync(FlowStep(flowId, stepId)), "a door that moved 6 s after its write failed its step");
        Assert.InRange(aircraft.Waited, 6000, 10_000 - 1);
        Assert.Single(io.Sent);
        Assert.Empty(speech.All);

        // a door that never moves fails, once the door's window has passed
        io = new A330PanelSetTests.FakeIo();
        (exec, _, _, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { lockEvent }, ("A330_CKPT_DOOR_LOCK", 1), (door, 1 - doorWanted));
        Assert.False(await exec.ExecuteStepAsync(FlowStep(flowId, stepId)));
        Assert.InRange(aircraft.Waited, 10_000, 10_000 + IniAirbusActionExecutor.ReadBackPollMs);
    }

    /// <summary>
    /// Before Start's door is confirmed once, by the lock step's own read-back on the door, run through a real flow from the
    /// lock to the Captain's door reminder after it: a door already closed hears no wait line over it, and a door that
    /// closes 6 s after the lock hears no "Skipping", no timeout and no wait line; the line is ticked either way.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(6000)]
    public async Task Before_starts_door_is_confirmed_once_by_its_own_read_back(int closesAtMs)
    {
        var ids = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "BEFORE_START").Steps.Select(s => s.Id).ToList();
        var fromTheLock = ids.Skip(ids.IndexOf("BS_COCKPITDOOR")).TakeWhile(id => id != "BS_DOORS").ToArray();
        string door = IniAirbusKeys.CockpitDoorOpen;

        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf("A330_CKPT_DOOR_LOCK") },
            ("A330_CKPT_DOOR_LOCK", 1), (door, closesAtMs == 0 ? 0 : 1));
        if (closesAtMs > 0) aircraft.MovesAt(closesAtMs, door, 0);
        var (flow, _) = await RunSteps(exec, state, speech, "BEFORE_START", fromTheLock);
        string heard = string.Join(" | ", speech.All);
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Waiting for", StringComparison.Ordinal));
        Assert.False(speech.All.Any(l => l.StartsWith("Skipping", StringComparison.Ordinal) || l.StartsWith("Timed out", StringComparison.Ordinal)),
            "the door was reported as failing: " + heard);
        Assert.DoesNotContain("BS_COCKPITDOOR", flow.UnfinishedChecklistItemIds);
        Assert.Equal(0, state.GetValue(door));
    }

    // ---------------------------------------------------------------- the lighting scenes' knobs

    /// <summary>The four knobs a lighting scene writes, in its order: the integral knobs, then the flood knobs.</summary>
    private static readonly string[] SceneKnobs = { "A330_INTEG_LT", "A330_FCU_INTEG_LT", "A330_MAIN_PNL_FLOOD_LT", "A330_PED_FLOOD_LT" };

    /// <summary>
    /// After Start's DimFlight scene (integral 50, flood 30). Over a dark panel: the four sends, one set of each knob's input
    /// event at its level, and each knob read back at its level. With the integral light at 46: the panel's planner sends
    /// nothing to a knob within half its map step of the level wanted (A330Write.ToPosition; the step is 10), so the
    /// integral light gets no send, and its read-back takes the same half step, so the scene is done through the flow, with
    /// nothing said and its line ticked. Read back within 0.5, it failed on every run until the knob was moved ("Integral
    /// light not set; the others went through.", then "Skipping: Panel and integral brightness: SET").
    /// </summary>
    [Fact]
    public async Task A_scene_reads_each_knob_back_within_half_its_step()
    {
        Assert.Equal(SceneKnobs, Keys.SceneWrites(IniAirbusKeys.LightScene.DimFlight).Select(w => w.Key));
        var events = SceneKnobs.Select(EventOf).ToArray();

        // a dark panel: the four sends, each knob read back at its level
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, events, SceneKnobs.Select(k => (k, 0.0)).ToArray());
        aircraft.LagMs = 1000;
        Assert.True(await exec.ExecuteStepAsync(FlowStep("AFTER_START", "AS_LTSCENE")), string.Join(" | ", speech.All));
        Assert.Equal(new[] { $"set {events[0]} 50", $"set {events[1]} 50", $"set {events[2]} 30", $"set {events[3]} 30" }, io.Sent);
        Assert.Equal(new[] { 50.0, 50.0, 30.0, 30.0 }, SceneKnobs.Select(k => state.GetValue(k)));
        Assert.Empty(speech.All);

        // the integral light at 46: no send for it, the other three sent; the scene done through the flow, its line ticked
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, events,
            SceneKnobs.Select(k => (k, k == SceneKnobs[0] ? 46.0 : 0.0)).ToArray());
        var (flow, _) = await RunSteps(exec, state, speech, "AFTER_START", "AS_LTSCENE");
        Assert.Equal(new[] { $"set {events[1]} 50", $"set {events[2]} 30", $"set {events[3]} 30" }, io.Sent);
        Assert.Equal(new[] { 46.0, 50.0, 30.0, 30.0 }, SceneKnobs.Select(k => state.GetValue(k)));
        Assert.False(speech.All.Any(l => l.Contains("not set", StringComparison.Ordinal) || l.StartsWith("Skipping", StringComparison.Ordinal)),
            "a knob within half a step of its level failed the scene: " + string.Join(" | ", speech.All));
        Assert.DoesNotContain("AS_LTSCENE", flow.UnfinishedChecklistItemIds);
    }

    /// <summary>
    /// A lighting knob's read-back tolerance is the panel planner's, from the same map row: on every knob a scene writes, a
    /// knob stuck at <paramref name="reading"/> and written to 50 is done, with no send, exactly when the planner finds it
    /// already there (within half its step of 10, the bounds excluded); otherwise the planner sends, and the stuck knob fails.
    /// </summary>
    [Theory]
    [InlineData(44.0, false)]
    [InlineData(45.0, false)]
    [InlineData(45.5, true)]
    [InlineData(46.0, true)]
    [InlineData(50.0, true)]
    [InlineData(54.5, true)]
    [InlineData(55.0, false)]
    [InlineData(56.0, false)]
    public async Task A_knob_is_done_with_no_send_exactly_where_the_panel_planner_sends_nothing(double reading, bool alreadyThere)
    {
        foreach (var knob in SceneKnobs)
        {
            var io = new A330PanelSetTests.FakeIo();
            var (exec, _, _, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(knob) }, (knob, reading));
            aircraft.Stuck.Add(knob);
            Assert.True(alreadyThere == await exec.Set(knob, 50), $"{knob} at {reading}: done is not {alreadyThere}");
            Assert.True(io.Sent.Count == (alreadyThere ? 0 : 1), $"{knob} at {reading}: sent {string.Join(", ", io.Sent)}");
        }
    }

    /// <summary>"APU bleed: ON" over an APU bleed read Off: the push-button is pressed once, and the step is done only
    /// once its read shows On, here a second later (the panel's batch refreshes it about once a second). Through the
    /// flow, no skip is said and the line is ticked.</summary>
    [Fact]
    public async Task A_pushbutton_that_went_on_reads_done()
    {
        string bleed = EventOf("A330_APU_BLEED");
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { bleed }, ("A330_APU_BLEED", 0));
        aircraft.LagMs = 1000;
        Assert.True(await exec.ExecuteStepAsync(FlowStep("BEFORE_START", "BS_APUBLEED")));
        Assert.True(aircraft.Moved, "the step was done before the push-button read On");
        Assert.InRange(aircraft.Waited, 1000, IniAirbusActionExecutor.SwitchReadBackMs - 1);
        Assert.Equal(new[] { $"set {bleed} 1" }, io.Sent);

        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { bleed }, ("A330_APU_BLEED", 0));
        aircraft.LagMs = 1000;
        var flowManager = await RunStep(exec, state, speech, "BEFORE_START", "BS_APUBLEED");
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Skipping", StringComparison.Ordinal));
        Assert.DoesNotContain("BS_APUBLEED", flowManager.UnfinishedChecklistItemIds);
        Assert.Equal(1, state.GetValue("A330_APU_BLEED"));
    }

    /// <summary>A switch that never reads the position written fails its step once its read-back window has passed
    /// (4 s, not the shared flow's 2.6 s): the flow says "Skipping" and keeps the line out of the latch (FO-6, FO-7),
    /// and the switch was pressed once, never again. In a group, the one that never moved is named, the others are not.</summary>
    [Fact]
    public async Task A_switch_that_never_moved_fails_its_step()
    {
        string bleed = EventOf("A330_APU_BLEED");
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { bleed }, ("A330_APU_BLEED", 0));
        aircraft.Stuck.Add("A330_APU_BLEED");
        var flowManager = await RunStep(exec, state, speech, "BEFORE_START", "BS_APUBLEED");
        Assert.Equal(new[] { $"set {bleed} 1" }, io.Sent);
        Assert.Contains("Skipping: APU bleed: ON", speech.All);
        Assert.Contains("BS_APUBLEED", flowManager.UnfinishedChecklistItemIds);
        Assert.InRange(aircraft.Waited, IniAirbusActionExecutor.SwitchReadBackMs,
            IniAirbusActionExecutor.SwitchReadBackMs + IniAirbusActionExecutor.ReadBackPollMs);

        // a group: battery 2 never moves
        string[] events = { EventOf("A330_BAT1"), EventOf("A330_BAT2"), EventOf("A330_APU_BAT") };
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, events, ("A330_BAT1", 0), ("A330_BAT2", 0), ("A330_APU_BAT", 0));
        aircraft.Stuck.Add("A330_BAT2");
        flowManager = await RunStep(exec, state, speech, "ELECTRICAL_POWER_UP", "EPU_BATS");
        Assert.Equal(3, io.Sent.Count);
        string said = $"{Said("A330_BAT2")} not set; the others went through.";
        int named = speech.All.IndexOf(said), skipped = speech.All.IndexOf("Skipping: Batteries: AUTO");
        Assert.True(named >= 0 && skipped > named, "the battery that never moved was not named before the skip: " + string.Join(" | ", speech.All));
        Assert.Contains("EPU_BATS", flowManager.UnfinishedChecklistItemIds);
    }

    // ---------------------------------------------------------------- the panel's echo of the First Officer's moves (2026-12-04)

    /// <summary>A flow step says its own write, so the panel's announcement of the switch moving is that write's echo and
    /// is marked to be silenced (the owner's ruling of 2026-12-04), but only while the step's line is spoken ("Speak flow
    /// progress", FO-26): with it off, the panel's announcement is the move's only word. A group step marks each switch.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_flow_steps_write_silences_the_panels_echo_only_while_its_line_is_spoken(bool progress)
    {
        string bleed = EventOf("A330_APU_BLEED");
        var io = new A330PanelSetTests.FakeIo();
        var (exec, _, _, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { bleed }, ("A330_APU_BLEED", 0));
        exec.AttachFlowProgressSpeech(() => progress);
        Assert.True(await exec.ExecuteStepAsync(FlowStep("BEFORE_START", "BS_APUBLEED")));
        Assert.Equal(new[] { $"set {bleed} 1" }, io.Sent);
        Assert.Equal(progress ? new[] { ("A330_APU_BLEED", 1.0) } : Array.Empty<(string, double)>(), aircraft.EchoMarks);

        string[] events = { EventOf("A330_BAT1"), EventOf("A330_BAT2"), EventOf("A330_APU_BAT") };
        io = new A330PanelSetTests.FakeIo();
        (exec, _, _, aircraft) = Rig(io, A330ControlMap.Embedded, events, ("A330_BAT1", 0), ("A330_BAT2", 0), ("A330_APU_BAT", 0));
        exec.AttachFlowProgressSpeech(() => progress);
        Assert.True(await exec.ExecuteStepAsync(FlowStep("ELECTRICAL_POWER_UP", "EPU_BATS")));
        Assert.Equal(3, io.Sent.Count);
        Assert.Equal(progress ? new[] { ("A330_BAT1", 1.0), ("A330_BAT2", 1.0), ("A330_APU_BAT", 1.0) } : Array.Empty<(string, double)>(),
            aircraft.EchoMarks);
    }

    /// <summary>An ECAM page step changes the page row, which the definition announces itself ("System Display Page"): the
    /// status key names no state row in the map (its page, 14, is measured), so the step marks the page row itself, with
    /// the page it shows; with progress off, nothing.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_ecam_page_step_silences_the_page_rows_echo_only_while_its_line_is_spoken(bool progress)
    {
        var io = new A330PanelSetTests.FakeIo();
        var (exec, _, _, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (Keys.EcamPageRead, 11));
        exec.CalcCanLand = _ => true;   // an ECAM key is pressed through the calculator path
        exec.AttachFlowProgressSpeech(() => progress);
        Assert.True(await exec.ExecuteStepAsync(FlowStep("AFTER_START", "AS_ECAMSTS")));
        Assert.NotEmpty(io.Sent);
        if (progress) Assert.Contains((Keys.EcamPageRead, 14.0), aircraft.EchoMarks);
        else Assert.Empty(aircraft.EchoMarks);
    }

    /// <summary>A hand tick says nothing of a write that landed, and neither do the automations (seatbelt signs, landing
    /// and nose lights), so the panel's announcement of the switch moving is their confirmation: nothing is marked,
    /// whatever "Speak flow progress" is.</summary>
    [Fact]
    public async Task A_hand_tick_and_the_automations_leave_the_panels_announcement()
    {
        string bleed = EventOf("A330_APU_BLEED");
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, _, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { bleed }, ("A330_APU_BLEED", 0));
        await Line("BEFORE_START", "BS_APUBLEED").CheckAction!(exec, state);
        Assert.Equal(new[] { $"set {bleed} 1" }, io.Sent);
        Assert.Empty(aircraft.EchoMarks);

        // a line's group of switches (SetGroupAsync)
        string[] events = { EventOf("A330_BAT1"), EventOf("A330_BAT2"), EventOf("A330_APU_BAT") };
        io = new A330PanelSetTests.FakeIo();
        (exec, state, _, aircraft) = Rig(io, A330ControlMap.Embedded, events, ("A330_BAT1", 0), ("A330_BAT2", 0), ("A330_APU_BAT", 0));
        await Line("ELEC_POWER_UP", "EPU_BATS").CheckAction!(exec, state);
        Assert.Equal(3, io.Sent.Count);
        Assert.Empty(aircraft.EchoMarks);

        // the seatbelt signs' automation
        string belts = EventOf(Keys.SeatBelts);
        io = new A330PanelSetTests.FakeIo();
        (exec, _, _, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { belts }, (Keys.SeatBelts, 0));
        Assert.True(await exec.SetSeatbeltSign(true));
        Assert.NotEmpty(io.Sent);
        Assert.Empty(aircraft.EchoMarks);
    }

    // ---------------------------------------------------------------- the ADIRS (plan 06), the First Officer's as the Fenix's

    private static string[] IrsEvents() => Keys.IrsModeReads.Select(EventOf).ToArray();

    /// <summary>Preflight's one ADIRS step writes the three mode selectors to Nav (1) through their input events, as the
    /// Fenix's "IRS 1, 2 and 3: NAV" does, and is done once each reads Nav; its line is ticked.</summary>
    [Fact]
    public async Task Preflight_sets_the_three_irs_to_nav()
    {
        var step = FlowStep("PREFLIGHT", "PF_IRS");
        Assert.Equal(FlowStepActionType.SetSwitchMultiple, step.ActionType);
        Assert.Equal(Keys.IrsModeReads.Select(k => (k, (int?)1)), step.MultiActions);
        Assert.Equal(new[] { "PF_IRS" }, step.LinkedChecklistItemIds);
        Assert.DoesNotContain(IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "PREFLIGHT").Steps,
            s => s.Id is "PF_IRS_CAPT" or "PF_IRS_CHECK");

        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, IrsEvents(), Keys.IrsModeReads.Select(k => (k, 0.0)).ToArray());
        aircraft.LagMs = 1000;
        var (flow, checklist) = await RunSteps(exec, state, speech, "PREFLIGHT", "PF_IRS");
        Assert.Equal(IrsEvents().Select(e => $"set {e} 1"), io.Sent);
        Assert.All(Keys.IrsModeReads, k => Assert.Equal(1, state.GetValue(k)));
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Skipping", StringComparison.Ordinal));
        Assert.DoesNotContain("PF_IRS", flow.UnfinishedChecklistItemIds);
        Assert.True(checklist.FindItem("PREFLIGHT", "PF_IRS")!.IsChecked);

        // the line's action writes the same three
        Assert.Equal(Keys.IrsModeReads.Select(k => (k, 1)), await ActionWrites(Line("PREFLIGHT", "PF_IRS")));
    }

    /// <summary>All three already at Nav: the step is skipped, nothing is sent. One short of Nav is written.</summary>
    [Fact]
    public async Task Irs_already_at_nav_are_left_alone()
    {
        var step = FlowStep("PREFLIGHT", "PF_IRS");
        Assert.True(step.SkipCondition!(Reading(Keys.IrsModeReads.Select(k => (k, 1.0)).ToArray())));
        Assert.False(step.SkipCondition!(Reading(Keys.IrsModeReads.Select((k, i) => (k, i == 1 ? 0.0 : 1.0)).ToArray())));
        Assert.False(step.SkipCondition!(Reading()));   // unread: not set

        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, IrsEvents(), Keys.IrsModeReads.Select(k => (k, 1.0)).ToArray());
        await RunSteps(exec, state, speech, "PREFLIGHT", "PF_IRS");
        Assert.Empty(io.Sent);
    }

    /// <summary>An IRS that never reaches Nav is named, after the others went through, before the flow's skip; the line
    /// stays out of the latch.</summary>
    [Fact]
    public async Task An_irs_that_never_reaches_nav_is_named()
    {
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, IrsEvents(), Keys.IrsModeReads.Select(k => (k, 0.0)).ToArray());
        aircraft.Stuck.Add("A330_IRS2_MODE");
        var (flow, _) = await RunSteps(exec, state, speech, "PREFLIGHT", "PF_IRS");
        Assert.Equal(3, io.Sent.Count);
        const string said = "IRS 2 not set; the others went through.";
        int named = speech.All.IndexOf(said), skipped = speech.All.IndexOf("Skipping: IRS 1, 2 and 3: NAV");
        Assert.True(named >= 0 && skipped > named, "the IRS that never moved was not named before the skip: " + string.Join(" | ", speech.All));
        Assert.Contains("PF_IRS", flow.UnfinishedChecklistItemIds);
    }

    /// <summary>Securing's ADIRS step writes the three to Off (0) and carries every FO-25 guard: the ground and the
    /// engines-stopped checks come first, read-only, and stop the flow; the checklist line is left alone unless on the
    /// ground with every engine stopped.</summary>
    [Fact]
    public async Task Securing_switches_the_irs_off_only_on_the_ground_with_engines_stopped()
    {
        var steps = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "SECURE").Steps;
        Assert.Equal(("SC_ON_GROUND", FlowStepFailurePolicy.Stop, "SIM_ON_GROUND"), (steps[0].Id, steps[0].FailurePolicy, steps[0].ConditionFieldName));
        Assert.Equal(("SC_ENGINES_STOPPED", FlowStepFailurePolicy.Stop, S.EnginesOff), (steps[1].Id, steps[1].FailurePolicy, steps[1].ConditionFieldName));
        Assert.DoesNotContain(steps, s => s.Id is "SC_ADIRS_CAPT" or "SC_ADIRS_CHECK");
        var step = steps.Single(s => s.Id == "SC_ADIRS");
        Assert.True(steps.IndexOf(step) > 1);
        Assert.Equal(FlowStepActionType.SetSwitchMultiple, step.ActionType);
        Assert.Equal(Keys.IrsModeReads.Select(k => (k, (int?)0)), step.MultiActions);
        Assert.Equal(new[] { "SC_ADIRS" }, step.LinkedChecklistItemIds);
        Assert.True(step.SkipCondition!(Reading(Keys.IrsModeReads.Select(k => (k, 0.0)).ToArray())));
        Assert.False(step.SkipCondition!(Reading(Keys.IrsModeReads.Select(k => (k, 1.0)).ToArray())));

        // the step writes Off and reads it back
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, IrsEvents(), Keys.IrsModeReads.Select(k => (k, 1.0)).ToArray());
        var (flow, _) = await RunSteps(exec, state, speech, "SECURE", "SC_ADIRS");
        Assert.Equal(IrsEvents().Select(e => $"set {e} 0"), io.Sent);
        Assert.DoesNotContain("SC_ADIRS", flow.UnfinishedChecklistItemIds);

        // the line: left alone unless on the ground and every engine stopped
        var line = Line("SECURE", "SC_ADIRS");
        Assert.NotNull(line.LeaveAloneWhen);
        Assert.True(line.LeaveAloneWhen!(Reading()));                                   // unread
        Assert.True(line.LeaveAloneWhen!(Reading(("SIM_ON_GROUND", 0))));               // airborne
        Assert.True(line.LeaveAloneWhen!(Reading(("SIM_ON_GROUND", 1))));               // engines unread
        Assert.Equal(Keys.IrsModeReads.Select(k => (k, 0)), await ActionWrites(line));
    }

    /// <summary>A fire test cut short by closing the window (the executor detached mid-hold) says nothing: it did not
    /// fail, it was never finished, so "did not light" would be false. Still not done.</summary>
    [Theory]
    [InlineData("A330_ENG_FIRE_TEST")]
    [InlineData("A330_APU_FIRE_TEST")]
    public async Task A_fire_test_cut_short_by_closing_the_window_says_nothing_false(string key)
    {
        string read = Keys.ReadKeyOf(key);
        var io = new A330PanelSetTests.FakeIo();
        var (exec, _, speech, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (read, 0));
        exec.CalcCanLand = _ => true;
        aircraft.Stuck.Add(read);
        int waited = 0;
        exec.Wait = ms => { waited += ms; if (waited == 1000) exec.SetSimConnect(null); return aircraft.Wait(ms); };
        Assert.False(await exec.Set(key, 1));
        Assert.Empty(speech.All);

        // in a group too
        io = new A330PanelSetTests.FakeIo();
        (exec, _, speech, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (read, 0));
        exec.CalcCanLand = _ => true;
        aircraft.Stuck.Add(read);
        waited = 0;
        exec.Wait = ms => { waited += ms; if (waited == 1000) exec.SetSimConnect(null); return aircraft.Wait(ms); };
        Assert.False(await exec.SetGroupAsync(new[] { (key, 1) }));
        Assert.Empty(speech.All);
    }

    // ---------------------------------------------------------------- reads that cannot show a write (defects 1 and 4)

    /// <summary>The First Officer's own name for a control, the one its result sentences say, never the panel row's
    /// (<see cref="IniAirbusActionExecutor.OwnNames"/>, pinned by IniAirbusA320ParityTests).</summary>
    private static string Said(string key) => IniAirbusActionExecutor.OwnNames[key];

    /// <summary>
    /// The controls whose map read is their own input event and which are no echo reads, because the aircraft models no
    /// other state for them: its own input value is the only state the switch has. Altitude reporting, measured 2026-12-01
    /// on the ground, powered: with the transponder On, TRANSPONDER STATE:1 read 4 (ALT); AIRLINER_TCAS_ALT set to Off
    /// changed no L:var at all and TRANSPONDER STATE stayed 4. The First Officer reads and reads back that input value, as
    /// the Fenix's altitude reporting is read on its own switch.
    /// </summary>
    private static readonly string[] OwnInputIsTheState = { "A330_XPDR_ALT_RPTG" };

    /// <summary>
    /// A write nothing can read back is said "sent, not confirmed", never "set", and is never read back. Every control
    /// the First Officer writes whose map read is its own input event is in <see cref="IniAirbusKeys.EchoReads"/>, unless the aircraft keeps its state on a
    /// key the First Officer reads (<see cref="IniAirbusKeys.StateReads"/>: recorder ground control's INI_GND_CTL, measured
    /// 2026-11-30), and each listed one is written by the
    /// First Officer. The evaluator reads each as unread whatever its cache holds, and a write of each, over a read that
    /// differs, is sent and said so, with no wait on its read.
    /// </summary>
    [Fact]
    public async Task A_step_with_no_read_back_says_sent_not_set()
    {
        var map = MapControls();
        var written = (await AllWrites()).Select(w => ControlKey(w.Key)).ToHashSet();
        // ...unless its state is read elsewhere (StateReads: recorder ground control's INI_GND_CTL, measured 2026-11-30)
        foreach (var key in written.Where(k => map.TryGetValue(k, out var c) && c.Read is { Length: > 0 } r
                     && A330ControlMap.ParseReadKind(r).kind == A330ControlMap.ReadKind.InputEvent))
            Assert.True(Keys.EchoReads.Contains(key) || Keys.StateReads.ContainsKey(key) || OwnInputIsTheState.Contains(key),
                $"{key} reads its own input event, and nothing else");
        Assert.DoesNotContain(Keys.StateReads.Keys, Keys.EchoReads.Contains);
        Assert.DoesNotContain(OwnInputIsTheState, Keys.EchoReads.Contains);
        Assert.All(Keys.EchoReads, key => Assert.Contains(key, written));

        foreach (var key in Keys.EchoReads)
        {
            Assert.True(double.IsNaN(Reading((key, 1)).GetValue(key)), $"{key} reads as if its echo were the switch");
            var io = new A330PanelSetTests.FakeIo();
            var (exec, _, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(key) }, (key, 1));
            Assert.True(await exec.Set(key, 0), $"{key}: a write that was sent failed");
            Assert.Single(io.Sent);
            Assert.Equal(new[] { $"{Said(key)} sent, not confirmed." }, speech.All);
            Assert.Equal(0, aircraft.Waited);   // never read back
        }
    }

    /// <summary>
    /// Altitude reporting is a normal step read on its own switch, as the Fenix's: the aircraft models nothing but the
    /// input's own value (measured 2026-12-01: switching it Off changed no L:var, and the transponder kept reporting ALT),
    /// so that value is the switch's state (<see cref="OwnInputIsTheState"/>). Already set when it reads On, done once it
    /// reads On after the write, failed (named, "Skipping", out of the latch) when it never does, and its line ticks from it.
    /// </summary>
    [Fact]
    public async Task Altitude_reporting_is_a_normal_step_read_on_its_own_switch()
    {
        const string alt = "A330_XPDR_ALT_RPTG";
        Assert.DoesNotContain(alt, Keys.EchoReads);
        Assert.Equal(alt, Keys.ReadKeyOf(alt));
        Assert.Equal(1, Reading((alt, 1)).GetValue(alt));   // read, never unread
        var step = FlowStep("PREFLIGHT", "PF_ALTRPTG");
        var line = Line("PREFLIGHT", "PF_ALTRPTG");
        Assert.Null(step.LeaveAloneWhen);
        Assert.True(step.SkipCondition!(Reading((alt, 1))), "On is already set");
        Assert.False(step.SkipCondition!(Reading((alt, 0))));
        Assert.False(step.SkipCondition!(Reading()), "unread is not already set");
        Assert.True(Done(line, Reading((alt, 1))));
        Assert.False(Done(line, Reading((alt, 0))));

        // Off: sent, read back On a second later, said nothing, the line ticked
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(alt) }, (alt, 0));
        aircraft.LagMs = 1000;
        var flowManager = await RunStep(exec, state, speech, "PREFLIGHT", "PF_ALTRPTG");
        Assert.Equal(new[] { $"set {EventOf(alt)} 1" }, io.Sent);
        Assert.True(aircraft.Moved);
        Assert.Equal(1, state.GetValue(alt));
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Skipping", StringComparison.Ordinal) || l.Contains("sent, not confirmed", StringComparison.Ordinal));
        Assert.DoesNotContain("PF_ALTRPTG", flowManager.UnfinishedChecklistItemIds);

        // already On: nothing sent, nothing asked of the Captain
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(alt) }, (alt, 1));
        flowManager = await RunStep(exec, state, speech, "PREFLIGHT", "PF_ALTRPTG");
        Assert.Empty(io.Sent);
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Captain action", StringComparison.Ordinal) || l.StartsWith("Skipping", StringComparison.Ordinal));
        Assert.DoesNotContain("PF_ALTRPTG", flowManager.UnfinishedChecklistItemIds);

        // an input that never reads On: the step fails and the line stays out of the latch
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(alt) }, (alt, 0));
        aircraft.Stuck.Add(alt);
        flowManager = await RunStep(exec, state, speech, "PREFLIGHT", "PF_ALTRPTG");
        Assert.Contains(speech.All, l => l.StartsWith("Skipping", StringComparison.Ordinal));
        Assert.Contains("PF_ALTRPTG", flowManager.UnfinishedChecklistItemIds);
    }

    /// <summary>
    /// The first officer's wiper reads FO_WIPER_SWITCH, which follows the switch (measured 2026-12-01: Slow took it 0 to 1
    /// and started the animation, Off took it back): it is no echo read, so a write of it is read back there, done once
    /// it reads Off, and a wiper that never moves is named. The line ticks from it.
    /// </summary>
    [Fact]
    public async Task The_first_officers_wiper_is_read_back_on_its_switch()
    {
        const string fo = "A330_FO_WIPER";
        Assert.DoesNotContain(fo, Keys.EchoReads);
        Assert.Equal(fo, Keys.ReadKeyOf(fo));
        Assert.Equal(1, Reading((fo, 1)).GetValue(fo));   // read, never unread

        // a wiper running (Slow, 1): the write is sent, the aircraft follows, nothing says "sent, not confirmed"
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(fo) }, (fo, 1));
        aircraft.LagMs = 1000;
        Assert.True(await exec.Set(fo, 0));
        Assert.Single(io.Sent);
        Assert.True(aircraft.Moved, "the write was done before the wiper's switch read Off");
        Assert.Equal(0, state.GetValue(fo));
        Assert.Empty(speech.All);

        // a wiper whose switch never moves is named, and the step fails
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(fo) }, (fo, 1));
        aircraft.Stuck.Add(fo);
        Assert.False(await exec.SetGroupAsync(new[] { (fo, 0) }));
        Assert.Equal(new[] { "First officer wiper not set." }, speech.All);
    }

    /// <summary>
    /// Electrical Power Up checks both wipers as one group step, the Fenix's "Wipers: OFF" (the id stays
    /// EPU_CHK_WIPERS): skipped when both read Off, each written and read back otherwise, a wiper that never moves named,
    /// and the checklist line ticks from both reads, never from a send.
    /// </summary>
    [Fact]
    public async Task Electrical_power_up_checks_both_wipers_as_one_step()
    {
        string[] wipers = { "A330_CPT_WIPER", "A330_FO_WIPER" };
        var flowDef = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "ELECTRICAL_POWER_UP");
        Assert.DoesNotContain(flowDef.Steps, s => s.Id == "EPU_CHK_WIPER_CPT");
        var step = flowDef.Steps.Single(s => s.Id == "EPU_CHK_WIPERS");
        var line = Line("ELEC_POWER_UP", "EPU_CHK_WIPERS");
        Assert.Equal(FlowStepActionType.SetSwitchMultiple, step.ActionType);
        Assert.Equal(wipers.Select(w => (w, 0)), StepWrites(step));
        Assert.Equal("EPU_CHK_WIPERS", step.CompletesChecklistItemId);
        Assert.Equal(line.Label, step.Label);
        Assert.Null(step.LeaveAloneWhen);
        Assert.Null(step.RequiresStepId);
        Assert.True(step.SkipCondition!(Reading((wipers[0], 0), (wipers[1], 0))), "both Off is already set");
        Assert.False(step.SkipCondition!(Reading((wipers[0], 0), (wipers[1], 1))));
        Assert.False(step.SkipCondition!(Reading((wipers[0], 2), (wipers[1], 0))));
        Assert.False(step.SkipCondition!(Reading((wipers[0], 0))), "an unread wiper is not already set");

        // the line, from both reads
        Assert.True(Done(line, Reading((wipers[0], 0), (wipers[1], 0))));
        Assert.False(Done(line, Reading((wipers[0], 0), (wipers[1], 1))));
        Assert.False(Done(line, Reading((wipers[0], 0))));

        // both running: each written and read back, no "sent", no "Skipping", the line ticked
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, wipers.Select(EventOf).ToArray(), (wipers[0], 2), (wipers[1], 2));
        var (flow, checklist) = await RunSteps(exec, state, speech, "ELECTRICAL_POWER_UP", "EPU_CHK_WIPERS");
        Assert.Equal(2, io.Sent.Count);
        Assert.Equal(0, state.GetValue(wipers[0]));
        Assert.Equal(0, state.GetValue(wipers[1]));
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Skipping", StringComparison.Ordinal) || l.Contains("sent, not confirmed", StringComparison.Ordinal));
        Assert.True(checklist.FindItem("ELEC_POWER_UP", "EPU_CHK_WIPERS")!.IsChecked);
        Assert.DoesNotContain("EPU_CHK_WIPERS", flow.UnfinishedChecklistItemIds);

        // both already Off: nothing sent, nothing asked of the Captain
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, wipers.Select(EventOf).ToArray(), (wipers[0], 0), (wipers[1], 0));
        (flow, checklist) = await RunSteps(exec, state, speech, "ELECTRICAL_POWER_UP", "EPU_CHK_WIPERS");
        Assert.Empty(io.Sent);
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Captain action", StringComparison.Ordinal) || l.StartsWith("Skipping", StringComparison.Ordinal));
        Assert.DoesNotContain("EPU_CHK_WIPERS", flow.UnfinishedChecklistItemIds);

        // the first officer's wiper never moves: it is named, the step fails and the line stays out of the latch
        io = new A330PanelSetTests.FakeIo();
        Aircraft aircraft;
        (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, wipers.Select(EventOf).ToArray(), (wipers[0], 2), (wipers[1], 2));
        aircraft.Stuck.Add(wipers[1]);
        (flow, checklist) = await RunSteps(exec, state, speech, "ELECTRICAL_POWER_UP", "EPU_CHK_WIPERS");
        Assert.Contains($"{Said(wipers[1])} not set; the others went through.", speech.All);
        Assert.Contains(speech.All, l => l.StartsWith("Skipping", StringComparison.Ordinal));
        Assert.Contains("EPU_CHK_WIPERS", flow.UnfinishedChecklistItemIds);
        Assert.False(checklist.FindItem("ELEC_POWER_UP", "EPU_CHK_WIPERS")!.IsChecked);
    }

    /// <summary>
    /// "Sent, not confirmed" is a write's result, never a step-by-step line, so "Speak flow progress" unticked never
    /// silences it (FO-26: only an executor's own wait line may be): a flow step writing a control whose read cannot show
    /// it says it, the step's own words dropped, and so does a hand tick of that line, whose only confirmation it is. A
    /// group's sent switches likewise (the FCU pushes, one by one).
    /// </summary>
    [Fact]
    public async Task Sent_not_confirmed_speaks_with_flow_progress_off()
    {
        const string left = "A330_FUEL_CTR_L", right = "A330_FUEL_CTR_R";
        const string sent = "Center tank pump L and Center tank pump R sent, not confirmed.";
        var events = Keys.FuelPumps.Select(p => EventOf(p.Key)).ToArray();
        var wingOn = Keys.FuelPumps.Where(p => p.Key is not (left or right)).Select(p => (p.Key, (double)p.On));

        // a flow step: the centre pumps (echo reads), the wing pumps already On
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, events, wingOn.Append((left, 1.0)).Append((right, 1.0)).ToArray());
        var flow = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "BEFORE_START");
        flow.Steps = flow.Steps.Where(s => s.Id is "BS_FUELPUMPS_WING" or "BS_FUELPUMPS").ToList();
        var flowManager = new FlowManager<IniAirbusActionExecutor, S>(state, exec,
            new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, IniAirbusChecklistDefinitions.Build(Keys)), speech)
        { SpeakProgress = false };
        await RunToEnd(flowManager, flow);
        Assert.Equal(new[] { $"set {EventOf(left)} 0", $"set {EventOf(right)} 0" }, io.Sent);
        Assert.Equal(new[] { "Before Start flow started", sent, "Before Start flow complete" }, speech.All);
        // the flow's setting reaches the executor: no step line is spoken, so the panel's lines are left to speak
        Assert.Empty(aircraft.EchoMarks);

        // a press nothing reads back (the FCU's speed knob push), a hand tick (the rig's panel, with no MobiFlight module,
        // says its own line about the calculator path too, as An_fcu_push_is_said_sent_not_confirmed hears)
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>());
        exec.CalcCanLand = _ => true;
        ProgressOff(exec);
        await Line("BEFORE_START", "BS_FCUSPD").CheckAction!(exec, state);
        Assert.Contains("FCU speed push sent, not confirmed.", speech.All);

        // a hand tick of a group of them: the centre pumps, the wing pumps already On
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, events, wingOn.Append((left, 1.0)).Append((right, 1.0)).ToArray());
        ProgressOff(exec);
        await Line("BEFORE_START", "BS_FUELPUMPS").CheckAction!(exec, state);
        Assert.Equal(new[] { sent }, speech.All);

        // the hook a window's FlowManager hands its "Speak flow progress" through, as the window does with it off
        static void ProgressOff(IFoActionExecutor exec) => exec.AttachFlowProgressSpeech(() => false);
    }

    /// <summary>
    /// The centre tank pumps read their own input event (defect 1): a freshly loaded aircraft reads 0, "On", whatever
    /// the pumps show. Over an echo of Off, "Fuel pumps: ALL ON" is never "Already set" from it: the wing pumps that
    /// already read On are left alone, the centre pumps are sent and said so, and that send ticks the line. The three
    /// lines that read the pumps (Before Start, Shutdown, Parking) are never ticked from the echo: unread while the wing
    /// pumps are right, not done as soon as one is wrong. An echo already at the position is the Captain's to check
    /// (<see cref="An_echo_already_at_the_wanted_position_asks_the_captain_to_check"/>).
    /// </summary>
    [Fact]
    public async Task A_centre_pump_step_is_not_done_by_its_own_input_event()
    {
        const string left = "A330_FUEL_CTR_L", right = "A330_FUEL_CTR_R";
        var wing = Keys.FuelPumps.Where(p => p.Key is not (left or right)).ToArray();
        var events = Keys.FuelPumps.Select(p => EventOf(p.Key)).ToArray();
        string centres = $"{Said(left)} and {Said(right)}";
        (string, double)[] WingOnAnd(double echo) =>
            wing.Select(p => (p.Key, (double)p.On)).Append((left, echo)).Append((right, echo)).ToArray();

        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, events, WingOnAnd(1));
        var (flow, checklist) = await RunSteps(exec, state, speech, "BEFORE_START", "BS_FUELPUMPS_WING", "BS_FUELPUMPS");
        Assert.Equal(new[] { $"set {EventOf(left)} 0", $"set {EventOf(right)} 0" }, io.Sent);
        Assert.Contains($"{centres} sent, not confirmed.", speech.All);
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Skipping", StringComparison.Ordinal));
        Assert.DoesNotContain(speech.All, l => l.Contains(Line("BEFORE_START", "BS_FUELPUMPS").Label, StringComparison.Ordinal));   // never "Already set" for all
        Assert.True(checklist.FindItem("BEFORE_START", "BS_FUELPUMPS")!.IsChecked, "the flow's send did not tick the line");
        Assert.DoesNotContain("BS_FUELPUMPS", flow.UnfinishedChecklistItemIds);

        foreach (var (group, id, on) in new[] { ("BEFORE_START", "BS_FUELPUMPS", true), ("SHUTDOWN", "SD_FUELPUMPS_OFF", false),
                     ("PARKING_CL", "PKC_FUELPUMPS", false) })
        {
            var line = Line(group, id);
            foreach (double echo in new[] { 0.0, 1.0 })
            {
                var pumps = wing.Select(p => (p.Key, (double)(on ? p.On : p.Off))).Append((left, echo)).Append((right, echo)).ToArray();
                Assert.True(double.IsNaN(Reading(pumps).GetValue(line.StateFieldName!)), $"{id} reads from the centre pumps' echo {echo}");
                Assert.False(Done(line, Reading(pumps)));
                pumps[0] = (pumps[0].Item1, on ? 0.0 : 1.0);   // one wing pump the other way
                Assert.Equal(0, Reading(pumps).GetValue(line.StateFieldName!));
            }
        }
    }

    /// <summary>
    /// A control whose read is its own echo, already at the position wanted: the panel would send nothing (it plans from
    /// that read), and nothing shows where the switch is. The step is neither failed nor done: nothing is sent, no
    /// "Skipping" is said, the Captain is asked to check that control, and its line stays unticked and out of the
    /// latch, as a skipped step's does. In a group the readable switches keep their write and read-back; only the
    /// echo-read ones go to the Captain. Cases: the centre pumps on a fresh load (their echo reads On) while the wing
    /// pumps read Off; the centre pumps OFF at Shutdown over an echo of Off; and a hand tick of "Fuel pumps: ALL ON", where
    /// the First Officer names the pumps for the Captain to check.
    /// </summary>
    [Fact]
    public async Task An_echo_already_at_the_wanted_position_asks_the_captain_to_check()
    {
        const string left = "A330_FUEL_CTR_L", right = "A330_FUEL_CTR_R";
        var wing = Keys.FuelPumps.Where(p => p.Key is not (left or right)).ToArray();
        var events = Keys.FuelPumps.Select(p => EventOf(p.Key)).ToArray();

        // every flow step that writes an echo-read control writes only such controls, and hands them to the Captain
        foreach (var f in IniAirbusFlowDefinitions.Build(Keys))
            foreach (var s in f.Steps.Where(s => s.ActionType is FlowStepActionType.SetSwitch or FlowStepActionType.SetSwitchMultiple))
            {
                var keys = StepWrites(s).Select(w => w.Key).ToArray();
                if (!keys.Any(Keys.EchoReads.Contains)) continue;
                Assert.True(keys.All(Keys.EchoReads.Contains), $"{f.Id}.{s.Id} mixes readable controls with echo-read ones");
                Assert.True(s.LeaveAloneWhen != null && s.LeaveAloneText!.StartsWith("Captain action required: Check ", StringComparison.Ordinal),
                    $"{f.Id}.{s.Id} does not hand an echo already at its position to the Captain");
            }

        // the centre pumps on a fresh load: the wing pumps are written and read back, the centre pumps go to the Captain
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, events,
            wing.Select(p => (p.Key, (double)p.Off)).Append((left, 0.0)).Append((right, 0.0)).ToArray());
        var (flow, checklist) = await RunSteps(exec, state, speech, "BEFORE_START", "BS_FUELPUMPS_WING", "BS_FUELPUMPS");
        Assert.Equal(wing.Select(p => $"set {EventOf(p.Key)} 1"), io.Sent);   // each wing pump pressed once, none centre
        Assert.All(wing, p => Assert.Equal(p.On, state.GetValue(p.Key)));       // and read back On
        AssertCaptainChecks(speech, flow, checklist, "BEFORE_START", "BS_FUELPUMPS", "Center tank pumps ON");

        // the centre pumps OFF at Shutdown over an echo of Off; the wing pumps already read Off
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, events,
            wing.Select(p => (p.Key, (double)p.Off)).Append((left, 1.0)).Append((right, 1.0)).ToArray());
        (flow, checklist) = await RunSteps(exec, state, speech, "SHUTDOWN", "SD_FUELPUMPS_OFF_WING", "SD_FUELPUMPS_OFF");
        Assert.Empty(io.Sent);
        AssertCaptainChecks(speech, flow, checklist, "SHUTDOWN", "SD_FUELPUMPS_OFF", "Center tank pumps OFF");

        // a hand tick: the wing pumps written and read back, the centre pumps named for the Captain
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, events,
            wing.Select(p => (p.Key, (double)p.Off)).Append((left, 0.0)).Append((right, 0.0)).ToArray());
        await Line("BEFORE_START", "BS_FUELPUMPS").CheckAction!(exec, state);
        Assert.Equal(wing.Select(p => $"set {EventOf(p.Key)} 1"), io.Sent);
        Assert.Equal(new[] { "Captain action required: Check Center tank pump L and Center tank pump R ON" }, speech.All);
    }

    /// <summary>
    /// One centre pump's echo already On, the other's Off (today's behaviour, pinned): the flow step is the Captain's as a
    /// whole, so neither centre pump is sent, and the Captain is asked to check both, in the step's own words; the wing
    /// pumps are still written and read back, and the line stays unticked and out of the latch. A hand tick of the same
    /// line goes switch by switch: the pump whose echo differs is sent and said so, the other named for the Captain.
    /// </summary>
    [Fact]
    public async Task One_centre_pump_echo_already_on_hands_the_whole_step_to_the_captain()
    {
        const string left = "A330_FUEL_CTR_L", right = "A330_FUEL_CTR_R";
        var wing = Keys.FuelPumps.Where(p => p.Key is not (left or right)).ToArray();
        var events = Keys.FuelPumps.Select(p => EventOf(p.Key)).ToArray();
        // the centre pumps' echo: 0 is On, 1 is Off
        var cached = wing.Select(p => (p.Key, (double)p.Off)).Append((left, 0.0)).Append((right, 1.0)).ToArray();

        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, events, cached);
        var (flow, checklist) = await RunSteps(exec, state, speech, "BEFORE_START", "BS_FUELPUMPS_WING", "BS_FUELPUMPS");
        Assert.Equal(wing.Select(p => $"set {EventOf(p.Key)} 1"), io.Sent);   // the wing pumps only: no centre pump sent
        Assert.All(wing, p => Assert.Equal(p.On, state.GetValue(p.Key)));
        Assert.Equal(new[] { "Before Start flow started", "Fuel pumps: ON", "Captain action required: Check Center tank pumps ON",
            "Before Start flow complete" }, speech.All);
        AssertCaptainChecks(speech, flow, checklist, "BEFORE_START", "BS_FUELPUMPS", "Center tank pumps ON");

        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, events, cached);
        await Line("BEFORE_START", "BS_FUELPUMPS").CheckAction!(exec, state);
        Assert.Equal(wing.Select(p => $"set {EventOf(p.Key)} 1").Append($"set {EventOf(right)} 0"), io.Sent);
        Assert.Equal(new[] { $"{Said(right)} sent, not confirmed.", $"Captain action required: Check {Said(left)} ON" }, speech.All);
    }

    // ---------------------------------------------------------------- an aircraft without centre tank pumps

    // Measured 2026-12-03: the A330-300 (RR) listed 647 input events and neither centre tank pump's (AIRLINER_FUEL_CTR_L,
    // AIRLINER_FUEL_CTR_R); the A330-200 lists 649 with both. The six wing pumps are on both.
    private const string CentreLeft = "A330_FUEL_CTR_L", CentreRight = "A330_FUEL_CTR_R";

    private static (string Key, int On, int Off)[] WingPumps() =>
        Keys.FuelPumps.Where(p => p.Key is not (CentreLeft or CentreRight)).ToArray();

    /// <summary>The input events the wing pumps are written through: every fuel pump's but the centre pumps'.</summary>
    private static string[] WingPumpEvents() => WingPumps().Select(p => EventOf(p.Key)).ToArray();

    private static (string Key, double Value)[] WingPumpsAt(bool on) =>
        WingPumps().Select(p => (p.Key, (double)(on ? p.On : p.Off))).ToArray();

    /// <summary>
    /// The rig over an aircraft whose COMPLETE list of input events is <paramref name="events"/> (an enumeration that has
    /// delivered its last page), with the executor and the evaluator bound as the First Officer window binds them, through
    /// the profile. <see cref="Rig"/> seeds its events with no enumeration behind them: there the list is not known to be
    /// complete, so nothing is decided from an event it lacks.
    /// </summary>
    private static (IniAirbusActionExecutor Exec, S State, GatedSpeechCapture Speech, Aircraft Aircraft) RigListing(
        A330PanelSetTests.FakeIo io, IEnumerable<string> events, params (string Key, double Value)[] cached)
    {
        var sc = SeededSimConnectCache.ListInputEvents(SeededSimConnectCache.ConnectedWith(cached), events);
        foreach (var (k, v) in cached) io.Cache[k] = v;
        var speech = new GatedSpeechCapture();
        var profile = new IniAirbusFoProfile(new A330PanelSetTests.Def(io, A330ControlMap.Embedded), speech);
        var exec = profile.CreateExecutor();
        profile.SetExecutorSimConnect(exec, sc);
        var aircraft = new Aircraft(io, A330ControlMap.Embedded, sc);
        exec.Wait = aircraft.Wait;
        var state = profile.CreateEvaluator();
        profile.BindDataManager(state, sc);
        return (exec, state, speech, aircraft);
    }

    /// <summary>The step left the line alone: unticked, and out of the latch once the flow's group is marked complete as
    /// the window marks it at the end of a flow. The next reading of the aircraft then ticks it from its own state, or
    /// leaves it unticked (<paramref name="stateReadsDone"/>).</summary>
    private static void AssertLineIsLeftToItsOwnState(FlowManager<IniAirbusActionExecutor, S> flow,
        ChecklistManager<IniAirbusActionExecutor, S> checklist, string groupId, string lineId, bool stateReadsDone)
    {
        var item = checklist.FindItem(groupId, lineId)!;
        Assert.Contains(lineId, flow.UnfinishedChecklistItemIds);
        Assert.False(item.IsChecked, $"{lineId} was ticked by the step");
        checklist.MarkGroupComplete(groupId, flow.UnfinishedChecklistItemIds);
        Assert.False(item.IsChecked, $"{lineId} was latched");
        Assert.True(item.ExemptFromCompletionLatch);
        checklist.EvaluateAutoDetection();
        Assert.Equal(stateReadsDone, item.IsChecked);
    }

    /// <summary>
    /// A fuel pump group on an aircraft whose complete list has no centre pump event: the six wing pumps are written and
    /// read back, nothing is sent and nothing is said for the centre pumps, and the group is done, where it said "Center
    /// L and Center R not pressed" and failed. The lines that read the pumps then read from the six wing pumps alone.
    /// A single write to a centre pump is done the same way.
    /// </summary>
    [Fact]
    public async Task A_pump_group_on_an_aircraft_without_centre_pumps_writes_the_wing_pumps_and_is_done()
    {
        var wing = WingPumps();

        // ON, as a hand tick of "Fuel pumps: ALL ON" asks for it
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, _) = RigListing(io, WingPumpEvents(), WingPumpsAt(on: false));
        await Line("BEFORE_START", "BS_FUELPUMPS").CheckAction!(exec, state);
        Assert.Equal(wing.Select(p => $"set {EventOf(p.Key)} 1"), io.Sent);   // each wing pump pressed once, no centre pump
        Assert.Empty(speech.All);
        Assert.Equal(1, state.GetValue(S.FuelPumpsOn));

        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = RigListing(io, WingPumpEvents(), WingPumpsAt(on: false));
        Assert.True(await exec.SetGroupAsync(Keys.FuelPumps.Select(p => (p.Key, p.On)).ToList()), "the group failed");

        // OFF
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = RigListing(io, WingPumpEvents(), WingPumpsAt(on: true));
        Assert.True(await exec.SetGroupAsync(Keys.FuelPumps.Select(p => (p.Key, p.Off)).ToList()), "the group failed");
        Assert.Equal(wing.Length, io.Sent.Count);
        Assert.DoesNotContain(io.Sent, s => s.Contains(EventOf(CentreLeft), StringComparison.Ordinal) || s.Contains(EventOf(CentreRight), StringComparison.Ordinal));
        Assert.Empty(speech.All);
        Assert.Equal(1, state.GetValue(S.FuelPumpsOff));

        // one write
        io = new A330PanelSetTests.FakeIo();
        (exec, _, speech, _) = RigListing(io, WingPumpEvents());
        Assert.True(await exec.Set(CentreLeft, 0), "a write to a pump the aircraft lacks was not done");
        Assert.Empty(io.Sent);
        Assert.Empty(speech.All);
    }

    /// <summary>
    /// Only a control declared as one not every aircraft has (<see cref="IniAirbusKeys.VariantControls"/>) is ever left out
    /// without a word. Any other control whose input event the complete list lacks is refused as before, named after its
    /// group, so an input event renamed by an aircraft update is never passed over in silence.
    /// </summary>
    [Fact]
    public async Task A_missing_input_event_of_any_other_control_is_still_refused_aloud()
    {
        var wing = WingPumps();
        string missing = wing[0].Key;

        // the complete list lacks one wing pump's event, and both centre pumps'
        var io = new A330PanelSetTests.FakeIo();
        var (exec, _, speech, _) = RigListing(io, WingPumpEvents().Except(new[] { EventOf(missing) }), WingPumpsAt(on: false));
        Assert.False(await exec.SetGroupAsync(Keys.FuelPumps.Select(p => (p.Key, p.On)).ToList()));
        Assert.Equal(wing.Skip(1).Select(p => $"set {EventOf(p.Key)} 1"), io.Sent);
        Assert.Equal(new[] { $"{Said(missing)} not pressed; the others went through." }, speech.All);

        // one write of a control that is not declared, on a complete list with no event at all
        io = new A330PanelSetTests.FakeIo();
        (exec, _, speech, _) = RigListing(io, Array.Empty<string>(), ("A330_PACK1", 0));
        Assert.False(await exec.Set("A330_PACK1", 1), "a write with no input event was done");
        Assert.Empty(io.Sent);
    }

    /// <summary>
    /// The pumps left out are not "the others" of a group whose every other switch was refused: with no pump event in the
    /// complete list, the six wing pumps are named as not pressed and nothing is said to have gone through.
    /// </summary>
    [Fact]
    public async Task With_every_other_pump_refused_nothing_is_said_to_have_gone_through()
    {
        var wing = WingPumps();
        var io = new A330PanelSetTests.FakeIo();
        var (exec, _, speech, _) = RigListing(io, Array.Empty<string>(), WingPumpsAt(on: false));
        Assert.False(await exec.SetGroupAsync(Keys.FuelPumps.Select(p => (p.Key, p.On)).ToList()));
        Assert.Empty(io.Sent);
        Assert.Equal(new[] { IniAirbusActionExecutor.NotPressedSentence(wing.Select(p => Said(p.Key)).ToArray(), groupSize: wing.Length) }, speech.All);
        Assert.EndsWith(" not pressed.", speech.All.Single(), StringComparison.Ordinal);
    }

    /// <summary>
    /// While the list of input events is not known to be complete (here: seeded with no enumeration behind it), an event
    /// it lacks is no proof that the aircraft lacks the control: a centre pump write is refused and named as before, and
    /// the lines that read the pumps never read done.
    /// </summary>
    [Fact]
    public async Task While_the_list_is_not_known_to_be_complete_a_centre_pump_write_is_refused_as_before()
    {
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, WingPumpEvents(), WingPumpsAt(on: false));
        Assert.False(await exec.SetGroupAsync(Keys.FuelPumps.Select(p => (p.Key, p.On)).ToList()));
        Assert.Equal(new[] { $"{Said(CentreLeft)} and {Said(CentreRight)} not pressed; the others went through." }, speech.All);
        Assert.True(double.IsNaN(state.GetValue(S.FuelPumpsOn)));

        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, WingPumpEvents(), WingPumpsAt(on: false));
        await RunSteps(exec, state, speech, "BEFORE_START", "BS_FUELPUMPS_WING", "BS_FUELPUMPS");
        Assert.Contains("Skipping: Center tank pumps: ON", speech.All);
    }

    /// <summary>
    /// On an aircraft whose complete list has both centre pump events, nothing changes: the centre pump step sends them,
    /// says "sent, not confirmed" and ticks its line, and the lines that read the pumps never read done from the wing
    /// pumps alone.
    /// </summary>
    [Fact]
    public async Task On_an_aircraft_that_lists_the_centre_pumps_they_are_written_as_before()
    {
        var events = Keys.FuelPumps.Select(p => EventOf(p.Key)).ToArray();
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, _) = RigListing(io, events, WingPumpsAt(on: true).Append((CentreLeft, 1.0)).Append((CentreRight, 1.0)).ToArray());
        var (flow, checklist) = await RunSteps(exec, state, speech, "BEFORE_START", "BS_FUELPUMPS_WING", "BS_FUELPUMPS");
        Assert.Equal(new[] { $"set {EventOf(CentreLeft)} 0", $"set {EventOf(CentreRight)} 0" }, io.Sent);
        Assert.Contains($"{Said(CentreLeft)} and {Said(CentreRight)} sent, not confirmed.", speech.All);
        Assert.True(checklist.FindItem("BEFORE_START", "BS_FUELPUMPS")!.IsChecked);
        Assert.DoesNotContain("BS_FUELPUMPS", flow.UnfinishedChecklistItemIds);
        Assert.True(double.IsNaN(state.GetValue(S.FuelPumpsOn)));
    }

    /// <summary>
    /// Before Start's "Center tank pumps: ON" and Shutdown's "Center tank pumps: OFF" on an aircraft whose complete list has no
    /// centre pump event: the step passes without a word in every case. Nothing is sent, and nothing is said of it: not
    /// its label, not "Skipping", and not the Captain check its two other rules would say (the pumps' own reads already at
    /// the position; the wing pump step before it not completed), which would ask the Captain to check pumps the aircraft
    /// does not have. Its line is not ticked by the step and stays out of the latch, so it ticks from its own state, the
    /// six wing pumps, and never over a wing pump that did not move.
    /// </summary>
    [Fact]
    public async Task The_centre_pump_step_passes_without_a_word_on_an_aircraft_without_centre_pumps()
    {
        var wing = WingPumps();
        static bool OfTheCentrePumps(string line) => line.Contains("Center", StringComparison.Ordinal)
            || line.StartsWith("Captain action", StringComparison.Ordinal) || line.Contains("sent, not confirmed", StringComparison.Ordinal);

        // Before Start over wing pumps that read Off: they are written and read back, and the line then ticks from them
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = RigListing(io, WingPumpEvents(), WingPumpsAt(on: false));
        var (flow, checklist) = await RunSteps(exec, state, speech, "BEFORE_START", "BS_FUELPUMPS_WING", "BS_FUELPUMPS");
        Assert.Equal(wing.Select(p => $"set {EventOf(p.Key)} 1"), io.Sent);
        Assert.Equal(new[] { "Before Start flow started", "Fuel pumps: ON", "Before Start flow complete" }, speech.All);
        AssertLineIsLeftToItsOwnState(flow, checklist, "BEFORE_START", "BS_FUELPUMPS", stateReadsDone: true);

        // the wing pumps already On, and the centre pumps' own reads holding On (0): no Captain check for them
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, aircraft) = RigListing(io, WingPumpEvents(), WingPumpsAt(on: true).Append((CentreLeft, 0.0)).Append((CentreRight, 0.0)).ToArray());
        (flow, checklist) = await RunSteps(exec, state, speech, "BEFORE_START", "BS_FUELPUMPS_WING", "BS_FUELPUMPS");
        Assert.Empty(io.Sent);
        Assert.Equal(new[] { "Before Start flow started", "Already set: Fuel pumps: ON", "Before Start flow complete" }, speech.All);
        AssertLineIsLeftToItsOwnState(flow, checklist, "BEFORE_START", "BS_FUELPUMPS", stateReadsDone: true);

        // a wing pump that never moves: its step fails and says so; nothing is said of the centre pumps, and the line
        // stays unticked
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, aircraft) = RigListing(io, WingPumpEvents(), WingPumpsAt(on: false));
        aircraft.Stuck.Add(wing[0].Key);
        (flow, checklist) = await RunSteps(exec, state, speech, "BEFORE_START", "BS_FUELPUMPS_WING", "BS_FUELPUMPS");
        Assert.Contains($"{Said(wing[0].Key)} not set; the others went through.", speech.All);
        Assert.Contains("Skipping: Fuel pumps: ON", speech.All);
        Assert.DoesNotContain(speech.All, OfTheCentrePumps);
        AssertLineIsLeftToItsOwnState(flow, checklist, "BEFORE_START", "BS_FUELPUMPS", stateReadsDone: false);

        // Shutdown over wing pumps that read On
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, aircraft) = RigListing(io, WingPumpEvents(), WingPumpsAt(on: true));
        (flow, checklist) = await RunSteps(exec, state, speech, "SHUTDOWN", "SD_FUELPUMPS_OFF_WING", "SD_FUELPUMPS_OFF");
        Assert.Equal(wing.Length, io.Sent.Count);
        Assert.DoesNotContain(speech.All, OfTheCentrePumps);
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Skipping", StringComparison.Ordinal));
        Assert.Equal(1, state.GetValue(S.FuelPumpsOff));
        AssertLineIsLeftToItsOwnState(flow, checklist, "SHUTDOWN", "SD_FUELPUMPS_OFF", stateReadsDone: true);
    }

    /// <summary>
    /// The steps that may pass as not fitted are exactly the two that write nothing but controls not every aircraft has
    /// (<see cref="IniAirbusKeys.VariantControls"/>): Before Start's and Shutdown's centre pump steps. Each passes only
    /// when the aircraft has none of the controls it writes, and no step requires one of them (a step that did would be
    /// skipped aloud after its silent pass).
    /// </summary>
    [Fact]
    public void Only_the_steps_that_write_nothing_but_controls_not_every_aircraft_has_may_pass_as_not_fitted()
    {
        var noneFitted = new S(Keys) { Fitted = key => !Keys.VariantControls.Contains(key) };
        var oneFitted = new S(Keys) { Fitted = key => key != Keys.VariantControls[0] };
        var allFitted = new S(Keys);
        var silent = new List<string>();
        foreach (var f in IniAirbusFlowDefinitions.Build(Keys))
        {
            foreach (var s in f.Steps)
            {
                var keys = s.ActionType is FlowStepActionType.SetSwitch or FlowStepActionType.SetSwitchMultiple
                    ? StepWrites(s).Select(w => w.Key).ToArray() : Array.Empty<string>();
                if (!keys.Any(Keys.VariantControls.Contains))
                {
                    Assert.True(s.NotFittedWhen == null, $"{f.Id}.{s.Id} may pass as not fitted and writes no control an aircraft may lack");
                    continue;
                }
                Assert.True(keys.All(Keys.VariantControls.Contains), $"{f.Id}.{s.Id} mixes controls every aircraft has with ones it may lack");
                Assert.True(s.NotFittedWhen != null, $"{f.Id}.{s.Id} does not pass in silence on an aircraft without its controls");
                Assert.True(s.NotFittedWhen!(noneFitted));
                Assert.False(s.NotFittedWhen!(oneFitted), $"{f.Id}.{s.Id} passes although the aircraft has one of its controls");
                Assert.False(s.NotFittedWhen!(allFitted));
                silent.Add(s.Id);
            }
            Assert.DoesNotContain(f.Steps, s => s.RequiresStepId != null && silent.Contains(s.RequiresStepId));
        }
        Assert.Equal(new[] { "BS_FUELPUMPS", "SD_FUELPUMPS_OFF" }, silent);
    }

    /// <summary>
    /// A hand tick's Captain check names the position wanted, as its flow step's does ("... Check Center tank pumps ON"),
    /// never the control alone: the pilot hears what to check it for. Several at one position say it once, after them
    /// ("Center tank pump L and Center tank pump R ON"); several at different positions say each its own. The centre pumps
    /// are the only echo reads left that a hand tick checks (a hand tick of them:
    /// <see cref="An_echo_already_at_the_wanted_position_asks_the_captain_to_check"/>).
    /// </summary>
    [Fact]
    public void A_hand_tick_captain_check_names_the_position()
    {
        // the words, in any culture
        Assert.Equal("Center tank pump L and Center tank pump R ON", TestCulture.Run("de-DE",
            () => IniAirbusActionExecutor.CheckedWhat(new[] { ("Center tank pump L", (string?)"On"), ("Center tank pump R", (string?)"On") })));
        Assert.Equal("Center tank pump L ON and Center tank pump R OFF", TestCulture.Run("sv-SE",
            () => IniAirbusActionExecutor.CheckedWhat(new[] { ("Center tank pump L", (string?)"On"), ("Center tank pump R", (string?)"Off") })));
        Assert.Equal("Altitude reporting", IniAirbusActionExecutor.CheckedWhat(new[] { ("Altitude reporting", (string?)null) }));
    }

    // ---------------------------------------------------------------- recorder ground control (measured 2026-11-30)

    private const string GndCtl = "A330_CVR_GND_CTL";

    /// <summary>
    /// Recorder ground control is read back on its own state, INI_GND_CTL, which followed the switch both ways within 2 s
    /// (measured 2026-11-30, the owner's run): no longer an echo read (defect 14), it is the First Officer's read for the
    /// control (<see cref="IniAirbusKeys.StateReads"/>), registered OnRequest and silent, as the First Officer's other
    /// reads. Over Auto the Preflight step presses GND CTL to On once and is done once INI_GND_CTL reads On, here a second
    /// later: nothing "sent, not confirmed", no "Skipping", and its line ticks from INI_GND_CTL. A switch whose state never
    /// moves fails the step once the switch window has passed ("Skipping", the line out of the latch); so does a write the
    /// panel never sends because the switch's own input event already reads On, never done from that echo.
    /// </summary>
    [Fact]
    public async Task Recorder_ground_control_is_read_back_on_its_own_state()
    {
        var def = new IniA330Definition();
        Assert.DoesNotContain(GndCtl, Keys.EchoReads);
        Assert.Equal(IniAirbusKeys.GndCtlRead, Keys.ReadKeyOf(GndCtl));
        var read = def.GetVariables()[IniAirbusKeys.GndCtlRead];
        Assert.Equal(("INI_GND_CTL", MSFSBlindAssist.SimConnect.UpdateFrequency.OnRequest, false),
            (read.Name, read.UpdateFrequency, read.IsAnnounced));
        Assert.Contains(IniAirbusKeys.GndCtlRead, new S(Keys).OnRequestPollFields);
        Assert.Null(def.FoWriteRoute(IniAirbusKeys.GndCtlRead));   // read only
        var line = Line("PREFLIGHT", "PF_GNDCTL");
        Assert.Equal(1, Reading((IniAirbusKeys.GndCtlRead, 1)).GetValue(line.StateFieldName!));
        Assert.True(double.IsNaN(Reading((GndCtl, 1)).GetValue(line.StateFieldName!)), "the line reads the switch's echo");

        // the write lands: INI_GND_CTL reads On a second later
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(GndCtl) },
            (GndCtl, 0), (IniAirbusKeys.GndCtlRead, 0));
        aircraft.LagMs = 1000;
        var (flow, checklist) = await RunSteps(exec, state, speech, "PREFLIGHT", "PF_GNDCTL");
        Assert.Equal(new[] { $"set {EventOf(GndCtl)} 1" }, io.Sent);
        Assert.True(aircraft.Waited >= 1000, "the step was done before INI_GND_CTL read On");
        Assert.Equal(1, state.GetValue(IniAirbusKeys.GndCtlRead));
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Skipping", StringComparison.Ordinal) || l.Contains(" sent, ", StringComparison.Ordinal));
        Assert.True(checklist.FindItem("PREFLIGHT", "PF_GNDCTL")!.IsChecked, "the read-back did not tick the line");
        Assert.DoesNotContain("PF_GNDCTL", flow.UnfinishedChecklistItemIds);

        // INI_GND_CTL never moves: failed once the switch window has passed, the line out of the latch
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(GndCtl) },
            (GndCtl, 0), (IniAirbusKeys.GndCtlRead, 0));
        aircraft.Stuck.Add(IniAirbusKeys.GndCtlRead);
        (flow, checklist) = await RunSteps(exec, state, speech, "PREFLIGHT", "PF_GNDCTL");
        Assert.Equal(new[] { $"set {EventOf(GndCtl)} 1" }, io.Sent);
        Assert.Contains("Skipping: Recorder ground control: ON", speech.All);
        Assert.Contains("PF_GNDCTL", flow.UnfinishedChecklistItemIds);
        Assert.False(checklist.FindItem("PREFLIGHT", "PF_GNDCTL")!.IsChecked);
        Assert.InRange(aircraft.Waited, IniAirbusActionExecutor.SwitchReadBackMs,
            IniAirbusActionExecutor.SwitchReadBackMs + IniAirbusActionExecutor.ReadBackPollMs);

        // its echo already On over a state of Auto: the panel sends nothing, and the step fails, never done from the echo
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(GndCtl) },
            (GndCtl, 1), (IniAirbusKeys.GndCtlRead, 0));
        (flow, _) = await RunSteps(exec, state, speech, "PREFLIGHT", "PF_GNDCTL");
        Assert.Empty(io.Sent);
        Assert.Contains("Skipping: Recorder ground control: ON", speech.All);
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Captain action required", StringComparison.Ordinal));
        Assert.Contains("PF_GNDCTL", flow.UnfinishedChecklistItemIds);
    }

    /// <summary>
    /// A recorder already On (INI_GND_CTL reads 1 before the step) is already set: nothing is sent, whatever its echo reads,
    /// and the line is done from its state. A hand tick then presses nothing (FO-12).
    /// </summary>
    [Fact]
    public async Task An_already_on_recorder_is_already_set()
    {
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(GndCtl) },
            (GndCtl, 0), (IniAirbusKeys.GndCtlRead, 1));
        var (flow, _) = await RunSteps(exec, state, speech, "PREFLIGHT", "PF_GNDCTL");
        Assert.Empty(io.Sent);
        Assert.Contains("Already set: Recorder ground control: ON", speech.All);
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Skipping", StringComparison.Ordinal)
            || l.StartsWith("Captain action required", StringComparison.Ordinal));
        Assert.DoesNotContain("PF_GNDCTL", flow.UnfinishedChecklistItemIds);
        Assert.True(Done(Line("PREFLIGHT", "PF_GNDCTL"), state));
        Assert.Equal(0, aircraft.Waited);

        // a hand tick over a recorder already On presses nothing (FO-12)
        io = new A330PanelSetTests.FakeIo();
        (exec, state, _, _) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(GndCtl) }, (GndCtl, 0), (IniAirbusKeys.GndCtlRead, 1));
        var hand = new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, IniAirbusChecklistDefinitions.Build(Keys));
        Assert.True(hand.ToggleItem("PREFLIGHT", "PF_GNDCTL"));
        Assert.False(hand.FindItem("PREFLIGHT", "PF_GNDCTL")!.AwaitingActionConfirmation, "a tick over a recorder already On ran its action");
        Assert.Empty(io.Sent);
    }

    // ---------------------------------------------------------------- the fire tests (measured 2026-11-30)

    /// <summary>The hold the map gives a held key, which the panel's own press holds it for (the definition's PushEvent:
    /// the key's _Push, then its _Release after the hold).</summary>
    private static int HoldOf(string key) => MapControls()[key].HoldMs!.Value;

    /// <summary>The engine fire test: the aircraft's one engine fire test key, lit on INI_ENG_FIRE_TEST.</summary>
    [Fact]
    public Task The_engine_fire_test_is_held_and_read_back() =>
        AFireTestIsHeldAndReadBack("PF_FIRE_ENG", "A330_ENG_FIRE_TEST", "Engine fire test", "INI_ENG_FIRE_TEST");

    /// <summary>The APU fire test (AIRLINER_APU_AGENT_TEST), lit on INI_APU_FIRE_TEST.</summary>
    [Fact]
    public Task The_apu_fire_test_is_held_and_read_back() =>
        AFireTestIsHeldAndReadBack("PF_FIRE_APU", "A330_APU_FIRE_TEST", "APU fire test", "INI_APU_FIRE_TEST");

    /// <summary>
    /// A fire test is the First Officer's, as the Fenix's are (measured 2026-11-30 on the ground, the owner's run: the held
    /// key lit its test with the master warning and its ECAM page, and the release cleared them). Its Preflight step, said
    /// in the A32NX's words, presses the key through the panel's own press, held for the map's hold (3 s, as the Fenix's and as
    /// long as the panel's button holds it), and is done once the test reads lit during the hold, here a second in; the step lasts the
    /// whole hold, so the key is released before the flow goes on. The test's state is a First Officer read (OnRequest,
    /// silent). Its line is an action line, as the Fenix's, whose tick does the same, with nothing said when it lights.
    /// </summary>
    private static async Task AFireTestIsHeldAndReadBack(string stepId, string key, string name, string variable)
    {
        var def = new IniA330Definition();
        string read = Keys.ReadKeyOf(key);
        var row = def.GetVariables()[read];
        Assert.Equal((variable, MSFSBlindAssist.SimConnect.UpdateFrequency.OnRequest, false), (row.Name, row.UpdateFrequency, row.IsAnnounced));
        Assert.Contains(read, new S(Keys).OnRequestPollFields);
        Assert.Null(def.FoWriteRoute(read));   // read only
        Assert.Contains(key, Keys.WriteKeys());
        Assert.Equal(name, Said(key));   // what a test that never lights names it by
        int hold = HoldOf(key);
        Assert.Equal(3000, hold);   // 3 s, as the Fenix's (the owner, 2026-12-01: 5 s was too long against the A320s)
        var route = def.FoWriteRoute(key);
        Assert.True(route is { Calc: true, InputEvent: null, Toggle: false } r && r.HoldMs == hold, $"route {route}");

        var step = FlowStep("PREFLIGHT", stepId);
        Assert.Equal((name, FlowStepActionType.SetSwitch, key, 1), (step.Label, step.ActionType, step.EventName, step.TargetValue));
        Assert.Equal(new[] { stepId }, step.LinkedChecklistItemIds);
        var line = Line("PREFLIGHT", stepId);
        Assert.Equal((name, ChecklistItemType.Actionable), (line.Label, line.Type));
        Assert.Equal(new[] { (key, 1) }, await ActionWrites(line));

        // the flow: lit a second into the hold, done at its end
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (read, 0));
        exec.CalcCanLand = _ => true;
        aircraft.LagMs = 1000;
        var (flow, checklist) = await RunSteps(exec, state, speech, "PREFLIGHT", stepId);
        Assert.Equal(new[] { $"press {EventOf(key)} {hold}" }, io.Sent);
        Assert.Equal(1, state.GetValue(read));
        Assert.Equal(hold, aircraft.Waited);
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Skipping", StringComparison.Ordinal)
            || l.Contains("did not light", StringComparison.Ordinal));
        Assert.True(checklist.FindItem("PREFLIGHT", stepId)!.IsChecked, $"{stepId} was not ticked");
        Assert.DoesNotContain(stepId, flow.UnfinishedChecklistItemIds);

        // a hand tick: the same held press, read back the same way, nothing said
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (read, 0));
        exec.CalcCanLand = _ => true;
        await line.CheckAction!(exec, state);
        Assert.Equal(new[] { $"press {EventOf(key)} {hold}" }, io.Sent);
        Assert.Equal(hold, aircraft.Waited);
        Assert.Empty(speech.All);
    }

    /// <summary>
    /// A fire test that never lights during its hold fails its step, said aloud: the First Officer names it ("Engine Fire
    /// Test did not light.") before the flow's "Skipping", and the line stays out of the latch. The key is held to the end
    /// all the same, so it is released before the flow goes on. A hand tick says it too: an action line has no state to
    /// revert, so nothing else would. A test whose state is unread is no light either.
    /// </summary>
    [Theory]
    [InlineData("PF_FIRE_ENG", "A330_ENG_FIRE_TEST")]
    [InlineData("PF_FIRE_APU", "A330_APU_FIRE_TEST")]
    public async Task A_fire_test_that_never_lights_fails(string stepId, string key)
    {
        string read = Keys.ReadKeyOf(key);
        Assert.NotEqual(key, read);
        int hold = HoldOf(key);
        string notLit = $"{Said(key)} did not light.";

        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (read, 0));
        exec.CalcCanLand = _ => true;
        aircraft.Stuck.Add(read);
        var (flow, checklist) = await RunSteps(exec, state, speech, "PREFLIGHT", stepId);
        Assert.Equal(new[] { $"press {EventOf(key)} {hold}" }, io.Sent);
        Assert.Equal(hold, aircraft.Waited);
        int said = speech.All.IndexOf(notLit), skipped = speech.All.IndexOf($"Skipping: {FlowStep("PREFLIGHT", stepId).Label}");
        Assert.True(said >= 0 && skipped > said, "the test that never lit was not named before the skip: " + string.Join(" | ", speech.All));
        Assert.Contains(stepId, flow.UnfinishedChecklistItemIds);
        Assert.False(checklist.FindItem("PREFLIGHT", stepId)!.IsChecked);

        // a hand tick
        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (read, 0));
        exec.CalcCanLand = _ => true;
        aircraft.Stuck.Add(read);
        await Line("PREFLIGHT", stepId).CheckAction!(exec, state);
        Assert.Equal(new[] { notLit }, speech.All);

        // the test's state unread
        io = new A330PanelSetTests.FakeIo();
        (exec, _, speech, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>());
        exec.CalcCanLand = _ => true;
        aircraft.Stuck.Add(read);
        Assert.False(await exec.Set(key, 1), "a test whose state is unread was done");
        Assert.Equal(new[] { notLit }, speech.All);
    }

    /// <summary>
    /// A held key is never left held. The panel's own press, lit or not, is the key's _Push and its _Release after the
    /// map's hold (the definition's PushEvent), and the step lasts that hold (above). A First Officer window closed mid-hold
    /// (an aircraft switch, app exit) releases it at once, through the panel's calculator path, as the other profiles'
    /// held presses are (ReleaseHeldPresses): on app exit MainForm disconnects right after closing the window, and a
    /// release left to the hold's own timer would leave the fire bell ringing. Released once; a hold that ended on its own
    /// leaves nothing for the window to send. The T.O CONFIG test, a held key of the same path, likewise.
    /// </summary>
    [Theory]
    [InlineData("A330_ENG_FIRE_TEST")]
    [InlineData("A330_APU_FIRE_TEST")]
    [InlineData("A330_TO_CONFIG")]
    public async Task A_held_test_key_is_always_released(string key)
    {
        string ev = EventOf(key);
        string press = $"press {ev} {HoldOf(key)}", release = $"calc (>B:{ev}_Release)";
        var seed = Keys.StateReads.TryGetValue(key, out var read) ? new[] { (read, 1.0) } : Array.Empty<(string, double)>();

        // the window closes a second into the hold
        var io = new A330PanelSetTests.FakeIo();
        var (exec, _, _, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), seed);
        exec.CalcCanLand = _ => true;
        IFoActionExecutor window = exec;
        int waited = 0;
        exec.Wait = ms => { waited += ms; if (waited == 1000) window.ReleaseHeldPresses(); return aircraft.Wait(ms); };
        await exec.Set(key, 1);
        Assert.Equal(new[] { press, release }, io.Sent);
        window.ReleaseHeldPresses();
        Assert.Equal(new[] { press, release }, io.Sent);   // once

        // the hold ends on its own: the panel's press releases the key; nothing is left for the window to send
        io = new A330PanelSetTests.FakeIo();
        (exec, _, _, _) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), seed);
        exec.CalcCanLand = _ => true;
        Assert.True(await exec.Set(key, 1));
        ((IFoActionExecutor)exec).ReleaseHeldPresses();
        Assert.Equal(new[] { press }, io.Sent);
    }

    /// <summary>
    /// Before Start's FCU knob pushes (defect 14) have nothing the app reads back yet: of plan 05's managed reads only the
    /// speed's (A330_M_SPD_MANAGED) is registered, unmeasured on the ground, and the heading and the altitude have none;
    /// the speed read is Task 4's first lead. Each press is said "sent, not confirmed", never "set", with no wait on a
    /// read, and the flow's send ticks its line. With the calculator path down each is refused: the flow says "Skipping"
    /// and the line stays out of the latch.
    /// </summary>
    [Fact]
    public async Task An_fcu_push_is_said_sent_not_confirmed()
    {
        string[] steps = { "BS_FCUSPD", "BS_FCUHDG", "BS_FCUALT" };
        string[] keys = { "A330_SPD_PUSH", "A330_HDG_PUSH", "A330_ALT_PUSH" };
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>());
        exec.CalcCanLand = _ => true;
        var (flow, checklist) = await RunSteps(exec, state, speech, "BEFORE_START", steps);
        foreach (var key in keys) Assert.Contains($"{Said(key)} sent, not confirmed.", speech.All);
        Assert.DoesNotContain(speech.All, l => l.StartsWith("Skipping", StringComparison.Ordinal));
        Assert.Equal(0, aircraft.Waited);   // never read back
        Assert.All(steps, id => Assert.True(checklist.FindItem("BEFORE_START", id)!.IsChecked, $"the flow's send did not tick {id}"));

        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, _) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>());
        exec.CalcCanLand = _ => false;
        (flow, _) = await RunSteps(exec, state, speech, "BEFORE_START", steps);
        Assert.Contains("Skipping: FCU speed: managed", speech.All);
        Assert.DoesNotContain(speech.All, l => l.Contains(" sent, ", StringComparison.Ordinal));
        Assert.All(steps, id => Assert.Contains(id, flow.UnfinishedChecklistItemIds));
    }

    /// <summary>
    /// The rudder trim reset is pressed as the panel presses a key with a press value: one set of that value through its
    /// input event, with no calculator line, so a calculator path that is down does not refuse it, and an aircraft with
    /// no such input event does. Its press is the step: nothing is said and nothing is read back.
    /// </summary>
    [Fact]
    public async Task The_rudder_trim_reset_is_pressed_through_its_input_event()
    {
        const string reset = "A330_RUD_TRIM_RESET";
        var io = new A330PanelSetTests.FakeIo();
        var (exec, _, speech, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(reset) });
        exec.CalcCanLand = _ => false;
        Assert.True(await exec.ExecuteStepAsync(FlowStep("AFTER_START", "AS_RUDDERTRIM")), "the reset was refused");
        Assert.Equal(new[] { $"set {EventOf(reset)} 1" }, io.Sent);
        Assert.Empty(speech.All);
        Assert.Equal(0, aircraft.Waited);

        io = new A330PanelSetTests.FakeIo();
        (exec, _, _, _) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>());
        exec.CalcCanLand = _ => true;
        Assert.False(await exec.ExecuteStepAsync(FlowStep("AFTER_START", "AS_RUDDERTRIM")), "a reset with no input event was done");
        Assert.Empty(io.Sent);
    }

    /// <summary>The step said the Captain check, and only that of it: not failed ("Skipping"), not "left as", not "sent";
    /// the flow went on to its end; the line is unticked, out of the latch, and stays unticked once the flow's group is
    /// marked complete.</summary>
    private static void AssertCaptainChecks(GatedSpeechCapture speech, FlowManager<IniAirbusActionExecutor, S> flow,
        ChecklistManager<IniAirbusActionExecutor, S> checklist, string groupId, string lineId, string what)
    {
        string all = string.Join(" | ", speech.All);
        Assert.True(speech.All.Contains($"Captain action required: Check {what}"), $"{lineId}: the Captain was not asked to check {what}: {all}");
        Assert.False(speech.All.Any(l => l.StartsWith("Skipping", StringComparison.Ordinal) || l.Contains(" left as ", StringComparison.Ordinal)
            || l.Contains(" sent, ", StringComparison.Ordinal) || l.Contains("flow stopped", StringComparison.Ordinal)), $"{lineId}: {all}");
        Assert.Contains(speech.All, l => l.EndsWith("flow complete", StringComparison.Ordinal));
        Assert.Contains(lineId, flow.UnfinishedChecklistItemIds);
        Assert.False(checklist.FindItem(groupId, lineId)!.IsChecked, $"{lineId} was ticked");
        checklist.MarkGroupComplete(groupId, flow.UnfinishedChecklistItemIds);
        var item = checklist.FindItem(groupId, lineId)!;
        Assert.False(item.IsChecked, $"{lineId} was latched");
        Assert.True(item.ExemptFromCompletionLatch);
    }

    // ---------------------------------------------------------------- the ECAM pages (defects 5 and 6)

    /// <summary>The ECAM pages the First Officer presses whose key the generated map names no page for, with the page
    /// measured in the simulator and the measurement. The map is plan 04's and stays as it is; the First Officer reads
    /// such a press back by the measured page (<see cref="IniAirbusKeys.MeasuredEcamPage"/>).</summary>
    internal static readonly (string Page, int Shows, string Measured)[] EcamPagesMeasured =
    {
        ("STS", 14, "measured 2026-11-30 on the ground (plan 06 Task 4): AIRLINER_ECAM_STS took INI_ECAM_ACTIVE_PAGE from 11 "
            + "(door) to 14, the number the page row names Status; the map's A330_ECAM_STS has no selects"),
    };

    /// <summary>
    /// Every ECAM page the First Officer presses is read back by the number the map's key selects (its <c>selects</c>,
    /// on the variable its <c>state</c> names, the one the system display page row reads), never by a table of the
    /// executor's own; a key the map names no page for is read back by the page measured for it, on
    /// <see cref="EcamPagesMeasured"/>, and by none if it has none.
    /// </summary>
    [Fact]
    public async Task Every_ecam_page_the_first_officer_presses_is_one_the_map_names()
    {
        var map = MapControls();
        string pageVar = A330ControlMap.ParseReadKind(map[Keys.EcamPageRead].Read!).name;
        var exec = new IniAirbusActionExecutor(Keys);
        exec.SetDefinition(new IniA330Definition());
        var listed = EcamPagesMeasured.ToDictionary(p => p.Page, p => p.Shows);
        var pressed = (await AllWrites()).Select(w => w.Key)
            .Where(k => k.StartsWith(IniAirbusActionExecutor.EcamPagePrefix, StringComparison.Ordinal))
            .Select(k => k[IniAirbusActionExecutor.EcamPagePrefix.Length..]).ToHashSet();
        Assert.NotEmpty(pressed);

        var problems = new List<string>();
        foreach (var page in pressed.Order())
        {
            var key = map[Keys.EcamKey(page)];
            int? named = key.State is { Length: > 0 } state && A330ControlMap.ParseReadKind(state).name == pageVar
                && key.Selects is double n ? (int)n : null;
            int? reads = exec.EcamPageFor(page);
            if (named != null)
            {
                if (reads != named) problems.Add($"ECAM_PAGE_{page}: the First Officer reads page {reads}, the map's {key.Key} selects {named}");
                if (listed.ContainsKey(page)) problems.Add($"EcamPagesMeasured lists {page}, which the map names: drop it");
            }
            else if (!listed.TryGetValue(page, out int measured))
                problems.Add($"ECAM_PAGE_{page}: the map names no page for {key.Key}, and none is measured: measure it, or list it with its measurement");
            else if (reads != measured)
                problems.Add($"ECAM_PAGE_{page}: the First Officer reads page {reads}, the measured page is {measured}");
        }
        foreach (var (page, shows, measuredText) in EcamPagesMeasured)
        {
            if (!pressed.Contains(page)) problems.Add($"EcamPagesMeasured lists {page}, which the First Officer does not press: drop it");
            Assert.Contains("measured 2026-", measuredText, StringComparison.Ordinal);
            Assert.Equal(shows, IniAirbusKeys.MeasuredEcamPage(page));
        }
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
        // the measured status page is the number the page row names Status
        Assert.Equal(IniAirbusKeys.EcamStatusPage, new IniA330Definition().FoPositionValue(Keys.EcamPageRead, "Status"));
    }

    /// <summary>
    /// "ECAM page: door" presses DOOR, and the step is done only once the system display reads the door page (the
    /// number the map's key selects); a page that never shows fails it, once the switch window has passed. A page
    /// already showing is not pressed again (a second press returns the display to automatic). The status page, which
    /// the map names no number for, is read back the same way by its measured page, 14 (2026-11-30), and said nothing
    /// more: no "sent, not confirmed".
    /// </summary>
    [Fact]
    public async Task An_ecam_page_press_reads_its_page_back()
    {
        string door = $"press {EventOf("A330_ECAM_DOOR")} {IniA330Definition.DefaultPushMs}";
        int doorPage = (int)MapControls()["A330_ECAM_DOOR"].Selects!.Value;

        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (Keys.EcamPageRead, 1));
        exec.CalcCanLand = _ => true;
        aircraft.LagMs = 1000;
        Assert.True(await exec.ExecuteStepAsync(FlowStep("PREFLIGHT", "PF_ECAMDOOR")));
        Assert.True(aircraft.Moved && aircraft.Waited >= 1000, "the step was done before the door page showed");
        Assert.Equal(new[] { door }, io.Sent);
        Assert.Equal(doorPage, state.GetValue(Keys.EcamPageRead));

        io = new A330PanelSetTests.FakeIo();
        (exec, _, _, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (Keys.EcamPageRead, 1));
        exec.CalcCanLand = _ => true;
        aircraft.Stuck.Add(Keys.EcamPageRead);
        Assert.False(await exec.ExecuteStepAsync(FlowStep("PREFLIGHT", "PF_ECAMDOOR")), "a page that never showed was done");
        Assert.Equal(new[] { door }, io.Sent);
        Assert.InRange(aircraft.Waited, IniAirbusActionExecutor.SwitchReadBackMs,
            IniAirbusActionExecutor.SwitchReadBackMs + IniAirbusActionExecutor.ReadBackPollMs);

        io = new A330PanelSetTests.FakeIo();
        (exec, _, _, _) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (Keys.EcamPageRead, doorPage));
        exec.CalcCanLand = _ => true;
        Assert.True(await exec.ExecuteStepAsync(FlowStep("SHUTDOWN", "SD_ECAMDOOR")));
        Assert.Empty(io.Sent);

        io = new A330PanelSetTests.FakeIo();
        (exec, state, speech, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (Keys.EcamPageRead, 11));
        exec.CalcCanLand = _ => true;
        aircraft.LagMs = 1000;
        Assert.True(await exec.ExecuteStepAsync(FlowStep("AFTER_START", "AS_ECAMSTS")));
        Assert.True(aircraft.Moved && aircraft.Waited >= 1000, "the step was done before the status page showed");
        Assert.Equal(new[] { $"press {EventOf("A330_ECAM_STS")} {IniA330Definition.DefaultPushMs}" }, io.Sent);
        Assert.Equal(IniAirbusKeys.EcamStatusPage, state.GetValue(Keys.EcamPageRead));
        Assert.Empty(speech.All);

        io = new A330PanelSetTests.FakeIo();
        (exec, _, speech, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (Keys.EcamPageRead, 11));
        exec.CalcCanLand = _ => true;
        aircraft.Stuck.Add(Keys.EcamPageRead);
        Assert.False(await exec.ExecuteStepAsync(FlowStep("AFTER_START", "AS_ECAMSTS")), "a status page that never showed was done");
        Assert.Equal(new[] { $"press {EventOf("A330_ECAM_STS")} {IniA330Definition.DefaultPushMs}" }, io.Sent);
        Assert.DoesNotContain(speech.All, l => l.Contains("sent, not confirmed", StringComparison.Ordinal));
    }

    /// <summary>The page an ECAM key shows: the map's, or the one measured for a key the map names none for.</summary>
    private static int PageShownBy(string page) =>
        MapControls()[Keys.EcamKey(page)].Selects is double n ? (int)n : IniAirbusKeys.MeasuredEcamPage(page)!.Value;

    /// <summary>The ECAM page lines, with their page.</summary>
    public static TheoryData<string, string, string> EcamPageLines() => new()
    {
        { "PREFLIGHT", "PF_ECAMDOOR", "DOOR" },
        { "BEFORE_START", "BS_ECAMAPU", "APU" },
        { "ENGINE_START", "ES_ECAMENG", "ENG" },
        { "AFTER_START", "AS_ECAMSTS", "STS" },
        { "SHUTDOWN", "SD_ECAMDOOR", "DOOR" },
    };

    /// <summary>
    /// An ECAM page line reads its page: INI_ECAM_ACTIVE_PAGE at the number the map's key selects (the status page: its
    /// measured 14), as the press's read-back does; unread while the page read is. So a hand tick whose page never shows is
    /// reverted by its state and said "Unable to complete" (FO-9), never left ticked in silence.
    /// </summary>
    [Theory]
    [MemberData(nameof(EcamPageLines))]
    public async Task An_ecam_page_line_reads_its_page(string groupId, string id, string page)
    {
        var line = Line(groupId, id);
        int number = PageShownBy(page);
        var exec = new IniAirbusActionExecutor(Keys);
        exec.SetDefinition(new IniA330Definition());
        Assert.Equal(number, exec.EcamPageFor(page));
        Assert.Equal(ChecklistItemType.AutoDetectable, line.Type);
        Assert.Equal(RevertBehavior.RevertToState, line.RevertBehavior);
        Assert.True(Done(line, Reading((Keys.EcamPageRead, number))));
        foreach (int other in MapControls().Values.Select(c => c.Selects).OfType<double>().Select(p => (int)p)
                     .Append(IniAirbusKeys.EcamStatusPage).Where(p => p != number))
            Assert.False(Done(line, Reading((Keys.EcamPageRead, other))), $"{id} reads done on page {other}");
        Assert.True(double.IsNaN(Reading().GetValue(line.StateFieldName!)), $"{id} reads an unread page");
        Assert.Equal(new[] { (IniAirbusActionExecutor.EcamPagePrefix + page, 1) }, await ActionWrites(line));
    }

    /// <summary>
    /// A hand tick of "ECAM page: door" through a real ChecklistManager: the door page never shows, so once the tick's grace has
    /// passed the line reverts and ItemActionFailed fires (the window's "Unable to complete: ECAM page: door", FO-9). When the
    /// page shows, the tick stands; when it already shows, the tick presses nothing (FO-12: a second press returns the
    /// display to automatic).
    /// </summary>
    [Fact]
    public async Task A_hand_tick_on_an_ecam_page_that_never_shows_is_unable_to_complete()
    {
        string door = $"press {EventOf("A330_ECAM_DOOR")} {IniA330Definition.DefaultPushMs}";
        int doorPage = (int)MapControls()["A330_ECAM_DOOR"].Selects!.Value;

        async Task<(ChecklistItem<IniAirbusActionExecutor, S> Item, List<string> Failed, A330PanelSetTests.FakeIo Io)> Tick(
            double pageReads, bool stuck)
        {
            var io = new A330PanelSetTests.FakeIo();
            var (exec, state, _, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (Keys.EcamPageRead, pageReads));
            exec.CalcCanLand = _ => true;
            if (stuck) aircraft.Stuck.Add(Keys.EcamPageRead);
            var checklist = new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, IniAirbusChecklistDefinitions.Build(Keys));
            var failed = new List<string>();
            checklist.ItemActionFailed += (_, i) => failed.Add(i.Id);
            Assert.True(checklist.ToggleItem("PREFLIGHT", "PF_ECAMDOOR"));
            var item = checklist.FindItem("PREFLIGHT", "PF_ECAMDOOR")!;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (item.ActionSettling)
            {
                Assert.True(sw.Elapsed < TimeSpan.FromSeconds(20), "the tick's action did not finish");
                await Task.Delay(20);
            }
            // past the tick's revert grace, as FoFailedTickAnnouncementTests steps past it
            item.LastManualCheckUtc = DateTime.UtcNow - TimeSpan.FromSeconds(11);
            item.ClearActionGrace();
            checklist.EvaluateAutoDetection();
            return (item, failed, io);
        }

        var (line, failed, sent) = await Tick(1, stuck: true);
        Assert.Equal(new[] { door }, sent.Sent);
        Assert.Equal(new[] { "PF_ECAMDOOR" }, failed);
        Assert.False(line.IsChecked);

        (line, failed, sent) = await Tick(1, stuck: false);
        Assert.Equal(new[] { door }, sent.Sent);
        Assert.Empty(failed);
        Assert.True(line.IsChecked);

        (line, failed, sent) = await Tick(doorPage, stuck: false);
        Assert.Empty(sent.Sent);
        Assert.Empty(failed);
        Assert.True(line.IsChecked);
    }

    /// <summary>
    /// The status page is left alone while INI_ECAM_ACTIVE_PAGE reads 14, its measured page (2026-11-30, the number the
    /// page row names Status): a second press of a selected key can return the display to another page. Nothing is
    /// pressed and nothing said. Any other page: STS is pressed and read back at 14, with nothing said.
    /// </summary>
    [Fact]
    public async Task A_status_page_already_showing_is_not_pressed_again()
    {
        Assert.Equal(14, IniAirbusKeys.EcamStatusPage);
        Assert.Equal(14, new IniA330Definition().FoPositionValue(Keys.EcamPageRead, "Status"));

        var io = new A330PanelSetTests.FakeIo();
        var (exec, _, speech, _) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (Keys.EcamPageRead, 14));
        exec.CalcCanLand = _ => true;
        Assert.True(await exec.ExecuteStepAsync(FlowStep("AFTER_START", "AS_ECAMSTS")));
        Assert.True(io.Sent.Count == 0, "STS was pressed while the status page showed: " + string.Join(" | ", io.Sent));
        Assert.Empty(speech.All);

        io = new A330PanelSetTests.FakeIo();
        (exec, var state, speech, _) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (Keys.EcamPageRead, 13));
        exec.CalcCanLand = _ => true;
        Assert.True(await exec.ExecuteStepAsync(FlowStep("AFTER_START", "AS_ECAMSTS")));
        Assert.Equal(new[] { $"press {EventOf("A330_ECAM_STS")} {IniA330Definition.DefaultPushMs}" }, io.Sent);
        Assert.Equal(14, state.GetValue(Keys.EcamPageRead));
        Assert.Empty(speech.All);
    }

    // ---------------------------------------------------------------- the start flow's settle time (defect 7)

    /// <summary>
    /// The engine masters and the start selector are read back in their own window (StartReadBackMs, 5 s, provisional
    /// until plan 04's Task 4 measures them in the sim), longer than a switch's and never the shared flow's 2.6 s verify:
    /// no A330 step leaves its read-back to that verify. A selector or a master that reads its position 4.5 s after the
    /// write still opens the start; a light switch that slow fails.
    /// </summary>
    [Fact]
    public async Task The_start_flow_waits_the_measured_settle_time()
    {
        foreach (var f in IniAirbusFlowDefinitions.Build(Keys))
            foreach (var s in f.Steps)
                Assert.True(s.VerifyFieldName == null, $"{f.Id}.{s.Id} is read back by the shared flow's 2.6 s verify");

        var start = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "ENGINE_START").Steps
            .Where(s => s.ActionType == FlowStepActionType.SetSwitch
                && !s.EventName!.StartsWith(IniAirbusActionExecutor.EcamPagePrefix, StringComparison.Ordinal)).ToList();
        Assert.Equal(new[] { "ES_MODE", "ES_ENG1", "ES_ENG2" }, start.Select(s => s.Id));
        // the selector back to NORM is After Start's (AS_MODE_NORM, as the A32NX's): the window goes by the key, so it is
        // read back in the start window too
        start.Add(IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "AFTER_START").Steps.Single(s => s.Id == "AS_MODE_NORM"));
        var windows = new IniAirbusActionExecutor(Keys);
        foreach (var s in start)
            Assert.True(windows.ReadBackWindowMs(s.EventName!) == IniAirbusActionExecutor.StartReadBackMs,
                $"{s.Id} ({s.EventName}) waits {windows.ReadBackWindowMs(s.EventName!)} ms, not the start window");
        Assert.True(IniAirbusActionExecutor.StartReadBackMs > IniAirbusActionExecutor.SwitchReadBackMs);

        string selector = Keys.EngineModeSelector;
        var io = new A330PanelSetTests.FakeIo();
        var (exec, state, _, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(selector) }, (selector, IniAirbusKeys.ModeNorm));
        aircraft.LagMs = 4500;
        Assert.True(await exec.ExecuteStepAsync(FlowStep("ENGINE_START", "ES_MODE")), "a selector that read IGN START 4.5 s after its write stopped the start");
        Assert.Equal(IniAirbusKeys.ModeIgnStart, state.GetValue(selector));

        io = new A330PanelSetTests.FakeIo();
        (exec, state, _, aircraft) = Rig(io, A330ControlMap.Embedded, Array.Empty<string>(), (Keys.Master(2), 0));
        exec.CalcCanLand = _ => true;
        aircraft.LagMs = 4500;
        Assert.True(await exec.ExecuteStepAsync(FlowStep("ENGINE_START", "ES_ENG2")), "a master that read ON 4.5 s after its write stopped the start");
        Assert.Equal(1, state.GetValue(Keys.Master(2)));

        io = new A330PanelSetTests.FakeIo();
        (exec, _, _, aircraft) = Rig(io, A330ControlMap.Embedded, new[] { EventOf(Keys.Beacon) }, (Keys.Beacon, 0));
        aircraft.LagMs = 4500;
        Assert.False(await exec.ExecuteStepAsync(FlowStep("BEFORE_START", "BS_BEACON")), "a light switch 4.5 s slow was done");
    }

    // ---------------------------------------------------------------- the panel's refusal (defect 9)

    private static FlowStep<S> Switch(string key, int value) =>
        new() { Id = "T", Label = "T", ActionType = FlowStepActionType.SetSwitch, EventName = key, TargetValue = value };

    /// <summary>
    /// A write the panel refuses fails the step. (a) A selector the executor may write (registered, its input event
    /// there) whose send the panel refuses: <c>HandleUIVariableSet</c> answers true for it (handled, so MainForm never
    /// writes the read variable), and the First Officer took that as sent. (b) A toggle whose cached reading is not a
    /// number: the panel's planner calls it unread and refuses it, the executor's own check only knew null. On the
    /// panel rows of A330PanelSetTests' in-memory map.
    /// </summary>
    [Fact]
    public async Task A_write_the_panel_refuses_fails_the_step()
    {
        var map = A330PanelSetTests.Map();

        // (a) the panel's send fails
        var io = new A330PanelSetTests.FakeIo { TrySetResult = false };
        var (exec, _, _, _) = Rig(io, map, new[] { "AIRLINER_TEST_SELECTOR" }, ("TEST_SELECTOR", 0));
        Assert.False(await exec.Set("TEST_SELECTOR", 1), "a write the panel refused answered true");
        Assert.False(await exec.ExecuteStepAsync(Switch("TEST_SELECTOR", 1)), "a step the panel refused was done");
        Assert.Empty(io.Sent);

        // ...and the same write that lands is still true
        io = new A330PanelSetTests.FakeIo();
        (exec, _, _, _) = Rig(io, map, new[] { "AIRLINER_TEST_SELECTOR" }, ("TEST_SELECTOR", 0));
        Assert.True(await exec.Set("TEST_SELECTOR", 1));
        Assert.Equal(new[] { "set AIRLINER_TEST_SELECTOR 0" }, io.Sent);   // On's input is 0 in that map

        // (b) a toggle read as NaN is unread: never pressed
        io = new A330PanelSetTests.FakeIo();
        (exec, _, _, _) = Rig(io, map, new[] { "AIRLINER_TEST_PUSH" }, ("TEST_PUSH_TOGGLE", double.NaN));
        Assert.False(await exec.Set("TEST_PUSH_TOGGLE", 1), "a toggle read as NaN was pressed as if read");
        Assert.Empty(io.Sent);
        foreach (double unread in new[] { double.NaN, double.PositiveInfinity })
            Assert.Equal("a toggling key whose state is not read yet",
                IniAirbusActionExecutor.Refusal("K", true, (false, "E", true, 0), true, _ => true, unread));
    }

    // ---------------------------------------------------------------- the autobrake (defect 15)

    /// <summary>The autobrake's levels are pressed, and a press of the level already armed turns it off, so its route
    /// is a toggle: refused while INI_AUTOBRAKE_LEVEL is unread, whatever the step's own leave-alone rule says. With a
    /// level read it is written as before.</summary>
    [Fact]
    public async Task The_autobrake_is_refused_while_its_level_is_unread()
    {
        var route = new IniA330Definition().FoWriteRoute(IniAirbusKeys.Autobrake);
        Assert.True(route is { Calc: false, InputEvent: "AIRLINER_AUTOBRK_HI", Toggle: true }, $"route {route}");

        var (exec, _, _, _) = Rig(new A330PanelSetTests.FakeIo(), A330ControlMap.Embedded, new[] { "AIRLINER_AUTOBRK_HI" });
        Assert.False(await exec.Set(IniAirbusKeys.Autobrake, IniAirbusKeys.AutobrakeMax), "MAX was pressed over an unread level");

        (exec, _, _, _) = Rig(new A330PanelSetTests.FakeIo(), A330ControlMap.Embedded, new[] { "AIRLINER_AUTOBRK_HI" },
            (IniAirbusKeys.Autobrake, double.NaN));
        Assert.False(await exec.Set(IniAirbusKeys.Autobrake, IniAirbusKeys.AutobrakeMax), "MAX was pressed over a level read as NaN");

        // a level read may be pressed (pure: the press itself is the definition's SetAutobrake, which only the sim takes)
        Assert.Null(IniAirbusActionExecutor.Refusal(IniAirbusKeys.Autobrake, true, route, true, _ => true, 0));
        Assert.NotNull(IniAirbusActionExecutor.Refusal(IniAirbusKeys.Autobrake, true, route, true, _ => true, null));
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    public void The_switches_a_group_could_not_press_are_named_in_any_culture(string culture)
    {
        Assert.Equal("APU battery not pressed; the others went through.", TestCulture.Run(culture,
            () => IniAirbusActionExecutor.NotPressedSentence(new[] { "APU battery" }, groupSize: 3)));
        Assert.Equal("Battery 2 and APU battery not pressed; the others went through.", TestCulture.Run(culture,
            () => IniAirbusActionExecutor.NotPressedSentence(new[] { "Battery 2", "APU battery" }, groupSize: 3)));
        Assert.Equal("Battery 1, Battery 2 and APU battery not pressed.", TestCulture.Run(culture,
            () => IniAirbusActionExecutor.NotPressedSentence(new[] { "Battery 1", "Battery 2", "APU battery" }, groupSize: 3)));
        // pressed, but never read the position wanted within the window
        Assert.Equal("Battery 2 not set; the others went through.", TestCulture.Run(culture,
            () => IniAirbusActionExecutor.GroupSentence(Array.Empty<string>(), new[] { "Battery 2" }, groupSize: 3)));
        Assert.Equal("APU battery not pressed; Battery 1 and Battery 2 not set.", TestCulture.Run(culture,
            () => IniAirbusActionExecutor.GroupSentence(new[] { "APU battery" }, new[] { "Battery 1", "Battery 2" }, groupSize: 3)));
        // a write nothing can read back
        Assert.Equal("FCU speed push sent, not confirmed.", TestCulture.Run(culture,
            () => IniAirbusActionExecutor.SentSentence(new[] { "FCU speed push" })));
        // an echo already at the position: the Captain checks it
        Assert.Equal("Captain action required: Check Center tank pumps ON", TestCulture.Run(culture,
            () => IniAirbusActionExecutor.CaptainCheckSentence("Center tank pumps ON")));
        // a held test that never lit
        Assert.Equal("Engine fire test did not light.", TestCulture.Run(culture,
            () => IniAirbusActionExecutor.NotLitSentence(new[] { "Engine fire test" })));
    }
}

using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.Aircraft.A330.Sweep;
using Xunit;
using Control = MSFSBlindAssist.Aircraft.A330.A330ControlMap.Control;
using Position = MSFSBlindAssist.Aircraft.A330.A330ControlMap.Position;
using ProofInfo = MSFSBlindAssist.Aircraft.A330.A330ControlMap.ProofInfo;

namespace MSFSBlindAssist.Tests;

public class A330PanelSweepPlannerTests
{
    private static Position P(double value, double input, string label) => new() { Value = value, Input = input, Label = label };

    private static Control Select(string key, params Position[] ps) => new()
    {
        Key = key, Label = key, Kind = "select", Event = "EV_" + key, Read = "INI_" + key, Positions = ps.ToList(),
    };

    // a cover's open position is its `open` field, never its label's text
    private static Control Guard(string key)
    {
        var g = Select(key, P(0, 0, "Closed"), P(1, 1, "Open"));
        g.Open = 1;
        return g;
    }

    private static SweepPlan Plan(IEnumerable<Control> controls, Dictionary<string, double?>? starts = null,
        Dictionary<string, string>? denied = null, Dictionary<string, string>? pageKeys = null) =>
        SweepPlanner.Plan(controls.ToList(), starts ?? new(), denied ?? new(), pageKeys ?? new());

    private static ControlPlan For(SweepPlan plan, string key) => plan.Controls.Single(c => c.Key == key);

    [Fact]
    public void A_selector_visits_every_other_position_and_returns()
    {
        // Three positions, read 0/1/2 written with inputs 1/0/2; it starts on the middle one (read 1).
        var sel = Select("SEL", P(0, 1, "A"), P(1, 0, "B"), P(2, 2, "C"));
        var plan = For(Plan(new[] { sel }, new() { ["SEL"] = 1 }), "SEL");

        Assert.Null(plan.SkipReason);
        // each position is written twice (the second write finds a toggle), then the start
        Assert.Equal(new[] { SweepStepKind.SetPosition, SweepStepKind.RepeatPosition, SweepStepKind.SetPosition, SweepStepKind.RepeatPosition, SweepStepKind.ReturnToStart },
            plan.Steps.Select(s => s.Kind).ToArray());
        Assert.Equal(new double?[] { 1, 1, 2, 2, 0 }, plan.Steps.Select(s => s.Input).ToArray());
        Assert.Equal(new double?[] { 0, 0, 2, 2, 1 }, plan.Steps.Select(s => s.ExpectedRead).ToArray());
    }

    /// <summary>A push-button the aircraft toggles (measured 2026-11-27), as the map has it: On read 1, written 0.</summary>
    private static Control Toggle(string key)
    {
        var c = Select(key, P(1, 0, "On"), P(0, 1, "Off"));
        c.Mode = "toggle";
        c.Press = 1;
        return c;
    }

    [Fact]
    public void The_planner_presses_a_toggle_and_presses_it_back()
    {
        // pressed once (its read should flip to the other position), pressed again (back), then put back by its read;
        // never a position's input written, never the same write twice
        var plan = For(Plan(new[] { Toggle("T") }, new() { ["T"] = 1 }), "T");
        Assert.Null(plan.SkipReason);
        Assert.Equal(new[] { SweepStepKind.TogglePress, SweepStepKind.TogglePress, SweepStepKind.ReturnToStart },
            plan.Steps.Select(s => s.Kind).ToArray());
        Assert.Equal(new double?[] { null, null, null }, plan.Steps.Select(s => s.Input).ToArray());
        Assert.Equal(new double?[] { 0, 1, 1 }, plan.Steps.Select(s => s.ExpectedRead).ToArray());
        Assert.Contains("by its read", plan.Steps[^1].Text);

        // from Off it goes On and back
        var off = For(Plan(new[] { Toggle("T") }, new() { ["T"] = 0 }), "T");
        Assert.Equal(new double?[] { 1, 0, 0 }, off.Steps.Select(s => s.ExpectedRead).ToArray());

        // behind a guard: opened first, closed last, as any switch
        var guard = Guard("COVER");
        var sw = Toggle("SW");
        sw.Guard = "COVER";
        var guarded = For(Plan(new[] { guard, sw }, new() { ["COVER"] = 0, ["SW"] = 1 }), "SW");
        Assert.Equal(new[] { SweepStepKind.OpenGuard, SweepStepKind.TogglePress, SweepStepKind.TogglePress, SweepStepKind.ReturnToStart, SweepStepKind.CloseGuard },
            guarded.Steps.Select(s => s.Kind).ToArray());

        // a press flips between two states: a toggle with three positions is not swept
        var three = Toggle("T3");
        three.Positions!.Add(P(2, 2, "Other"));
        Assert.Contains("two positions", For(Plan(new[] { three }, new() { ["T3"] = 1 }), "T3").SkipReason);
        // and its start must still be read and be one of its positions
        Assert.Equal("start not read", For(Plan(new[] { Toggle("T") }), "T").SkipReason);
    }

    [Fact]
    public void A_denied_control_is_skipped_with_its_reason()
    {
        var sel = Select("BAT", P(1, 0, "Auto"), P(0, 1, "Off"));
        var plan = For(Plan(new[] { sel }, new() { ["BAT"] = 1 }, new() { ["BAT"] = "the cockpit goes dark" }), "BAT");

        Assert.Empty(plan.Steps);
        Assert.Equal("denied: the cockpit goes dark", plan.SkipReason);
    }

    [Fact]
    public void A_guard_is_opened_only_to_reach_its_switch_and_closed_again()
    {
        var guard = Guard("COVER");
        var sw = Select("SW", P(0, 0, "Off"), P(1, 1, "On"));
        sw.Guard = "COVER";
        var plan = Plan(new[] { guard, sw }, new() { ["COVER"] = 0, ["SW"] = 0 });

        var guardPlan = For(plan, "COVER");
        Assert.Empty(guardPlan.Steps);
        Assert.NotNull(guardPlan.SkipReason);

        var kinds = For(plan, "SW").Steps.Select(s => s.Kind).ToArray();
        Assert.Equal(new[] { SweepStepKind.OpenGuard, SweepStepKind.SetPosition, SweepStepKind.RepeatPosition, SweepStepKind.ReturnToStart, SweepStepKind.CloseGuard }, kinds);
        Assert.All(For(plan, "SW").Steps.Where(s => s.Kind is SweepStepKind.OpenGuard or SweepStepKind.CloseGuard),
            s => Assert.Equal("COVER", s.ControlKey));

        // A guard that was already open is left open: the sweep puts back what it found.
        var open = For(Plan(new[] { guard, sw }, new() { ["COVER"] = 1, ["SW"] = 0 }), "SW");
        Assert.DoesNotContain(open.Steps, s => s.Kind is SweepStepKind.OpenGuard or SweepStepKind.CloseGuard);
    }

    [Fact]
    public void A_button_with_no_state_is_skipped()
    {
        var noState = new Control { Key = "CALL", Label = "Call", Kind = "button", Event = "EV", Mode = "push" };
        var withState = new Control { Key = "ECAM", Label = "ECAM", Kind = "button", Event = "EV2", Mode = "push", State = "INI_X" };
        var plan = Plan(new[] { noState, withState });

        Assert.Equal("no readable state", For(plan, "CALL").SkipReason);
        Assert.Equal(new[] { SweepStepKind.Press }, For(plan, "ECAM").Steps.Select(s => s.Kind).ToArray());
    }

    [Fact]
    public void A_proof_on_a_lower_ecam_page_selects_the_page_first()
    {
        var guard = Guard("COVER");
        var sw = Select("PUMP", P(0, 0, "Off"), P(1, 1, "On"));
        sw.Guard = "COVER";
        // a proof names its page by the page's number (what its ECAM key selects: FUEL is 8)
        sw.Proof = new ProofInfo { Kind = "sd_page", Page = "8", Text = "PUMP" };
        var pageKeys = new Dictionary<string, string> { ["8"] = "ECAM_FUEL_KEY" };
        var plan = For(Plan(new[] { guard, sw }, new() { ["COVER"] = 0, ["PUMP"] = 0 }, pageKeys: pageKeys), "PUMP");

        Assert.Equal(SweepStepKind.PressEcamPage, plan.Steps[0].Kind);
        Assert.Equal("ECAM_FUEL_KEY", plan.Steps[0].ControlKey);
        Assert.Equal(SweepStepKind.OpenGuard, plan.Steps[1].Kind);

        var missing = For(Plan(new[] { guard, sw }, new() { ["COVER"] = 0, ["PUMP"] = 0 }), "PUMP");
        Assert.Empty(missing.Steps);
        Assert.Contains("'8'", missing.SkipReason);
    }

    [Fact]
    public void The_ecam_page_keys_and_the_family_values_come_from_the_selects_field_never_the_label()
    {
        // two ECAM keys whose labels say nothing of their page: the map's `selects` alone names it
        var fuel = new Control { Key = "A330_ECAM_FUEL", Label = "x", Kind = "button", Event = "E1", Mode = "set", State = "INI_ECAM_ACTIVE_PAGE", Selects = 8 };
        var all = new Control { Key = "A330_ECAM_ALL", Label = "y", Kind = "button", Event = "E2", Mode = "set", State = "INI_ECAM_ACTIVE_PAGE" };
        var page = new Control { Key = "A330_ECAM_PAGE", Label = "z", Kind = "status", Read = "INI_ECAM_ACTIVE_PAGE",
            Positions = new() { P(8, 8, "Fuel") } };
        var controls = new List<Control> { fuel, all, page };
        Assert.Equal(new Dictionary<string, string> { ["8"] = "A330_ECAM_FUEL" }, SweepSession.EcamPageKeys(controls));
        var family = Assert.Single(KeyFamilies.Find(controls));
        Assert.Equal(8, Assert.Single(family.KnownValues, kv => kv.Key == "A330_ECAM_FUEL").Value);
        Assert.False(family.KnownValues.ContainsKey("A330_ECAM_ALL"));
        Assert.Equal("A330_ECAM_FUEL", family.KnownKeyFor(8));
    }

    [Fact]
    public void A_cover_without_its_open_field_is_never_opened()
    {
        var guard = Select("COVER", P(0, 0, "Closed"), P(1, 1, "Open"));   // labels alone: no `open`
        var sw = Select("SW", P(0, 0, "Off"), P(1, 1, "On"));
        sw.Guard = "COVER";
        var plan = For(Plan(new[] { guard, sw }, new() { ["COVER"] = 0, ["SW"] = 0 }), "SW");
        Assert.Empty(plan.Steps);
        Assert.Contains("open", plan.SkipReason);
    }

    [Fact]
    public void Every_control_is_planned_or_skipped_once_in_the_maps_order_and_unknown_starts_are_never_guessed()
    {
        var a = Select("A", P(0, 0, "x"), P(1, 1, "y"));
        var status = new Control { Key = "S", Kind = "status", Read = "INI_S" };
        var cont = new Control { Key = "C", Kind = "continuous", Event = "E", Read = "INI_C", Min = 0, Max = 100, Step = 5 };
        var plan = Plan(new[] { a, status, cont }, new() { ["C"] = 30 });

        Assert.Equal(new[] { "A", "S", "C" }, plan.Controls.Select(c => c.Key).ToArray());
        Assert.Equal("start not read", For(plan, "A").SkipReason);
        Assert.Equal("read-only row", For(plan, "S").SkipReason);
        Assert.Equal(new double?[] { 0, 0, 50, 50, 100, 100, 30 }, For(plan, "C").Steps.Select(s => s.Input).ToArray());
        Assert.Equal(SweepStepKind.ReturnToStart, For(plan, "C").Steps[^1].Kind);
    }

    [Fact]
    public void A_multi_press_key_is_restored_by_its_presses_to_cycle()
    {
        var chrono = new Control { Key = "CH", Kind = "button", Event = "E", Mode = "push", State = "INI_CH", PressesToCycle = 3 };
        var steps = For(Plan(new[] { chrono }), "CH").Steps;

        Assert.Equal(new[] { SweepStepKind.Press, SweepStepKind.RestorePress, SweepStepKind.RestorePress },
            steps.Select(s => s.Kind).ToArray());
    }

    // Three keys that each select one radio (their `selects` field), read by one variable, and the status row that names
    // its values.
    private static Control RadioKey(string key, string label, double selects) => new()
    {
        Key = key, Label = label, Kind = "button", Event = "EV_" + key, Mode = "push", State = "INI_RADIO", Selects = selects,
    };

    private static Control[] Radios() => new[]
    {
        RadioKey("K1", "Radio VHF 1", 1), RadioKey("K2", "Radio VHF 2", 2), RadioKey("K3", "Radio VHF 3", 3),
        new Control { Key = "RADIO_SEL", Label = "Radio panel selected radio", Kind = "status", Read = "INI_RADIO",
            Positions = new() { P(1, 1, "VHF 1"), P(2, 2, "VHF 2"), P(3, 3, "VHF 3") } },
    };

    private static Dictionary<string, double?> RadioStarts(double? v) => new() { ["K1"] = v, ["K2"] = v, ["K3"] = v, ["RADIO_SEL"] = v };

    [Fact]
    public void Keys_that_share_one_state_are_one_unit_pressed_in_turn_and_put_back_by_the_key_that_selects_the_start()
    {
        var plan = Plan(Radios(), RadioStarts(2));

        var unit = For(plan, "INI_RADIO");
        Assert.NotNull(unit.Family);
        Assert.Null(unit.SkipReason);
        Assert.Equal("radio", unit.Family!.Noun);
        Assert.Equal("K3", unit.Family.KnownKeyFor(3));
        // each key pressed in turn, then the ONE key that selects the start
        Assert.Equal(new[] { SweepStepKind.Press, SweepStepKind.Press, SweepStepKind.Press, SweepStepKind.ReturnToStart }, unit.Steps.Select(s => s.Kind).ToArray());
        Assert.Equal(new[] { "K1", "K2", "K3", "K2" }, unit.Steps.Select(s => s.ControlKey).ToArray());
        Assert.Equal(new double?[] { 1, 2, 3, 2 }, unit.Steps.Select(s => s.ExpectedRead).ToArray());

        // the unit stands where its first key does; each key is listed once, as pressed with the unit
        var keys = plan.Controls.Select(c => c.Key).ToList();
        Assert.Equal(keys.IndexOf("K1") - 1, keys.IndexOf("INI_RADIO"));
        foreach (string k in new[] { "K1", "K2", "K3" })
        {
            Assert.Empty(For(plan, k).Steps);
            Assert.Contains("INI_RADIO", For(plan, k).SkipReason);
        }
    }

    [Fact]
    public void A_family_whose_start_no_key_selects_is_skipped_before_any_press()
    {
        var unknown = For(Plan(Radios(), RadioStarts(9)), "INI_RADIO");
        Assert.Empty(unknown.Steps);
        Assert.Equal("its start (9) is not a radio any of its keys selects", unknown.SkipReason);

        var unread = For(Plan(Radios(), RadioStarts(null)), "INI_RADIO");
        Assert.Empty(unread.Steps);
        Assert.Equal("its start (not read) is not a radio any of its keys selects", unread.SkipReason);
    }

    [Fact]
    public void Deny_list_text_parses_key_tab_reason_and_refuses_a_line_without_a_reason()
    {
        var d = DenyList.Parse("# comment\n\nA330_X\tcalls the cabin\r\nA330_Y\tthe cockpit goes dark\n");
        Assert.Equal("calls the cabin", d["A330_X"]);
        Assert.Equal(2, d.Count);
        Assert.Throws<FormatException>(() => DenyList.Parse("A330_X\n"));
        Assert.Throws<FormatException>(() => DenyList.Parse("A330_X\tone\nA330_X\ttwo\n"));
    }

    [Fact]
    public void Every_key_in_the_deny_list_file_is_a_control_the_aircraft_offers()
    {
        string root = RepoRoot();
        var denied = DenyList.Parse(File.ReadAllText(Path.Combine(root, "tools", "a330-gen", "PanelSweep", "denylist.txt")));
        var known = new HashSet<string>(A330ControlMap.Embedded.Controls.Select(c => c.Key));
        foreach (var (_, _, key) in IniA330Definition.OwnPlacedControls) known.Add(key);

        Assert.NotEmpty(denied);
        Assert.Empty(denied.Keys.Where(k => !known.Contains(k)));
    }

    // What the sweep must never drive: deleting a line of the deny list for one of these must fail a test.
    private static readonly string[] MustDeny =
    {
        "A330_ENG1_MASTER", "A330_ENG2_MASTER", "A330_ENG_MODE", "A330_MAN_START1", "A330_MAN_START2",
        "A330_ENG1_FIRE", "A330_ENG2_FIRE", "A330_APU_FIRE",
        "A330_ENG1_AGENT1", "A330_ENG1_AGENT2", "A330_ENG2_AGENT1", "A330_ENG2_AGENT2", "A330_APU_AGENT",
        "A330_ENG_FIRE_TEST", "A330_APU_FIRE_TEST", "A330_CARGO_SMOKE_TEST", "A330_FWD_CARGO_AGENT", "A330_AFT_CARGO_AGENT",
        "A330_IDG1", "A330_IDG2", "A330_RAT",
        "A330_IRS1_MODE", "A330_IRS2_MODE", "A330_IRS3_MODE", "A330_IR1", "A330_IR2", "A330_IR3",
        "A330_BAT1", "A330_BAT2", "A330_APU_BAT", "A330_EXT_A", "A330_EXT_B",
        "A330_APU_MASTER", "A330_APU_START", "A330_DITCHING", "A330_EMER_EXIT_LT",
        "A330_CALL_ALL", "A330_CALL_FWD", "A330_CALL_MID", "A330_CALL_AFT", "A330_CALL_PURS", "A330_CALL_EXIT", "A330_MECH_CALL",
        "A330_ECAM_EMER_CANC",
        "A330_RMP1_NAV", "A330_CLOCK_RST", "A330_ISIS_RST", "A330_DFDR_EVENT", "A330_CPT_RAIN_RPL",
        // Task 5 (2026-11-29): the third radio panel's NAV, as the first two; the DCDU and EFB brightness rockers (a pick
        // jumps the brightness, which the rocker's rest position does not restore)
        "A330_RMP3_NAV", "A330_CPT_DCDU_BRT", "A330_FO_DCDU_BRT", "A330_CPT_EFB_BRT", "A330_FO_EFB_BRT",
        // the cockpit door lock switch: its LOCK left the door open, and no write closed it
        "A330_CKPT_DOOR_LOCK",
        // measured 2026-11-29: a press cancels the warning or caution that is lit, and a cancelled light cannot be put back
        "A330_MASTER_WARN", "A330_MASTER_CAUT",
        // the passenger masks' manual on: it would drop the cabin's masks (never written)
        "A330_MASK_MAN",
        // the emergency generator test, MAN ON (it deploys the RAT), the emergency call, the evacuation command and the horn shutoff: never written
        "A330_EMER_GEN_TEST", "A330_EMER_MAN_ON", "A330_EMER_CALL", "A330_EVAC_COMMAND", "A330_EVAC_HORN",
        // the gravity gear extension handle: it lowers the gear by gravity (never written)
        "A330_GRAVITY_GEAR",
        // the sidesticks' AP disconnects: a press latches a sound flag that no write cleared
        "A330_CPT_AP_DISC", "A330_FO_AP_DISC",
        // the rudder trim knob: spring-loaded, it keeps trimming until CENTER is picked (never written)
        "A330_RUD_TRIM",
        "A330_GEAR", "A330_FLAPS", "A330_SPDBRK", "A330_SPLR_ARM", "A330_PARKBRK",
    };

    [Fact]
    public void The_controls_that_cannot_be_undone_or_move_the_aircraft_stay_in_the_deny_list()
    {
        var denied = DenyList.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "tools", "a330-gen", "PanelSweep", "denylist.txt")));
        Assert.Empty(MustDeny.Where(k => !denied.ContainsKey(k)));
    }

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "MSFSBlindAssist.sln"))) return dir.FullName;
        throw new InvalidOperationException($"MSFSBlindAssist.sln was not found above {AppContext.BaseDirectory}");
    }

    [Fact]
    public void The_dry_run_of_the_embedded_map_plans_every_guarded_switch_and_every_family()
    {
        // The planner finds a guard's Open and Closed positions, a family key's value and an ECAM page key by the map's
        // labels. A label renamed (the aircraft's own names, Task 2 Step 2 and Task 3) would skip them all without a
        // word, so the dry run's coverage is pinned here, by key and count. Starts as the dry run assumes them: each
        // control at its first position, a continuous control at its minimum, a family at its first key's value.
        var map = A330ControlMap.Embedded.Controls;
        var denied = DenyList.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "tools", "a330-gen", "PanelSweep", "denylist.txt")));
        var starts = map.ToDictionary(c => c.Key, c => c.Kind == "continuous" ? c.Min : c.Positions is { Count: > 0 } ps ? ps[0].Value : (double?)null);
        var families = KeyFamilies.Find(map, denied);
        foreach (var f in families)
            if (f.KnownValues.TryGetValue(f.Members[0], out double first))
                foreach (string m in f.Members) starts[m] = first;
        var pageKeys = SweepSession.EcamPageKeys(map);
        var plan = SweepPlanner.Plan(map, starts, denied, pageKeys);

        // every guarded switch is planned with its guard opened and closed, or denied (its own or its guard's), or a key with
        // no readable state, which the sweep presses nowhere (Task 5's N1 mode keys); the 28th (2026-11-28) is the first
        // officer's radio panel NAV key, denied as the captain's; Task 5 (2026-11-29) adds the rest
        var guarded = map.Where(c => c.Guard != null).ToList();
        Assert.Equal(41, guarded.Count);
        var opened = new List<string>();
        var stateless = new List<string>();
        foreach (var c in guarded)
        {
            var cp = For(plan, c.Key);
            if (!cp.IsPlanned)
            {
                if (cp.SkipReason == "no readable state") { stateless.Add(c.Key); continue; }
                Assert.True(cp.SkipReason!.StartsWith("denied", StringComparison.Ordinal) || cp.SkipReason.StartsWith("its guard", StringComparison.Ordinal),
                    $"{c.Key}: {cp.SkipReason}");
                continue;
            }
            Assert.Equal(SweepStepKind.OpenGuard, cp.Steps[0].Kind);
            Assert.Equal(c.Guard, cp.Steps[0].ControlKey);
            Assert.Equal(SweepStepKind.CloseGuard, cp.Steps[^1].Kind);
            opened.Add(c.Key);
        }
        // 14, and (Task 5) the three selectors the aircraft interlocks with their guards: trim tank feed, landing gear
        // system, the pressurization manual valve selector; and the nose wheel towing switch, behind its cover
        Assert.Equal(18, opened.Count);
        Assert.Equal(new[] { "A330_N1_MODE1", "A330_N1_MODE2" }, stateless);

        // the families (the ECAM pages, each radio panel's selected radio, each audio panel's transmit channel), each planned
        // as one unit, the value of every key known but ECAM ALL's (it shows no single page)
        var radios = new[]
        {
            ("INI_SELECTED_RADIO_CPT", 5), ("INI_SELECTED_RADIO_FO", 5), ("INI_SELECTED_RADIO_COM3", 5),
            ("INI_CPT_TRANSMIT_CHANNEL", 9), ("INI_FO_TRANSMIT_CHANNEL", 9), ("INI_STBY_TRANSMIT_CHANNEL", 9),
        };
        Assert.Equal(radios.Select(r => r.Item1).Append("INI_ECAM_ACTIVE_PAGE").OrderBy(k => k, StringComparer.Ordinal),
            families.Select(f => f.Key).OrderBy(k => k, StringComparer.Ordinal).ToArray());
        var ecam = families.Single(f => f.Key == "INI_ECAM_ACTIVE_PAGE");
        Assert.Equal(13, ecam.Members.Count);
        Assert.Equal(ecam.Members.Where(m => m != "A330_ECAM_ALL"), ecam.Members.Where(ecam.KnownValues.ContainsKey));
        foreach (var (key, count) in radios)
        {
            var radio = families.Single(f => f.Key == key);
            Assert.Equal(count, radio.Members.Count);
            Assert.Equal(radio.Members, radio.Members.Where(radio.KnownValues.ContainsKey));
        }
        foreach (var f in families)
        {
            var unit = For(plan, f.Key);
            Assert.True(unit.IsPlanned, unit.SkipReason);
            Assert.Equal(f.Members.Count, unit.Steps.Count(s => s.Kind == SweepStepKind.Press));
        }

        // every ECAM page key is found by its page's number (its `selects`), for a proof on a lower ECAM page; ECAM ALL
        // shows no single page
        Assert.Equal(12, pageKeys.Count);
        Assert.Equal(ecam.Members.Where(m => m != "A330_ECAM_ALL").OrderBy(m => m, StringComparer.Ordinal),
            pageKeys.Values.OrderBy(m => m, StringComparer.Ordinal));
        Assert.Equal("A330_ECAM_FUEL", pageKeys["8"]);
    }
}

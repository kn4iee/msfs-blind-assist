using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.Forms;
using MSFSBlindAssist.Forms.IniA330;
using MSFSBlindAssist.Services;
using MSFSBlindAssist.Settings;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>The generated map and the panels (plan 04): the map, the input values, the autobrake and trim words.</summary>
public class A330ControlMapTests
{
    private static readonly IniA330Definition Def = new();
    private static readonly A330ControlMap Map = A330ControlMap.Embedded;

    [Fact]
    public void The_generated_map_is_embedded()
        => Assert.True(Map.Controls.Count > 200, $"only {Map.Controls.Count} controls in the embedded map");

    [Fact]
    public void Every_map_control_has_an_input_event_or_its_own_key_line_and_every_select_has_two_positions()
    {
        // a control with no input event of the aircraft's writes its own calculator line: only the rudder trim nudges, the
        // simulator's RUDDER_TRIM_LEFT and _RIGHT, which the aircraft's trim answers (measured 2026-11-29), and the standby
        // baro's two steps, the aircraft's own plus and minus commands (measured 2026-12-01: the knob's event lowers
        // the setting on both of its steps)
        var bad = Map.Controls.Where(c => c.Kind != "status" && string.IsNullOrEmpty(c.Event)
                                         && !(c.Mode == "rpn" && !string.IsNullOrWhiteSpace(c.Rpn))).Select(c => c.Key)
            .Concat(Map.Controls.Where(c => c.Kind == "select" && (c.Positions?.Count ?? 0) < 2).Select(c => c.Key + " (positions)"))
            .ToList();
        Assert.True(bad.Count == 0, string.Join(", ", bad));
        Assert.Equal(new[] { "A330_ISIS_BARO_DEC", "A330_ISIS_BARO_INC", "A330_RUD_TRIM_LEFT", "A330_RUD_TRIM_RIGHT" },
            Map.Controls.Where(c => c.Kind != "status" && string.IsNullOrEmpty(c.Event)).Select(c => c.Key).OrderBy(k => k, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void Momentary_keys_use_their_push_action_and_switches_set_a_value()
    {
        Assert.Equal("push", Map.Controls.Single(c => c.Key == "A330_ECAM_HYD").Mode);
        Assert.Equal("set", Map.Controls.Single(c => c.Key == "A330_STROBE").Mode);
    }

    [Theory]
    // a push-button: read 1 (on) is input 0 — measured on PACK 1
    [InlineData("A330_PACK1", 1, 0)]
    [InlineData("A330_PACK1", 0, 1)]
    // three-position switch numbered from the top: strobe ON is 0
    [InlineData("A330_STROBE", 0, 0)]
    [InlineData("A330_STROBE", 2, 2)]
    public void Picks_translate_to_the_measured_input_value(string key, double read, double input)
        => Assert.Equal(input, A330ControlMap.InputFor(Map.Controls.Single(c => c.Key == key), read));

    [Fact]
    public void Read_kinds_parse()
    {
        Assert.Equal(A330ControlMap.ReadKind.InputEvent, A330ControlMap.ParseReadKind("B:AIRLINER_X").kind);
        Assert.Equal(A330ControlMap.ReadKind.LVar, A330ControlMap.ParseReadKind("INI_X").kind);
        var sv = A330ControlMap.ParseReadKind("A:GENERAL ENG FUEL VALVE:1, bool");
        Assert.Equal((A330ControlMap.ReadKind.SimVar, "GENERAL ENG FUEL VALVE:1", "bool"), sv);
    }

    [Fact]
    public void Predictive_windshear_position_0_is_auto()
    {
        // measured in flight 2026-11-22: the switch reading 1 showed the E/WD memo PRED W/S OFF
        var pws = Map.Controls.Single(c => c.Key == "A330_WX_PWS");
        Assert.Equal("Auto", pws.Positions!.Single(p => p.Value == 0).Label);
        Assert.Equal("Off", pws.Positions!.Single(p => p.Value == 1).Label);
    }

    [Fact]
    public void Pressurization_mode_reads_the_mode_sel_button_and_is_a_toggle()
    {
        // measured 2026-11-28: the First Officer's one set of AIRLINER_MODE_SEL moved INI_CABIN_MAN_PRESS from 0 to 1
        // (MANUAL) and the next set back to 0, while INI_CABIN_PRESS_MODE, today's read, stayed 0 throughout
        var mode = Map.Controls.Single(c => c.Key == "A330_PRESS_MODE");
        Assert.Equal("INI_CABIN_MAN_PRESS", mode.Read);
        Assert.True(A330Write.PressedByValue(mode));
        Assert.Equal("Auto", mode.Positions!.Single(p => p.Value == 0).Label);
        Assert.Equal("Manual", mode.Positions!.Single(p => p.Value == 1).Label);
    }

    [Fact]
    public void Autobrake_levels_map_to_their_buttons()
    {
        Assert.Equal("AIRLINER_AUTOBRK_LO", IniA330Definition.AutobrakeEvent(1));
        Assert.Equal("AIRLINER_AUTOBRK_HI", IniA330Definition.AutobrakeEvent(3));
        Assert.Null(IniA330Definition.AutobrakeEvent(0));
    }

    [Theory]
    [InlineData(1.7, "1.7 up")]
    [InlineData(-0.4, "0.4 down")]
    [InlineData(0.01, "0.0")]
    public void Trim_reads_up_and_down(double deg, string text) => Assert.Equal(text, IniA330Definition.FormatTrim(deg));

    // ---------------- the generator's guards, on the map the app embeds (CI runs these; it runs no Python) ----------------

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "MSFSBlindAssist.sln"))) return dir.FullName;
        throw new InvalidOperationException($"MSFSBlindAssist.sln was not found above {AppContext.BaseDirectory}");
    }

    [Fact]
    public void Every_key_the_map_ever_had_is_still_a_key()
    {
        // A control's key never changes (Ctrl+M settings, the First Officer and the display windows hold keys): every
        // line of tools/a330-gen/keys.txt is a key of the embedded map, or retired in the curation with its reason
        string gen = Path.Combine(RepoRoot(), "tools", "a330-gen");
        var known = File.ReadAllLines(Path.Combine(gen, "keys.txt")).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        using var curation = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(gen, "curation.json")));
        var retired = curation.RootElement.TryGetProperty("retired_keys", out var r)
            ? r.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal) : new HashSet<string>(StringComparer.Ordinal);
        var now = Map.Controls.Select(c => c.Key).ToHashSet(StringComparer.Ordinal);

        Assert.True(known.Count >= 281, $"keys.txt holds only {known.Count} keys");
        var gone = known.Where(k => !now.Contains(k) && !retired.Contains(k)).ToList();
        Assert.True(gone.Count == 0, "keys gone from the map: " + string.Join(", ", gone));
    }

    [Fact]
    public void Every_panels_controls_come_out_in_the_curations_order()
    {
        // Plan 04 Task 6: inside a panel, what the simulator's own procedures move comes first, in the order they first
        // use it; the curation's control_order holds each panel's order (by key). The map and the panel the pilot walks
        // (after the definition's own rows, which come first) follow it.
        string gen = Path.Combine(RepoRoot(), "tools", "a330-gen");
        using var curation = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(gen, "curation.json")));
        var panelControls = Def.GetPanelControls();
        var panelDisplays = Def.GetPanelDisplayVariables();
        int panels = 0, keys = 0;
        foreach (var section in curation.RootElement.GetProperty("control_order").EnumerateObject())
            foreach (var panel in section.Value.EnumerateObject())
            {
                var want = panel.Value.EnumerateArray().Select(k => k.GetString()!).ToList();
                var map = Map.Controls.Where(c => c.Section == section.Name && c.Panel == panel.Name).Select(c => c.Key).ToList();
                Assert.True(want.SequenceEqual(map), $"{section.Name}/{panel.Name}: the map has {string.Join(", ", map)}");
                var mine = new HashSet<string>(map, StringComparer.Ordinal);
                foreach (var shown in new[] { panelControls, panelDisplays })
                {
                    var rows = shown.TryGetValue(panel.Name, out var r) ? r.Where(mine.Contains).ToList() : new List<string>();
                    Assert.True(want.Where(rows.Contains).SequenceEqual(rows), $"{panel.Name}: the panel shows {string.Join(", ", rows)}");
                }
                panels++;
                keys += want.Count;
            }
        Assert.True(panels >= 45, $"control_order orders only {panels} panels");
        Assert.Equal(Map.Controls.Count(c => c.Panel != "Landing Gear"), keys);   // every control but an own panel's
        // the first rows of a cold and dark cockpit: the batteries, then external power (PRELIMINARY COCKPIT PREP)
        Assert.Equal(new[] { "A330_BAT1", "A330_BAT2", "A330_APU_BAT", "A330_EXT_B", "A330_EXT_A" },
            Map.Controls.Where(c => c.Panel == "Electrical").Select(c => c.Key).Take(5));
        // the BlueBird 757's exception: the Fire panel opens with a fire handle's guard and ends with the two tests, and
        // Warnings opens with master warning, so a key pressed on a panel's first control during a fire is no test bell
        var fire = Map.Controls.Where(c => c.Panel == "Fire").Select(c => c.Key).ToList();
        Assert.Equal("A330_ENG1_FIRE_COVER", fire[0]);
        Assert.Equal(new[] { "A330_APU_FIRE_TEST", "A330_ENG_FIRE_TEST" }, fire.TakeLast(2));
        Assert.Equal("A330_MASTER_WARN", Map.Controls.First(c => c.Panel == "Warnings").Key);
        // Landing Gear, the definition's own panel, keeps the curation's order: the gravity gear's outer guard just before
        // the handle it covers, then the left and right guards behind it (they move only while it is open)
        var gear = Map.Controls.Where(c => c.Panel == "Landing Gear").Select(c => c.Key).ToList();
        int outer = gear.IndexOf("A330_GRAVITY_COVER");
        Assert.Equal(new[] { "A330_GRAVITY_COVER", "A330_GRAVITY_GEAR", "A330_GRAVITY_LEFT_GUARD", "A330_GRAVITY_RIGHT_GUARD" },
            gear.Skip(outer).Take(4));
        var walked = panelControls.TryGetValue("Landing Gear", out var g) ? g.Where(gear.Contains).ToList() : new List<string>();
        Assert.Equal(gear.Where(walked.Contains), walked);
    }

    /// <summary>The 73 push-buttons the 2026-11-27 sweep measured as toggles (tools/a330-gen/README.md).</summary>
    private static readonly string[] MeasuredToggles =
    {
        "A330_PRIM1", "A330_PRIM2", "A330_PRIM3", "A330_SEC1", "A330_SEC2",
        "A330_FUEL1L1", "A330_FUEL1L2", "A330_FUEL1LSTBY", "A330_FUEL2R1", "A330_FUEL2R2", "A330_FUEL2RSTBY",
        "A330_FUEL_XFEED", "A330_FUEL_TRIM_MODE", "A330_FUEL_TK_XFR", "A330_INR_TK_L", "A330_INR_TK_R",
        "A330_GEN1", "A330_GEN2", "A330_APU_GEN", "A330_BUS_TIE", "A330_AC_ESS", "A330_GALLEY", "A330_COMMERCIAL",
        "A330_HYD_GREEN", "A330_HYD_GREEN_ENG2", "A330_HYD_BLUE", "A330_HYD_YELLOW",
        "A330_HYD_GREEN_ELEC_OFF", "A330_HYD_GREEN_ELEC_ON", "A330_HYD_BLUE_ELEC_OFF", "A330_HYD_BLUE_ELEC_ON",
        "A330_HYD_YELLOW_ELEC_OFF", "A330_HYD_YELLOW_ELEC_ON",
        "A330_BULK_ISO", "A330_ENG1_BLEED", "A330_ENG2_BLEED", "A330_APU_BLEED", "A330_PACK1", "A330_PACK2",
        "A330_HOT_AIR1", "A330_HOT_AIR2", "A330_CARGO_HOT_AIR", "A330_RAM_AIR", "A330_CAB_FANS", "A330_EXTRACT",
        "A330_WING_ANTI_ICE", "A330_ENG1_ANTI_ICE", "A330_ENG2_ANTI_ICE", "A330_FADEC1", "A330_FADEC2", "A330_CREW_OXY",
        "A330_CPT_FD", "A330_CPT_LS", "A330_CPT_ND_CSTR", "A330_CPT_ND_WPT", "A330_CPT_ND_VOR", "A330_CPT_ND_NDB",
        "A330_CPT_ND_ARPT", "A330_CPT_TERR_ON_ND",
        "A330_FO_FD", "A330_FO_LS", "A330_FO_ND_CSTR", "A330_FO_ND_WPT", "A330_FO_ND_VOR", "A330_FO_ND_NDB",
        "A330_FO_ND_ARPT", "A330_FO_TERR_ON_ND",
        "A330_BRAKE_FAN", "A330_GPWS_SYS", "A330_GPWS_TERR", "A330_GPWS_GS", "A330_GPWS_FLAP", "A330_LAND_RECOVERY",
        // measured 2026-11-28: one set of AIRLINER_MODE_SEL flipped INI_CABIN_MAN_PRESS, and the next flipped it back
        "A330_PRESS_MODE",
        // measured 2026-11-28: a set of 1 to AIRLINER_ADIRn flipped INI_ADRn_BUTTON from 1 to 0, a second set of 1 back
        "A330_ADR1", "A330_ADR2", "A330_ADR3",
        // measured 2026-11-28: the radio panels' VOR, LS, ADF, BFO and NAV keys ignored _Push / _Release (the captain's,
        // offered as push keys until then, did nothing); a set of 1 flipped their INI_COMM_ / RADIO_MODE state, a second back
        "A330_CPT_COM_VOR", "A330_CPT_COM_LS", "A330_CPT_COM_ADF", "A330_CPT_COM_BFO", "A330_RMP1_NAV",
        "A330_FO_COM_VOR", "A330_FO_COM_LS", "A330_FO_COM_ADF", "A330_FO_COM_BFO", "A330_RMP2_NAV",
        // measured 2026-11-29 (A330-300), by hand through the app's own route: one write flipped the read, a second
        // identical write flipped it back (the batteries from cold, the read settled in 2.1 to 2.3 s)
        "A330_BAT1", "A330_BAT2", "A330_APU_BAT", "A330_EXT_A", "A330_EXT_B", "A330_IR1", "A330_IR2", "A330_IR3",
        "A330_APU_MASTER",
        // measured 2026-11-29 (A330-300), the full sweep: one write flipped the read, the same write again flipped it back
        "A330_NORTH_REF", "A330_ISIS_BARO_STD", "A330_NWS_TOWING",
        // measured 2026-11-29 (A330-300), the survey: one set of 1 flipped the read, the same set again flipped it back
        // (the third radio panel's AM, NAV, VOR, LS, ADF and BFO keys)
        "A330_COM3_COM_AM", "A330_RMP3_NAV", "A330_COM3_COM_VOR", "A330_COM3_COM_LS", "A330_COM3_COM_ADF", "A330_COM3_COM_BFO",
        // the same survey: either EFB power key flipped INI_EFB_STATE, and the same set again flipped it back
        "A330_CPT_EFB_POWER", "A330_FO_EFB_POWER",
        // measured 2026-12-01 in flight (plan 13): ISIS LS, ISIS Bugs and both PFD/ND transfer keys ignored _Push and
        // _Release; one set of 1 flipped their own state and the same set again flipped it back
        "A330_ISIS_LS", "A330_ISIS_BUGS", "A330_CPT_PFD_ND_XFR", "A330_FO_PFD_ND_XFR",
        // the same survey: the cockpit door video (INI_CKPT_DOOR_VIDEO) and the ECAM video key (INI_ECAM_VIDEO_STATE)
        "A330_CKPT_DOOR_VIDEO", "A330_ECAM_VIDEO",
        // the same survey: the passenger masks' guard (INI_OXYGEN_MASK_MAN_GUARD) and the oxygen timer reset (INI_TMR_RESET_STATE)
        "A330_MASK_MAN_COVER", "A330_OXY_TMR_RESET",
        // the same survey: the emergency generator test's guard (INI_EMER_GEN_TEST_BUTTON_GUARD) and the MAN ON guard (INI_MAN_ON_GUARD)
        "A330_EMER_GEN_TEST_COVER", "A330_EMER_MAN_ON_COVER",
        // the same survey: the maintenance keys with a state (ground HF datalink, IFEC, passenger system, service interphone override, turbulence damper)
        "A330_GND_HF_DATALINK", "A330_IFEC", "A330_PAX_SYS", "A330_SVCE_INT_OVRD", "A330_TURB_DAMP",
        // the same survey: either autoland key flipped INI_AUTOLAND_LIGHT_TEST, the same set flipped it back
        "A330_CPT_AUTOLAND", "A330_FO_AUTOLAND",
    };

    [Fact]
    public void The_radio_panels_nav_keys_show_their_own_state()
    {
        // the third radio panel's the same (measured 2026-11-29)
        foreach (string side in new[] { "CPT", "FO", "COM3" })
            foreach (string key in new[] { "VOR", "LS", "ADF", "BFO" })
            {
                var c = Map.Controls.Single(x => x.Key == $"A330_{side}_COM_{key}");
                Assert.Equal(($"INI_COMM_{key}_{side}", "select"), (c.Read, c.Kind));
                Assert.Equal(new[] { "Off", "On" }, c.Positions!.OrderBy(p => p.Value).Select(p => p.Label));
            }
        Assert.Equal("INI_CPT_RADIO_MODE", Map.Controls.Single(x => x.Key == "A330_RMP1_NAV").Read);
        Assert.Equal("INI_FO_RADIO_MODE", Map.Controls.Single(x => x.Key == "A330_RMP2_NAV").Read);
        Assert.Equal("INI_COMM_NAV_COM3_COMMAND", Map.Controls.Single(x => x.Key == "A330_RMP3_NAV").Read);
    }

    [Fact]
    public void Each_audio_panel_has_a_reception_key_for_every_channel()
    {
        // 16 a side, each set by value and read by its own XMLVAR_..._SWITCH_DOWN (measured 2026-11-28; the third audio
        // panel's 2026-11-29)
        foreach (string side in new[] { "CPT", "FO", "COM3" })
        {
            var rx = Map.Controls.Where(c => c.Key.StartsWith($"A330_{side}_RX_", StringComparison.Ordinal)).ToList();
            Assert.Equal(16, rx.Count);
            Assert.All(rx, c => Assert.True(c.Read!.StartsWith("XMLVAR_", StringComparison.Ordinal)
                                            && c.Read.EndsWith($"_{side}_SWITCH_DOWN", StringComparison.Ordinal), c.Key));
            Assert.All(rx, c => Assert.False(A330Write.PressedByValue(c), c.Key));
        }
    }

    [Fact]
    public void The_ADR_buttons_read_their_own_button()
    {
        // INI_ADRn_STATE, today's read, is whether the ADR runs: 0 with the IRS off, whatever the button (the
        // sweep's "dead"); INI_ADRn_BUTTON followed every press (measured 2026-11-28)
        foreach (int n in new[] { 1, 2, 3 })
        {
            var adr = Map.Controls.Single(c => c.Key == $"A330_ADR{n}");
            Assert.Equal($"INI_ADR{n}_BUTTON", adr.Read);
            Assert.Equal("On", adr.Positions!.Single(p => p.Value == 1).Label);
            Assert.Equal("Off", adr.Positions!.Single(p => p.Value == 0).Label);
        }
    }

    [Fact]
    public void The_altimeter_units_and_the_wipers_read_the_aircrafts_own_variables()
    {
        // measured 2026-11-29 (A330-300): the unit reads 0 at IN/HG and 1 at HPA, the wiper follows 0, 1 and 2; the
        // read was the control's own input event until then
        foreach (var (key, read) in new[] { ("A330_CPT_BARO_UNIT", "XMLVAR_BARO_SELECTOR_HPA_1"), ("A330_FO_BARO_UNIT", "XMLVAR_BARO_SELECTOR_HPA_2"),
                                            ("A330_CPT_WIPER", "CPT_WIPER_SWITCH"), ("A330_FO_WIPER", "FO_WIPER_SWITCH") })
        {
            var c = Map.Controls.Single(x => x.Key == key);
            Assert.Equal(read, c.Read);
            Assert.Equal(A330ControlMap.ReadKind.LVar, A330ControlMap.ParseReadKind(c.Read!).kind);
            Assert.All(c.Positions!, p => Assert.Equal(p.Value, p.Input));
        }
    }

    [Fact]
    public void The_chronos_come_back_in_three_presses()
    {
        // measured 2026-11-29 (A330-300): each steps 0 Reset, 1 Running, 2 Stopped, 0 again
        Assert.Equal(new[] { "A330_CHRONO", "A330_FO_CHRONO" },
            Map.Controls.Where(c => c.PressesToCycle != null).Select(c => c.Key).OrderBy(k => k, StringComparer.Ordinal));
        Assert.All(new[] { "A330_CHRONO", "A330_FO_CHRONO" }, k => Assert.Equal(3, Map.Controls.Single(c => c.Key == k).PressesToCycle));
    }

    [Fact]
    public void The_measured_toggles_are_pressed_in_the_embedded_map()
    {
        Assert.Equal(124, MeasuredToggles.Distinct(StringComparer.Ordinal).Count());
        foreach (string key in MeasuredToggles)
        {
            var c = Map.Controls.Single(x => x.Key == key);
            Assert.True(A330Write.PressedByValue(c), key);
            Assert.Equal(1, c.Press);
            // one press is one set of 1, toward whichever position, and only from a known read that differs
            var other = c.Positions!.Single(p => p.Value != c.Positions![0].Value);
            Assert.Equal(new A330InputEventPressCall(c.Event!, 1), Assert.Single(A330Write.ToPosition(c, c.Positions![0].Value, other.Value).Calls));
            Assert.Equal(A330WriteOutcome.Refused, A330Write.ToPosition(c, null, other.Value).Outcome);
        }
        // nothing else is pressed that way: the engine masters stay toggles that write their Set's value
        Assert.Equal(MeasuredToggles.OrderBy(k => k, StringComparer.Ordinal),
            Map.Controls.Where(A330Write.PressedByValue).Select(c => c.Key).OrderBy(k => k, StringComparer.Ordinal));
    }
}

/// <summary>The A330's panel words read the same on a comma-decimal PC.</summary>
public class A330ControlMapCultureTests
{
    public static TheoryData<string> Cultures() => new() { "sv-SE", "de-DE", "en-US" };

    private static (IniA330Definition def, SimConnectManager sim) Shown(params (string Key, double Value)[] cache)
    {
        var sim = Tests.FirstOfficer.SeededSimConnectCache.With(cache);
        var def = new IniA330Definition();
        def.GetVariables();
        def.OnDisplayPanelShown("test", sim);   // hands the definition its cache, as MainForm does
        return (def, sim);
    }

    private static string Display(IniA330Definition def, string key, double value)
    {
        Assert.True(def.TryGetDisplayOverride(key, value, out var text));
        return text;
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void The_trim_reads_a_decimal_point_on_every_culture(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            Assert.Equal("1.7 up", IniA330Definition.FormatTrim(1.7));
            Assert.Equal("0.4 down", IniA330Definition.FormatTrim(-0.4));
            Assert.Equal("0.0", IniA330Definition.FormatTrim(0.01));
            var (def, _) = Shown();
            // the row is fed the simulator's value, 0.4 of the cockpit's trim (measured 2026-12-01: -0.19995 at "0.5 DN")
            Assert.Equal("0.5 down", Display(def, "A330_TRIM", -0.19995));
            return 0;
        });

    // the rudder trim read-out (RUDDER_TRIM_ACTUAL_ANGLE, negative nose left: measured 2026-11-29 with the hydraulics on),
    // in the A32NX's words: "Neutral" under a tenth of a degree, else the side and the degrees with a point
    [Theory]
    [MemberData(nameof(Cultures))]
    public void The_rudder_trim_reads_left_and_right_with_a_point_on_every_culture(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            Assert.Equal("Left 1.1 degrees", IniA330Definition.FormatRudderTrim(-1.0987));
            Assert.Equal("Right 0.5 degrees", IniA330Definition.FormatRudderTrim(0.5298));
            Assert.Equal("Neutral", IniA330Definition.FormatRudderTrim(-0.05));
            Assert.Equal("Neutral", IniA330Definition.FormatRudderTrim(0));
            var (def, _) = Shown();
            Assert.Equal("Left 5.6 degrees", Display(def, "A330_RUD_TRIM_POS", -5.572));
            return 0;
        });

    [Fact]
    public void The_rudder_trim_keys_reach_the_aircraft_by_their_measured_routes()
    {
        // measured 2026-11-29 (evening), hydraulics on: the reset key's _Push / _Release did nothing and one set of its
        // input event reset the trim; the simulator's RUDDER_TRIM_LEFT and _RIGHT step it about 0.55 degrees a press
        var byKey = A330ControlMap.Embedded.Controls.ToDictionary(c => c.Key);
        var reset = A330Write.Press(byKey["A330_RUD_TRIM_RESET"], 1);
        Assert.Equal(A330WriteOutcome.Writes, reset.Outcome);
        Assert.Equal(new A330InputEventPressCall("AIRLINER_TRIM_RESET", 1), Assert.Single(reset.Calls));
        foreach (var (key, rpn) in new[] { ("A330_RUD_TRIM_LEFT", "(>K:RUDDER_TRIM_LEFT)"), ("A330_RUD_TRIM_RIGHT", "(>K:RUDDER_TRIM_RIGHT)") })
        {
            var plan = A330Write.Press(byKey[key], 1);
            Assert.Equal(new A330CalcCall(rpn), Assert.Single(plan.Calls));
            Assert.Null(byKey[key].State);   // stateless: the press says "<label> pressed", as the A32NX's nudges
        }
        var pos = byKey["A330_RUD_TRIM_POS"];
        Assert.Equal(("status", "RUDDER_TRIM_ACTUAL_ANGLE", "Rudder Trim"), (pos.Kind, pos.Read, pos.Label));
        Assert.Equal("Flight Controls", pos.Panel);
    }
}

/// <summary>The landing elevation read-out is a silent display row: no lamp positions, so no spoken change and no Ctrl+M row.</summary>
public class A330LandingElevationReadOutTests
{
    [Fact]
    public void Landing_elevation_read_out_is_not_announced_and_has_no_ctrl_m_row()
    {
        var v = new IniA330Definition().GetVariables()["A330_LDG_ELEV_FT"];
        Assert.False(v.IsAnnounced);
        Assert.True(v.ExcludeFromMonitorManager);
        Assert.Empty(v.ValueDescriptions);
    }
}

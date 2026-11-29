using MSFSBlindAssist.Aircraft.A330;

namespace MSFSBlindAssist.Tests;

/// <summary>The fields the generated map carries beyond the positions: which positions are proven, which
/// guard covers a switch, what a key's press changes, a slider's unit (plan 04). In-memory maps, so no
/// test depends on a label.</summary>
public class A330PanelMapFieldsTests
{
    [Fact]
    public void An_unproven_position_is_marked_in_the_map()
    {
        var map = A330ControlMap.Parse("""
            { "version": 1, "sections": [], "controls": [
              { "key": "K_A", "kind": "select", "event": "E", "positions": [
                  { "value": 0, "input": 0, "label": "a", "proven": true },
                  { "value": 1, "input": 1, "label": "b", "proven": false },
                  { "value": 2, "input": 2, "label": "c" } ] } ] }
            """);
        var ps = map.Controls.Single().Positions!;
        Assert.True(ps[0].Proven);
        Assert.False(ps[1].Proven);
        Assert.False(ps[2].Proven);

        var embedded = A330ControlMap.Embedded.Controls;
        Assert.All(embedded.Single(c => c.Key == "A330_WX_PWS").Positions!, p => Assert.True(p.Proven));
        // the strobe's On is proven (LIGHT STROBE reads 1 there); Auto on the ground and Off both read 0, so they are not
        var strobe = embedded.Single(c => c.Key == "A330_STROBE").Positions!;
        Assert.True(strobe.Single(p => p.Value == 0).Proven);
        Assert.All(strobe.Where(p => p.Value != 0), p => Assert.False(p.Proven));
        // a control nothing has proven stays unmarked
        Assert.All(embedded.Single(c => c.Key == "A330_PACK1").Positions!, p => Assert.False(p.Proven));
    }

    [Fact]
    public void Each_position_the_2026_11_29_session_proved_is_marked_and_no_other_of_its_controls()
    {
        var by = A330ControlMap.Embedded.Controls.ToDictionary(c => c.Key);
        var expected = new Dictionary<string, double[]>
        {
            ["A330_SEAT_BELTS"] = new double[] { 0, 1 }, ["A330_NO_SMOKING"] = new double[] { 0 }, ["A330_LANDING_LT"] = new double[] { 0, 1 },
            ["A330_STROBE"] = new double[] { 0 }, ["A330_NOSE_LT"] = new double[] { 2 }, ["A330_XPDR_MODE"] = new double[] { 0, 1, 2 },
            ["A330_TCAS_MODE"] = new double[] { 0, 1, 2 }, ["A330_WX_SYS"] = new double[] { 1 }, ["A330_CPT_WIPER"] = new double[] { 0 },
            ["A330_FUEL1L1"] = new double[] { 0, 1 }, ["A330_XBLEED"] = new double[] { 0 },
            // Task 5: the guards the aircraft interlocks (the switch refuses at 0), the trim tank feed by its valve
            ["A330_TRIM_TANK_FEED_COVER"] = new double[] { 0, 1 }, ["A330_LDG_SYS_COVER"] = new double[] { 0, 1 },
            ["A330_PRESS_VALVE_SEL_COVER"] = new double[] { 0, 1 }, ["A330_TRIM_TANK_FEED"] = new double[] { 0, 2 },
            // the gravity gear's outer guard: the left and right guards move only while it reads 1
            ["A330_GRAVITY_COVER"] = new double[] { 0, 1 },
        };
        foreach (var (key, values) in expected)
        {
            var c = by[key];
            Assert.Equal(values, c.Positions!.Where(p => p.Proven).Select(p => p.Value).OrderBy(v => v));
            Assert.Equal("2026-11-29", c.Proof!.Measured);
        }
        // the lamp proofs name the variable the runner reads; a by-hand proof names none
        Assert.Equal("INI_TCAS_TARA", by["A330_TCAS_MODE"].Proof!.Read);
        Assert.Equal("INI_OUTER_TANK_LEFT_PUMP_ON", by["A330_FUEL1L1"].Proof!.Read);
        Assert.All(by.Values.Where(c => c.Proof?.Kind == "measured"), c => Assert.Null(c.Proof!.Read));
    }

    [Fact]
    public void A_measured_proof_parses()
    {
        var map = A330ControlMap.Parse("""
            { "version": 1, "sections": [], "controls": [
              { "key": "K_NOSE", "kind": "select", "event": "E", "positions": [
                  { "value": 2, "input": 2, "label": "Off", "proven": true } ],
                "proof": { "kind": "measured", "text": "LIGHT TAXI reads 1 at T.O. and Taxi, 0 at Off", "measured": "2026-11-29" } } ] }
            """);
        var proof = map.Controls.Single().Proof!;
        Assert.Equal("measured", proof.Kind);
        Assert.Equal("LIGHT TAXI reads 1 at T.O. and Taxi, 0 at Off", proof.Text);
        Assert.Equal("2026-11-29", proof.Measured);
        Assert.Null(proof.Read);
        Assert.Null(proof.When);
    }

    [Fact]
    public void A_guard_state_unit_and_proof_parse()
    {
        var map = A330ControlMap.Parse("""
            { "version": 1, "sections": [], "controls": [
              { "key": "K_SW", "kind": "select", "event": "E1", "guard": "K_SW_COVER" },
              { "key": "K_BTN", "kind": "button", "event": "E2", "state": "INI_X", "pressesToCycle": 3 },
              { "key": "K_TILT", "kind": "continuous", "event": "E3", "min": 0, "max": 30,
                "unit": { "name": "degrees", "min": -15, "max": 15 } },
              { "key": "K_PWS", "kind": "select", "event": "E4",
                "proof": { "kind": "ewd_memo", "text": "PRED W/S OFF", "when": "1", "measured": "2026-11-22" } },
              { "key": "K_PLAIN", "kind": "button", "event": "E5" } ] }
            """);
        var by = map.Controls.ToDictionary(c => c.Key);
        Assert.Equal("K_SW_COVER", by["K_SW"].Guard);
        Assert.Equal("INI_X", by["K_BTN"].State);
        Assert.Equal(3, by["K_BTN"].PressesToCycle);
        Assert.Equal("degrees", by["K_TILT"].Unit!.Name);
        Assert.Equal(-15, by["K_TILT"].Unit!.Min);
        Assert.Equal(15, by["K_TILT"].Unit!.Max);
        var proof = by["K_PWS"].Proof!;
        Assert.Equal("ewd_memo", proof.Kind);
        Assert.Equal("PRED W/S OFF", proof.Text);
        Assert.Equal("1", proof.When);
        Assert.Null(proof.Page);
        Assert.Null(by["K_PLAIN"].Guard);
        Assert.Null(by["K_PLAIN"].State);
        Assert.Null(by["K_PLAIN"].Unit);
        Assert.Null(by["K_PLAIN"].Proof);
        Assert.Null(by["K_PLAIN"].PressesToCycle);
    }

    [Fact]
    public void A_keys_selects_and_a_covers_open_parse()
    {
        var map = A330ControlMap.Parse("""
            { "version": 1, "sections": [], "controls": [
              { "key": "K_FUEL", "kind": "button", "event": "E1", "state": "INI_P", "selects": 8 },
              { "key": "K_ALL", "kind": "button", "event": "E2", "state": "INI_P", "selects": null },
              { "key": "K_COVER", "kind": "select", "event": "E3", "open": 1 },
              { "key": "K_PLAIN", "kind": "button", "event": "E4" } ] }
            """);
        var by = map.Controls.ToDictionary(c => c.Key);
        Assert.Equal(8, by["K_FUEL"].Selects);
        Assert.Null(by["K_ALL"].Selects);
        Assert.Equal(1, by["K_COVER"].Open);
        Assert.Null(by["K_PLAIN"].Selects);
        Assert.Null(by["K_PLAIN"].Open);
    }

    [Fact]
    public void Every_cover_is_silent_and_out_of_the_ctrl_m_list()
    {
        // a cover is a control another names as its guard (the map's field), whatever its label says: it is operated on
        // the way to its switch, so it is never narrated and has no Ctrl+M row
        var covers = A330ControlMap.Embedded.Controls.Where(c => c.Guard != null).Select(c => c.Guard!).ToHashSet();
        Assert.Equal(41, covers.Count);   // Task 5 (2026-11-29): and the third radio panel's NAV cover
        var def = new MSFSBlindAssist.Aircraft.IniA330Definition();
        var vars = def.GetVariables();
        var rows = MSFSBlindAssist.Services.MonitorRowBuilder.Build(vars).Select(r => r.Key).ToHashSet();
        foreach (string k in covers)
        {
            Assert.True(vars.ContainsKey(k), k);
            Assert.True(vars[k].ExcludeFromMonitorManager, k);
            Assert.DoesNotContain(k, rows);
            var speech = new SpeechCapture();
            foreach (double v in vars[k].ValueDescriptions.Keys)
                Assert.True(def.ProcessSimVarUpdate(k, v, speech), k);   // consumed, so MainForm says nothing either
            Assert.Empty(speech.All);
            Assert.True(vars[k].RefreshesControlWhenDefHandled(vars[k].ValueDescriptions.Keys.First()), k);
        }
    }
}

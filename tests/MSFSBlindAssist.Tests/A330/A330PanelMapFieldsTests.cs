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
        Assert.All(embedded.Single(c => c.Key == "A330_STROBE").Positions!, p => Assert.False(p.Proven));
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
        Assert.Equal(28, covers.Count);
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

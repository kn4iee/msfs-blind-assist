using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>COM tuning and the squawk as the A32NX's panels offer them (typed fields MainForm's generic path drives
/// with the stock events), the A330's own frequency rows, and the first officer's radio and audio panels. Measured
/// 2026-11-28 on the ground: K:COM_STBY_RADIO_SET_HZ, COM2_STBY_RADIO_SET_HZ, COM1_RADIO_SWAP and COM2_RADIO_SWAP
/// moved INI_COMn_(STBY_)FREQUENCY, K:XPNDR_SET moved TRANSPONDER CODE:1; COM3_STBY_RADIO_SET_HZ moved nothing.</summary>
public class A330RadioTests
{
    private static readonly IniA330Definition Def = new();

    [Theory]
    [InlineData("Captain Radio Panel", "COM_STANDBY_FREQUENCY_SET:1", "COM_ACTIVE_FREQUENCY_SET:1")]
    [InlineData("First Officer Radio Panel", "COM_STANDBY_FREQUENCY_SET:2", "COM_ACTIVE_FREQUENCY_SET:2")]
    public void Each_radio_panel_offers_its_COM_frequencies_first(string panel, string standby, string active)
    {
        var rows = Def.GetPanelControls()[panel];
        Assert.Equal(new[] { standby, active }, rows.Take(2));
        var vars = Def.GetVariables();
        // MainForm's generic typed-field path keys on the name: "COM_", "FREQUENCY_SET" and the radio's ":n"
        Assert.Equal(SimVarType.SimVar, vars[standby].Type);
        Assert.False(vars[standby].IsAnnounced);
        Assert.Null(Def.StockComTuningRefusal);   // the aircraft follows the stock events (measured)
    }

    [Fact]
    public void The_transponder_panel_offers_the_squawk_first()
    {
        Assert.Equal("TRANSPONDER_CODE_SET", Def.GetPanelControls()["Transponder and TCAS"][0]);
        Assert.Equal(SimVarType.Event, Def.GetVariables()["TRANSPONDER_CODE_SET"].Type);
        Assert.Contains("A330_XPDR_CODE", Def.GetPanelDisplayVariables()["Transponder and TCAS"]);
    }

    [Theory]
    [InlineData("Captain Radio Panel", "A330_COM1_ACTIVE", "INI_COM1_FREQUENCY")]
    [InlineData("Captain Radio Panel", "A330_COM1_STANDBY", "INI_COM1_STBY_FREQUENCY")]
    [InlineData("First Officer Radio Panel", "A330_COM2_ACTIVE", "INI_COM2_FREQUENCY")]
    [InlineData("First Officer Radio Panel", "A330_COM2_STANDBY", "INI_COM2_STBY_FREQUENCY")]
    public void The_frequency_rows_read_the_aircrafts_own_radios(string panel, string key, string lvar)
    {
        Assert.Contains(key, Def.GetPanelDisplayVariables()[panel]);
        Assert.Equal(lvar, Def.GetVariables()[key].Name);
        Assert.Equal(SimVarType.LVar, Def.GetVariables()[key].Type);
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    [InlineData("en-US")]
    public void A_frequency_shows_in_MHz_with_a_point_on_any_culture(string culture)
    {
        // the aircraft's own rows hold kHz (124850 is 124.850 MHz)
        Assert.Equal("124.850", TestCulture.Run(culture, () => IniA330Definition.FormatFrequency(124850)));
        Assert.Equal("121.500", TestCulture.Run(culture, () => IniA330Definition.FormatFrequency(121500)));
    }

    [Theory]
    [InlineData(0x2000, "2000")]   // TRANSPONDER CODE:1 in BCO16, as the A32NX reads it (0x2000 = 8192 is 2000)
    [InlineData(0x0422, "0422")]
    [InlineData(0x7700, "7700")]
    public void A_squawk_shows_four_digits(double bco16, string shown) => Assert.Equal(shown, IniA330Definition.FormatSquawk(bco16));

    [Fact]
    public void The_first_officers_radio_keys_read_back_its_own_selected_radio()
    {
        var map = A330ControlMap.Embedded;
        foreach (var key in new[] { "A330_FO_COM_VHF1", "A330_FO_COM_VHF2", "A330_FO_COM_VHF3", "A330_FO_COM_HF1", "A330_FO_COM_HF2" })
        {
            var c = map.Controls.Single(x => x.Key == key);
            Assert.Equal("First Officer Radio Panel", c.Panel);
            Assert.Equal("INI_SELECTED_RADIO_FO", c.State);
        }
        var row = map.Controls.Single(x => x.Key == "A330_RMP2_SELECTED");
        Assert.Equal(("status", "INI_SELECTED_RADIO_FO"), (row.Kind, row.Read));
        Assert.Equal(map.Controls.Single(x => x.Key == "A330_RMP1_SELECTED").Positions!.Select(p => (p.Value, p.Label)),
            row.Positions!.Select(p => (p.Value, p.Label)));
    }
}

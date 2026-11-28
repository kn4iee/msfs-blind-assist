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

    // ---- the active frequency: the A330 applies a standby set 150 to 350 ms later (measured 2026-11-28), and its swap
    // acts on what its own standby holds, so MainForm's generic set-then-swap 100 ms apart swapped the OLD standby in
    // (typed 118.7: active 121.500, the previous standby, and "Active frequency set to 118.700" said all the same)

    /// <summary>A panel I/O whose fresh reads follow a script per key, logging reads and writes in one order.</summary>
    private sealed class Scripted
    {
        public readonly List<string> Log = new();
        public readonly Dictionary<string, Queue<double?>> Fresh = new(StringComparer.Ordinal);
        public bool CanCalc = true;
        public A330PanelIo Io => new()
        {
            CanCalc = () => CanCalc,
            TrySetInput = (e, v) => { Log.Add($"set {e} {v}"); return true; },
            Press = (e, ms) => Log.Add($"press {e}"),
            Calc = rpn => Log.Add($"calc {rpn}"),
            Cached = _ => null,
            ReadFresh = (k, ct) =>
            {
                Log.Add($"read {k}");
                if (!Fresh.TryGetValue(k, out var q) || q.Count == 0) return Task.FromResult<double?>(null);
                return Task.FromResult(q.Count > 1 ? q.Dequeue() : q.Peek());   // the last value stays
            },
            Request = _ => { },
            Delay = _ => Task.CompletedTask,
        };
    }

    private sealed class RadioDef : IniA330Definition
    {
        public RadioDef(Scripted io) : base(A330ControlMap.Embedded) => PanelIo = _ => io.Io;
    }

    private static (Scripted io, A330PanelSetTests.Spoken said) SetActive(string key, double mhz, double[] standby, double[] active)
    {
        var io = new Scripted();
        io.Fresh[key.EndsWith(":2") ? "A330_COM2_STANDBY" : "A330_COM1_STANDBY"] = new Queue<double?>(standby.Select(v => (double?)v));
        io.Fresh[key.EndsWith(":2") ? "A330_COM2_ACTIVE" : "A330_COM1_ACTIVE"] = new Queue<double?>(active.Select(v => (double?)v));
        var def = new RadioDef(io);
        var said = new A330PanelSetTests.Spoken();
        Assert.True(def.HandleUIVariableSet(key, mhz, def.GetVariables()[key], new SimConnectManager(IntPtr.Zero), said));
        return (io, said);
    }

    [Fact]
    public void An_active_frequency_swaps_only_once_the_standby_reads_it()
    {
        var (io, said) = SetActive("COM_ACTIVE_FREQUENCY_SET:1", 118.7, standby: new[] { 124850.0, 124850, 118700 }, active: new[] { 118700.0 });
        var writes = io.Log.Where(l => l.StartsWith("calc", StringComparison.Ordinal)).ToList();
        Assert.Equal(new[] { "calc 118700000 (>K:COM_STBY_RADIO_SET_HZ)", "calc (>K:COM1_RADIO_SWAP)" }, writes);
        // the swap comes after the read that saw the typed frequency, never before it
        int landed = io.Log.FindIndex(l => l == "calc (>K:COM1_RADIO_SWAP)");
        Assert.Equal(3, io.Log.Take(landed).Count(l => l == "read A330_COM1_STANDBY"));
        Assert.Equal(new[] { "Active frequency set to 118.700" }, said.Lines);
    }

    [Fact]
    public void A_standby_that_never_reads_the_frequency_is_never_swapped()
    {
        var (io, said) = SetActive("COM_ACTIVE_FREQUENCY_SET:1", 118.7, standby: new[] { 124850.0 }, active: new[] { 124850.0 });
        Assert.DoesNotContain(io.Log, l => l.Contains("RADIO_SWAP", StringComparison.Ordinal));
        Assert.Equal(new[] { "COM 1 active frequency not set: the standby did not change to 118.700." }, said.Lines);
    }

    [Fact]
    public void A_swap_that_did_not_land_says_the_active_frequency_it_reads()
    {
        var (_, said) = SetActive("COM_ACTIVE_FREQUENCY_SET:1", 118.7, standby: new[] { 118700.0 }, active: new[] { 124850.0 });
        Assert.Equal(new[] { "COM 1 active: 124.850" }, said.Lines);
    }

    [Fact]
    public void COM_2_uses_its_own_events()
    {
        var (io, said) = SetActive("COM_ACTIVE_FREQUENCY_SET:2", 121.5, standby: new[] { 121500.0 }, active: new[] { 121500.0 });
        Assert.Equal(new[] { "calc 121500000 (>K:COM2_STBY_RADIO_SET_HZ)", "calc (>K:COM2_RADIO_SWAP)" },
            io.Log.Where(l => l.StartsWith("calc", StringComparison.Ordinal)));
        Assert.Equal(new[] { "Active frequency set to 121.500" }, said.Lines);
    }

    [Theory]
    [InlineData(117.975)]
    [InlineData(137.0)]
    [InlineData(double.NaN)]
    public void An_active_frequency_out_of_range_is_refused(double mhz)
    {
        var (io, said) = SetActive("COM_ACTIVE_FREQUENCY_SET:1", mhz, standby: new[] { 124850.0 }, active: new[] { 124850.0 });
        Assert.Empty(io.Log.Where(l => l.StartsWith("calc", StringComparison.Ordinal)));
        Assert.Equal(new[] { "Invalid COM frequency. Range: 118.000 to 136.975 MHz" }, said.Lines);
    }

    [Fact]
    public void An_active_frequency_without_the_calculator_path_is_refused()
    {
        var io = new Scripted { CanCalc = false };
        var def = new RadioDef(io);
        var said = new A330PanelSetTests.Spoken();
        Assert.True(def.HandleUIVariableSet("COM_ACTIVE_FREQUENCY_SET:1", 118.7, def.GetVariables()["COM_ACTIVE_FREQUENCY_SET:1"], new SimConnectManager(IntPtr.Zero), said));
        Assert.Empty(io.Log);
        Assert.Equal(new[] { "COM 1 Active Frequency unavailable: the MobiFlight module is not responding." }, said.Lines);
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    public void The_active_frequency_writes_and_words_do_not_depend_on_the_culture(string culture)
    {
        var (io, said) = TestCulture.Run(culture, () => SetActive("COM_ACTIVE_FREQUENCY_SET:1", 118.275, standby: new[] { 118275.0 }, active: new[] { 118275.0 }));
        Assert.Contains("calc 118275000 (>K:COM_STBY_RADIO_SET_HZ)", io.Log);
        Assert.Equal(new[] { "Active frequency set to 118.275" }, said.Lines);
    }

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

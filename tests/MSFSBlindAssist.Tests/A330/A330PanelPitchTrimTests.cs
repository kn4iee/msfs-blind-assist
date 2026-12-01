using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>Plan 13 Task 2: the A330's pitch trim as a typed field in Flight Controls, as the Fenix has one. Measured
/// 2026-12-01 on the ground with both engines running: <c>5149 (&gt;B:AIRLINER_ELEVATORTRIM_Set)</c> set the
/// stabiliser at once to 4.3998 degrees nose up (5149 is the nose-up share of 16384 of the 14 degree up limit), and
/// <c>ELEVATOR TRIM POSITION</c> (nose up positive) reads what the MCDU's THS shows. Nose down was not measured.</summary>
public class A330PanelPitchTrimTests
{
    private const string Key = A330PitchTrim.SetKey;

    // ---------------- the scale (pure) ----------------

    [Fact]
    public void Four_point_four_up_is_the_measured_5149()
    {
        Assert.True(A330PitchTrim.TryToInput(4.4, out double input, out string? error));
        Assert.Null(error);
        Assert.Equal(5149, input);
    }

    [Theory]
    [InlineData(0.14, 117)]    // a tenth: 0.1 / 14 x 16384
    [InlineData(0.16, 234)]    // two tenths
    [InlineData(0, 0)]
    [InlineData(-0.04, 0)]     // rounds to 0.0: no nose down
    [InlineData(14.0, 16383)]  // the up limit, at the input's top
    public void A_tenth_is_the_smallest_step(double degrees, double expected)
    {
        Assert.True(A330PitchTrim.TryToInput(degrees, out double input, out _));
        Assert.Equal(expected, input);
    }

    [Theory]
    [InlineData(-0.8)]
    [InlineData(-0.05)]
    public void Nose_down_is_refused_until_measured(double degrees)
    {
        Assert.False(A330PitchTrim.TryToInput(degrees, out _, out string? error));
        Assert.Equal("Pitch trim down is not available yet. Range: up 0.0 to up 14.0", error);
    }

    [Theory]
    [InlineData(14.1)]
    [InlineData(20)]
    public void Above_fourteen_is_out_of_range(double degrees)
    {
        Assert.False(A330PitchTrim.TryToInput(degrees, out _, out string? error));
        Assert.Equal("Pitch trim out of range. Range: up 0.0 to up 14.0", error);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void NaN_is_an_invalid_number(double degrees)
    {
        Assert.False(A330PitchTrim.TryToInput(degrees, out _, out string? error));
        Assert.Equal("Invalid number format", error);
    }

    [Theory]
    [InlineData(4.4)]
    [InlineData(0)]
    [InlineData(0.04)]
    [InlineData(13.96)]
    [InlineData(-0.8)]
    public void Describe_says_what_the_Fenix_says(double degrees)
        => Assert.Equal(FenixA320ElevatorTrim.Describe(degrees), A330PitchTrim.Describe(degrees));

    [Theory]
    [InlineData("sv-SE")]
    [InlineData("de-DE")]
    public void The_words_and_the_range_keep_a_point_under_a_comma_culture(string culture)
    {
        Assert.Equal("up 4.4", TestCulture.Run(culture, () => A330PitchTrim.Describe(4.4)));
        string? error = TestCulture.Run(culture, () => { A330PitchTrim.TryToInput(15, out _, out string? e); return e; });
        Assert.Equal("Pitch trim out of range. Range: up 0.0 to up 14.0", error);
    }

    // ---------------- the field ----------------

    private static readonly IniA330Definition Def = new();

    [Fact]
    public void The_field_is_first_in_flight_controls()
    {
        Assert.Equal(Key, Def.GetPanelControls()["Flight Controls"][0]);
        var v = Def.GetVariables()[Key];
        Assert.Contains("_SET", Key);   // MainForm renders a key with _SET as a typed field
        Assert.Equal("Pitch Trim", v.DisplayName);   // the Fenix's name
        Assert.True(v.UnparseableTextAsNaN);   // letters are refused, never written as 0
        Assert.Contains("Enter", v.EntryHelpText);
        Assert.False(v.IsAnnounced);
    }

    /// <summary>A panel I/O whose fresh reads of the field's own row follow a script, logging reads and writes in one
    /// order; its delays move a clock the trim call-out reads.</summary>
    private sealed class Scripted
    {
        public readonly List<string> Log = new();
        public readonly Queue<double?> Trim = new();
        public bool CanCalc = true;
        public long Now;
        public Action<string>? OnCalc;
        public Func<Task>? DelayGate;
        public A330PanelIo Io => new()
        {
            CanCalc = () => CanCalc,
            TrySetInput = (e, v) => { Log.Add($"set {e} {v}"); return true; },
            Press = (e, ms) => Log.Add($"press {e}"),
            Calc = rpn => { Log.Add($"calc {rpn}"); OnCalc?.Invoke(rpn); },
            Cached = _ => null,
            ReadFresh = (k, ct) =>
            {
                Log.Add($"read {k}");
                if (k != Key || Trim.Count == 0) return Task.FromResult<double?>(null);
                return Task.FromResult(Trim.Count > 1 ? Trim.Dequeue() : Trim.Peek());   // the last value stays
            },
            Request = _ => { },
            Delay = ms => { Now += ms; return DelayGate?.Invoke() ?? Task.CompletedTask; },
        };
    }

    private sealed class TrimDef : IniA330Definition
    {
        public TrimDef(Scripted io) : base(A330ControlMap.Embedded)
        {
            PanelIo = _ => io.Io;
            TrimClockMs = () => io.Now;
        }
    }

    private static bool Type(IniA330Definition def, double degrees, A330PanelSetTests.Spoken said)
        => def.HandleUIVariableSet(Key, degrees, def.GetVariables()[Key], new SimConnectManager(IntPtr.Zero), said);

    private static IEnumerable<string> Calcs(Scripted io) => io.Log.Where(l => l.StartsWith("calc ") || l.StartsWith("set ") || l.StartsWith("press "));

    [Fact]
    public void A_typed_trim_writes_one_calculator_line()
    {
        var io = new Scripted();
        io.Trim.Enqueue(4.3998);
        Assert.True(Type(new TrimDef(io), 4.4, new A330PanelSetTests.Spoken()));
        Assert.Equal(new[] { "calc 5149 (>B:AIRLINER_ELEVATORTRIM_Set)" }, Calcs(io));
    }

    [Fact]
    public void The_trim_is_said_once_it_reads_back()
    {
        // the old trim first, then the new: said once, from the read-back, in the Fenix's sentence
        var io = new Scripted();
        foreach (var v in new double?[] { 0.0, 0.0, 4.3998 }) io.Trim.Enqueue(v);
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 4.4, said);
        Assert.Equal(new[] { "Pitch trim set to up 4.4" }, said.Lines);
    }

    [Fact]
    public void The_read_back_reads_the_fields_own_on_request_row()
    {
        // The "Stabilizer trim" row streams once a second on its own subscription, so a fresh read of it waits for the
        // next delivery (FreshReadPolicy: AwaitNextDelivery); the field's own row is read on request, within a frame.
        Assert.Equal(UpdateFrequency.OnRequest, Def.GetVariables()[Key].UpdateFrequency);
        Assert.Equal("ELEVATOR TRIM POSITION", Def.GetVariables()[Key].Name);
        var io = new Scripted();
        io.Trim.Enqueue(4.3998);
        Type(new TrimDef(io), 4.4, new A330PanelSetTests.Spoken());
        Assert.Equal(new[] { $"read {Key}" }, io.Log.Where(l => l.StartsWith("read ")));
    }

    [Fact]
    public void A_moving_trim_is_followed_until_it_arrives()
    {
        var io = new Scripted();
        foreach (var v in new double?[] { 0.0, 1.0, 2.0, 3.0, 4.0, 4.3998 }) io.Trim.Enqueue(v);
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 4.4, said);
        Assert.Equal(new[] { "Pitch trim set to up 4.4" }, said.Lines);
    }

    [Fact]
    public void A_trim_the_aircraft_did_not_follow_says_where_it_is()
    {
        // it never moved: said once it has read the same for two seconds (8 reads after the first), not after the 20 s
        var io = new Scripted();
        io.Trim.Enqueue(0.0);
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 4.4, said);
        Assert.Equal(new[] { "Pitch trim not set: it reads up 0.0" }, said.Lines);
        Assert.Equal(IniA330Definition.PitchTrimStillReads + 1, io.Log.Count(l => l.StartsWith("read ")));
    }

    [Fact]
    public void A_trim_that_stops_short_says_where_it_stopped()
    {
        var io = new Scripted();
        foreach (var v in new double?[] { 0.0, 1.0, 2.0 }) io.Trim.Enqueue(v);
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 4.4, said);
        Assert.Equal(new[] { "Pitch trim not set: it reads up 2.0" }, said.Lines);
    }

    [Fact]
    public void A_trim_that_never_stops_is_said_where_it_is_after_the_callouts_wait()
    {
        var io = new Scripted();
        for (int i = 0; i < 200; i++) io.Trim.Enqueue(i % 2 == 0 ? 1.0 : 1.2);   // moving, never there
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 4.4, said);
        Assert.Single(said.Lines);
        Assert.StartsWith("Pitch trim not set: it reads up 1.", said.Lines[0]);
        Assert.Equal(BaseAircraftDefinition.TypedTrimTravelMs, io.Now);
    }

    [Fact]
    public void A_trim_that_cannot_be_read_is_not_confirmed()
    {
        var io = new Scripted();
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 4.4, said);
        Assert.Equal(new[] { "Pitch trim not confirmed." }, said.Lines);
        Assert.Equal(IniA330Definition.PitchTrimStillReads, io.Log.Count(l => l.StartsWith("read ")));
    }

    [Fact]
    public void After_not_set_a_later_move_of_the_trim_is_spoken()
    {
        // "not set: up 0.0" (no hydraulic pressure, say) leaves the shared call-out with the trim just said and no wait:
        // the trim moving afterwards (the pressure comes on) is spoken as any change, never hidden as the typed trim's way
        var io = new Scripted();
        io.Trim.Enqueue(0.0);
        var said = new A330PanelSetTests.Spoken();
        var def = new TrimDef(io);
        def.ProcessSimVarUpdate("MON_ElevatorTrim", 0.0, said);   // the first reading, silent
        Type(def, 4.4, said);
        def.ProcessSimVarUpdate("MON_ElevatorTrim", 4.4, said);
        Assert.Equal(new[] { "Pitch trim not set: it reads up 0.0", "Trim up 4.4" }, said.Lines);
    }

    [Theory]
    [InlineData(-0.8, "Pitch trim down is not available yet. Range: up 0.0 to up 14.0")]
    [InlineData(double.NaN, "Invalid number format")]
    [InlineData(14.5, "Pitch trim out of range. Range: up 0.0 to up 14.0")]
    public void A_refused_value_writes_nothing(double degrees, string sentence)
    {
        var io = new Scripted();
        io.Trim.Enqueue(0.0);
        var said = new A330PanelSetTests.Spoken();
        Assert.True(Type(new TrimDef(io), degrees, said));   // handled: MainForm must not write it itself
        Assert.Empty(Calcs(io));
        Assert.Equal(new[] { sentence }, said.Lines);
    }

    [Fact]
    public void A_trim_with_the_calculator_path_down_says_so_and_writes_nothing()
    {
        var io = new Scripted { CanCalc = false };
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 4.4, said);
        Assert.Empty(Calcs(io));
        Assert.Equal(new[] { "Pitch Trim unavailable: the MobiFlight module is not responding." }, said.Lines);
    }

    [Fact]
    public void The_shared_trim_callout_is_told_before_the_write()
    {
        // The shared call-out (Output Shift+T) hears the stabiliser through MON_ElevatorTrim. The trim arriving the
        // moment the line is sent, and on its way, is the pilot's own typed value: said once, by the field (CORE-7).
        var io = new Scripted();
        foreach (var v in new double?[] { 0.0, 4.3998 }) io.Trim.Enqueue(v);
        var said = new A330PanelSetTests.Spoken();
        var def = new TrimDef(io) { TrimClockMs = () => 0 };
        def.ProcessSimVarUpdate("MON_ElevatorTrim", 0.0, said);   // the first reading, silent
        io.OnCalc = _ => def.ProcessSimVarUpdate("MON_ElevatorTrim", 4.3998, said);
        Type(def, 4.4, said);
        def.ProcessSimVarUpdate("MON_ElevatorTrim", 4.3998, said);
        Assert.Equal(new[] { "Pitch trim set to up 4.4" }, said.Lines);
    }

    [Fact]
    public void A_newer_entry_cancels_the_older_read_back()
    {
        var gates = new List<TaskCompletionSource>();
        var io = new Scripted { DelayGate = () => { var g = new TaskCompletionSource(); gates.Add(g); return g.Task; } };
        io.Trim.Enqueue(2.0);
        var said = new A330PanelSetTests.Spoken();
        var def = new TrimDef(io);
        Type(def, 4.4, said);
        Type(def, 2.0, said);
        Assert.Equal(2, gates.Count);
        gates[0].SetResult();   // the first entry's wait ends after the second was typed: it says nothing
        gates[1].SetResult();
        Assert.Equal(new[] { "Pitch trim set to up 2.0" }, said.Lines);
        Assert.Equal(new[] { "calc 5149 (>B:AIRLINER_ELEVATORTRIM_Set)", "calc 2341 (>B:AIRLINER_ELEVATORTRIM_Set)" }, Calcs(io));
    }

    [Theory]
    [InlineData("sv-SE")]
    [InlineData("de-DE")]
    public void The_line_and_the_sentence_are_invariant_under_a_comma_culture(string culture)
    {
        var io = new Scripted();
        io.Trim.Enqueue(0.3);
        var said = new A330PanelSetTests.Spoken();
        TestCulture.Run(culture, () => Type(new TrimDef(io), 0.3, said));
        Assert.Equal(new[] { "calc 351 (>B:AIRLINER_ELEVATORTRIM_Set)" }, Calcs(io));
        Assert.Equal(new[] { "Pitch trim set to up 0.3" }, said.Lines);
    }
}

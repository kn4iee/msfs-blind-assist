using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>Plan 13 Task 2: the A330's pitch trim as a typed field in Flight Controls, as the Fenix has one, in the
/// degrees the cockpit shows. Measured 2026-12-01 on the ground with both engines running, each write read on the
/// lower ECAM's F/CTL page and on <c>ELEVATOR TRIM POSITION</c>: the simulator's value is 0.4 of the cockpit's trim
/// (1.15818 at "2.9 UP", 1.76025 at "4.4 UP", 4.39978 at "11.0 UP"), and <c>n (&gt;B:AIRLINER_ELEVATORTRIM_Set)</c> sets
/// it, 16384 being 35 of the cockpit's degrees: 2060 gave 4.4 UP, 5149 gave 11.0 UP, -234 gave 0.5 DN, -4000 gave 2.0 DN
/// (the value stopped at -0.787), 16383 gave 14.0 UP (the value stopped at 5.6), exactly 0 moved nothing and 1 gave
/// 0.0 UP.</summary>
public class A330PanelPitchTrimTests
{
    private const string Key = A330PitchTrim.SetKey;

    private const string OutOfRange = "Pitch trim out of range. Range: down 2.0 to up 14.0";

    // ---------------- the scale (pure) ----------------

    [Theory]
    [InlineData(1.15818, 2.9)]
    [InlineData(1.76025, 4.4)]
    [InlineData(4.39978, 11.0)]
    [InlineData(-0.19995, -0.5)]
    [InlineData(-0.787, -2.0)]     // the down stop
    [InlineData(5.6, 14.0)]        // the up stop
    [InlineData(0.00085, 0.0)]
    public void The_cockpit_shows_two_and_a_half_times_the_simulators_trim(double simulator, double cockpit)
        => Assert.Equal(cockpit, A330PitchTrim.Tenths(A330PitchTrim.ToCockpit(simulator)));

    [Fact]
    public void Four_point_four_up_is_the_measured_2060()
    {
        Assert.True(A330PitchTrim.TryToInput(4.4, out double input, out string? error));
        Assert.Null(error);
        Assert.Equal(2060, input);
    }

    [Theory]
    [InlineData(0.14, 47)]     // a tenth: 0.1 / 35 x 16384
    [InlineData(0.16, 94)]     // two tenths
    [InlineData(0, 1)]         // exactly 0 moved nothing; 1 gave 0.0 UP
    [InlineData(-0.04, 1)]     // rounds to 0.0
    [InlineData(-0.5, -234)]   // measured: 0.5 DN
    [InlineData(-2.0, -936)]   // the down stop
    [InlineData(14.0, 6554)]   // the up stop
    public void A_tenth_is_the_smallest_step(double degrees, double expected)
    {
        Assert.True(A330PitchTrim.TryToInput(degrees, out double input, out _));
        Assert.Equal(expected, input);
    }

    [Theory]
    [InlineData(14.1)]
    [InlineData(20)]
    [InlineData(-2.1)]
    [InlineData(-8)]
    public void Past_the_stops_is_out_of_range(double degrees)
    {
        Assert.False(A330PitchTrim.TryToInput(degrees, out _, out string? error));
        Assert.Equal(OutOfRange, error);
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
        Assert.Equal(OutOfRange, error);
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
        Assert.Contains("down 2 to up 14", v.EntryHelpText);
        Assert.False(v.IsAnnounced);
    }

    /// <summary>A panel I/O whose fresh reads of the field's own row follow a script (the simulator's value, 0.4 of the
    /// cockpit's trim), logging reads and writes in one order; its delays move a clock the trim call-out reads.</summary>
    private sealed class Scripted
    {
        public readonly List<string> Log = new();
        public readonly Queue<double?> Trim = new();
        public bool CanCalc = true;
        public long Now;
        public Action<string>? OnCalc;
        public Func<Task>? DelayGate;

        /// <summary>The trim call-out's own last reading before the set (the simulator's value); null: none yet.</summary>
        public double? Before;

        public A330PanelIo Io => new()
        {
            CanCalc = () => CanCalc,
            TrySetInput = (e, v) => { Log.Add($"set {e} {v}"); return true; },
            Press = (e, ms) => Log.Add($"press {e}"),
            Calc = rpn => { Log.Add($"calc {rpn}"); OnCalc?.Invoke(rpn); },
            Cached = k => k == "MON_ElevatorTrim" ? Before : null,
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

    private const string NeedsPressure = " On the ground the stabilizer needs blue or yellow hydraulic pressure.";

    [Fact]
    public void A_typed_trim_writes_one_calculator_line()
    {
        var io = new Scripted();
        io.Trim.Enqueue(1.76025);
        Assert.True(Type(new TrimDef(io), 4.4, new A330PanelSetTests.Spoken()));
        Assert.Equal(new[] { "calc 2060 (>B:AIRLINER_ELEVATORTRIM_Set)" }, Calcs(io));
    }

    [Fact]
    public void A_typed_zero_and_a_typed_nose_down_write_what_was_measured()
    {
        var io = new Scripted();
        io.Trim.Enqueue(0.00085);
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 0, said);
        io.Trim.Clear();
        io.Trim.Enqueue(-0.19995);
        Type(new TrimDef(io), -0.5, said);
        Assert.Equal(new[] { "calc 1 (>B:AIRLINER_ELEVATORTRIM_Set)", "calc -234 (>B:AIRLINER_ELEVATORTRIM_Set)" }, Calcs(io));
        Assert.Equal(new[] { "Pitch trim set to up 0.0", "Pitch trim set to down 0.5" }, said.Lines);
    }

    [Fact]
    public void A_trim_typed_at_a_stop_is_said_set_where_the_aircraft_stops()
    {
        // the simulator's value stops at -0.787 and at 5.6: the cockpit then shows 2.0 DN and 14.0 UP
        var io = new Scripted();
        io.Trim.Enqueue(-0.787);
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), -2.0, said);
        io.Trim.Clear();
        io.Trim.Enqueue(5.6);
        Type(new TrimDef(io), 14.0, said);
        Assert.Equal(new[] { "Pitch trim set to down 2.0", "Pitch trim set to up 14.0" }, said.Lines);
    }

    [Fact]
    public void The_trim_is_said_once_it_reads_back()
    {
        // the old trim first, then the new: said once, from the read-back, in the Fenix's sentence
        var io = new Scripted();
        foreach (var v in new double?[] { 1.15818, 1.15818, 1.76025 }) io.Trim.Enqueue(v);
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
        io.Trim.Enqueue(1.76025);
        Type(new TrimDef(io), 4.4, new A330PanelSetTests.Spoken());
        Assert.Equal(new[] { $"read {Key}" }, io.Log.Where(l => l.StartsWith("read ")));
    }

    [Fact]
    public void A_moving_trim_is_followed_until_it_arrives()
    {
        var io = new Scripted();
        foreach (var v in new double?[] { 0.0, 0.4, 0.8, 1.2, 1.6, 1.76025 }) io.Trim.Enqueue(v);
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 4.4, said);
        Assert.Equal(new[] { "Pitch trim set to up 4.4" }, said.Lines);
    }

    [Fact]
    public void A_trim_the_aircraft_did_not_follow_says_where_it_is_and_what_it_needs()
    {
        // It never moved: said once it has read the same for two seconds (8 reads after the first), not after the 20 s,
        // with what the stabilizer needs. Measured 2026-12-01 with the simulator's own trim axis: no pump, and the green
        // electric pump alone, left the stabilizer where it was; the blue or the yellow pump alone moved it within a second.
        var io = new Scripted { Before = 1.6 };
        io.Trim.Enqueue(1.6);
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 4.4, said);
        Assert.Equal(new[] { "Pitch trim not set: it reads up 4.0." + NeedsPressure }, said.Lines);
        Assert.Equal(IniA330Definition.PitchTrimStillReads + 1, io.Log.Count(l => l.StartsWith("read ")));

        // with no reading before the set, the first one after it stands in
        var bare = new Scripted();
        bare.Trim.Enqueue(1.6);
        said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(bare), 4.4, said);
        Assert.Equal(new[] { "Pitch trim not set: it reads up 4.0." + NeedsPressure }, said.Lines);
    }

    [Fact]
    public void A_trim_that_went_somewhere_else_gets_no_word_on_pressure()
    {
        // Measured 2026-12-01: the simulator's value is at the new trim at the first read after a set. So "did not move"
        // is judged against the reading before the set: here 4.0 UP before, and 5.0 UP from the first read on.
        var io = new Scripted { Before = 1.6 };
        io.Trim.Enqueue(2.0);
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 4.4, said);
        Assert.Equal(new[] { "Pitch trim not set: it reads up 5.0" }, said.Lines);
    }

    [Fact]
    public void A_trim_that_stops_short_says_where_it_stopped()
    {
        var io = new Scripted();
        foreach (var v in new double?[] { 0.0, 0.4, 0.8 }) io.Trim.Enqueue(v);
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 4.4, said);
        Assert.Equal(new[] { "Pitch trim not set: it reads up 2.0" }, said.Lines);
    }

    [Fact]
    public void A_trim_that_never_stops_is_said_where_it_is_after_the_callouts_wait()
    {
        var io = new Scripted();
        for (int i = 0; i < 200; i++) io.Trim.Enqueue(i % 2 == 0 ? 0.4 : 0.48);   // moving, never there
        var said = new A330PanelSetTests.Spoken();
        Type(new TrimDef(io), 4.4, said);
        Assert.Single(said.Lines);
        Assert.StartsWith("Pitch trim not set: it reads up 1.", said.Lines[0]);
        Assert.DoesNotContain("pressure", said.Lines[0]);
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
        // "not set: up 4.0" (no hydraulic pressure) leaves the shared call-out with the trim just said and no wait: the
        // trim moving afterwards (the pressure comes on) is spoken as any change, never hidden as the typed trim's way
        var io = new Scripted();
        io.Trim.Enqueue(1.6);
        var said = new A330PanelSetTests.Spoken();
        var def = new TrimDef(io);
        def.ProcessSimVarUpdate("MON_ElevatorTrim", 1.6, said);   // the first reading, silent
        Type(def, 4.4, said);
        def.ProcessSimVarUpdate("MON_ElevatorTrim", 1.76025, said);
        Assert.Equal(new[] { "Pitch trim not set: it reads up 4.0." + NeedsPressure, "Trim up 4.4" }, said.Lines);
    }

    [Fact]
    public void The_call_out_and_the_trim_row_say_the_cockpits_degrees()
    {
        // The shared call-out and the "Stabilizer trim" row spoke the simulator's value as it is: "1.6 up" beside a
        // cockpit showing 4.0 UP and an MCDU asking for 4.4.
        var def = new TrimDef(new Scripted());
        var said = new A330PanelSetTests.Spoken();
        def.ProcessSimVarUpdate("MON_ElevatorTrim", 1.6, said);   // the first reading, silent
        def.ProcessSimVarUpdate("MON_ElevatorTrim", 1.76025, said);
        Assert.Equal(new[] { "Trim up 4.4" }, said.Lines);

        Assert.True(def.TryGetDisplayOverride(A330SharedKeys.Trim, 1.6, out string up));
        Assert.Equal("4.0 up", up);
        Assert.True(def.TryGetDisplayOverride(A330SharedKeys.Trim, -0.19995, out string down));
        Assert.Equal("0.5 down", down);
    }

    [Theory]
    [InlineData(-2.5, OutOfRange)]
    [InlineData(double.NaN, "Invalid number format")]
    [InlineData(14.5, OutOfRange)]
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
        foreach (var v in new double?[] { 1.6, 1.76025 }) io.Trim.Enqueue(v);
        var said = new A330PanelSetTests.Spoken();
        var def = new TrimDef(io) { TrimClockMs = () => 0 };
        def.ProcessSimVarUpdate("MON_ElevatorTrim", 1.6, said);   // the first reading, silent
        io.OnCalc = _ => def.ProcessSimVarUpdate("MON_ElevatorTrim", 1.76025, said);
        Type(def, 4.4, said);
        def.ProcessSimVarUpdate("MON_ElevatorTrim", 1.76025, said);
        Assert.Equal(new[] { "Pitch trim set to up 4.4" }, said.Lines);
    }

    [Fact]
    public void A_newer_entry_cancels_the_older_read_back()
    {
        var gates = new List<TaskCompletionSource>();
        var io = new Scripted { DelayGate = () => { var g = new TaskCompletionSource(); gates.Add(g); return g.Task; } };
        io.Trim.Enqueue(0.8);   // 2.0 UP
        var said = new A330PanelSetTests.Spoken();
        var def = new TrimDef(io);
        Type(def, 4.4, said);
        Type(def, 2.0, said);
        Assert.Equal(2, gates.Count);
        gates[0].SetResult();   // the first entry's wait ends after the second was typed: it says nothing
        gates[1].SetResult();
        Assert.Equal(new[] { "Pitch trim set to up 2.0" }, said.Lines);
        Assert.Equal(new[] { "calc 2060 (>B:AIRLINER_ELEVATORTRIM_Set)", "calc 936 (>B:AIRLINER_ELEVATORTRIM_Set)" }, Calcs(io));
    }

    [Theory]
    [InlineData("sv-SE")]
    [InlineData("de-DE")]
    public void The_line_and_the_sentence_are_invariant_under_a_comma_culture(string culture)
    {
        var io = new Scripted { Before = 1.6 };
        io.Trim.Enqueue(0.12);   // 0.3 UP
        var said = new A330PanelSetTests.Spoken();
        TestCulture.Run(culture, () => Type(new TrimDef(io), 0.3, said));
        Assert.Equal(new[] { "calc 140 (>B:AIRLINER_ELEVATORTRIM_Set)" }, Calcs(io));
        Assert.Equal(new[] { "Pitch trim set to up 0.3" }, said.Lines);

        // the sentence for a trim that did not move, too
        var still = new Scripted { Before = 1.6 };
        still.Trim.Enqueue(1.6);
        said = new A330PanelSetTests.Spoken();
        TestCulture.Run(culture, () => Type(new TrimDef(still), 4.4, said));
        Assert.Equal(new[] { "Pitch trim not set: it reads up 4.0." + NeedsPressure }, said.Lines);
    }
}

using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;

namespace MSFSBlindAssist.Tests;

/// <summary>
/// A knob turned on hardware is called out (plan 05, Task 5): the A330's own value words ("Heading 270"), once the
/// dial has stopped changing, never while it turns, never for BA's own write, with a Ctrl+M row per knob and the
/// first reading after a flight load silent. The settle step (A330FcuCallouts) is tested alone, then the wiring
/// through the real definition: deliveries through ProcessSimVarUpdate, a sample ending with batch 1's
/// OnContinuousBatchDelivered, which is where the shared announcer releases what it was handed.
/// </summary>
[Collection("SettingsManagerGlobalState")]
public class A330FcuCalloutsTests : A330FcuAnnounceTestBase
{
    // ---- the pure settle step ----

    private static A330FcuCallouts Step(params (string Key, double Value)[] values)
    {
        var step = new A330FcuCallouts();
        foreach (var (key, value) in values) step.Record(key, value);
        return step;
    }

    /// <summary>The handovers of <paramref name="samples"/> quiet samples, in order.</summary>
    private static List<A330FcuHandover> Samples(A330FcuCallouts step, int samples)
    {
        var all = new List<A330FcuHandover>();
        for (int i = 0; i < samples; i++) all.AddRange(step.OnSample());
        return all;
    }

    private static readonly (string, double)[] HeadingShown = { (A330SharedKeys.FcuHdg, 270), (A330FcuState.HeadingDashed, 0) };

    [Fact]
    public void The_step_hands_a_dial_over_only_after_two_quiet_samples()
    {
        var step = Step(HeadingShown);
        Assert.Empty(step.OnSample());   // first sight
        Assert.Empty(step.OnSample());   // one quiet sample
        var first = Assert.Single(step.OnSample());   // two: settled, the baseline
        Assert.Equal(new A330FcuHandover(A330FcuWindow.Heading, A330SharedKeys.FcuHdg, "Heading 270", false), first);
        Assert.Empty(Samples(step, 5));   // nothing new while it stays

        step.Record(A330SharedKeys.FcuHdg, 280);
        Assert.Empty(step.OnSample());
        Assert.Empty(step.OnSample());
        Assert.Equal("Heading 280", Assert.Single(step.OnSample()).Phrase);
    }

    [Fact]
    public void The_step_hands_nothing_while_a_dial_turns_one_click_a_sample()
    {
        var step = Step(HeadingShown);
        Samples(step, 3);
        var during = new List<A330FcuHandover>();
        for (int click = 1; click <= 10; click++)
        {
            step.Record(A330SharedKeys.FcuHdg, 270 + click);
            during.AddRange(step.OnSample());
        }
        Assert.Empty(during);
        var after = Samples(step, 5);
        Assert.Equal("Heading 280", Assert.Single(after).Phrase);
    }

    [Fact]
    public void The_step_rides_out_one_quiet_sample_inside_a_turn()
    {
        // one click a second against a once-a-second sample can leave one sample without a change
        var step = Step(HeadingShown);
        Samples(step, 3);
        step.Record(A330SharedKeys.FcuHdg, 271);
        Assert.Empty(step.OnSample());
        Assert.Empty(step.OnSample());   // a quiet sample inside the turn
        step.Record(A330SharedKeys.FcuHdg, 273);
        Assert.Empty(step.OnSample());
        Assert.Equal("Heading 273", Assert.Single(Samples(step, 3)).Phrase);
    }

    [Fact]
    public void The_step_marks_its_own_write_and_the_mark_expires()
    {
        var step = Step(HeadingShown);
        Samples(step, 3);
        step.Mark(A330FcuCallouts.MarkedBy(A330FcuCallouts.WindowSet(A330FcuWindow.Heading)));
        step.Record(A330SharedKeys.FcuHdg, 90);
        var own = Assert.Single(Samples(step, 3));
        Assert.True(own.OwnWrite);
        Assert.Equal("Heading 090", own.Phrase);

        // a mark that moved nothing expires: a later knob turn is a knob turn again
        step.Mark(new[] { A330FcuWindow.Heading });
        Samples(step, A330FcuCallouts.MarkHoldSamples + 1);
        step.Record(A330SharedKeys.FcuHdg, 100);
        Assert.False(Assert.Single(Samples(step, 3)).OwnWrite);
    }

    [Fact]
    public void A_refused_write_leaves_no_mark()
    {
        var step = Step(HeadingShown.Concat(new[] { (A330SharedKeys.FcuSpd, 250.0), (A330FcuState.SpeedDashed, 0.0) }).ToArray());
        Samples(step, 3);
        // the speed window's set marked its window, then its unit swap was refused before anything was sent
        step.Mark(A330FcuCallouts.MarkedBy(A330FcuCallouts.WindowSet(A330FcuWindow.Speed)));
        step.Unmark(A330FcuCallouts.MarkedBy(A330FcuCallouts.WindowSet(A330FcuWindow.Speed)));
        step.Record(A330SharedKeys.FcuSpd, 260);
        var turn = Assert.Single(Samples(step, 3));
        Assert.Equal("Speed 260 knots", turn.Phrase);
        Assert.False(turn.OwnWrite);   // the next hardware turn is a knob turn

        // clearing one window's mark leaves another window's alone
        step.Mark(new[] { A330FcuWindow.Heading, A330FcuWindow.Speed });
        step.Unmark(new[] { A330FcuWindow.Speed });
        step.Record(A330SharedKeys.FcuHdg, 90);
        step.Record(A330SharedKeys.FcuSpd, 270);
        var both = Samples(step, 3);
        Assert.True(both.Single(h => h.Window == A330FcuWindow.Heading).OwnWrite);
        Assert.False(both.Single(h => h.Window == A330FcuWindow.Speed).OwnWrite);
    }

    [Fact]
    public void The_step_reads_the_value_in_its_mode_and_nothing_while_dashed()
    {
        var read = new Dictionary<string, double>();
        double? R(string k) => read.TryGetValue(k, out double v) ? v : null;
        Assert.False(A330FcuCallouts.TryPhrase(A330FcuWindow.Heading, R, out _));   // unread: no phrase yet

        read[A330SharedKeys.FcuHdg] = 270; read[A330SharedKeys.FcuTrk] = 268;
        Assert.True(A330FcuCallouts.TryPhrase(A330FcuWindow.Heading, R, out string? hdg));
        Assert.Equal("Heading 270", hdg);
        read[A330SharedKeys.MTrkfpa] = 1;
        Assert.True(A330FcuCallouts.TryPhrase(A330FcuWindow.Heading, R, out string? trk));
        Assert.Equal("Track 268", trk);
        read[A330FcuState.HeadingDashed] = 1;
        Assert.True(A330FcuCallouts.TryPhrase(A330FcuWindow.Heading, R, out string? dashed));
        Assert.Null(dashed);

        // speed: Mach below 10 whatever the unit flag says, so the flag and the dial may arrive apart
        read[A330SharedKeys.FcuSpd] = 250; read[A330SharedKeys.MMach] = 1;
        Assert.True(A330FcuCallouts.TryPhrase(A330FcuWindow.Speed, R, out string? knots));
        Assert.Equal("Speed 250 knots", knots);
        read[A330SharedKeys.FcuSpd] = 0.62; read[A330SharedKeys.MMach] = 0;
        Assert.True(A330FcuCallouts.TryPhrase(A330FcuWindow.Speed, R, out string? mach));
        Assert.Equal("Mach 0.62", mach);
    }

    [Fact]
    public void The_presses_that_mark_a_dial_are_those_something_else_confirms()
    {
        Assert.Equal(new[] { A330FcuWindow.Speed }, A330FcuCallouts.MarkedBy("A330_SPD_PUSH"));
        Assert.Equal(new[] { A330FcuWindow.Speed }, A330FcuCallouts.MarkedBy("A330_SPD_PULL"));
        Assert.Equal(new[] { A330FcuWindow.Heading }, A330FcuCallouts.MarkedBy("A330_HDG_PUSH"));
        Assert.Equal(new[] { A330FcuWindow.Heading }, A330FcuCallouts.MarkedBy("A330_HDG_PULL"));
        Assert.Equal(new[] { A330FcuWindow.Heading, A330FcuWindow.VerticalSpeed }, A330FcuCallouts.MarkedBy(A330FcuCallouts.TrkFpaPress));
        // nothing else says a V/S level-off or pull: the dial call-out is its confirmation
        Assert.Empty(A330FcuCallouts.MarkedBy("A330_VS_PUSH"));
        Assert.Empty(A330FcuCallouts.MarkedBy("A330_VS_PULL"));
        foreach (string none in new[] { "A330_ALT_PUSH", "A330_ALT_PULL", "A330_ALT_BTN", "A330_AP1", "A330_AP2", "A330_ATHR", "A330_LOC", "A330_APPR", "A330_SPD_MACH", "A330_METRIC" })
            Assert.Empty(A330FcuCallouts.MarkedBy(none));
        // a value window's own set marks the window it writes
        foreach (A330FcuWindow w in Enum.GetValues<A330FcuWindow>())
            Assert.Equal(new[] { w }, A330FcuCallouts.MarkedBy(A330FcuCallouts.WindowSet(w)));
    }

    [Fact]
    public void The_words_are_the_A32NXs_for_speed_Mach_and_altitude()
    {
        double? R(string k) => k switch
        {
            A330SharedKeys.FcuSpd => 250,
            A330SharedKeys.FcuAlt => 5000,
            _ => null,
        };
        _ = TestCulture.Run("de-DE", () =>
        {
            Assert.True(A330FcuCallouts.TryPhrase(A330FcuWindow.Speed, R, out string? speed));
            Assert.Equal(FcuValuePhrases.Speed(250), speed);
            Assert.True(A330FcuCallouts.TryPhrase(A330FcuWindow.Speed, k => k == A330SharedKeys.FcuSpd ? 0.82 : null, out string? mach));
            Assert.Equal(FcuValuePhrases.Speed(0.82), mach);
            Assert.True(A330FcuCallouts.TryPhrase(A330FcuWindow.Altitude, R, out string? alt));
            Assert.Equal(FcuValuePhrases.Altitude(5000, "feet"), alt);
            return 0;
        });
    }

    // ---- the wiring, through the real definition ----

    /// <summary>One sample of the sim: the deliveries it carried, then batch 1's end.</summary>
    private static void Sample(Session s, params (string Key, double Value)[] deliveries)
    {
        foreach (var (key, value) in deliveries) s.Deliver(key, value);
        s.Def.OnContinuousBatchDelivered(1);
    }

    private static void Quiet(Session s, int samples)
    {
        for (int i = 0; i < samples; i++) Sample(s);
    }

    /// <summary>A session whose four windows show values and have settled: their baselines are taken, silently.</summary>
    private static Session Settled(double heading = 270, double speed = 250, double altitude = 5000, double vs = 0)
    {
        var s = new Session();
        Sample(s, (A330SharedKeys.FcuHdg, heading), (A330FcuState.HeadingDashed, 0),
            (A330SharedKeys.FcuSpd, speed), (A330FcuState.SpeedDashed, 0),
            (A330SharedKeys.FcuAlt, altitude),
            (A330SharedKeys.FcuVs, vs), (A330FcuState.VerticalSpeedDashed, 0));
        Quiet(s, 3);
        Assert.Empty(s.Speech.All);   // the first reading is silent
        return s;
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void A_dial_that_settles_is_spoken_once_with_its_unit(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            var s = Settled();
            Sample(s, (A330SharedKeys.FcuHdg, 280));
            Quiet(s, 5);
            Assert.Equal(new[] { "Heading 280" }, s.Speech.All);
            s.Speech.All.Clear();

            Sample(s, (A330SharedKeys.FcuSpd, 260));
            Quiet(s, 5);
            Sample(s, (A330SharedKeys.FcuAlt, 7000));
            Quiet(s, 5);
            Sample(s, (A330SharedKeys.FcuVs, 1500));
            Quiet(s, 5);
            Assert.Equal(new[] { "Speed 260 knots", "Altitude 7000 feet", "Vertical speed 1500 feet per minute" }, s.Speech.All);
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void A_dial_still_turning_is_not_spoken(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            // ten changes, one a second, then a stop: spoken once, the final value. One click a second against a
            // once-a-second sample can leave a sample without a change: one such sample sits inside the turn.
            var s = Settled();
            for (int click = 1; click <= 10; click++)
            {
                Sample(s, (A330SharedKeys.FcuHdg, 270 + click));
                if (click == 5) Sample(s);
                Assert.Empty(s.Speech.All);
            }
            Quiet(s, 5);
            Assert.Equal(new[] { "Heading 280" }, s.Speech.All);
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void BAs_own_write_is_not_a_knob_turn(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            var s = Settled();
            // a value window's set (SetAndConfirm marks its window before the write) says its own read-back
            s.Def.MarkOwnFcuWrite(A330FcuWindow.Heading);
            Sample(s, (A330SharedKeys.FcuHdg, 90));
            Quiet(s, 5);
            // a speed pull: "FCU SPEED Mode" says it
            s.Def.MarkOwnFcuPress("A330_SPD_PULL");
            Sample(s, (A330SharedKeys.FcuSpd, 230));
            Quiet(s, 5);
            Assert.DoesNotContain(s.Speech.All, line => line.StartsWith("Heading", StringComparison.Ordinal) || line.StartsWith("Speed", StringComparison.Ordinal));

            // the next turn on hardware is spoken
            Sample(s, (A330SharedKeys.FcuHdg, 100));
            Quiet(s, 5);
            Assert.Contains("Heading 100", s.Speech.All);

            // a V/S pull is confirmed by nothing else: the dial call-out says it
            s.Speech.All.Clear();
            s.Def.MarkOwnFcuPress("A330_VS_PULL");
            Sample(s, (A330SharedKeys.FcuVs, -700));
            Quiet(s, 5);
            Assert.Equal(new[] { "Vertical speed -700 feet per minute" }, s.Speech.All);
            return 0;
        });

    [Fact]
    public void The_own_writes_mark_before_they_send()
    {
        // No write can reach a sim in a test (a never-connected sim refuses on the calculator path), so the
        // order is a scan of the real code: each marks the dials before its write.
        string source = File.ReadAllText(Path.Combine(ClaudeContextBudgetTests.RepoRoot(),
            "MSFSBlindAssist", "Aircraft", "IniA330Definition.Fcu.cs"));
        AssertBefore(source, "private async Task SetAndConfirm(", "MarkOwnFcuWrite(window)", "Write(sim, A330FcuEntry.Rpn(plan))");
        AssertBefore(source, "private async Task SetAndConfirm(", "MarkOwnFcuWrite(window)", "SetInputEvent(sim, announcer, press.What");
        // a refused unit swap, before the dial write is sent, takes the mark back
        Assert.Contains("if (!SetInputEvent(sim, announcer, press.What, press.InputEvent, press.Value)) { UnmarkOwnFcuWrite(window); return; }", source);
        AssertBefore(source, "private void PressAutopilot(", "MarkOwnFcuPress(key)", "Pulse(sim, b.pulse)");
        AssertBefore(source, "private void PressAutopilot(", "MarkOwnFcuPress(key)", "PushEvent(sim, b.inputEvent)");
        AssertBefore(source, "private void PressAutopilot(", "MarkOwnFcuPress(key)", "PressByValue(sim, b.inputEvent)");
        // the HDG-V/S / TRK-FPA key, from the heading window and from its panel row
        int marks = System.Text.RegularExpressions.Regex.Matches(source,
            @"MarkOwnFcuPress\(A330FcuCallouts\.TrkFpaPress\);\s*Pulse\(sim, ""INI_FCU_HDG_VS_COMMAND""\)").Count;
        int pulses = System.Text.RegularExpressions.Regex.Matches(source, @"Pulse\(sim, ""INI_FCU_HDG_VS_COMMAND""\)").Count;
        Assert.Equal(2, pulses);
        Assert.Equal(pulses, marks);
    }

    private static void AssertBefore(string source, string method, string first, string then)
    {
        int start = source.IndexOf(method, StringComparison.Ordinal);
        Assert.True(start >= 0, method + " was not found");
        int open = source.IndexOf('{', start), depth = 0, end = open;
        for (int i = open; i < source.Length; i++)
        {
            if (source[i] == '{') depth++;
            else if (source[i] == '}' && --depth == 0) { end = i; break; }
        }
        string body = source[open..end];
        int a = body.IndexOf(first, StringComparison.Ordinal), b = body.IndexOf(then, StringComparison.Ordinal);
        Assert.True(a >= 0, $"{method}: {first} was not found");
        Assert.True(b >= 0, $"{method}: {then} was not found");
        Assert.True(a < b, $"{method}: {first} comes after {then}");
    }

    [Fact]
    public void Each_dial_has_its_Ctrl_M_row_and_a_muted_row_says_nothing()
    {
        var vars = new IniA330Definition().GetVariables();
        foreach (string row in new[] { A330SharedKeys.FcuSpd, A330SharedKeys.FcuHdg, A330SharedKeys.FcuAlt, A330SharedKeys.FcuVs })
            Assert.False(vars[row].ExcludeFromMonitorManager, row + " is a knob's Ctrl+M row");
        // the heading row covers the track, the V/S row the flight path angle
        Assert.True(vars[A330SharedKeys.FcuTrk].ExcludeFromMonitorManager);
        Assert.True(vars[A330SharedKeys.FcuFpa].ExcludeFromMonitorManager);
        Assert.Equal(A330SharedKeys.FcuHdg, A330FcuCallouts.RowKey(A330FcuWindow.Heading));
        Assert.Equal(A330SharedKeys.FcuVs, A330FcuCallouts.RowKey(A330FcuWindow.VerticalSpeed));

        _ = TestCulture.Run("de-DE", () =>
        {
            var s = Settled();
            Mute(A330SharedKeys.FcuHdg);
            Mute(A330SharedKeys.FcuVs);
            Sample(s, (A330SharedKeys.FcuHdg, 300), (A330SharedKeys.FcuVs, -1000));
            Quiet(s, 5);
            // and the flight path angle, under the V/S row
            Sample(s, (A330SharedKeys.MTrkfpa, 1), (A330SharedKeys.FcuFpa, -2.5), (A330SharedKeys.FcuTrk, 300));
            Quiet(s, 5);
            Sample(s, (A330SharedKeys.FcuFpa, -3.0));
            Quiet(s, 5);
            Assert.DoesNotContain(s.Speech.All, line => line.StartsWith("Heading", StringComparison.Ordinal)
                || line.StartsWith("Track", StringComparison.Ordinal) || line.StartsWith("Vertical speed", StringComparison.Ordinal)
                || line.StartsWith("Flight path angle", StringComparison.Ordinal));
            // a row not muted still speaks
            Sample(s, (A330SharedKeys.FcuAlt, 9000));
            Quiet(s, 5);
            Assert.Contains("Altitude 9000 feet", s.Speech.All);
            return 0;
        });
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void The_first_reading_after_a_flight_load_is_silent(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            var s = Settled();
            s.Def.OnSimContextReset();
            Sample(s, (A330SharedKeys.FcuHdg, 90), (A330SharedKeys.FcuSpd, 140), (A330SharedKeys.FcuAlt, 3000));
            Quiet(s, 10);
            Assert.Empty(s.Speech.All);
            // once the load has settled, a turn is a turn
            Quiet(s, FcuValueAnnouncer.SettleMaxDeliveries);
            Sample(s, (A330SharedKeys.FcuHdg, 100));
            Quiet(s, 5);
            Assert.Equal(new[] { "Heading 100" }, s.Speech.All);
            return 0;
        });

    [Fact]
    public void A_negative_VS_is_said_with_a_plain_minus_on_sv_SE() =>
        _ = TestCulture.Run("sv-SE", () =>
        {
            var s = Settled();
            Sample(s, (A330SharedKeys.FcuVs, -700));
            Quiet(s, 5);
            Assert.Equal(new[] { "Vertical speed -700 feet per minute" }, s.Speech.All);
            Assert.DoesNotContain('−', s.Speech.All[0]);
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void A_dashed_window_is_silent_whatever_its_dial_does(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            var s = Settled();
            Sample(s, (A330FcuState.HeadingDashed, 1), (A330FcuState.SpeedDashed, 1), (A330FcuState.VerticalSpeedDashed, 1));
            Quiet(s, 5);
            for (int i = 1; i <= 6; i++)
            {
                Sample(s, (A330SharedKeys.FcuHdg, 270 + 10 * i), (A330SharedKeys.FcuSpd, 250 + i), (A330SharedKeys.FcuVs, 500 * i));
                Quiet(s, 3);
            }
            Assert.Empty(s.Speech.All);
            // the dashes go (a pull on hardware): the value the window now shows is said
            Sample(s, (A330FcuState.HeadingDashed, 0));
            Quiet(s, 5);
            Assert.Equal(new[] { "Heading 330" }, s.Speech.All);
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void The_unit_flip_says_the_target_in_the_new_unit_once(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            // SPD/MACH on hardware: the unit flag and the dial arrive on different samples
            var s = Settled();
            Sample(s, (A330SharedKeys.MMach, 1));
            Sample(s, (A330SharedKeys.FcuSpd, 0.62));
            Quiet(s, 5);
            Assert.Equal(new[] { "Mach 0.62" }, s.Speech.All);
            s.Speech.All.Clear();
            Sample(s, (A330SharedKeys.FcuSpd, 251));
            Sample(s, (A330SharedKeys.MMach, 0));
            Quiet(s, 5);
            Assert.Equal(new[] { "Speed 251 knots" }, s.Speech.All);
            return 0;
        });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void A_TRK_FPA_flip_says_the_windows_in_the_new_mode_and_BAs_flip_says_nothing_more(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            // on hardware, as the A32NX: the windows now show track and flight path angle
            var s = Settled();
            Sample(s, (A330SharedKeys.FcuTrk, 268), (A330SharedKeys.FcuFpa, -2.5));
            Quiet(s, 5);
            Assert.Empty(s.Speech.All);   // the other mode's dials are not shown
            Sample(s, (A330SharedKeys.MTrkfpa, 1));
            Quiet(s, 5);
            Assert.Equal(new[] { "Track 268", "Flight path angle -2.5 degrees" }, s.Speech.All);

            // BA's own TRK-FPA key: its own state call-out says the flip
            s.Speech.All.Clear();
            s.Def.MarkOwnFcuPress(A330FcuCallouts.TrkFpaPress);
            Sample(s, (A330SharedKeys.MTrkfpa, 0));
            Quiet(s, 5);
            Assert.Empty(s.Speech.All);
            return 0;
        });
}

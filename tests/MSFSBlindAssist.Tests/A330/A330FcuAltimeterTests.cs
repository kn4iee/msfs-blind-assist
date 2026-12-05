using MSFSBlindAssist.Aircraft.A330;

namespace MSFSBlindAssist.Tests;

/// <summary>The A330 altimeter's Standard press (the Ctrl+B window's Standard button) and what is said after it.</summary>
public class A330FcuAltimeterTests
{
    /// <summary>A pretend aircraft: records each press by value and moves the mode of the sides that follow.</summary>
    private sealed class FakeAltimeters
    {
        public readonly List<string> Presses = new();
        public double CaptainMode;
        public double FirstOfficerMode;
        public bool CaptainFollows = true;
        public bool FirstOfficerFollows = true;

        public void PressByValue(string inputEvent)
        {
            Presses.Add(inputEvent);
            // measured: PULL turns the mode 0 to 3 (Standard), PUSH 3 to 0 (QNH)
            double to = inputEvent.EndsWith("_PULL", StringComparison.Ordinal) ? 3 : 0;
            if (inputEvent.StartsWith("AIRLINER_CPT_", StringComparison.Ordinal) && CaptainFollows) CaptainMode = to;
            if (inputEvent.StartsWith("AIRLINER_FO_", StringComparison.Ordinal) && FirstOfficerFollows) FirstOfficerMode = to;
        }
    }

    [Fact]
    public void Standard_presses_only_measured_presses()
    {
        // to Standard: each knob pulled by value (captain 2026-11-19, first officer 2026-11-20)
        var toStd = new FakeAltimeters();
        A330FcuAltimeter.PressStandard(toStd: true, toStd.PressByValue);
        Assert.Equal(new[] { "AIRLINER_CPT_BARO_SET_PULL", "AIRLINER_FO_BARO_SET_PULL" }, toStd.Presses);
        Assert.Equal(3, toStd.CaptainMode);
        Assert.Equal(3, toStd.FirstOfficerMode);

        // to QNH: each knob pushed by value
        var toQnh = new FakeAltimeters { CaptainMode = 3, FirstOfficerMode = 3 };
        A330FcuAltimeter.PressStandard(toStd: false, toQnh.PressByValue);
        Assert.Equal(new[] { "AIRLINER_CPT_BARO_SET_PUSH", "AIRLINER_FO_BARO_SET_PUSH" }, toQnh.Presses);
        Assert.Equal(0, toQnh.CaptainMode);
        Assert.Equal(0, toQnh.FirstOfficerMode);

        // the presses never measured to work are gone from the definition: the event's own _Push/_Release action
        // and the INI_*_ALTIMETER_*_COMMAND L:vars; the definition names no altimeter press of its own
        string src = File.ReadAllText(Path.Combine(ClaudeContextBudgetTests.RepoRoot(),
            "MSFSBlindAssist", "Aircraft", "IniA330Definition.Fcu.cs"));
        Assert.DoesNotContain("ALTIMETER_", src);
        Assert.DoesNotContain("BARO_SET", src);
        Assert.DoesNotContain("AltimeterCommandPresses", src);
        Assert.DoesNotContain("BaroPresses", src);
    }

    [Fact]
    public void A_side_that_does_not_follow_is_named()
    {
        static string Toggle(FakeAltimeters fake, double? captainMb = 1013.2, double? foMb = 1013.2, bool foReports = true, bool captainReports = true)
        {
            bool toStd = !A330FcuAltimeter.IsStd(fake.CaptainMode);
            A330FcuAltimeter.PressStandard(toStd, fake.PressByValue);
            return A330FcuAltimeter.StandardVerdict(toStd,
                captainReports ? fake.CaptainMode : null, foReports ? fake.FirstOfficerMode : null, captainMb, foMb);
        }

        // both followed: today's sentence
        Assert.Equal("Altimeter standard", Toggle(new FakeAltimeters()));
        Assert.Equal("Altimeter 1013 hectopascals, 29.92 inches", Toggle(new FakeAltimeters { CaptainMode = 3, FirstOfficerMode = 3 }));

        // one side did not follow: the side that did, then the other, named
        Assert.Equal("Altimeter standard. First officer's altimeter did not change.",
            Toggle(new FakeAltimeters { FirstOfficerFollows = false }));
        Assert.Equal("Altimeter standard. Captain's altimeter did not change.",
            Toggle(new FakeAltimeters { CaptainFollows = false }));
        // to QNH, the first officer's side alone followed: its own setting is said
        Assert.Equal("Altimeter 1020 hectopascals, 30.12 inches. Captain's altimeter did not change.",
            Toggle(new FakeAltimeters { CaptainMode = 3, FirstOfficerMode = 3, CaptainFollows = false }, foMb: 1020));

        // neither followed: today's form
        Assert.Equal("Altimeter did not change. Altimeter 1013 hectopascals, 29.92 inches",
            Toggle(new FakeAltimeters { CaptainFollows = false, FirstOfficerFollows = false }));
        Assert.Equal("Altimeter did not change. Altimeter standard",
            Toggle(new FakeAltimeters { CaptainMode = 3, FirstOfficerMode = 3, CaptainFollows = false, FirstOfficerFollows = false }));

        // a side that does not report back is named the same way
        Assert.Equal("Altimeter standard. First officer's altimeter did not report back.",
            Toggle(new FakeAltimeters(), foReports: false));
        Assert.Equal("Altimeter standard. Captain's altimeter did not report back.",
            Toggle(new FakeAltimeters(), captainReports: false));
        Assert.Equal("Altimeter did not change. Altimeter 1013 hectopascals, 29.92 inches. First officer's altimeter did not report back.",
            Toggle(new FakeAltimeters { CaptainFollows = false }, foReports: false));
        Assert.Equal("Altimeter did not report back",
            Toggle(new FakeAltimeters(), foReports: false, captainReports: false));
        // neither followed and the captain did not report: the first officer's sentence, then the captain named
        Assert.Equal("Altimeter did not change. Altimeter 1013 hectopascals, 29.92 inches. Captain's altimeter did not report back.",
            Toggle(new FakeAltimeters { CaptainFollows = false, FirstOfficerFollows = false }, captainReports: false));
    }

    [Fact]
    public void The_Standard_press_does_not_depend_on_the_calculator_path()
    {
        // the presses are input events (PressByValue) and the reads native data definitions: no MobiFlight gate, and no
        // calculator write; a second press while one runs does nothing
        string src = File.ReadAllText(Path.Combine(ClaudeContextBudgetTests.RepoRoot(),
            "MSFSBlindAssist", "Aircraft", "IniA330Definition.Fcu.cs"));
        int start = src.IndexOf("private async Task ToggleStandard(", StringComparison.Ordinal);
        int end = src.IndexOf("internal List<ToggleButtonDef> BaroToggles(", StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start, "ToggleStandard not found before BaroToggles");
        string body = src[start..end];
        Assert.DoesNotContain("CanCalc", body);
        Assert.DoesNotContain("CalcWriteCanLand", body);
        Assert.DoesNotContain("Write(", body);
        Assert.DoesNotContain("Pulse(", body);
        Assert.DoesNotContain("PushEvent(", body);
        Assert.Contains("PressByValue(sim, inputEvent)", body);
        Assert.Contains("if (_standardRunning) return;", body);
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    public void The_Standard_verdict_reads_the_same_on_a_comma_decimal_PC(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            Assert.Equal("Altimeter 1013 hectopascals, 29.92 inches. First officer's altimeter did not change.",
                A330FcuAltimeter.StandardVerdict(toStd: false, captainMode: 0, firstOfficerMode: 3, captainMb: 1013.2, firstOfficerMb: 1013.2));
            return 0;
        });

    [Theory]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    [InlineData("en-US")]
    public void The_altimeter_window_reads_back_all_three_altimeters_on_every_culture(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            static string Say(double typed, double? cpt, double? fo, double? stby, double? cptMode = 0)
                => A330FcuAltimeter.QnhVerdict(typed, cpt, cptMode, fo, stby);

            // all three within tolerance of what was typed: today's one sentence
            Assert.Equal("Altimeter 1013 hectopascals, 29.91 inches", Say(1013, 1013, 1013.2, 1012.8));
            // inches typed: 29.92 inHg is 1013.2 hPa
            Assert.Equal("Altimeter 1013 hectopascals, 29.92 inches", Say(29.92 * 33.8639, 1013.2, 1013.2, 1013.2));

            // one that differs or does not report is named after it
            Assert.Equal("Altimeter 1013 hectopascals, 29.91 inches. Standby altimeter shows 1012 hectopascals, 29.88 inches.",
                Say(1013, 1013, 1013, 1012));
            Assert.Equal("Altimeter 1013 hectopascals, 29.91 inches. First officer's altimeter did not report back.",
                Say(1013, 1013, null, 1013));
            Assert.Equal("Altimeter 1013 hectopascals, 29.91 inches. First officer's altimeter shows 1020 hectopascals, 30.12 inches. "
                + "Standby altimeter did not report back.", Say(1013, 1013, 1020, null));

            // the captain's own special cases stay, with the others named after them
            Assert.Equal("Altimeter shows 1012 hectopascals, not 1013", Say(1013.4, 1012, 1013.4, 1013.4));
            Assert.Equal("Altimeter shows 1012 hectopascals, not 1013. First officer's altimeter did not report back.",
                Say(1013.4, 1012, null, 1013.4));
            Assert.Equal("Altimeter sent, it did not report back", Say(1013, null, 1013, 1013));
            Assert.Equal("Altimeter sent, it did not report back. Standby altimeter shows 1012 hectopascals, 29.88 inches.",
                Say(1013, null, 1013, 1012));
            return 0;
        });

    [Theory]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    [InlineData("en-US")]
    public void A_set_still_in_Standard_says_Standard_before_any_value(string culture) =>
        _ = TestCulture.Run(culture, () =>
        {
            // 2026-12-04, short final: 1017.6 typed three times in Standard. The captain's setting reads 1013.25 in
            // Standard, so the value check spoke first ("shows 1013 hectopascals, not 1018") and Standard was never named.
            // (the first officer's mode unread: its setting is checked as before)
            Assert.Equal("Standard is still selected, not 1018 hectopascals. First officer's altimeter shows 1013 hectopascals, 29.92 inches.",
                A330FcuAltimeter.QnhVerdict(1017.6, 1013.25, 3, 1013.25, 1017.6));
            Assert.Equal("Standard is still selected, not 1018 hectopascals",
                A330FcuAltimeter.QnhVerdict(1017.6, 1013.25, 3, 1017.6, 1017.6));
            Assert.Equal("Standard is still selected, not 1018 hectopascals",
                A330FcuAltimeter.QnhVerdict(1017.6, null, 3, 1017.6, 1017.6));
            // the first officer's side still in Standard is named as that, not as a value it does not show
            Assert.Equal("Standard is still selected, not 1018 hectopascals. First officer's altimeter is still standard.",
                A330FcuAltimeter.QnhVerdict(1017.6, 1013.25, 3, 1013.25, 1017.6, firstOfficerMode: 3));
            Assert.Equal("Altimeter 1018 hectopascals, 30.05 inches. First officer's altimeter is still standard.",
                A330FcuAltimeter.QnhVerdict(1017.6, 1017.6, 0, 1013.25, 1017.6, firstOfficerMode: 3));
            // out of Standard: the value check as before
            Assert.Equal("Altimeter shows 1013 hectopascals, not 1018", A330FcuAltimeter.QnhVerdict(1017.6, 1013.25, 0, 1017.6, 1017.6, 0));
            Assert.Equal("Altimeter 1018 hectopascals, 30.05 inches", A330FcuAltimeter.QnhVerdict(1017.6, 1017.6, 0, 1017.6, 1017.6, 0));
            return 0;
        });

    [Fact]
    public void A_set_made_in_Standard_leaves_it_first_as_on_the_Fenix()
    {
        // the Fenix's window pushes the knob out of STD before it sets (FenixA320Definition.SetFCUBaro); the A32NX's
        // greys the value box out in STD. The A330's windows follow the Fenix's (owner, 2026-11-21).
        Assert.True(A330FcuAltimeter.SetLeavesStandardFirst(3));
        Assert.True(A330FcuAltimeter.SetLeavesStandardFirst(2));
        Assert.False(A330FcuAltimeter.SetLeavesStandardFirst(0));
        Assert.False(A330FcuAltimeter.SetLeavesStandardFirst(null));   // unread is not Standard: set as before

        // the set leaves Standard with the Standard button's own measured presses, pushed, before its writes
        string src = File.ReadAllText(Path.Combine(ClaudeContextBudgetTests.RepoRoot(),
            "MSFSBlindAssist", "Aircraft", "IniA330Definition.Fcu.cs"));
        int start = src.IndexOf("private async Task SetBaroAndConfirm(", StringComparison.Ordinal);
        Assert.True(start >= 0, "SetBaroAndConfirm not found");
        string body = src[start..];
        int leave = body.IndexOf("A330FcuAltimeter.PressStandard(toStd: false", StringComparison.Ordinal);
        int write = body.IndexOf("KOHLSMAN_SET", StringComparison.Ordinal);
        Assert.True(leave >= 0 && write > leave, "Standard is not left before the setting is written");
    }
}

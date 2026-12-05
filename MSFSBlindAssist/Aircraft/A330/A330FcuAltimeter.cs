using System.Globalization;

namespace MSFSBlindAssist.Aircraft.A330;

/// <summary>
/// The A330 altimeter's Standard press and what is said after it, apart from the simulator so a test can reach them.
/// The definition sends the presses and reads the modes back; this class decides which presses and which sentence.
/// </summary>
internal static class A330FcuAltimeter
{
    /// <summary>The captain's and the first officer's baro modes (XMLVAR_Baro1_Mode, XMLVAR_Baro2_Mode), on request.</summary>
    internal const string CaptainModeKey = "A330_BARO_MODE_FRESH";
    internal const string FirstOfficerModeKey = "A330_BARO2_MODE_FRESH";

    /// <summary>The captain's and the first officer's altimeter settings in millibars, on request.</summary>
    internal const string CaptainMbKey = "A330_BARO_FRESH";
    internal const string FirstOfficerMbKey = "A330_BARO2_FRESH";

    /// <summary>The standby altimeter's setting in millibars, on request (index 3; not measured on this aircraft).</summary>
    internal const string StandbyMbKey = "A330_BARO3_FRESH";

    /// <summary>The wait after a typed QNH's writes before the three altimeters are read back.</summary>
    internal const int QnhReadBackDelayMs = 500;

    /// <summary>The wait after the presses before the modes are read back.</summary>
    internal const int ReadBackDelayMs = 700;

    /// <summary>The only presses measured to work, one per side, each pressed by value (set 1, then 0): the knob
    /// pulled for Standard, pushed for QNH. Measured on the ground, powered: the captain's PULL turned
    /// XMLVAR_Baro1_Mode 0 to 3 and PUSH 3 to 0 (2026-11-19); the first officer's the same on XMLVAR_Baro2_Mode
    /// (2026-11-20).</summary>
    public static IReadOnlyList<string> StandardPresses(bool toStd)
    {
        string knob = toStd ? "PULL" : "PUSH";
        return new[] { $"AIRLINER_CPT_BARO_SET_{knob}", $"AIRLINER_FO_BARO_SET_{knob}" };
    }

    /// <summary>Presses both sides towards <paramref name="toStd"/>, each by value.</summary>
    public static void PressStandard(bool toStd, Action<string> pressByValue)
    {
        foreach (string inputEvent in StandardPresses(toStd)) pressByValue(inputEvent);
    }

    /// <summary>A baro mode of 2 or more is Standard. Measured: 3 in Standard (2026-10-17 at FL220, and 2026-11-19
    /// after a knob pull on the ground), 0 in QNH.</summary>
    public static bool IsStd(double? mode) => mode is double m && m >= 1.5;

    /// <summary>One altimeter as the B key says it: "Altimeter standard", or the setting in hectopascals and inches.</summary>
    public static string Describe(double? millibars, double? mode)
    {
        if (IsStd(mode)) return "Altimeter standard";
        if (millibars is not double mb || mb <= 0) return "Altimeter not available";
        return $"Altimeter {Hpa(mb)} hectopascals, {Inches(mb)} inches";
    }

    /// <summary>
    /// What is said after the Standard press, from both sides' modes read back (null: that side did not report).
    /// Both followed: the captain's sentence. One followed: that side's sentence, then the other side named. Neither
    /// followed: "Altimeter did not change." and the captain's sentence (the first officer's when the captain did not
    /// report). Neither reported: "Altimeter did not report back".
    /// </summary>
    public static string StandardVerdict(bool toStd, double? captainMode, double? firstOfficerMode, double? captainMb, double? firstOfficerMb)
    {
        bool cptFollowed = captainMode is not null && IsStd(captainMode) == toStd;
        bool foFollowed = firstOfficerMode is not null && IsStd(firstOfficerMode) == toStd;
        if (captainMode is null && firstOfficerMode is null) return "Altimeter did not report back";

        string first;
        var named = new List<string>();
        if (cptFollowed)
        {
            first = Describe(captainMb, captainMode);
            if (!foFollowed) named.Add(SideMiss("First officer's", firstOfficerMode));
        }
        else if (foFollowed)
        {
            first = Describe(firstOfficerMb, firstOfficerMode);
            named.Add(SideMiss("Captain's", captainMode));
        }
        else
        {
            // neither followed: today's form, from the captain's side when it reported
            first = captainMode is not null
                ? $"Altimeter did not change. {Describe(captainMb, captainMode)}"
                : $"Altimeter did not change. {Describe(firstOfficerMb, firstOfficerMode)}";
            if (captainMode is null) named.Add(SideMiss("Captain's", null));
            if (firstOfficerMode is null) named.Add(SideMiss("First officer's", null));
        }
        return Join(first, named);
    }

    /// <summary>A typed QNH made while the captain's side reads Standard leaves Standard first (both knobs pushed,
    /// <see cref="PressStandard"/>), as the Fenix's altimeter window does: in Standard the aircraft holds KOHLSMAN
    /// SETTING MB at 1013.25, so a setting written there is not shown (2026-12-04, three sets on short final, all
    /// left in Standard). An unread mode is not Standard: the setting goes straight in.</summary>
    public static bool SetLeavesStandardFirst(double? captainMode) => IsStd(captainMode);

    /// <summary>
    /// What the altimeter window (Ctrl+B) says after a typed QNH is written to all three altimeters and read back
    /// (null: that altimeter did not report). The captain's sentence first: Standard still selected before anything
    /// else (in Standard the setting reads 1013.25, and a value check first said "shows 1013, not 1018" and never why),
    /// then its own cases (did not report, shows another value); then the first officer's and the standby's, each
    /// named only when it is still in Standard, did not report or differs from what was typed by more than
    /// <see cref="QnhToleranceHpa"/>. Every number in the invariant culture ([CORE-21]).
    /// </summary>
    public static string QnhVerdict(double typedHpa, double? captainMb, double? captainMode, double? firstOfficerMb, double? standbyMb,
        double? firstOfficerMode = null)
    {
        string first = IsStd(captainMode) ? $"Standard is still selected, not {Hpa(typedHpa)} hectopascals"
            : captainMb is not double cpt ? "Altimeter sent, it did not report back"
            : !Within(cpt, typedHpa) ? $"Altimeter shows {Hpa(cpt)} hectopascals, not {Hpa(typedHpa)}"
            : Describe(cpt, captainMode);
        var named = new List<string>();
        if (IsStd(firstOfficerMode)) named.Add("First officer's altimeter is still standard");
        else Other("First officer's", firstOfficerMb);
        Other("Standby", standbyMb);
        return Join(first, named);

        void Other(string side, double? mb)
        {
            if (mb is not double v) named.Add($"{side} altimeter did not report back");
            else if (!Within(v, typedHpa)) named.Add($"{side} altimeter shows {Hpa(v)} hectopascals, {Inches(v)} inches");
        }
    }

    /// <summary>How far an altimeter may read from the typed setting and still count as set (the captain's existing
    /// tolerance: the setting is written in sixteenths of a millibar and read back in millibars).</summary>
    internal const double QnhToleranceHpa = 0.6;

    private static bool Within(double readHpa, double typedHpa) => Math.Abs(readHpa - typedHpa) <= QnhToleranceHpa;

    private static string SideMiss(string side, double? mode)
        => mode is null ? $"{side} altimeter did not report back" : $"{side} altimeter did not change";

    private static string Join(string first, IReadOnlyList<string> more)
        => more.Count == 0 ? first : first + string.Concat(more.Select(m => ". " + m)) + ".";

    internal static string Hpa(double mb) => mb.ToString("0", CultureInfo.InvariantCulture);

    internal static string Inches(double mb) => (mb / 33.8639).ToString("0.00", CultureInfo.InvariantCulture);
}

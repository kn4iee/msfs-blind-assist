namespace MSFSBlindAssist.Aircraft.A330;

/// <summary>
/// What an FCU window shows, in the pilot's words: the value and whether it is managed or selected, or the dashes.
/// The windows' panel rows say it, and plan 10's read-out hotkeys call <see cref="Describe"/>.
/// </summary>
internal static class A330FcuState
{
    // The keys the definition registers (IniA330Definition.Fcu.cs) for the L:vars measured 2026-11-20 at the gate.
    internal const string SpeedDot = "A330_FCU_SPD_DOT";
    internal const string SpeedDashed = "A330_FCU_SPD_DASHED";
    internal const string HeadingDot = "A330_FCU_HDG_DOT";
    internal const string HeadingDashed = "A330_FCU_HDG_DASHED";
    internal const string AltitudeDot = "A330_FCU_ALT_DOT";
    internal const string VerticalSpeedDashed = "A330_FCU_VS_DASHED";

    // The reading of those variables lives in these two methods only: when the owner's measurement in the air
    // shows a different meaning, this is the one place to correct. Today: DOT = 1 is the managed dot lit,
    // DASHED = 1 is a window showing dashes.
    internal static bool IsManaged(double dot) => dot > 0.5;
    internal static bool IsDashed(double dashed) => dashed > 0.5;

    /// <summary>The bare mode word of the speed, heading or altitude window: "managed" or "selected", empty while the
    /// dot has not been read (and for the V/S window, which has no dot).</summary>
    public static string ModeWord(A330FcuWindow window, Func<string, double?> read)
    {
        string dotKey = window switch
        {
            A330FcuWindow.Heading => HeadingDot,
            A330FcuWindow.Speed => SpeedDot,
            A330FcuWindow.Altitude => AltitudeDot,
            _ => "",
        };
        if (dotKey.Length == 0 || read(dotKey) is not double dot) return "";
        return IsManaged(dot) ? "managed" : "selected";
    }

    /// <summary>True while the V/S window shows dashes.</summary>
    public static bool IsVerticalSpeedDashed(Func<string, double?> read)
        => read(VerticalSpeedDashed) is double dashed && IsDashed(dashed);

    /// <summary>
    /// The window as the pilot would read it: "Heading 270, selected", "Altitude 5000 feet, managed", "Speed managed"
    /// (dashes with the dot lit), "V/S dashes". A dot or dash that cannot be read leaves the value alone. Track and
    /// flight path angle are named when TRK-FPA is shown. The altitude window has no dashed variable and the V/S
    /// window no dot, so those two say what they have.
    /// </summary>
    public static string Describe(A330FcuWindow window, Func<string, double?> read)
    {
        bool trackFpa = (read(A330SharedKeys.MTrkfpa) ?? 0) > 0.5;
        bool mach = (read(A330SharedKeys.MMach) ?? 0) > 0.5;
        (string dotKey, string dashKey) = window switch
        {
            A330FcuWindow.Heading => (HeadingDot, HeadingDashed),
            A330FcuWindow.Speed => (SpeedDot, SpeedDashed),
            A330FcuWindow.Altitude => (AltitudeDot, ""),
            _ => ("", VerticalSpeedDashed),
        };
        string name = window switch
        {
            A330FcuWindow.Heading => trackFpa ? "Track" : "Heading",
            A330FcuWindow.Speed => "Speed",
            A330FcuWindow.Altitude => "Altitude",
            _ => trackFpa ? "FPA" : "V/S",
        };
        double? dot = dotKey.Length == 0 ? null : read(dotKey);
        double? dashed = dashKey.Length == 0 ? null : read(dashKey);

        if (dashed is double d && IsDashed(d))
            return dot is double dd && IsManaged(dd) ? $"{name} managed" : $"{name} dashes";

        string valueKey = window switch
        {
            A330FcuWindow.Heading => trackFpa ? A330SharedKeys.FcuTrk : A330SharedKeys.FcuHdg,
            A330FcuWindow.Speed => A330SharedKeys.FcuSpd,
            A330FcuWindow.Altitude => A330SharedKeys.FcuAlt,
            _ => trackFpa ? A330SharedKeys.FcuFpa : A330SharedKeys.FcuVs,
        };
        if (read(valueKey) is not double value) return $"{name} not available";
        string said = A330FcuEntry.Say(window, value, mach, trackFpa);
        return dot is double shown ? $"{said}, {(IsManaged(shown) ? "managed" : "selected")}" : said;
    }
}

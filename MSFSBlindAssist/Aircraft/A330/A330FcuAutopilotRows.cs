namespace MSFSBlindAssist.Aircraft.A330;

/// <summary>
/// The state word of each Ctrl+P autopilot button, from the aircraft's variables and its flight-mode text. Pure: the
/// window's rows call it with the cache's reader, the tests with a dictionary. An empty word means "the label alone":
/// a variable that has not been read yet, or a button nothing measured says a state for.
/// </summary>
internal static class A330FcuAutopilotRows
{
    /// <param name="key">The button's key (<c>A330_AP1</c>, <c>A330_LOC</c> and so on).</param>
    public static string State(string key, Func<string, double?> read, A330FmaText fma)
    {
        switch (key)
        {
            case "A330_AP1": return EngagedOrOff(read("A330_AP1_ON"));
            case "A330_AP2": return EngagedOrOff(read("A330_AP2_ON"));
            case "A330_ATHR": return EngagedOrOff(read("A330_ATHR_ON"));
            case "A330_LOC":
                if (fma.Armed.Contains("LOC")) return "armed";
                return fma.Lateral.StartsWith("LOC") ? "active" : "";
            case "A330_APPR":
                if (fma.Armed.Contains(GlideSlope)) return "armed";
                return fma.Vertical.StartsWith(GlideSlope) || IsApproachWord(fma.Vertical) ? "active" : "";
            case "A330_SPD_PUSH" or "A330_SPD_PULL": return A330FcuState.ModeWord(A330FcuWindow.Speed, read);
            case "A330_HDG_PUSH" or "A330_HDG_PULL": return A330FcuState.ModeWord(A330FcuWindow.Heading, read);
            case "A330_ALT_PUSH" or "A330_ALT_PULL": return A330FcuState.ModeWord(A330FcuWindow.Altitude, read);
            case "A330_VS_PUSH" or "A330_VS_PULL": return A330FcuState.IsVerticalSpeedDashed(read) ? "dashes" : "";
            default: return "";
        }
    }

    // the glideslope's own spelling in the flight-mode text, and the approach words (LAND, FLARE, ROLL OUT)
    private static readonly string GlideSlope = A330Fma.Vertical(7, false, false, false);

    private static bool IsApproachWord(string vertical)
    {
        for (int mode = 1; mode <= 3; mode++)
        {
            string word = A330Fma.Approach(mode);
            if (word.Length > 0 && vertical.StartsWith(word)) return true;
        }
        return false;
    }

    private static string EngagedOrOff(double? on) => on is double v ? (v > 0.5 ? "engaged" : "off") : "";
}

namespace MSFSBlindAssist.Aircraft.A330;

/// <summary>
/// The A330's universal auto-engage decisions (FO-18). AP 1 is a toggle, so it is pressed only on a definite OFF:
/// engaged when either autopilot reads above 0.5, off only when both have been read (a NaN is unread) and both are
/// dark, unknown until then. Pure, so a test can reach it without a simulator; the send is a thin call in the
/// definition.
/// </summary>
internal static class A330FcuAutopilotEngage
{
    internal const string Ap1Key = "A330_AP1";
    internal const string Ap1On = "A330_AP1_ON";
    internal const string Ap2On = "A330_AP2_ON";

    /// <summary>True when AP 1 or AP 2 reads engaged; false only when both read definitively off; null while
    /// either is unread or NaN (unread is null, never false).</summary>
    public static bool? IsEngaged(Func<string, double?> read)
    {
        double? ap1 = read(Ap1On);
        double? ap2 = read(Ap2On);
        if (ap1 > 0.5 || ap2 > 0.5) return true;
        if (ap1 is not double a || ap2 is not double b || double.IsNaN(a) || double.IsNaN(b)) return null;
        return false;
    }

    /// <summary>The button key to press, or null when nothing is pressed: only a definite OFF presses AP 1, and only
    /// when the calculator path can land the press (<c>SimConnectManager.CalcWriteCanLand</c>); otherwise nothing is
    /// pressed and nothing is queued for later (the service retries).</summary>
    public static string? PressFor(Func<string, double?> read, bool canLand)
        => canLand && IsEngaged(read) == false ? Ap1Key : null;
}

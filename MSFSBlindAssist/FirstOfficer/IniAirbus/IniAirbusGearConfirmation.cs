using System;
using System.Collections.Generic;
using System.Linq;

namespace MSFSBlindAssist.FirstOfficer.IniAirbus;

/// <summary>
/// The iniBuilds A330's landing gear confirmed from the lever AND the legs, never the lever alone
/// (FO-13), by the FlyByWire rule: UP = lever up and every leg below 5 %; DOWN = lever down and every
/// leg above 95 %. NaN whenever the lever or any leg is unread, so an unread field never reads
/// "confirmed". Pure logic; <see cref="IniAirbusStateEvaluator"/> feeds it the cache and publishes
/// the verdicts as <see cref="UpField"/> and <see cref="DownField"/>. The gear stays the Captain's:
/// nothing here writes.
/// </summary>
public static class IniAirbusGearConfirmation
{
    public const string UpField = "FO_GEAR_UP";
    public const string DownField = "FO_GEAR_DOWN";

    /// <summary>INI_GEAR_HANDLE_STATUS, 1 Down (read only).</summary>
    public const string LeverField = IniAirbusKeys.GearLever;

    /// <summary>Nose, left main and right main leg extension in percent, with the name spoken for each.</summary>
    public static IReadOnlyList<(string Field, string Name)> Legs { get; } = new[]
    {
        (IniAirbusKeys.GearNose, "Nose gear"),
        (IniAirbusKeys.GearLeft, "Left main gear"),
        (IniAirbusKeys.GearRight, "Right main gear"),
    };

    private const double UpBelowPercent = 5.0;
    private const double DownAbovePercent = 95.0;

    public static double UpValue(Func<string, double> read) => Verdict(read, up: true);

    public static double DownValue(Func<string, double> read) => Verdict(read, up: false);

    private static double Verdict(Func<string, double> read, bool up)
    {
        double lever = read(LeverField);
        var legs = Legs.Select(l => read(l.Field)).ToList();
        if (double.IsNaN(lever) || legs.Any(double.IsNaN)) return double.NaN;
        return up
            ? lever < 0.5 && legs.All(l => l < UpBelowPercent) ? 1.0 : 0.0
            : lever > 0.5 && legs.All(l => l > DownAbovePercent) ? 1.0 : 0.0;
    }

    /// <summary>
    /// What is not down, in words, for the call that confirms the gear down: "Gear lever is up" when
    /// the lever is not down, then each leg not over 95 % by name ("Nose gear not down, left main gear
    /// not down"). Null when everything is down (nothing to name) or when anything is unread (nothing
    /// is known, so nothing is named).
    /// </summary>
    public static string? NotDownText(Func<string, double> read) => NotText(read, up: false);

    /// <summary>The "Landing gear: DOWN" line's live value (A330-only: no other profile gives its
    /// gear line one): the gear named when not down, "Three green" when all down, null when unread.</summary>
    public static string? DownLiveText(Func<string, double> read) =>
        NotDownText(read) ?? (DownValue(read) > 0.5 ? "Three green" : null);

    /// <summary>The same for the gear up: "Gear lever is down", then each leg not under 5 %
    /// ("Nose gear not up"). Null when all up or anything unread. No caller yet: kept for plan 12's
    /// FlowStep timeout-text hook, so After Takeoff's gear wait can name the gear not up.</summary>
    public static string? NotUpText(Func<string, double> read) => NotText(read, up: true);

    private static string? NotText(Func<string, double> read, bool up)
    {
        double lever = read(LeverField);
        var legs = Legs.Select(l => (l.Name, V: read(l.Field))).ToList();
        if (double.IsNaN(lever) || legs.Any(l => double.IsNaN(l.V))) return null;
        string word = up ? "up" : "down";
        var parts = new List<string>();
        if (up ? lever >= 0.5 : lever < 0.5) parts.Add($"Gear lever is {(up ? "down" : "up")}");
        parts.AddRange(legs
            .Where(l => up ? !(l.V < UpBelowPercent) : !(l.V > DownAbovePercent))
            .Select(l => $"{l.Name} not {word}"));
        if (parts.Count == 0) return null;
        // sentence case for the first part, lower case after it: "Nose gear not down, left main gear not down"
        return string.Join(", ", parts.Select((p, i) => i == 0 ? p : char.ToLowerInvariant(p[0]) + p[1..]));
    }
}

// Plan 13 owns this file: the pitch trim's typed field.

using System.Globalization;

namespace MSFSBlindAssist.Aircraft.A330;

/// <summary>
/// The A330's pitch trim (THS) as the Flight Controls panel's typed field sets it, in the degrees the MCDU's THS shows,
/// nose up positive. The aircraft ignores the stock trim events; its own input <c>AIRLINER_ELEVATORTRIM</c> set through
/// the calculator moves the stabiliser at once (measured 2026-12-01 on the ground, both engines running:
/// <c>5149 (&gt;B:AIRLINER_ELEVATORTRIM_Set)</c> gave 4.3998 degrees nose up and held). The input is the nose-up share
/// of 16384 of the 14 degree up limit (<c>ELEVATOR TRIM UP LIMIT</c>). Nose down was not measured, so it is refused
/// until plan 13's Task 4 measures its scale. <c>ELEVATOR TRIM POSITION</c> reads the trim back, as the MCDU shows it.
/// </summary>
public static class A330PitchTrim
{
    /// <summary>The panel's typed-entry key; "_SET" makes MainForm render it as a text field.</summary>
    public const string SetKey = "A330_PITCH_TRIM_SET";

    /// <summary>The aircraft's own pitch trim input.</summary>
    public const string InputEvent = "AIRLINER_ELEVATORTRIM";

    /// <summary>The input at the up limit (measured: 5149 of it gave 4.3998 degrees of 14).</summary>
    public const double FullScale = 16384;

    /// <summary>The highest input written: the input event's top.</summary>
    public const double MaxInput = 16383;

    /// <summary><c>ELEVATOR TRIM UP LIMIT</c> on the A330 (read 2026-12-01).</summary>
    public const double MaxNoseUpDegrees = 14.0;

    private static readonly string Range = string.Create(CultureInfo.InvariantCulture, $"Range: up 0.0 to up {MaxNoseUpDegrees:F1}");

    /// <summary>A typed trim in degrees rounded to the tenth the MCDU shows (positive = up).</summary>
    public static double Tenths(double degrees) => Math.Round(degrees, 1, MidpointRounding.AwayFromZero);

    /// <summary>
    /// A typed trim in degrees (positive = up, as the shared "Trim up 0.3" call-out reads it) as the input to write,
    /// rounded to the tenth the MCDU shows. Refuses NaN, anything past the up limit and, until measured, nose down,
    /// each with the sentence to speak.
    /// </summary>
    public static bool TryToInput(double degrees, out double input, out string? error)
    {
        input = 0;
        if (!double.IsFinite(degrees))
        {
            error = "Invalid number format";
            return false;
        }
        double tenths = Tenths(degrees);
        if (tenths < 0)
        {
            error = $"Pitch trim down is not available yet. {Range}";
            return false;
        }
        if (tenths > MaxNoseUpDegrees)
        {
            error = $"Pitch trim out of range. {Range}";
            return false;
        }
        input = Math.Min(MaxInput, Math.Round(tenths / MaxNoseUpDegrees * FullScale, MidpointRounding.AwayFromZero));
        error = null;
        return true;
    }

    /// <summary>The calculator line that sets <paramref name="input"/>, a whole number written invariantly ([VAR-5]).</summary>
    public static string SetLine(double input) =>
        string.Create(CultureInfo.InvariantCulture, $"{Math.Round(input):0} (>B:{InputEvent}_Set)");

    /// <summary>True when a read-back of <c>ELEVATOR TRIM POSITION</c> shows the typed tenth.</summary>
    public static bool Reached(double degrees, double target) => Math.Abs(Tenths(degrees) - Tenths(target)) < 0.05;

    /// <summary>"up 4.4" / "down 0.8", invariant-formatted as the cockpit writes it: the Fenix's words.</summary>
    public static string Describe(double degrees)
    {
        double tenths = Tenths(degrees);
        string direction = tenths >= 0 ? "up" : "down";
        return string.Create(CultureInfo.InvariantCulture, $"{direction} {Math.Abs(tenths):F1}");
    }
}

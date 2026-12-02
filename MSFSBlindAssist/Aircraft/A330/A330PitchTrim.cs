// Plan 13 owns this file: the pitch trim's typed field.

using System.Globalization;

namespace MSFSBlindAssist.Aircraft.A330;

/// <summary>
/// The A330's pitch trim (THS) as the Flight Controls panel's typed field sets it, in the degrees the cockpit shows
/// (the lower ECAM's F/CTL page, the MCDU's THS), nose up positive. The aircraft ignores the stock trim keys; its own
/// input <c>AIRLINER_ELEVATORTRIM</c> set through the calculator moves the stabiliser at once. Measured 2026-12-01 on
/// the ground with both engines running, each write read on the F/CTL page and on <c>ELEVATOR TRIM POSITION</c>:
/// <list type="bullet">
/// <item>The simulator's <c>ELEVATOR TRIM POSITION</c> is 0.4 of the trim the cockpit shows: 1.15818 at "2.9 UP",
/// 1.76025 at "4.4 UP", 4.39978 at "11.0 UP", -0.19995 at "0.5 DN". So nothing here speaks or compares that value as it
/// is: <see cref="ToCockpit"/> first.</item>
/// <item>The input is the share of 16384 of 35 of the cockpit's degrees (14 of the simulator's, its
/// <c>ELEVATOR TRIM UP LIMIT</c>): 2060 gave 4.4 UP and 5149 gave 11.0 UP.</item>
/// <item>Nose down is the same scale: -234 gave 0.5 DN. The aircraft stops at 2.0 DN (-4000: the value stopped at
/// -0.787) and at 14.0 UP (16383: the value stopped at 5.6).</item>
/// <item>Exactly 0 moved nothing; 1 gave 0.0 UP.</item>
/// </list>
/// With the simulator's own trim axis (<c>AXIS_ELEV_TRIM_SET</c>, the same scale) and one electric pump at a time, the
/// stabiliser moved within a second on blue or on yellow pressure and stayed where it was on green alone and with no
/// pump; the aircraft's own input was not tried without pressure.
/// </summary>
public static class A330PitchTrim
{
    /// <summary>The panel's typed-entry key; "_SET" makes MainForm render it as a text field.</summary>
    public const string SetKey = "A330_PITCH_TRIM_SET";

    /// <summary>The aircraft's own pitch trim input.</summary>
    public const string InputEvent = "AIRLINER_ELEVATORTRIM";

    /// <summary>The input's full scale (measured: 2060 of it gave 4.4 UP, 5149 gave 11.0 UP).</summary>
    public const double FullScale = 16384;

    /// <summary>The cockpit's degrees at the input's full scale: 14 of the simulator's, times 2.5.</summary>
    public const double FullScaleDegrees = 35.0;

    /// <summary>The up stop in the cockpit's degrees (measured: 16383 gave 14.0 UP).</summary>
    public const double MaxNoseUpDegrees = 14.0;

    /// <summary>The down stop in the cockpit's degrees (measured: -4000 gave 2.0 DN).</summary>
    public const double MaxNoseDownDegrees = 2.0;

    /// <summary>The cockpit's trim over the simulator's <c>ELEVATOR TRIM POSITION</c> (measured: 1.15818 at "2.9 UP",
    /// 1.76025 at "4.4 UP", 4.39978 at "11.0 UP", -0.19995 at "0.5 DN").</summary>
    public const double CockpitPerSimulatorDegree = 2.5;

    private static readonly string Range = string.Create(CultureInfo.InvariantCulture,
        $"Range: down {MaxNoseDownDegrees:F1} to up {MaxNoseUpDegrees:F1}");

    /// <summary>The simulator's <c>ELEVATOR TRIM POSITION</c> (degrees) as the trim the cockpit shows.</summary>
    public static double ToCockpit(double simulatorDegrees) => simulatorDegrees * CockpitPerSimulatorDegree;

    /// <summary>A typed trim in degrees rounded to the tenth the MCDU shows (positive = up).</summary>
    public static double Tenths(double degrees) => Math.Round(degrees, 1, MidpointRounding.AwayFromZero);

    /// <summary>
    /// A typed trim in the cockpit's degrees (positive = up, as the shared "Trim up 0.3" call-out reads it) as the
    /// input to write, rounded to the tenth the MCDU shows. Refuses NaN and anything past the stops, each with the
    /// sentence to speak. Zero is written as 1, the nearest input the aircraft answers.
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
        if (tenths < -MaxNoseDownDegrees || tenths > MaxNoseUpDegrees)
        {
            error = $"Pitch trim out of range. {Range}";
            return false;
        }
        input = Math.Round(tenths / FullScaleDegrees * FullScale, MidpointRounding.AwayFromZero);
        if (input == 0) input = 1;
        error = null;
        return true;
    }

    /// <summary>The calculator line that sets <paramref name="input"/>, a whole number written invariantly ([VAR-5]).</summary>
    public static string SetLine(double input) =>
        string.Create(CultureInfo.InvariantCulture, $"{Math.Round(input):0} (>B:{InputEvent}_Set)");

    /// <summary>True when a trim in the cockpit's degrees shows the typed tenth.</summary>
    public static bool Reached(double degrees, double target) => Math.Abs(Tenths(degrees) - Tenths(target)) < 0.05;

    /// <summary>"up 4.4" / "down 0.8", invariant-formatted as the cockpit writes it: the Fenix's words.</summary>
    public static string Describe(double degrees)
    {
        double tenths = Tenths(degrees);
        string direction = tenths >= 0 ? "up" : "down";
        return string.Create(CultureInfo.InvariantCulture, $"{direction} {Math.Abs(tenths):F1}");
    }
}

using System.Globalization;

namespace MSFSBlindAssist.Aircraft.A330;

/// <summary>The A330's four FCU value windows: Ctrl+H, Ctrl+S, Ctrl+A and Ctrl+V.</summary>
internal enum A330FcuWindow { Heading, Speed, Altitude, VerticalSpeed }

/// <summary>An input event set BY VALUE before a window's dial write (the speed window's unit swap);
/// <paramref name="What"/> names the control when the aircraft does not take it.</summary>
internal sealed record A330FcuPress(string InputEvent, double Value, string What);

/// <summary>What one typed entry does: the presses before the write (a unit or mode swap), the variable and
/// value written, and what to read back. <paramref name="Spoken"/> is the value written, as the window says it.</summary>
internal sealed record A330FcuPlan(IReadOnlyList<A330FcuPress> PressesFirst, string WriteVariable, double WriteValue, string ReadBackKey, string Spoken);

/// <summary>
/// The typed entries of the FCU value windows, apart from the forms and the simulator so a test reaches them:
/// what a typed value writes (<see cref="Plan"/>) and what is said after the fresh read-back
/// (<see cref="Confirm"/>). Ranges and steps are the windows' own, the Fenix A320's words for a refusal; a
/// read-back that differs is said in the Fenix's miss sentence ("Altitude set to 7100, not 7000.").
/// </summary>
internal static class A330FcuEntry
{
    internal const string HeadingDial = "INI_HEADING_DIAL";
    internal const string TrackDial = "INI_TRK_DIAL";
    internal const string SpeedDial = "INI_AIRSPEED_DIAL";
    internal const string AltitudeDial = "INI_ALTITUDE_DIAL";
    internal const string VsDial = "INI_VVI_DIAL";
    internal const string FpaDial = "INI_FPA_DIAL";
    /// <summary>The SPD/MACH key, set by value: 1 Mach, 0 knots.</summary>
    internal const string SpeedMachEvent = "AIRLINER_SPDMACH";

    /// <summary>The wait after the presses before the dial write: one window holds both units (measured:
    /// SPD/MACH turned 100 into 0.151), so the swap lands first.</summary>
    internal const int AfterPressesMs = 600;
    /// <summary>The wait after the write before the fresh read-back, and that read's time-out.</summary>
    internal const int ReadBackDelayMs = 400;
    internal const int ReadBackTimeoutMs = 1500;

    private static readonly A330FcuPress[] NoPresses = Array.Empty<A330FcuPress>();

    /// <summary>What the dial written shows: the window and the mode it is in.</summary>
    private enum Dial { Heading, Track, Knots, Mach, Altitude, VerticalSpeed, FlightPathAngle }

    /// <summary>
    /// The write for <paramref name="typed"/> in <paramref name="window"/>, with the FCU as it is now: the speed
    /// window showing Mach (<paramref name="machShown"/>), the FCU in TRK-FPA (<paramref name="trackFpaShown"/>).
    /// Null with <paramref name="error"/> set when the text is not a value this window takes: the window's own
    /// check (<see cref="A330FcuWindowSpec.Check"/>), its words and its order.
    /// </summary>
    public static A330FcuPlan? Plan(A330FcuWindow window, string typed, bool machShown, bool trackFpaShown, out string? error)
    {
        A330FcuPlan? plan = null;
        var (article, noun) = Noun(window, trackFpaShown);
        error = A330FcuWindowSpec.Check(typed, article, noun,
            v => RangeError(window, v, trackFpaShown),
            v =>
            {
                plan = Build(window, v, machShown, trackFpaShown);
                return static () => { };
            }).Error;
        return error == null ? plan : null;
    }

    /// <summary>What is said after the fresh read-back: the value read, in the unit typed, when it is the value
    /// written ("Heading 270"); otherwise the Fenix's miss sentence ("Heading set to 270, not 090.").</summary>
    public static string Confirm(A330FcuWindow window, double readBack, A330FcuPlan plan)
    {
        Dial dial = DialOf(window, plan);
        return Same(dial, readBack, plan.WriteValue)
            ? Said(dial, readBack)
            : $"{Name(dial)} set to {Short(dial, readBack)}, not {Short(dial, plan.WriteValue)}.";
    }

    /// <summary>A value as a window says it ("Heading 270", "Mach 0.82", "Flight path angle -2.5 degrees"): the one
    /// formatter the windows' read-back and <see cref="A330FcuState.Describe"/> share, so they cannot drift.</summary>
    public static string Say(A330FcuWindow window, double value, bool machShown, bool trackFpaShown) => Said(window switch
    {
        A330FcuWindow.Heading => trackFpaShown ? Dial.Track : Dial.Heading,
        A330FcuWindow.Speed => machShown ? Dial.Mach : Dial.Knots,
        A330FcuWindow.Altitude => Dial.Altitude,
        _ => trackFpaShown ? Dial.FlightPathAngle : Dial.VerticalSpeed,
    }, value);

    /// <summary>What is said when the FCU did not answer the read-back.</summary>
    public static string NotReported(A330FcuPlan plan) => $"{plan.Spoken} sent, the FCU did not report back";

    /// <summary>The calculator code that writes the plan's value (the definition adds its sequence prefix):
    /// invariant fixed-point ([VAR-5]), so a comma-decimal PC writes "0.82", never "0,82".</summary>
    public static string Rpn(A330FcuPlan plan)
        => $"{plan.WriteValue.ToString("0.####", CultureInfo.InvariantCulture)} (>L:{plan.WriteVariable})";

    private static (string Article, string Noun) Noun(A330FcuWindow window, bool trackFpaShown) => window switch
    {
        A330FcuWindow.Heading => ("a", trackFpaShown ? "track" : "heading"),
        A330FcuWindow.Speed => ("a", "speed"),
        A330FcuWindow.Altitude => ("an", "altitude"),
        _ => ("a", trackFpaShown ? "flight path angle" : "vertical speed"),
    };

    /// <summary>The window's words for a number it does not take, or null when it takes it.</summary>
    private static string? RangeError(A330FcuWindow window, double v, bool trackFpaShown) => window switch
    {
        A330FcuWindow.Heading => v < 0 || v > 360 ? $"{(trackFpaShown ? "Track" : "Heading")} must be between 0 and 360 degrees" : null,
        A330FcuWindow.Speed => (v >= 100 && v <= 399) || (v >= 0.10 && v <= 0.89) ? null : "Speed must be 100-399 knots or 0.10-0.89 Mach",
        A330FcuWindow.Altitude => v < 100 || v > 49000 ? "Altitude must be between 100 and 49000 feet" : null,
        _ => trackFpaShown
            ? (Math.Abs(v) > 9.9 ? "Flight path angle must be between -9.9 and 9.9 degrees" : null)
            : (Math.Abs(v) > 6000 ? "Vertical speed must be between -6000 and 6000 feet per minute" : null),
    };

    private static A330FcuPlan Build(A330FcuWindow window, double v, bool machShown, bool trackFpaShown)
    {
        switch (window)
        {
            case A330FcuWindow.Heading:
            {
                // plain Math.Round, as the Fenix's window (270.5 -> 270); 360 is the FCU's 000
                double h = (int)Math.Round(v) % 360;
                return trackFpaShown
                    ? new(NoPresses, TrackDial, h, A330SharedKeys.FcuTrk, Said(Dial.Track, h))
                    : new(NoPresses, HeadingDial, h, A330SharedKeys.FcuHdg, Said(Dial.Heading, h));
            }
            case A330FcuWindow.Speed:
            {
                // a value under 1 is Mach; the window is swapped to the unit typed before the write
                bool mach = v < 1;
                double target = mach ? Math.Round(v, 2) : Math.Round(v);
                var presses = mach == machShown ? NoPresses : new[] { new A330FcuPress(SpeedMachEvent, mach ? 1 : 0, "Speed/Mach") };
                return new(presses, SpeedDial, target, A330SharedKeys.FcuSpd, Said(mach ? Dial.Mach : Dial.Knots, target));
            }
            case A330FcuWindow.Altitude:
            {
                double alt = Math.Round(v / 100.0) * 100;
                return new(NoPresses, AltitudeDial, alt, A330SharedKeys.FcuAlt, Said(Dial.Altitude, alt));
            }
            default:
            {
                if (trackFpaShown)
                {
                    double fpa = NoNegativeZero(Math.Round(v, 1));
                    return new(NoPresses, FpaDial, fpa, A330SharedKeys.FcuFpa, Said(Dial.FlightPathAngle, fpa));
                }
                double vs = NoNegativeZero(Math.Round(v / 100.0) * 100);
                return new(NoPresses, VsDial, vs, A330SharedKeys.FcuVs, Said(Dial.VerticalSpeed, vs));
            }
        }
    }

    private static Dial DialOf(A330FcuWindow window, A330FcuPlan plan) => window switch
    {
        A330FcuWindow.Heading => plan.WriteVariable == TrackDial ? Dial.Track : Dial.Heading,
        A330FcuWindow.Speed => plan.WriteValue < 1 ? Dial.Mach : Dial.Knots,
        A330FcuWindow.Altitude => Dial.Altitude,
        _ => plan.WriteVariable == FpaDial ? Dial.FlightPathAngle : Dial.VerticalSpeed,
    };

    /// <summary>True when the read-back is the value written, within the window's tolerance; a heading
    /// modulo 360 (a read-back of 360 is the 000 written).</summary>
    private static bool Same(Dial dial, double readBack, double written) => dial switch
    {
        Dial.Heading or Dial.Track => Degrees(readBack) == Degrees(written),
        Dial.Mach => Math.Abs(readBack - written) < 0.006,
        Dial.VerticalSpeed => Math.Abs(readBack - written) < 60,
        Dial.FlightPathAngle => Math.Abs(readBack - written) < 0.06,
        _ => Math.Abs(readBack - written) < 0.6,
    };

    private static int Degrees(double v) => ((int)Math.Round(v) % 360 + 360) % 360;

    private static double NoNegativeZero(double v) => v == 0 ? 0 : v;

    /// <summary>A value as the window says it, invariant: "Heading 270", "Mach 0.82", "Vertical speed -700 feet per minute".</summary>
    private static string Said(Dial dial, double v)
    {
        v = NoNegativeZero(v);
        return dial switch
        {
            Dial.Heading => FormattableString.Invariant($"Heading {Degrees(v):000}"),
            Dial.Track => FormattableString.Invariant($"Track {Degrees(v):000}"),
            Dial.Mach => FormattableString.Invariant($"Mach {v:0.00}"),
            Dial.Knots => FormattableString.Invariant($"Speed {v:0} knots"),
            Dial.Altitude => FormattableString.Invariant($"Altitude {v:0} feet"),
            Dial.VerticalSpeed => FormattableString.Invariant($"Vertical speed {v:0} feet per minute"),
            _ => FormattableString.Invariant($"Flight path angle {v:0.0} degrees"),
        };
    }

    /// <summary>The name in the miss sentence, the Fenix knob's own where it has one (a Mach is the Fenix's "Speed").</summary>
    private static string Name(Dial dial) => dial switch
    {
        Dial.Heading => "Heading",
        Dial.Track => "Track",
        Dial.Knots or Dial.Mach => "Speed",
        Dial.Altitude => "Altitude",
        Dial.VerticalSpeed => "Vertical speed",
        _ => "Flight path angle",
    };

    /// <summary>A number in the miss sentence, as the Fenix's knob formats it (FenixFcuKnob.Format): a heading in
    /// three digits, a speed under 1 as Mach, a V/S signed; the flight path angle in tenths. Invariant.</summary>
    private static string Short(Dial dial, double v)
    {
        v = NoNegativeZero(v);
        return dial switch
        {
            Dial.Heading or Dial.Track => Degrees(v).ToString("000", CultureInfo.InvariantCulture),
            // the Fenix rounds its Mach times 100 the same way
            Dial.Knots or Dial.Mach => v < 1
                ? (Math.Round(v * 100) / 100).ToString("0.00", CultureInfo.InvariantCulture)
                : Math.Round(v).ToString("0", CultureInfo.InvariantCulture),
            Dial.VerticalSpeed => Math.Round(v).ToString("+0;-0;0", CultureInfo.InvariantCulture),
            Dial.FlightPathAngle => v.ToString("0.0", CultureInfo.InvariantCulture),
            _ => Math.Round(v).ToString("0", CultureInfo.InvariantCulture),
        };
    }
}

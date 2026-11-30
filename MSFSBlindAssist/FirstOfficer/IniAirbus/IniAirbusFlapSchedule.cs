using System.Globalization;

namespace MSFSBlindAssist.FirstOfficer.IniAirbus;

/// <summary>
/// The iniBuilds A330's automatic flap schedule as a pure step (plan 06, spec D6): the flap handle position the
/// First Officer selects, or none. Every transition and threshold is the FlyByWire A32NX's and A380's
/// (<c>FbwA320FOAutoManager</c> and <c>FbwA380FOAutoManager</c>, CheckFlaps), the Airbus SOP:
/// <list type="bullet">
/// <item>Retraction, after a takeoff or a go-around: flaps 2 or more to 1 at F, flaps 1 to up at S.</item>
/// <item>Extension, on the approach, held unless the airspeed is at least <see cref="VfeNextMarginKts"/> below VFE
/// next: up to 1 below green dot, 1 to 2 below S, 2 to 3 below F (for a CONF 3 landing only with the gear down), 3 to
/// full below F with the gear down (never for a CONF 3 landing).</item>
/// <item>The go-around: one step, whatever the speed, full to 3 or 3 to 2.</item>
/// </list>
/// Nothing below <see cref="MinActionIasKts"/> or on an unread airspeed or handle. One deliberate difference from the
/// FlyByWire step: a speed that reads 0 (F, S, green dot, VFE next) is unread, since this aircraft's read 0 where it
/// has none, and the FlyByWire step would take a 0 F as passed and retract at once.
/// <para>Which phase applies, the dwell between movements and the "never re-fight the pilot" rules are the
/// manager's (<see cref="IniAirbusFOAutoManager"/>), as in the FlyByWire managers.</para>
/// </summary>
public static class IniAirbusFlapSchedule
{
    /// <summary>The schedule's three parts.</summary>
    public enum Phase
    {
        /// <summary>The climb-out after a takeoff or a go-around.</summary>
        Retraction,
        /// <summary>The approach.</summary>
        Extension,
        /// <summary>The go-around's one step.</summary>
        GoAround,
    }

    /// <summary>No schedule below this airspeed (the FlyByWire managers' sanity floor on a bogus or zero airspeed).</summary>
    internal const double MinActionIasKts = 30;

    /// <summary>Extension holds unless the airspeed is this far below VFE next (the FlyByWire managers' guard).</summary>
    internal const double VfeNextMarginKts = 5;

    /// <summary>
    /// The handle position (0 up, 1, 2, 3, 4 full) to select, or null for none. <paramref name="speed"/> is the
    /// indicated airspeed; <paramref name="f"/>, <paramref name="s"/>, <paramref name="greenDot"/> and
    /// <paramref name="vfeNext"/> are the aircraft's speeds (NaN or 0: unread); <paramref name="flapHandle"/> is
    /// FLAPS HANDLE INDEX (NaN: unread). <paramref name="gearDown"/> and <paramref name="conf3"/> (a CONF 3 landing
    /// selected) gate the last extension steps; their defaults, and VFE next's, are what an unread one means: hold.
    /// </summary>
    public static int? Decide(Phase phase, double speed, double f, double s, double greenDot, double flapHandle,
        double vfeNext = double.NaN, bool gearDown = false, bool conf3 = false)
    {
        if (double.IsNaN(speed) || speed < MinActionIasKts) return null;
        if (double.IsNaN(flapHandle)) return null;
        int flaps = (int)Math.Round(flapHandle);

        switch (phase)
        {
            case Phase.GoAround:
                return flaps >= 3 ? flaps - 1 : null;

            case Phase.Retraction:
                if (flaps >= 2 && Read(f) is double fr && speed >= fr) return 1;
                if (flaps == 1 && Read(s) is double sr && speed >= sr) return 0;
                return null;

            case Phase.Extension:
                if (Read(vfeNext) is not double vfe || speed >= vfe - VfeNextMarginKts) return null;
                return flaps switch
                {
                    0 when Read(greenDot) is double gd && speed < gd => 1,
                    1 when Read(s) is double se && speed < se => 2,
                    // with CONF 3 selected this is the final landing step: the gear gate
                    2 when Read(f) is double fe && speed < fe => !conf3 || gearDown ? 3 : null,
                    // the final step of a FULL landing: the gear gate; a CONF 3 landing stops at 3
                    3 when !conf3 && Read(f) is double fe && speed < fe && gearDown => 4,
                    _ => null,
                };

            default:
                return null;
        }
    }

    /// <summary>What the First Officer says when it selects <paramref name="handle"/> in <paramref name="phase"/>: the
    /// FlyByWire managers' sentences ("Flaps 1.", "Flaps up.", "Speed checked. Flaps full.", "Go-around. Flaps 3.").</summary>
    public static string Sentence(Phase phase, int handle) => phase switch
    {
        Phase.Retraction => $"Flaps {Name(handle)}.",
        Phase.Extension => $"Speed checked. Flaps {Name(handle)}.",
        _ => $"Go-around. Flaps {Name(handle)}.",
    };

    private static string Name(int handle) => handle switch
    {
        0 => "up",
        4 => "full",
        _ => handle.ToString(CultureInfo.InvariantCulture),
    };

    /// <summary>A speed, or null when it is unread (NaN) or reads 0 or less (none on this aircraft).</summary>
    private static double? Read(double kts) => double.IsNaN(kts) || kts <= 0 ? null : kts;
}

using MSFSBlindAssist.Accessibility;

namespace MSFSBlindAssist.FirstOfficer.IniAirbus;

/// <summary>
/// The iniBuilds A330's automation manager: the FlyByWire A32NX's and A380's automatic flap schedule (spec D6), behind
/// the same "Auto-manage flaps" setting, and SWITCHED OFF until both of D6's conditions are measured: the flap lever's
/// write and read through the First Officer's route (<see cref="IniAirbusKeys.FlapWriteMeasured"/>, plan 06's Task 4)
/// and the F, S and green dot speeds live in flight (<see cref="IniAirbusKeys.FlapSpeedsMeasured"/>, plan 11): while
/// either is false nothing reaches the lever, whatever the setting says. Each transition is <see cref="IniAirbusFlapSchedule.Decide"/>; the
/// rest is the FlyByWire managers' (<c>FbwA320FOAutoManager</c>, <c>FbwA380FOAutoManager</c>), constant for constant:
/// the approach context armed only on a real descent, the go-around detection, the retraction only after a takeoff or
/// go-around it watched, the 4 s dwell and never re-fighting the pilot. Takeoff flaps stay the Captain's, and so does
/// the lever on the ground but for After Landing's flaps up.
///
/// The lever's write is measured at 1 and 0 (2026-11-30); the schedule's other detents (2, 3, full) are not, and the
/// proof gate (IniAirbusReadBackTests) fails them once both gates are on, until they are measured too.
///
/// What this aircraft lacks today, so the schedule does less than the FlyByWire's even once switched on: no VFE next
/// read (<see cref="IniAirbusKeys.VfeNextRead"/> null: plan 10 finds it), so the approach extends nothing, as the
/// FlyByWire managers hold on an unread VFE next; and no CONF 3 selection the First Officer can read, so a landing is
/// taken as FULL, as theirs take an unread one.
///
/// The Fenix's manager, this one's model, automates nothing: gear and autopilot engagement are the app-wide
/// UniversalAutomationService's, and the 10,000 ft lights, the seat belts and the transition altimeters are the phase
/// monitor's (<see cref="IniAirbusFlightPhaseMonitor"/>), so none of them is here.
/// </summary>
public sealed class IniAirbusFOAutoManager : IFoAutoManager
{
    private readonly IniAirbusActionExecutor _executor;
    private readonly IniAirbusStateEvaluator _state;
    private readonly ScreenReaderAnnouncer _announcer;
    private readonly Func<DateTime> _utcNow;

    /// <summary>The flap schedule's switch. Switched on while not known to be on the ground, the
    /// retraction waits for the next takeoff (or a go-around this manager detects).</summary>
    public bool AutoFlapsEnabled
    {
        get => _autoFlapsEnabled;
        set
        {
            if (value && !_autoFlapsEnabled && _lastOnGround != true) _retractionArmed = false;
            _autoFlapsEnabled = value;
        }
    }
    private bool _autoFlapsEnabled;

    /// <summary>Whether the schedule may move the lever at all: both of spec D6's conditions, the lever's write
    /// (<see cref="IniAirbusKeys.FlapWriteMeasured"/>) and the speeds live in flight (<see cref="IniAirbusKeys.FlapSpeedsMeasured"/>,
    /// plan 11).</summary>
    private bool ScheduleMeasured => _executor.Keys.FlapWriteMeasured && _executor.Keys.FlapSpeedsMeasured;

    private bool? _lastOnGround;   // null = no sample since construction or Reset

    // The retraction schedule runs only after a takeoff this manager watched (a ground sample) or a
    // go-around it detected, and only until the flaps first read up in the air, whoever moved them
    // (the FlyByWire managers' second review, 2026-10-18).
    private bool _retractionArmed;

    // The highest MSL altitude since the leg began or the approach context was last left (NaN = none
    // yet). The approach context arms only on a descent at least ApproachArmDescentFt below it. MSL,
    // never AGL: AGL follows the terrain.
    private double _peakMsl = double.NaN;
    private const double ApproachArmDescentFt = 300;

    // When the current climb (VS above +200 fpm) began, on the clock; null while not climbing. The
    // go-around fallback needs an ESTABLISHED climb.
    private DateTime? _climbingSinceUtc;

    // ---- Flap schedule state (the FlyByWire managers' constants; the speed thresholds are the schedule's) ----
    private const int FlapDwellSeconds = 4;      // min gap between automatic lever movements
    private const double GaClimbFpm = 500;       // go-around: sustained climb rate…
    private const double GaAglGainFt = 200;      // …plus AGL regained above the approach minimum
    private const double GaFallbackClimbSeconds = 10;   // the fallback's established climb (a judgement)

    // Approach context: armed by a DESCENDING sample below 5000 ft AGL at least ApproachArmDescentFt
    // below the leg's highest MSL altitude (_peakMsl), one-way until go-around or touchdown. Extension
    // runs ONLY while armed, and retraction ONLY while disarmed (the FlyByWire managers' final review C1, I3).
    private bool _extensionArmed;
    private double _minAglInApproach = double.MaxValue;
    private int _lastExtendCommand = -1;         // don't re-fight a pilot who pulled flaps back
    private int _lastRetractCommand = 99;        // don't re-fight a pilot who re-extended
    private DateTime _lastFlapMoveUtc = DateTime.MinValue;

    /// <param name="utcNow">The clock (a test's own; the system clock when omitted). Every duration
    /// here is clock time, never a sample count.</param>
    public IniAirbusFOAutoManager(
        IniAirbusActionExecutor executor,
        IniAirbusStateEvaluator state,
        ScreenReaderAnnouncer announcer,
        Func<DateTime>? utcNow = null)
    {
        _executor = executor;
        _state = state;
        _announcer = announcer;
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
    }

    public void Reset()
    {
        _lastOnGround = null;
        _retractionArmed = false;
        ResetFlapState();
    }

    private void ResetFlapState()
    {
        _extensionArmed     = false;
        _minAglInApproach   = double.MaxValue;
        _lastExtendCommand  = -1;
        _lastRetractCommand = 99;
        _lastFlapMoveUtc    = DateTime.MinValue;
        _peakMsl            = double.NaN;
        _climbingSinceUtc   = null;
    }

    // Leave the approach context (go-around detected): extension disarms and a
    // fresh extension ladder is armed for the next approach, measured from a new peak.
    private void Disarm()
    {
        _extensionArmed    = false;
        _minAglInApproach  = double.MaxValue;
        _lastExtendCommand = -1;
        _peakMsl           = double.NaN;
    }

    public void Update(double altitudeMsl, double verticalSpeedFpm, double altitudeAgl, double airspeedKts, bool onGround)
    {
        if (!_executor.IsAvailable) return;

        if (onGround)
        {
            if (_lastOnGround != true)
                ResetFlapState();   // touchdown: flaps up after landing is the After Landing flow's, never the schedule's
            _lastOnGround = true;
            _retractionArmed = true;   // a takeoff from here is watched
            return;
        }
        _lastOnGround = false;
        if (!double.IsNaN(altitudeMsl) && (double.IsNaN(_peakMsl) || altitudeMsl > _peakMsl))
            _peakMsl = altitudeMsl;

        bool climbing   = verticalSpeedFpm >  200;
        bool descending = verticalSpeedFpm < -100;
        if (!climbing) _climbingSinceUtc = null;
        else _climbingSinceUtc ??= _utcNow();

        // nothing reaches the lever until both gates are measured, whatever the setting
        if (AutoFlapsEnabled && ScheduleMeasured)
            CheckFlaps(airspeedKts, verticalSpeedFpm, altitudeAgl, altitudeMsl, climbing, descending);
    }

    // -----------------------------------------------------------------------
    // Flap schedule: extension on approach, retraction after takeoff /
    // go-around, Airbus-SOP go-around one step (IniAirbusFlapSchedule).
    // Flaps handle index 0..4 (0/1/2/3/FULL).
    // -----------------------------------------------------------------------
    private void CheckFlaps(double ias, double vs, double agl, double msl, bool climbing, bool descending)
    {
        if (double.IsNaN(agl) || double.IsNaN(ias)) return;
        if (ias < IniAirbusFlapSchedule.MinActionIasKts) return;   // bogus/cold IAS: never schedule on it

        double flapsRaw = _state.GetValue(IniAirbusKeys.Flaps);
        if (double.IsNaN(flapsRaw)) return;  // handle position unknown: do nothing
        int flaps = (int)Math.Round(flapsRaw);

        // The takeoff (or go-around) retraction is complete once the flaps read up in the air,
        // whoever moved them: only a detected go-around arms it again.
        if (flaps == 0) _retractionArmed = false;

        double f  = _state.GetValue(IniAirbusKeys.FSpeed);
        double s  = _state.GetValue(IniAirbusKeys.SSpeed);
        double gd = _state.GetValue(IniAirbusKeys.GreenDot);

        // Arm the approach context on a real descent below 5000 ft AGL (one-way until
        // go-around or touchdown).
        if (!_extensionArmed && descending && agl < 5000 && msl <= _peakMsl - ApproachArmDescentFt)
            _extensionArmed = true;

        // Track the lowest AGL seen while in the approach context: the go-around
        // detector needs a real climb-out signature a turbulence gust can't fake.
        if (_extensionArmed && agl < _minAglInApproach)
            _minAglInApproach = agl;

        // ---- Go-around: disarm + SOP one-step retraction ----
        if (_extensionArmed)
        {
            // Primary signature: sustained climb AND real height regained above the approach's minimum.
            bool gaPrimary  = vs > GaClimbFpm && agl >= _minAglInApproach + GaAglGainFt;
            // The high safeguard: clears a stuck approach context on an ESTABLISHED climb above 3000 ft AGL.
            // LATCH-CLEAR ONLY: it never commands the SOP step nor arms a retraction.
            bool gaFallback = ClimbEstablished() && agl > 3000;

            if (gaPrimary && IniAirbusFlapSchedule.Decide(IniAirbusFlapSchedule.Phase.GoAround, ias, f, s, gd, flapsRaw) is int step)
            {
                // Dwell-blocked (a balked landing seconds after "Flaps full")? Stay armed and retry next
                // tick: the SOP step must never be silently lost.
                if (!DwellElapsed()) return;
                CommandFlaps(step, IniAirbusFlapSchedule.Sentence(IniAirbusFlapSchedule.Phase.GoAround, step));
                _lastRetractCommand = step;
                Disarm();
                _retractionArmed = true;   // the climb-out after a go-around retracts too
                return;   // one movement per tick
            }
            if (gaPrimary)
            {
                Disarm();
                _lastRetractCommand = 99;   // fresh retraction sequence for the climb-out
                _retractionArmed = true;
            }
            else if (gaFallback)
            {
                Disarm();   // the approach latch only: nothing armed, nothing moved
            }
        }

        // ---- Retraction (climbing or level, NOT in the approach context) ----
        // Only after a takeoff or go-around this manager watched, until the flaps first read up.
        if (_retractionArmed && !_extensionArmed && !descending)
        {
            if (IniAirbusFlapSchedule.Decide(IniAirbusFlapSchedule.Phase.Retraction, ias, f, s, gd, flapsRaw) is int up)
            {
                TryRetract(up, IniAirbusFlapSchedule.Sentence(IniAirbusFlapSchedule.Phase.Retraction, up));
                return;
            }
        }

        // ---- Extension (ARMED approach context, not climbing, below 5000 AGL, VFE-next protected) ----
        if (_extensionArmed && !climbing && agl < 5000)
        {
            // VFE next: none on this aircraft yet (IniAirbusKeys.VfeNextRead), so NaN and the schedule holds
            double vfeNext = _executor.Keys.VfeNextRead is { } vfeKey ? _state.GetValue(vfeKey) : double.NaN;
            double gearRaw = _state.GetValue(IniAirbusKeys.GearLever);
            bool gearDown = !double.IsNaN(gearRaw) && gearRaw > 0.5;   // unknown = NOT down (the gate holds)
            // CONF 3: this aircraft publishes no landing configuration the First Officer can read, so FULL, as the
            // FlyByWire managers take an unread one (IniAirbusStateEvaluator.IsLandingFlaps)
            const bool conf3 = false;

            if (IniAirbusFlapSchedule.Decide(IniAirbusFlapSchedule.Phase.Extension, ias, f, s, gd, flapsRaw, vfeNext, gearDown, conf3)
                is int down)
                TryExtend(down, IniAirbusFlapSchedule.Sentence(IniAirbusFlapSchedule.Phase.Extension, down));
        }
    }

    // Extension is monotonic per approach: if the pilot pulled flaps back after we
    // extended, we do not re-fight them (target must exceed the last auto command).
    private void TryExtend(int target, string announcement)
    {
        if (target <= _lastExtendCommand || !DwellElapsed()) return;
        CommandFlaps(target, announcement);
        _lastExtendCommand = target;
    }

    // Retraction is monotonic per climb-out: if the pilot re-extended after we
    // retracted, we do not re-fight them.
    private void TryRetract(int target, string announcement)
    {
        if (target >= _lastRetractCommand || !DwellElapsed()) return;
        CommandFlaps(target, announcement);
        _lastRetractCommand = target;
        _lastExtendCommand = -1;   // a genuine retraction re-arms a later approach
    }

    // The write is the panel's own, through the executor (IniA330Definition.FoWriteRoute: the calculator FLAPS_SET), read
    // back there. The call is QUEUED (Announce), never interrupting, so a flow's Captain reminder or a phase-monitor call
    // spoken just before it is never cut off.
    private void CommandFlaps(int target, string announcement)
    {
        if (!ScheduleMeasured) return;   // never reached while false (Update), kept so no other path can write
        _ = _executor.Set(IniAirbusKeys.Flaps, target);
        _announcer.Announce(announcement);
        _lastFlapMoveUtc = _utcNow();
    }

    private bool DwellElapsed()
        => (_utcNow() - _lastFlapMoveUtc).TotalSeconds >= FlapDwellSeconds;

    private bool ClimbEstablished()
        => _climbingSinceUtc is DateTime since
           && (_utcNow() - since).TotalSeconds >= GaFallbackClimbSeconds;
}

using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.FirstOfficer.Airbus;
using MSFSBlindAssist.FirstOfficer.Generic;

namespace MSFSBlindAssist.FirstOfficer.IniAirbus;

/// <summary>
/// Reads iniBuilds A330 state from the SimConnect cache for the First Officer. Every field is a key the
/// definition registers (IniAirbusFoTests), or one of the synthetic <c>FO_*</c> fields below, composed
/// from registered keys. An unread field is NaN (indeterminate: no tick, no revert, no guard pass), the
/// contract every First Officer evaluator keeps. Engine N2 arrives through
/// <see cref="IFoStateEvaluator.SetEngineN2"/> (the window's TURB ENG N2 pushes), NaN until its first answer.
/// </summary>
public sealed class IniAirbusStateEvaluator : LVarStateEvaluator
{
    public IniAirbusKeys Keys { get; }

    /// <summary>For reflection-based sweeps that build every LVarStateEvaluator (FoPollSilenceTests);
    /// the profile passes <see cref="IniAirbusKeys.A330"/> itself.</summary>
    public IniAirbusStateEvaluator() : this(IniAirbusKeys.A330) { }

    public IniAirbusStateEvaluator(IniAirbusKeys keys)
    {
        Keys = keys;
        var poll = new List<string>
        {
            // OnRequest keys (never on the continuous batch): the FO's own reads and the altimeter.
            IniAirbusKeys.Eng1Avail, IniAirbusKeys.Eng2Avail, IniAirbusKeys.ApuFlap,
            IniAirbusKeys.GearLeft, IniAirbusKeys.GearRight, IniAirbusKeys.EngineCovers,
            IniAirbusKeys.BaroMb, IniAirbusKeys.BaroMode,
        };
        // a written control's state read elsewhere (recorder ground control's INI_GND_CTL): its steps and lines read it
        poll.AddRange(keys.StateReads.Values);
        // the flap schedule's speeds, only once it may act (IniAirbusFOAutoManager, both its gates): no reads for a schedule
        // that is off
        if (keys.FlapWriteMeasured && keys.FlapSpeedsMeasured)
        {
            poll.AddRange(new[] { IniAirbusKeys.FSpeed, IniAirbusKeys.SSpeed, IniAirbusKeys.GreenDot });
            if (keys.VfeNextRead is { } vfe) poll.Add(vfe);
        }
        _poll = poll.ToArray();
    }

    private readonly string[] _poll;
    public override IReadOnlyList<string> OnRequestPollFields => _poll;

    /// <summary>
    /// Whether the loaded aircraft has the control <paramref name="key"/>: the profile binds it to the definition's
    /// answer from the aircraft's own list of input events (<c>IniAirbusFoProfile.BindDataManager</c>,
    /// <c>IniA330Definition.IsFitted</c>). Until it is bound every control is fitted, as on a list not known yet, so an
    /// evaluator with no window behind it reads as it always did.
    /// </summary>
    public Func<string, bool> Fitted { get; set; } = _ => true;

    /// <summary>True when <paramref name="key"/> is a control not every aircraft has (<see cref="IniAirbusKeys.VariantControls"/>)
    /// and the loaded aircraft is not fitted with it: its lines read without it, and a flow step that writes nothing else
    /// passes without a word. False for every other control, whatever the aircraft lists.</summary>
    public bool NotFitted(string key) => Keys.LeftOut(key, Fitted);

    // ---- synthetic field names ----
    public const string Eng1Running = "FO_ENG1_RUNNING", Eng2Running = "FO_ENG2_RUNNING";
    /// <summary>Engine n STARTED: running (its AVAIL) and settled — the engine-start waits read these.</summary>
    public const string Eng1Started = "FO_ENG1_STARTED", Eng2Started = "FO_ENG2_STARTED";
    public const string EnginesOff = "FO_ENGINES_OFF";
    /// <summary>1 unless the engine covers definitely read on (an unread cover is not "on": covers only make a start slow,
    /// so this is no cut guard under FO-25); 0 with a cover read on.</summary>
    public const string EngineCoversOff = "FO_ENGINE_COVERS_OFF";
    public const string MastersOff = "FO_MASTERS_OFF";
    public const string ApuOrExtPower = "FO_APU_OR_EXT_POWER";
    public const string ExtPowerAvailable = "FO_EXT_POWER_AVAILABLE";
    public const string ExtPowerOn = "FO_EXT_POWER_ON";
    public const string ExtPowerOff = "FO_EXT_POWER_OFF";
    public const string BatteriesOn = "FO_BATTERIES_ON", BatteriesOff = "FO_BATTERIES_OFF";
    public const string FuelPumpsOn = "FO_FUEL_PUMPS_ON", FuelPumpsOff = "FO_FUEL_PUMPS_OFF";
    public const string PacksOn = "FO_PACKS_ON";
    public const string HotAirOn = "FO_HOT_AIR_ON";
    public const string IrsNav = "FO_IRS_NAV", IrsOff = "FO_IRS_OFF";
    public const string WxrOnAuto = "FO_WXR_ON_AUTO", WxrPwsOff = "FO_WXR_PWS_OFF";
    public const string SignsOn = "FO_SIGNS_ON";
    public const string SeatBeltsOn = "FO_SEAT_BELTS_ON", SeatBeltsOff = "FO_SEAT_BELTS_OFF";
    public const string TaxiMemoOk = "FO_TAXI_MEMO_OK";
    public const string LdgFlapsSet = "FO_LDG_FLAPS_SET";
    public const string LdgMemoOk = "FO_LDG_MEMO_OK";
    public const string GearUp = IniAirbusGearConfirmation.UpField, GearDown = IniAirbusGearConfirmation.DownField;
    public const string AntiIceOff = "FO_ANTI_ICE_OFF";
    public const string LsOn = "FO_LS_ON", LsOff = "FO_LS_OFF";
    public const string FdsOn = "FO_FDS_ON";
    public const string WipersOff = "FO_WIPERS_OFF";
    public const string AutobrakeMax = "FO_AUTOBRAKE_MAX";
    /// <summary>"Dome light: BRIGHT": the dome on (CTL TOGGLE) and DOME LTS at Bright.</summary>
    public const string DomeBright = "FO_DOME_BRIGHT";
    /// <summary>1 while the system display shows the ENG, APU, DOOR or STS page: INI_ECAM_ACTIVE_PAGE at the number the map's
    /// key selects (STS: its measured 14, 2026-11-30), the press's own read-back (<see cref="EcamPageShowsField"/>).</summary>
    public const string EcamEngShows = "FO_ECAM_ENG_SHOWS", EcamApuShows = "FO_ECAM_APU_SHOWS", EcamDoorShows = "FO_ECAM_DOOR_SHOWS",
        EcamStsShows = "FO_ECAM_STS_SHOWS";

    /// <summary>The field that reads whether <paramref name="page"/> (ENG, APU, DOOR, STS) shows.</summary>
    public static string EcamPageShowsField(string page) => page switch
    {
        "ENG" => EcamEngShows, "APU" => EcamApuShows, "DOOR" => EcamDoorShows, "STS" => EcamStsShows,
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, "no page number the map names or was measured"),
    };

    /// <summary>Engine <paramref name="n"/>'s running field (1-2).</summary>
    public static string RunningField(int n) => n switch
    {
        1 => Eng1Running, 2 => Eng2Running,
        _ => throw new ArgumentOutOfRangeException(nameof(n)),
    };

    /// <summary>Engine <paramref name="n"/>'s started (running and settled) field (1-2).</summary>
    public static string StartedField(int n) => n switch
    {
        1 => Eng1Started, 2 => Eng2Started,
        _ => throw new ArgumentOutOfRangeException(nameof(n)),
    };

    /// <summary>Engine <paramref name="n"/> (1-2) N2, NaN while unread.</summary>
    public double EngineN2(int n) => n switch { 1 => Eng1N2, 2 => Eng2N2, _ => double.NaN };

    private double EngineAvail(int n) => GetValue(Keys.EngineAvail[n - 1]);

    /// <summary>Engine idle N2 floor used ONLY when the aircraft's own AVAIL L:var is unread. The A330's
    /// ready_for_takeoff panel state shows idle N2 48.5 %, so 45 %. The stock N2 is used, never
    /// ini_engineN_n2.</summary>
    internal const double RunningN2Fallback = 45;

    /// <summary>N2 below which an engine counts as stopped (the guards).</summary>
    internal const double StoppedN2Below = 10;

    /// <summary>Running: the aircraft's ENGINE_n_AVAIL reads 1 (the E/WD's green AVAIL). With it
    /// unread, N2 at or above <see cref="RunningN2Fallback"/>. NaN when neither is known.</summary>
    internal static double RunningFrom(double avail, double n2)
    {
        if (!double.IsNaN(avail) && avail > 0.5) return 1;
        if (double.IsNaN(avail))
            return double.IsNaN(n2) ? double.NaN : n2 >= RunningN2Fallback ? 1 : 0;
        return 0;
    }

    /// <summary>Both engines stopped: both N2 READ and below <see cref="StoppedN2Below"/>, and neither
    /// AVAIL reading 1. An unread N2 is NaN: the stock N2 is the robust reading, the AVAIL only adds (a
    /// known-running engine is never hidden by an unread one: an AVAIL lit is 0 at once).</summary>
    internal static double EnginesOffFrom(double n2a, double n2b, double avail1, double avail2)
    {
        if (avail1 > 0.5 || avail2 > 0.5) return 0;
        bool unknown = false;
        foreach (double v in new[] { n2a, n2b })
        {
            if (double.IsNaN(v)) { unknown = true; continue; }
            if (v >= StoppedN2Below) return 0;
        }
        return unknown ? double.NaN : 1;
    }

    // ---- STARTED: running and settled (the engine-start waits) ----

    /// <summary>How long an engine must read running, with N2 steady, before the next one is started.</summary>
    public static readonly TimeSpan StartedHold = TimeSpan.FromSeconds(3);

    /// <summary>N2 change (% per second) over the hold below which the engine is no longer accelerating.</summary>
    public const double StartedMaxRatePctPerSec = 0.3;

    /// <summary>The clock the started test reads (tests replace it).</summary>
    internal Func<DateTime> Clock { get; set; } = () => DateTime.UtcNow;

    private readonly List<(DateTime At, double Running, double N2)>[] _history = { new(), new() };
    private readonly object _historyLock = new();

    /// <summary>
    /// Started from an engine's observed samples (oldest first, ending now): a stable-running rule
    /// over the aircraft's own AVAIL. NaN when there are no samples or the
    /// newest is unread; 1 when every sample in the last <see cref="StartedHold"/> — and one at or before
    /// its start, so the hold is really covered — reads running, and, where N2 is read at both ends, N2
    /// moved less than <see cref="StartedMaxRatePctPerSec"/> a second across it (the next engine never
    /// starts while this one is still accelerating); else 0.
    /// </summary>
    internal static double StartedFrom(IReadOnlyList<(DateTime At, double Running, double N2)> samples, DateTime now)
    {
        if (samples.Count == 0 || double.IsNaN(samples[^1].Running)) return double.NaN;
        var last = samples[^1];
        if (last.Running < 0.5) return 0;
        DateTime from = now - StartedHold;
        int anchor = -1;
        for (int i = samples.Count - 1; i >= 0; i--)
        {
            if (!(samples[i].Running > 0.5)) return 0;
            if (samples[i].At <= from) { anchor = i; break; }
        }
        if (anchor < 0) return 0;   // not yet held for the whole window
        double a = samples[anchor].N2, b = last.N2;
        if (double.IsNaN(a) || double.IsNaN(b)) return 1;   // AVAIL held; no N2 to judge the settle by
        double dt = (last.At - samples[anchor].At).TotalSeconds;
        if (dt <= 0) return 0;
        return Math.Abs(b - a) / dt < StartedMaxRatePctPerSec ? 1 : 0;
    }

    private double Started(int n)
    {
        double running = RunningFrom(EngineAvail(n), EngineN2(n));
        DateTime now = Clock();
        lock (_historyLock)
        {
            var h = _history[n - 1];
            if (double.IsNaN(running)) { h.Clear(); return double.NaN; }
            if (h.Count > 0 && h[^1].At == now) h[^1] = (now, running, EngineN2(n));
            else h.Add((now, running, EngineN2(n)));
            // keep a little more than the hold; never an anchor older than twice the hold
            DateTime cut = now - StartedHold - StartedHold;
            while (h.Count > 0 && h[0].At < cut) h.RemoveAt(0);
            return StartedFrom(h.ToArray(), now);
        }
    }

    /// <summary>1 when every key reads <paramref name="value"/>, 0 when any reads otherwise, NaN when any
    /// is unread and none reads otherwise.</summary>
    private double All(IEnumerable<string> keys, Func<double, bool> test)
    {
        bool anyNaN = false, any = false;
        foreach (var k in keys)
        {
            any = true;
            double v = GetValue(k);
            if (double.IsNaN(v)) { anyNaN = true; continue; }
            if (!test(v)) return 0;
        }
        return !any || anyNaN ? double.NaN : 1;
    }

    /// <summary>Flap handle (FLAPS HANDLE INDEX, 0 Up .. 4 Full) at a takeoff position, 1-3.</summary>
    internal static bool IsTakeoffFlaps(double lever) => lever is >= 0.5 and <= 3.5;

    /// <summary>The SimBrief plan's take-off flaps (1..3) as the flap lever's index (the same numbering), or -1 when no plan
    /// is loaded or its setting is out of range: the Fenix's and the A32NX's evaluators' twin. Each index is a measured
    /// detent (2026-11-30, plan 06 Task 4).</summary>
    public int TakeoffFlapsLeverIndex()
    {
        int f = GetTakeoffFlaps();
        return f is >= 1 and <= 3 ? f : -1;
    }

    /// <summary>The flaps line of the landing memo: FULL (index 4). CONF 3 landings: the iniBuilds
    /// aircraft publish no CONF 3 selection the First Officer can read, so a CONF 3 approach leaves this
    /// line for the pilot's tick.</summary>
    internal static bool IsLandingFlaps(double lever) => Math.Abs(lever - 4) < 0.5;

    protected override bool TryGetSyntheticValue(string field, out double value)
    {
        var k = Keys;
        // a read that cannot show the switch (its own input event: the last value written, whether the switch moved or
        // not) is unread, never the switch's state: nothing is "Already set" and no line is ticked from it
        if (k.EchoReads.Contains(field))
        {
            value = double.NaN;
            return true;
        }
        // a control whose map read is no read of the switch, read where the aircraft keeps its state (StateReads: recorder
        // ground control on INI_GND_CTL, measured 2026-11-30): "Already set" and a line's tick come from that state
        if (k.StateReads.TryGetValue(field, out var state))
        {
            value = GetValue(state);
            return true;
        }
        switch (field)
        {
            case Eng1Running: value = RunningFrom(EngineAvail(1), EngineN2(1)); return true;
            case Eng2Running: value = RunningFrom(EngineAvail(2), EngineN2(2)); return true;
            case Eng1Started: value = Started(1); return true;
            case Eng2Started: value = Started(2); return true;
            case EnginesOff: value = EnginesOffFrom(EngineN2(1), EngineN2(2), EngineAvail(1), EngineAvail(2)); return true;
            case EngineCoversOff: value = GetValue(IniAirbusKeys.EngineCovers) > 0.5 ? 0 : 1; return true;
            case MastersOff: value = All(k.EngineMasters, v => v < 0.5); return true;
            case ExtPowerAvailable:
            {
                double lamp = GetValue(k.ExtPowerAvailLamp);
                value = double.IsNaN(lamp) ? double.NaN : lamp > 0.5 ? 1 : 0;
                return true;
            }
            case ExtPowerOn: value = AnyOn(k.ExtPower); return true;
            case ExtPowerOff: value = All(k.ExtPower, v => v < 0.5); return true;
            case ApuOrExtPower: value = AnyLit(GetValue(k.ApuAvailLamp), AnyOn(k.ExtPower)); return true;
            case BatteriesOn: value = All(k.Batteries, v => v > 0.5); return true;
            case BatteriesOff: value = All(k.Batteries, v => v < 0.5); return true;
            case FuelPumpsOn: value = AllPumps(on: true); return true;
            case FuelPumpsOff: value = AllPumps(on: false); return true;
            case PacksOn: value = All(k.Packs, v => v > 0.5); return true;
            case HotAirOn: value = All(k.HotAir, v => v > 0.5); return true;
            case IrsNav: value = All(k.IrsModeReads, v => Math.Abs(v - 1) < 0.5); return true;
            case IrsOff: value = All(k.IrsModeReads, v => v < 0.5); return true;
            case WxrOnAuto:
                value = Both(GetValue(k.WxSystem), GetValue(k.Pws), (sys, pws) => Math.Abs(sys - 1) > 0.5 && Math.Abs(pws - IniAirbusKeys.PwsAuto) < 0.5);
                return true;
            case WxrPwsOff:
                value = Both(GetValue(k.WxSystem), GetValue(k.Pws), (sys, pws) => Math.Abs(sys - 1) < 0.5 && Math.Abs(pws - IniAirbusKeys.PwsOff) < 0.5);
                return true;
            case SeatBeltsOn:
            {
                double b = GetValue(k.SeatBelts);
                value = double.IsNaN(b) ? double.NaN : b > 0.5 ? 1 : 0;
                return true;
            }
            case SeatBeltsOff:
            {
                double b = GetValue(k.SeatBelts);
                value = double.IsNaN(b) ? double.NaN : b < 0.5 ? 1 : 0;
                return true;
            }
            case SignsOn:
                // the memo's SIGNS line: seat belts ON and no smoking ON or AUTO (0 On / 1 Auto / 2 Off)
                value = Both(GetValue(SeatBeltsOn), GetValue(k.NoSmoking), (belts, smoking) => belts > 0.5 && smoking < 1.5);
                return true;
            case TaxiMemoOk:
                // read-only check of the takeoff memo the Captain set: spoilers armed, takeoff flaps, signs on
                value = TaxiMemoFrom(GetValue(IniAirbusKeys.SpoilersArmed), GetValue(IniAirbusKeys.Flaps), GetValue(SignsOn));
                return true;
            case LdgFlapsSet:
            {
                double f = GetValue(IniAirbusKeys.Flaps);
                value = double.IsNaN(f) ? double.NaN : IsLandingFlaps(f) ? 1 : 0;
                return true;
            }
            case LdgMemoOk:
                value = Both(GetValue(SeatBeltsOn), GetValue(LdgFlapsSet), (belts, flaps) => belts > 0.5 && flaps > 0.5);
                return true;
            case GearUp: value = Gear(up: true); return true;
            case GearDown: value = Gear(up: false); return true;
            case AntiIceOff: value = All(k.EngAntiIce.Append(k.WingAntiIce), v => v < 0.5); return true;
            case LsOn: value = All(new[] { k.CaptLs, k.FoLs }, v => v > 0.5); return true;
            case LsOff: value = All(new[] { k.CaptLs, k.FoLs }, v => v < 0.5); return true;
            case FdsOn: value = All(new[] { k.CaptFd, k.FoFd }, v => v > 0.5); return true;
            case WipersOff: value = All(k.Wipers, v => v < 0.5); return true;
            case DomeBright: value = DomeBrightFrom(GetValue(k.Dome), GetValue(k.DomeLts)); return true;
            case EcamEngShows: value = EcamPageShows("ENG"); return true;
            case EcamApuShows: value = EcamPageShows("APU"); return true;
            case EcamDoorShows: value = EcamPageShows("DOOR"); return true;
            case EcamStsShows: value = EcamPageShows("STS"); return true;
            case AutobrakeMax:
            {
                double a = GetValue(IniAirbusKeys.Autobrake);
                value = double.IsNaN(a) ? double.NaN : Math.Abs(a - IniAirbusKeys.AutobrakeMax) < 0.5 ? 1 : 0;
                return true;
            }
        }
        value = double.NaN;
        return false;
    }

    /// <summary>
    /// Whether the raw read of a control in <see cref="IniAirbusKeys.EchoReads"/> already shows <paramref name="value"/>.
    /// That read is the last value written (its own input event), never the switch's state, so this says only that the
    /// panel, which plans from it, would send nothing for a write of that value: the step then leaves the control to the
    /// Captain to check. Never a reading of the switch: <see cref="LVarStateEvaluator.GetValue"/> reads these as unread.
    /// </summary>
    public bool EchoShows(string key, double value) =>
        Keys.EchoReads.Contains(key) && Sc?.GetCachedVariableValue(key) is double v && double.IsFinite(v) && Math.Abs(v - value) < 0.01;

    /// <summary>The page each ECAM key of the generated map selects, by key (only the keys that name one).</summary>
    private static readonly Lazy<IReadOnlyDictionary<string, int>> MapEcamPages = new(() =>
        A330ControlMap.Embedded.Controls
            .Where(c => !string.IsNullOrEmpty(c.Key))
            .GroupBy(c => c.Key, StringComparer.Ordinal)
            .Select(g => (g.Key, Page: IniA330Definition.EcamPageSelectedBy(g.First())))
            .Where(x => x.Page != null)
            .ToDictionary(x => x.Key, x => x.Page!.Value, StringComparer.Ordinal));

    /// <summary>1 while INI_ECAM_ACTIVE_PAGE reads the number the map's key for <paramref name="page"/> selects (where the
    /// map names none, the page measured for it: <see cref="IniAirbusKeys.MeasuredEcamPage"/>), 0 on any other page, NaN
    /// while it is unread or the page has no number.</summary>
    private double EcamPageShows(string page)
    {
        if (!MapEcamPages.Value.TryGetValue(Keys.EcamKey(page), out int number))
        {
            if (IniAirbusKeys.MeasuredEcamPage(page) is not int measured) return double.NaN;
            number = measured;
        }
        double shows = GetValue(Keys.EcamPageRead);
        return double.IsNaN(shows) ? double.NaN : Math.Abs(shows - number) < 0.5 ? 1 : 0;
    }

    /// <summary>"Dome light: BRIGHT": 0 as soon as either switch reads otherwise, NaN while either is unread, else 1.</summary>
    internal static double DomeBrightFrom(double dome, double domeLts)
    {
        bool domeOn = Math.Abs(dome - IniAirbusKeys.DomeOn) < 0.5, bright = Math.Abs(domeLts - IniAirbusKeys.DomeLtsBright) < 0.5;
        if ((!double.IsNaN(dome) && !domeOn) || (!double.IsNaN(domeLts) && !bright)) return 0;
        return double.IsNaN(dome) || double.IsNaN(domeLts) ? double.NaN : 1;
    }

    /// <summary>The Taxi memo check: NaN when any input is unread, else 1 only when all three hold.</summary>
    internal static double TaxiMemoFrom(double spoilersArmed, double flaps, double signsOn) =>
        double.IsNaN(spoilersArmed) || double.IsNaN(flaps) || double.IsNaN(signsOn)
            ? double.NaN
            : spoilersArmed > 0.5 && IsTakeoffFlaps(flaps) && signsOn > 0.5 ? 1 : 0;

    private double AnyOn(IEnumerable<string> keys)
    {
        bool anyNaN = false;
        foreach (var key in keys)
        {
            double v = GetValue(key);
            if (v > 0.5) return 1;
            if (double.IsNaN(v)) anyNaN = true;
        }
        return anyNaN ? double.NaN : 0;
    }

    /// <summary>Every pump at its ON (or OFF) value: 0 as soon as one reads otherwise, NaN while one is unread. The
    /// centre pumps always read unread (<see cref="IniAirbusKeys.EchoReads"/>), so where the aircraft has them ALL ON and
    /// ALL OFF are never 1. A pump the loaded aircraft is not fitted with (<see cref="NotFitted"/>: the centre pumps,
    /// where its complete list of input events has neither) is left out, so there the six wing pumps alone decide.</summary>
    private double AllPumps(bool on)
    {
        bool anyNaN = false;
        foreach (var (key, onV, offV) in Keys.FuelPumps)
        {
            if (NotFitted(key)) continue;
            double v = GetValue(key);
            if (double.IsNaN(v)) { anyNaN = true; continue; }
            if (Math.Abs(v - (on ? onV : offV)) >= 0.5) return 0;
        }
        return anyNaN ? double.NaN : 1;
    }

    private double Gear(bool up) =>
        up ? IniAirbusGearConfirmation.UpValue(GetValue) : IniAirbusGearConfirmation.DownValue(GetValue);

    // ---- read-back live values ----

    /// <summary>Total fuel in the aircraft's unit (INI_IS_METRIC 1 = kilograms); null when unknown.</summary>
    public string? FuelText()
    {
        double lb = GetValue(IniAirbusKeys.FuelTotalLb), metric = GetValue(IniAirbusKeys.WeightMetric);
        if (double.IsNaN(lb) || double.IsNaN(metric)) return null;
        return AirbusReadbackFormat.FuelQuantity(lb / 2.20462262, pounds: metric < 0.5);
    }

    /// <summary>The After Start "Anti-ice: SET" read-back in the A320-family words; null while any is
    /// unread.</summary>
    public string? AntiIceText() =>
        AirbusReadbackFormat.AntiIce(GetValue(Keys.EngAntiIce[0]), GetValue(Keys.EngAntiIce[1]), GetValue(Keys.WingAntiIce));

    /// <summary>The generated map's positions of each control, by key (the labels its panel row says).</summary>
    private static readonly Lazy<IReadOnlyDictionary<string, A330ControlMap.Position[]>> MapPositions = new(() =>
        A330ControlMap.Embedded.Controls
            .Where(c => !string.IsNullOrEmpty(c.Key) && c.Positions is { Count: > 0 })
            .GroupBy(c => c.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().Positions!.ToArray(), StringComparer.Ordinal));

    /// <summary>The position the generated control <paramref name="key"/> reads, in the panel's own words: the map's label
    /// for it (a cockpit word, as the aircraft writes it; the panel row's ValueDescriptions are the same labels). Null
    /// while unread, or when the read is no position of the map's.</summary>
    public string? PositionName(string key)
    {
        double v = GetValue(key);
        if (double.IsNaN(v) || !MapPositions.Value.TryGetValue(key, out var positions)) return null;
        return positions.FirstOrDefault(p => Math.Abs(p.Value - v) < 0.5)?.Label;
    }

    /// <summary>The autobrake level in words ("off", "low", "medium", "max"); null when unread.</summary>
    public string? AutobrakeText()
    {
        double raw = GetValue(IniAirbusKeys.Autobrake);
        return double.IsNaN(raw) ? null : AirbusReadbackFormat.Autobrake(raw);
    }

    /// <summary>Captain's altimeter: "standard" from the cockpit's own baro mode (2/3 = STD, the
    /// convention the B key reads), else the QNH in the unit the captain's EFIS shows (hectopascals
    /// while the unit is unread). Null when unknown.</summary>
    public string? BaroText()
    {
        double mode = GetValue(IniAirbusKeys.BaroMode), mb = GetValue(IniAirbusKeys.BaroMb);
        if (double.IsNaN(mode)) return null;
        if (IniA330Definition.IsStdMode(mode)) return "standard";
        if (double.IsNaN(mb) || mb <= 0) return null;
        bool inHg = GetValue(Keys.CaptBaroUnit) is var u && !double.IsNaN(u) && u < 0.5;
        return AirbusReadbackFormat.Baro(0, inHg ? mb / 33.8639 : mb, inHg);
    }
}

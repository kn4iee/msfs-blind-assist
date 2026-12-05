// Plan 04 owns this file: the panels (the generated controls and the definition's own).

using System.Globalization;
using MSFSBlindAssist.Accessibility;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.SimConnect;
using MSFSBlindAssist.Utils.Logging;

namespace MSFSBlindAssist.Aircraft;

public partial class IniA330Definition
{
    private readonly List<(string panel, string key)> _mapDisplayRows = new();
    private readonly Dictionary<string, A330ControlMap.Control> _controlsByKey = new();

    /// <summary>A selector that reads a variable an earlier selector reads (the captain's and the first officer's keys of
    /// one shared variable): its key to that first row's key.</summary>
    private readonly Dictionary<string, string> _sharedReadFirst = new(StringComparer.Ordinal);

    /// <summary>The first rows of the shared variables: said by this definition, like a key's state row.</summary>
    private readonly HashSet<string> _sharedReadFirsts = new(StringComparer.Ordinal);

    internal static readonly (string section, string panel, string key)[] OwnPlacedControls =
    {
        ("Pedestal", "Flaps and Speedbrake", A330SharedKeys.Flaps), ("Pedestal", "Flaps and Speedbrake", "A330_SPDBRK"),
        ("Pedestal", "Flaps and Speedbrake", "A330_SPLR_ARM"), ("Pedestal", "Parking Brake", "A330_PARKBRK"),
        ("Main Instrument Panel", "Landing Gear", A330SharedKeys.Gear), ("Main Instrument Panel", "Brakes", A330SharedKeys.Autobrake),
        // typed fields MainForm's generic path drives with the stock events, first in their panels as the A32NX's RMP has
        // them (the aircraft follows K:COM_STBY_RADIO_SET_HZ, COM2_STBY_RADIO_SET_HZ, COMn_RADIO_SWAP and XPNDR_SET,
        // measured 2026-11-28; COM 3, the data radio, moved on none, so it has no field)
        ("Pedestal", "Captain Radio Panel", "COM_STANDBY_FREQUENCY_SET:1"), ("Pedestal", "Captain Radio Panel", "COM_ACTIVE_FREQUENCY_SET:1"),
        ("Pedestal", "First Officer Radio Panel", "COM_STANDBY_FREQUENCY_SET:2"), ("Pedestal", "First Officer Radio Panel", "COM_ACTIVE_FREQUENCY_SET:2"),
        ("Pedestal", "Transponder and TCAS", "TRANSPONDER_CODE_SET"),
        // the pitch trim, typed in degrees as the Fenix's Flight Controls panel has it beside its rudder trim (plan 13)
        ("Pedestal", "Flight Controls", A330PitchTrim.SetKey),
    };

    internal static readonly (string panel, string key)[] OwnPlacedDisplays =
    {
        ("Flaps and Speedbrake", A330SharedKeys.SlatAngle), ("Flaps and Speedbrake", A330SharedKeys.FlapAngle),
        ("Flaps and Speedbrake", A330SharedKeys.Trim), ("Landing Gear", "A330_GEAR_POS"),
        ("Captain Radio Panel", "A330_COM1_ACTIVE"), ("Captain Radio Panel", "A330_COM1_STANDBY"),
        ("First Officer Radio Panel", "A330_COM2_ACTIVE"), ("First Officer Radio Panel", "A330_COM2_STANDBY"),
        ("Transponder and TCAS", "A330_XPDR_CODE"),
    };

    /// <summary>A COM frequency from the aircraft's own rows, which hold kHz (124850 is 124.850 MHz), in MHz with a
    /// point on any PC ([CORE-21]).</summary>
    internal static string FormatFrequency(double kHz) => (kHz / 1000.0).ToString("0.000", CultureInfo.InvariantCulture);

    /// <summary>The squawk from TRANSPONDER CODE:1 read in BCO16 (each hex digit a squawk digit, 0x2000 = 2000), as the
    /// A32NX decodes it.</summary>
    internal static string FormatSquawk(double bco16)
    {
        int n = (int)Math.Round(bco16);
        int code = ((n >> 12) & 0xF) * 1000 + ((n >> 8) & 0xF) * 100 + ((n >> 4) & 0xF) * 10 + (n & 0xF);
        return code.ToString("D4", CultureInfo.InvariantCulture);
    }

    /// <summary>The A330's flap lever (FS flight model: 4 handle positions after UP; 1+F is automatic).</summary>
    // Also used by Readouts (plan 10).
    internal static readonly string[] FlapDetents = { "Flaps up", "Flaps 1", "Flaps 2", "Flaps 3", "Flaps full" };

    /// <summary>What INI_AUTOBRAKE_LEVEL reads for each autobrake setting (0 off, 1 LO, 2 MED, 3 MAX).
    /// The panel combo writes the raw value back to <c>SetAutobrake</c>. The words are the cockpit's, which the
    /// A32NX says too (its A32NX_AUTOBRAKES_ARMED_MODE row: LO, MED, MAX); the A330 has no DIS word, so its rest
    /// position stays "Off".</summary>
    internal static readonly Dictionary<double, string> AutobrakeLevels = new() { [0] = "Off", [1] = "LO", [2] = "MED", [3] = "MAX" };

    /// <summary>A flap lever reading that is one of its detents (the handle index is whole).</summary>
    internal static bool IsFlapDetent(double v) =>
        !double.IsNaN(v) && Math.Abs(v - Math.Round(v)) < 0.01 && Math.Round(v) >= 0 && Math.Round(v) < FlapDetents.Length;

    /// <summary>A speedbrake lever at one of the positions its combo names (retracted, half, full), never
    /// between them where it is travelling ([VAR-6]).</summary>
    internal static bool IsSpeedbrakeAtRest(double v) =>
        !double.IsNaN(v) && (Math.Abs(v) < 0.02 || Math.Abs(v - 0.5) < 0.02 || Math.Abs(v - 1) < 0.02);

    internal static string? AutobrakeEvent(int level) => level switch
    {
        1 => "AIRLINER_AUTOBRK_LO", 2 => "AIRLINER_AUTOBRK_MED", 3 => "AIRLINER_AUTOBRK_HI", _ => null,
    };

    /// <summary>Measured: pressing a level button (by value) arms it; Off = press the ACTIVE level again.
    /// The level buttons are input events, so no MobiFlight is needed.</summary>
    private static void SetAutobrake(SimConnectManager sim, int level, double? current)
    {
        if (AutobrakeEvent(level) is { } a) { PressByValue(sim, a); return; }
        if (current is double c && AutobrakeEvent((int)Math.Round(c)) is { } b) PressByValue(sim, b);
    }

    /// <summary>The parking brake lever's input for set / released: 0 = set (measured: input 0 with
    /// the brake set, INI status 1).</summary>
    internal static double ParkingBrakeInput(bool set) => set ? 0 : 1;

    /// <summary>Where the parking brake's state is read (A330_PARKBRK: 1 = set): iniBuilds' own
    /// INI_PARKING_BRAKE_STATUS.</summary>
    internal static readonly (string name, string units, SimVarType type) ParkingBrakeRead =
        ("INI_PARKING_BRAKE_STATUS", "number", SimVarType.LVar);

    private int _lastFlapIndex = -1;
    private int _lastSpoilerBand = -1;   // the speedbrake lever's 10 % band last seen; -1 until the first (silent) reading

    /// <summary>How long after a pilot's own lever pick the travel stays quiet if the lever never reaches the picked
    /// band: twice the read-back delay, the same window a key's own-press echo holds ([CORE-9]'s time-only match is
    /// consumed by the first delivery, so the rest of a sweep through several bands would speak).</summary>
    internal const int SpeedbrakePickQuietMs = 2 * ReadBackDelayMs;

    /// <summary>The pilot's own lever pick in flight: its band and when the quiet ends. Null: none.</summary>
    private (int band, long until)? _speedbrakePick;

    private static int BandOf(double v) => (int)Math.Round(Math.Max(0.0, Math.Min(1.0, v)) * 10.0);

    internal static string FormatTrim(double deg) =>
        Math.Abs(deg) < 0.05 ? "0.0" : $"{Math.Abs(deg).ToString("0.0", CultureInfo.InvariantCulture)} {(deg > 0 ? "up" : "down")}";

    /// <summary>The shared trim call-out speaks the degrees the cockpit shows: the simulator's <c>ELEVATOR TRIM
    /// POSITION</c> it is fed is 0.4 of them (<see cref="A330PitchTrim"/>, measured 2026-12-01), and it said "1.6 up"
    /// beside a cockpit showing 4.0 UP.</summary>
    protected override double ElevatorTrimDegrees(double value) => A330PitchTrim.ToCockpit(value);

    /// <summary>The rudder trim read-out (A330_RUD_TRIM_POS, the aircraft's RUDDER_TRIM_ACTUAL_ANGLE in degrees, negative
    /// nose left: measured 2026-11-29), in the A32NX's words ("Neutral", "Left 0.6 degrees"), with a point on any PC
    /// ([CORE-21]).</summary>
    internal static string FormatRudderTrim(double deg) =>
        Math.Abs(deg) < 0.1 ? "Neutral"
            : FormattableString.Invariant($"{(deg < 0 ? "Left" : "Right")} {Math.Abs(deg):0.0} degrees");

    /// <summary>The standby altimeter's setting read-out (A330_ISIS_BARO, <c>KOHLSMAN SETTING MB:3</c> in hPa), in both
    /// units as the instrument draws them ("1021 hPa, 30.15 inHg"), with a point on any PC ([CORE-21]).</summary>
    internal static string FormatStandbyBaro(double hPa) =>
        FormattableString.Invariant($"{hPa:0} hPa, {hPa / HPaPerInHg:0.00} inHg");

    private const double HPaPerInHg = 33.8638866667;

    partial void AddPanelVariables(Dictionary<string, SimVarDefinition> vars)
    {
        // ---------------- Flight controls (the definition's own) ----------------
        Add(vars, A330SharedKeys.Flaps, new SimVarDefinition
        {
            Name = "FLAPS HANDLE INDEX", DisplayName = "Flaps", Type = SimVarType.SimVar, Units = "number",
            UpdateFrequency = UpdateFrequency.Continuous, IsAnnounced = true,
            ValueDescriptions = Enumerable.Range(0, FlapDetents.Length).ToDictionary(i => (double)i, i => FlapDetents[i]),
        });
        _silentKeys.Add(A330SharedKeys.Flaps);   // detent call-outs come from ProcessSimVarUpdate
        Add(vars, "A330_SPDBRK", new SimVarDefinition
        {
            // the aircraft's own lever, 0 to 1 (measured 2026-11-28: K:SPOILERS_SET moves the lever and this follows it,
            // while the stock SPOILERS HANDLE POSITION stays 0 at every position)
            Name = "INI_SPOILERS_HANDLE_POSITION", DisplayName = "Speedbrake lever", Type = SimVarType.LVar, Units = "number",
            UpdateFrequency = UpdateFrequency.Continuous, IsAnnounced = true,
            ValueDescriptions = new Dictionary<double, string> { [0] = "Retracted", [0.5] = "Half", [1] = "Full" },
            ValueToDescriptionKey = v => v < 0.25 ? 0 : v < 0.75 ? 0.5 : 1,
            // said by ProcessPanelUpdate in the A32NX's 10 % bands, so it has its Ctrl+M row (MainForm's mute wrap covers it)
        });
        // the aircraft's own (measured 2026-11-28: K:SPOILERS_ARM_ON set it to 1 while the stock SPOILERS ARMED stayed 0)
        Watched(vars, "A330_SPLR_ARM", "INI_SPOILERS_ARMED", "Ground spoilers", new() { [0] = "Disarmed", [1] = "Armed" });
        Watched(vars, A330SharedKeys.Gear, "INI_GEAR_HANDLE_STATUS", "Landing gear lever", new() { [0] = "Up", [1] = "Down" });
        Watched(vars, "A330_PARKBRK", ParkingBrakeRead.name, "Parking brake", new() { [0] = "Off", [1] = "On" },   // the A32NX's "Parking Brake: On" (A32NX_PARK_BRAKE_LEVER_POS), the Fenix's too
            units: ParkingBrakeRead.units, type: ParkingBrakeRead.type);
        Watched(vars, A330SharedKeys.Autobrake, "INI_AUTOBRAKE_LEVEL", "Autobrake", new(AutobrakeLevels));

        // ---------------- COM tuning and the squawk (typed fields; MainForm's generic path sends the stock events) ----------------
        // Named as the A32NX's: MainForm keys the COM fields on "COM_", "FREQUENCY_SET" and ":n", the squawk on its key.
        foreach (int n in new[] { 1, 2 })
        {
            Add(vars, $"COM_STANDBY_FREQUENCY_SET:{n}", new SimVarDefinition
            {
                Name = $"COM STANDBY FREQUENCY:{n}", DisplayName = $"COM {n} Standby Frequency", Type = SimVarType.SimVar,
                Units = "kHz", UpdateFrequency = UpdateFrequency.OnRequest,
            });
            Add(vars, $"COM_ACTIVE_FREQUENCY_SET:{n}", new SimVarDefinition
            {
                Name = $"COM ACTIVE FREQUENCY:{n}", DisplayName = $"COM {n} Active Frequency", Type = SimVarType.SimVar,
                Units = "kHz", UpdateFrequency = UpdateFrequency.OnRequest,
            });
            // the aircraft's own radios, in kHz; shown, not spoken: a typed field is confirmed by MainForm's own sentence
            Silent(vars, $"A330_COM{n}_ACTIVE", $"INI_COM{n}_FREQUENCY", $"COM {n} active");
            Silent(vars, $"A330_COM{n}_STANDBY", $"INI_COM{n}_STBY_FREQUENCY", $"COM {n} standby");
        }
        Add(vars, "TRANSPONDER_CODE_SET", new SimVarDefinition
        {
            Name = "XPNDR_SET", DisplayName = "Squawk", Type = SimVarType.Event, UpdateFrequency = UpdateFrequency.OnRequest,
        });
        Silent(vars, "A330_XPDR_CODE", "TRANSPONDER CODE:1", "Squawk code", "BCO16", SimVarType.SimVar);

        // ---------------- Pitch trim (a typed field, set by HandlePanelSet, read back from ELEVATOR TRIM POSITION) ----------------
        Add(vars, A330PitchTrim.SetKey, new SimVarDefinition
        {
            Name = "ELEVATOR TRIM POSITION", DisplayName = "Pitch Trim", Type = SimVarType.SimVar, Units = "degrees",
            UpdateFrequency = UpdateFrequency.OnRequest,
            // letters are refused as NaN, never written as 0 (a real trim)
            UnparseableTextAsNaN = true,
            EntryHelpText = "Degrees, as the MCDU writes the THS: 4.4 for up 4.4, minus 0.5 for down 0.5. Range down 2 to up 14. Press Enter to set.",
        });
        Silent(vars, A330SharedKeys.FlapAngle, "TRAILING EDGE FLAPS LEFT ANGLE", "Flap angle", "degrees", SimVarType.SimVar);
        Silent(vars, A330SharedKeys.SlatAngle, "LEADING EDGE FLAPS LEFT ANGLE", "Slat angle", "degrees", SimVarType.SimVar);
        Silent(vars, "A330_GEAR_POS", "GEAR CENTER POSITION", "Nose gear", "percent", SimVarType.SimVar);
        Silent(vars, A330SharedKeys.Trim, "ELEVATOR TRIM POSITION", "Stabilizer trim", "degrees", SimVarType.SimVar);
        // The base class also reads this name, and two Continuous batched keys with one Name shift every later
        // struct slot in the batch ([VAR-7]), so this silent copy takes its own once-a-second subscription
        // instead: the same sample rate, so nothing a pilot hears or sees changes.
        vars[A330SharedKeys.Trim].ExcludeFromBatch = true;

        // ---------------- Generated cockpit controls ----------------
        // a cover is a control another names as its guard (the map's own field), never found by its label's text
        var covers = new HashSet<string>(_map.Controls.Where(c => !string.IsNullOrEmpty(c.Guard)).Select(c => c.Guard!), StringComparer.Ordinal);
        // the first selector to read each variable; a later one reading it too is that row's copy (below)
        var firstReader = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        _sharedReadFirst.Clear();
        _sharedReadFirsts.Clear();
        foreach (var c in _map.Controls)
        {
            if (string.IsNullOrEmpty(c.Key) || vars.ContainsKey(c.Key)) continue;
            _controlsByKey[c.Key] = c;
            var read = c.Read is { Length: > 0 } ? A330ControlMap.ParseReadKind(c.Read) : ((A330ControlMap.ReadKind, string, string)?)null;
            var positions = c.Positions?.GroupBy(p => p.Value).ToDictionary(g => g.Key, g => g.First().Label) ?? new Dictionary<double, string>();
            SimVarType TypeOf(A330ControlMap.ReadKind k) => k switch
            {
                A330ControlMap.ReadKind.SimVar => SimVarType.SimVar,
                A330ControlMap.ReadKind.InputEvent => SimVarType.InputEvent,
                _ => SimVarType.LVar,
            };
            switch (c.Kind)
            {
                case "select" when read is { } r && positions.Count >= 2:
                {
                    // Two selectors can read one variable (both EFB power keys toggle INI_EFB_STATE, both EFB brightness
                    // rockers set INI_EFB_BRIGHTNESS_SWITCH, both autoland keys INI_AUTOLAND_LIGHT_TEST, measured
                    // 2026-11-29). The first is the variable's row: batched, in Ctrl+M, said by this definition
                    // (ProcessPanelUpdate) so a copy's pick can mark its echo. A copy takes its own subscription, so the
                    // batch never holds the name twice ([VAR-7]), and is silent and out of Ctrl+M: a change is said once.
                    string name = TypeOf(r.Item1) + ":" + r.Item2;
                    bool copy = false;
                    if (!covers.Contains(c.Key))
                    {
                        if (firstReader.TryGetValue(name, out var first))
                        {
                            copy = true;
                            _sharedReadFirst[c.Key] = first;
                            _sharedReadFirsts.Add(first);
                        }
                        else firstReader[name] = c.Key;
                    }
                    bool silent = covers.Contains(c.Key) || copy;
                    Add(vars, c.Key, new SimVarDefinition
                    {
                        Name = r.Item2, DisplayName = c.Label, Type = TypeOf(r.Item1), Units = r.Item3,
                        UpdateFrequency = UpdateFrequency.Continuous, IsAnnounced = true, ValueDescriptions = positions,
                        // a guard is operated on the way to its switch: never narrate it
                        ExcludeFromMonitorManager = silent,
                        ExcludeFromBatch = copy,
                    });
                    if (silent) _silentKeys.Add(c.Key);
                    break;
                }
                case "button":
                    Button(vars, c.Key, c.Label);
                    break;
                case "continuous" when read is { } ru && c.Unit is { } && !string.IsNullOrEmpty(c.Event):
                {
                    // offered as a combo of its steps, each in the aircraft's unit (a TrackBar can only say 0..100);
                    // the reading snaps to the nearest step. Quiet like the slider it replaces: a pilot's own knob
                    // turn is said by the combo itself (CORE-7).
                    var unitControl = c;
                    Add(vars, c.Key, new SimVarDefinition
                    {
                        Name = ru.Item2, DisplayName = c.Label, Type = TypeOf(ru.Item1), Units = ru.Item3,
                        UpdateFrequency = UpdateFrequency.Continuous, IsAnnounced = true, ExcludeFromMonitorManager = true,
                        ValueDescriptions = A330Units.Descriptions(c),
                        ValueToDescriptionKey = v => A330Units.NearestStep(unitControl, v),
                    });
                    _silentKeys.Add(c.Key);
                    break;
                }
                case "continuous" when read is { } rc:
                    Add(vars, c.Key, new SimVarDefinition
                    {
                        Name = rc.Item2, DisplayName = c.Label, Type = TypeOf(rc.Item1), Units = rc.Item3,
                        UpdateFrequency = UpdateFrequency.Continuous, IsAnnounced = true, ExcludeFromMonitorManager = true,
                        RenderAsSlider = true, SliderMin = c.Min ?? 0, SliderMax = c.Max ?? 100,
                    });
                    _silentKeys.Add(c.Key);
                    break;
                case "status" when read is { } rs:
                    if (_usedNames.Contains(TypeOf(rs.Item1) + ":" + rs.Item2)) break;
                    Add(vars, c.Key, new SimVarDefinition
                    {
                        Name = rs.Item2, DisplayName = c.Label, Type = TypeOf(rs.Item1), Units = rs.Item3,
                        UpdateFrequency = UpdateFrequency.Continuous, IsAnnounced = positions.Count > 0, ValueDescriptions = positions,
                        ExcludeFromMonitorManager = positions.Count == 0,
                    });
                    if (positions.Count == 0) _silentKeys.Add(c.Key);
                    _mapDisplayRows.Add((c.Panel, c.Key));
                    break;
            }
            if (c.Lamps == null) continue;
            int n = 0;
            foreach (var lamp in c.Lamps)
            {
                n++;
                if (string.IsNullOrWhiteSpace(lamp.Read)) continue;
                var lr = A330ControlMap.ParseReadKind(lamp.Read);
                if (_usedNames.Contains(TypeOf(lr.kind) + ":" + lr.name)) continue;
                string lk = $"{c.Key}_LAMP{n}";
                string legend = string.IsNullOrWhiteSpace(lamp.Legend) ? "light" : $"{lamp.Legend} light";
                Add(vars, lk, new SimVarDefinition
                {
                    Name = lr.name, DisplayName = $"{c.Label} {legend}", Type = TypeOf(lr.kind), Units = lr.units,
                    UpdateFrequency = UpdateFrequency.Continuous, IsAnnounced = true,
                    ValueDescriptions = new Dictionary<double, string> { [0] = "Off", [1] = "On" },   // as the Fenix says a light ("<name>: On"), never "Lit"
                    ValueToDescriptionKey = v => v > 0.5 ? 1 : 0,
                });
                _mapDisplayRows.Add((c.Panel, lk));
            }
        }

        // ProcessSimVarUpdate consumes these (it returns true), which skips MainForm's control refresh, so an
        // open panel kept the position it was built with. Each control below follows a change made elsewhere
        // through RefreshControlWhenDefHandled: its write fires on a user commit alone, so a refresh sends nothing.
        vars[A330SharedKeys.Flaps].RefreshControlWhenDefHandled = IsFlapDetent;
        vars["A330_SPDBRK"].RefreshControlWhenDefHandled = IsSpeedbrakeAtRest;
        foreach (var (defKey, def) in vars)
        {
            if (def.RenderAsSlider)
                def.RefreshControlWhenDefHandled = v => !double.IsNaN(v);
            else if (_controlsByKey.TryGetValue(defKey, out var uc) && uc.Unit != null && uc.Kind == "continuous")
                def.RefreshControlWhenDefHandled = v => !double.IsNaN(v);   // the combo follows any reading, to its nearest step
            else if ((covers.Contains(defKey) || _sharedReadFirst.ContainsKey(defKey) || _sharedReadFirsts.Contains(defKey))
                     && def.ValueDescriptions.Count > 0)
            {
                // consumed by the definition (a cover, a copy, the first row of a shared variable): its open combo still follows
                var d = def;
                d.RefreshControlWhenDefHandled = v => !double.IsNaN(v) && d.ValueDescriptions.ContainsKey(d.DescriptionKeyFor(v));
            }
        }
    }

    /// <summary>How long after a pick the control is read back, so the row shows where the aircraft really is.
    /// Until Task 4 measures each control's settle time: the BlueBird 757's read-back delay, which is also
    /// the plan's "lagged" threshold. A measured per-control time replaces it.</summary>
    internal const int ReadBackDelayMs = 1500;

    // The master warning and master caution keys (A330_MASTER_WARN, A330_MASTER_CAUT) read back through the key
    // mechanism, by the variables their `state` names, INI_MASTER_WARNING_ACTIVE and INI_MASTER_CAUTION_ACTIVE.
    // Measured 2026-11-28 for master warning: the engine fire test set INI_MASTER_WARNING_ACTIVE to 1, and one set
    // of the key's input event (its `press`) returned it to 0. Master caution's name is its twin's, unmeasured: no
    // caution could be lit on the ground.

    private const int FreshReadTimeoutMs = 1500;

    /// <summary>MainForm's quiet start: <c>simVarMonitor.EnableAnnouncements</c> waits 5000 ms after a connect
    /// (MainForm.AircraftSwitch.cs, <c>announcementGracePeriodTimer.Interval</c>) and after an aircraft switch
    /// (<c>gracePeriodTimer.Interval</c>), so the settling burst of a load is never spoken. The key state rows are
    /// announced by this definition and never reach that monitor, so they keep the same quiet start themselves.</summary>
    internal const int StartGraceMs = 5000;

    // ---------------- controls the loaded aircraft does not have ----------------
    // Measured 2026-12-03: the A330-300 (RR) lists 647 input events and the A330-200 649, and of the events the generated
    // map uses the A330-300 (RR) lacks six: the centre tank pumps and transfer (AIRLINER_FUEL_CTR_L, AIRLINER_FUEL_CTR_R,
    // AIRLINER_FUEL_CTR_XFR) and three cargo air controls (AIRLINER_CARGO_AIR_TEMP1, AIRLINER_CARGO_AIR_TEMP_MODE,
    // AIRLINER_CARGO_TEMP_PRESEL). The A330-300 (GE) listed 647 on 2026-11-29. No aircraft is named below: a control is
    // left out by the loaded aircraft's own list alone.

    /// <summary>
    /// True when the loaded aircraft has no such control: its list of input events has fully arrived
    /// (<paramref name="listComplete"/>, <see cref="SimConnectManager.InputEventListComplete"/>), the control is written
    /// through an input event, and the list (<paramref name="listed"/>) has no such event. Never while the list is not
    /// known: with no connection, before or during an enumeration, or over a list from before the latest aircraft load,
    /// a name the list lacks proves nothing, and every control stays.
    /// </summary>
    internal static bool NotFitted(string? inputEvent, bool listComplete, Func<string, bool> listed) =>
        listComplete && !string.IsNullOrEmpty(inputEvent) && !listed(inputEvent);

    /// <summary>The input event the map control <paramref name="c"/> is written through; null when it has none, or is
    /// written by a calculator line of its own that does not name its event (APU START's writes an L:var), so a list
    /// without that event says nothing of the control.</summary>
    internal static string? WrittenEvent(A330ControlMap.Control c) =>
        string.IsNullOrEmpty(c.Event) ? null
        : !string.IsNullOrWhiteSpace(c.Rpn) && !c.Rpn.Contains(c.Event, StringComparison.OrdinalIgnoreCase) ? null
        : c.Event;

    /// <summary>
    /// False only for a control of the generated map the loaded aircraft does not have (<see cref="NotFitted"/>, asked
    /// of <paramref name="sim"/>'s list). True for every key that is no map control, and for every key with no manager or
    /// no connection. The panels ask it of each control (<see cref="IsPanelControlVisible"/>); the First Officer asks it
    /// of the controls it writes that not every aircraft has (FirstOfficer/IniAirbus, <c>IniAirbusKeys.VariantControls</c>).
    /// The first ask over each completed enumeration logs which controls are left out (<see cref="NotFittedReport"/>).
    /// </summary>
    internal bool IsFitted(string key, SimConnectManager? sim)
    {
        if (sim is not { IsConnected: true }) return true;
        GetVariables();   // the map's controls by key are filled with the variables
        bool complete = sim.InputEventListComplete;
        if (complete && NotFittedReport(sim) is { } line) Log.Info("A330", line);
        return !_controlsByKey.TryGetValue(key, out var c) || !NotFitted(WrittenEvent(c), complete, sim.HasInputEvent);
    }

    /// <summary>A map control the loaded aircraft does not have is not offered (<see cref="IsFitted"/>): its pick could
    /// only answer "unavailable: this aircraft does not have that control". Asked each time a panel is built, so a panel
    /// opened while the list was still arriving shows every control until it is opened again.</summary>
    public override bool IsPanelControlVisible(string varKey, SimConnectManager? simConnect) => IsFitted(varKey, simConnect);

    /// <summary>The count of completed enumerations the controls left out were last reported for; -1: never.</summary>
    private int _notFittedReportedFor = -1;

    /// <summary>
    /// The line for the log, once for each completed enumeration: which of the map's panel controls are left out because
    /// <paramref name="sim"/>'s complete list has no such input event (<see cref="NotFittedLine"/>). Null while the list
    /// is not complete, and once this list has been reported.
    /// </summary>
    internal string? NotFittedReport(SimConnectManager sim)
    {
        if (!sim.InputEventListComplete) return null;
        int completed = sim.InputEventEnumerationsCompleted;
        if (Interlocked.Exchange(ref _notFittedReportedFor, completed) == completed) return null;
        var vars = GetVariables();
        return NotFittedLine(_controlsByKey.Values
            .Where(c => c.Kind != "status" && vars.ContainsKey(c.Key) && NotFitted(WrittenEvent(c), true, sim.HasInputEvent))
            .Select(c => (c.Key, Event: c.Event!))
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .ToArray());
    }

    /// <summary>The report's words: each control left out by its key with its input event, or that none is.</summary>
    internal static string NotFittedLine(IReadOnlyList<(string Key, string Event)> leftOut) =>
        leftOut.Count == 0
            ? "no map control left out of the panels: this aircraft lists every input event the map uses"
            : $"{leftOut.Count} map control{(leftOut.Count == 1 ? "" : "s")} left out of the panels, this aircraft lists no such input event: "
              + string.Join(", ", leftOut.Select(x => $"{x.Key} ({x.Event})"));

    /// <summary>The picks' sim access, replaced by tests; null: the real one.</summary>
    internal Func<SimConnectManager, A330PanelIo>? PanelIo { get; init; }

    private A330PanelIo IoFor(SimConnectManager sim) => PanelIo?.Invoke(sim) ?? new A330PanelIo
    {
        CanCalc = () => sim.CalcWriteCanLand,
        TrySetInput = sim.TrySetInputEvent,
        Press = (inputEvent, holdMs) => PushEvent(sim, inputEvent, holdMs),
        Calc = rpn => Write(sim, rpn),
        Cached = sim.GetCachedVariableValue,
        ReadFresh = (key, ct) => sim.ReadFreshAsync(key, FreshReadTimeoutMs, ct),
        Request = key => sim.RequestVariable(key, forceUpdate: true),
        // awaited on the caller's context (the UI thread), as PushEvent's release is (SIM-20)
        Delay = Task.Delay,
    };

    /// <summary>True while a display window's press is being handled: the window has no combo that follows the
    /// row, so a pick that did not land is said by the definition itself.</summary>
    private bool _windowPress;

    /// <summary>Set by a write the panel refused; read by <see cref="PressFromWindow"/> for the write in progress.</summary>
    private bool _writeRefused;

    private bool Can(SimConnectManager sim, ScreenReaderAnnouncer announcer, string what)
    {
        if (CanCalc(sim, announcer, what)) return true;
        _writeRefused = true;
        return false;
    }

    /// <summary>Sends a plan through the write paths. A refused write (nothing could be sent) says so once,
    /// resyncs the row with a fresh read and answers false; a sent one is read back after the settle time.
    /// Every pick that sends, or that the planner found already there, is the row's newest: an older pick's read-back
    /// never resyncs over it. One found already there while an earlier pick is still being read back takes over that
    /// read-back (it is read back itself). A refused pick sent nothing, so it leaves the earlier pick's read-back alone.</summary>
    private bool SendPick(string key, SimVarDefinition varDef, double target, A330WritePlan plan, A330PanelIo io, ScreenReaderAnnouncer announcer)
    {
        if (plan.Outcome == A330WriteOutcome.AtPosition)
        {
            // nothing to send; with no earlier pick still settling, nothing to check either
            if (!_pendingPick.ContainsKey(key)) return true;
            _pendingPick[key] = target;
            _ = ReadBackAsync(key, varDef, target, io, announcer, _windowPress, NextGeneration(key));
            return true;
        }
        string? refusal = Dispatch(varDef, plan, io);
        if (refusal != null)
        {
            announcer.AnnounceImmediate(refusal);
            _writeRefused = true;
            io.Request(key);   // the row goes back to where the aircraft is
            return false;
        }
        // a newer pick of this row supersedes this one's read-back (arrowing through a selector commits one per step)
        _pendingPick[key] = target;
        _ = ReadBackAsync(key, varDef, target, io, announcer, _windowPress, NextGeneration(key));
        return true;
    }

    private int NextGeneration(string key)
    {
        _pickGeneration.TryGetValue(key, out int generation);
        return _pickGeneration[key] = generation + 1;
    }

    /// <summary>The target of each row's pick whose read-back is still to come; UI thread only, like every pick. Until
    /// then the row's cached reading (the continuous batch, refreshed once a second) can be from before that pick.</summary>
    private readonly Dictionary<string, double> _pendingPick = new(StringComparer.Ordinal);

    /// <summary>What a pick of <paramref name="key"/> plans from. While an earlier pick of the row is still being read
    /// back the cache is not trusted: a by-value write writes anyway (null: unread; writing a position again is
    /// harmless), and a toggle (<paramref name="toggle"/>) takes that pick's target as where it is, so a quick pick back
    /// is a press too. Otherwise the cached reading.</summary>
    private double? PlanFrom(string key, bool toggle, A330PanelIo io) =>
        _pendingPick.TryGetValue(key, out double pending) ? (toggle ? pending : null) : io.Cached(key);

    /// <summary>Sends a plan's calls through the write paths; the refusal to say when nothing could be sent (null: sent).
    /// A push-button that toggles is pressed by ONE set of its press value: every set to its event is a press, so a
    /// release would be a second one (the 2026-11-27 sweep's 23:05 trial).</summary>
    private string? Dispatch(SimVarDefinition varDef, A330WritePlan plan, A330PanelIo io)
    {
        if (plan.Outcome == A330WriteOutcome.Refused)
            return plan.Reason is { } why ? $"{varDef.DisplayName} unavailable: {why}." : $"{varDef.DisplayName} unavailable";
        foreach (var call in plan.Calls)
        {
            string? refusal = null;
            if (call is A330InputEventCall ie)
            {
                if (!io.TrySetInput(ie.Event, ie.Value)) refusal = $"{varDef.DisplayName} unavailable: this aircraft does not have that control.";
            }
            else if (call is A330InputEventPressCall vp)
            {
                if (!io.TrySetInput(vp.Event, vp.Press)) refusal = $"{varDef.DisplayName} unavailable: this aircraft does not have that control.";
            }
            else if (!io.CanCalc())
            {
                refusal = $"{varDef.DisplayName} unavailable: the MobiFlight module is not responding.";
            }
            if (refusal != null) return refusal;
            switch (call)
            {
                case A330PressCall p: io.Press(p.Event, p.HoldMs); break;
                case A330CalcCall c: io.Calc(c.Rpn); break;
            }
        }
        return null;
    }

    /// <summary>A key's press (a <c>button</c> control). A refused write says so and answers false; a sent one is
    /// confirmed once: a key with a state row reads it after the settle time and says its description, a key with
    /// none says "{label} pressed" at once. Never both. Nothing is resynced (a key has no combo).</summary>
    private bool SendPress(string key, A330ControlMap.Control c, SimVarDefinition varDef, double value, A330PanelIo io, ScreenReaderAnnouncer announcer)
    {
        string? refusal = Dispatch(varDef, A330Write.Press(c, value), io);
        if (refusal != null)
        {
            announcer.AnnounceImmediate(refusal);
            _writeRefused = true;
            return false;
        }
        string? stateKey = StateRowKey(c);
        if (stateKey == null)
        {
            announcer.Announce(A330Write.PressedSentence(varDef.DisplayName));
            return true;
        }
        // an automated press (announcer suppressed) is not the pilot's: nothing is read back and nothing armed here (CORE-7);
        // the First Officer, which says its own press, arms the row's echo itself (FoSet's MarkFoEcho)
        if (announcer.Suppressed) return true;
        // keys that read one row (the ECAM pages) share a generation: the newest press's read-back is the one said
        _pickGeneration.TryGetValue(stateKey, out int generation);
        _pickGeneration[stateKey] = ++generation;
        // the row's own change is this press's echo until the read-back says it (or the window ends): MainForm's
        // generic announce of the row would be a second voice for it
        _pressEchoUntil[stateKey] = NowMs() + 2L * ReadBackDelayMs;
        _ = ConfirmPressAsync(stateKey, io, announcer, generation);
        return true;
    }

    /// <summary>The rows the keys' <c>State</c> variables are read through (built once, from the map).</summary>
    private HashSet<string>? _stateRowKeys;

    private HashSet<string> StateRowKeys => _stateRowKeys ??= _map.Controls
        .Select(StateRowKey).Where(k => k != null).Select(k => k!).ToHashSet(StringComparer.Ordinal);

    /// <summary>Until when (NowMs) a change of a state row is a load's settling and stays unspoken (its baseline still
    /// moves). Started by a reset (a connect: <c>ResetAnnouncementBaselines</c>; a flight load or a lost
    /// connection: <c>OnSimContextReset</c>) and by the first delivery of a definition no reset has reached (an
    /// aircraft switch builds a new definition and resets nothing); MinValue: not started.</summary>
    private long _quietUntil = long.MinValue;

    /// <summary>What the definition last saw of each state row; the first delivery seeds it silently.</summary>
    private readonly Dictionary<string, double> _stateBaseline = new(StringComparer.Ordinal);

    /// <summary>Until when (NowMs) a change of a state row is the pilot's own press's echo, consumed silently.</summary>
    private readonly Dictionary<string, long> _pressEchoUntil = new(StringComparer.Ordinal);

    /// <summary>True while <paramref name="stateKey"/>'s change is a press's echo; an expired window is dropped.</summary>
    private bool IsPressEcho(string stateKey)
    {
        if (!_pressEchoUntil.TryGetValue(stateKey, out long until)) return false;
        if (NowMs() < until) return true;
        _pressEchoUntil.Remove(stateKey);
        return false;
    }

    /// <summary>The row a key's <c>State</c> variable is read through: the row of this definition that reads that
    /// L:var, preferring one that names its values. Null for a key with no state, or whose state no row reads.</summary>
    private string? StateRowKey(A330ControlMap.Control c)
    {
        if (string.IsNullOrWhiteSpace(c.State)) return null;
        string name = A330ControlMap.ParseReadKind(c.State).name;
        string? any = null;
        foreach (var (rowKey, row) in GetVariables())
        {
            if (row.Type != SimVarType.LVar || row.UpdateFrequency != UpdateFrequency.Continuous
                || !string.Equals(row.Name, name, StringComparison.OrdinalIgnoreCase)) continue;
            if (row.ValueDescriptions.Count > 0) return rowKey;
            any ??= rowKey;
        }
        return any;
    }

    /// <summary>Waits the settle time, then says what the state row reads, once, unless a newer press of a key
    /// reading that row came in. A state that cannot be read says nothing (a guessed word would be a fiction).</summary>
    private async Task ConfirmPressAsync(string stateKey, A330PanelIo io, ScreenReaderAnnouncer announcer, int generation)
    {
        try
        {
            await io.Delay(ReadBackDelayMs);
            if (_pickGeneration[stateKey] != generation) return;
            double? read = await io.ReadFresh(stateKey, CancellationToken.None);
            if (_pickGeneration[stateKey] != generation) return;
            _pressEchoUntil.Remove(stateKey);   // this read-back is the row's state now: later changes speak again
            if (read is double v && double.IsFinite(v) && GetVariables().TryGetValue(stateKey, out var row))
            {
                _stateBaseline[stateKey] = v;
                announcer.AnnounceImmediate(A330Write.StateSentence(row, v));
            }
            else
                Log.Debug("A330", $"{stateKey}: the state was not readable after the press");
        }
        catch (Exception ex)
        {
            Log.Error("A330", $"{stateKey}: press read-back failed: {ex.Message}");
        }
    }

    /// <summary>The newest pick per row; UI thread only, like every pick.</summary>
    private readonly Dictionary<string, int> _pickGeneration = new(StringComparer.Ordinal);

    /// <summary>How many fresh reads, <see cref="ComSettlePollMs"/> apart, a COM standby set gets to show in the aircraft's
    /// own row before its swap, and the swap to show in the active row: the A330 applied a standby set 150 to 350 ms
    /// after it (measured 2026-11-28), and its swap acts on what its own standby holds.</summary>
    internal const int ComSettleTries = 12;
    internal const int ComSettlePollMs = 150;

    /// <summary>A typed pitch trim's read-back reads the field's own row (<c>ELEVATOR TRIM POSITION</c> on request,
    /// answered within a frame; the "Stabilizer trim" row streams once a second, so a fresh read of it waits for its next
    /// delivery) every <see cref="PitchTrimPollMs"/>. It ends when the trim reaches the typed tenth; when the trim has
    /// not moved for <see cref="PitchTrimStillReads"/> reads in a row (2 s: the trim moved at once when it was measured,
    /// 2026-12-01, so a trim that stands still is not going there); or after the shared call-out's own wait for a typed
    /// trim (<see cref="BaseAircraftDefinition.TypedTrimTravelMs"/>), for a trim still moving.</summary>
    internal const int PitchTrimPollMs = 250;
    internal const int PitchTrimStillReads = 8;
    internal const int PitchTrimMaxReads = (int)(TypedTrimTravelMs / PitchTrimPollMs);

    /// <summary>How far a read must move from the last to count as moving: twice the 0.01 degree hydraulic jitter the
    /// shared call-out's hysteresis allows for.</summary>
    private const double PitchTrimMoveDegrees = 0.02;

    /// <summary>The newest typed pitch trim: a newer one cancels an older one's read-back.</summary>
    private int _pitchTrimGeneration;

    /// <summary>"Pitch Trim": refused aloud when the value is out of range or the calculator path is down; else the shared
    /// trim call-out is told first (the trim may arrive before the read-back), one calculator line is sent, and the trim
    /// is read back. A typed number is always confirmed ([CORE-7]), from the read-back, never from the write alone.</summary>
    private void SetPitchTrim(double degrees, SimVarDefinition varDef, A330PanelIo io, ScreenReaderAnnouncer announcer)
    {
        if (!A330PitchTrim.TryToInput(degrees, out double input, out string? error))
        {
            announcer.AnnounceImmediate(error!);
            _writeRefused = true;
            return;
        }
        if (!io.CanCalc())
        {
            announcer.AnnounceImmediate($"{varDef.DisplayName} unavailable: the MobiFlight module is not responding.");
            _writeRefused = true;
            return;
        }
        double target = A330PitchTrim.Tenths(degrees);
        int generation = ++_pitchTrimGeneration;
        // Where the stabiliser is before the write: the trim call-out's own last reading (the same simulator value,
        // delivered all the time). The value is at the new trim at the first read after a write (measured 2026-12-01),
        // so no read taken afterwards can stand for it.
        double? before = io.Cached(ElevatorTrimKey) is double was && double.IsFinite(was) ? was : null;
        NoteElevatorTrimAnnounced(target);
        io.Calc(A330PitchTrim.SetLine(input));
        _ = ConfirmPitchTrimAsync(target, before, io, announcer, generation);
    }

    /// <summary>What a trim that did not move is told (measured 2026-12-01 with the simulator's own trim axis, one
    /// electric pump at a time: blue or yellow pressure moved the stabiliser within a second; green alone, and no pump,
    /// left it where it was).</summary>
    internal const string PitchTrimNeedsPressure = "On the ground the stabilizer needs blue or yellow hydraulic pressure.";

    /// <summary>The read-back of a typed trim. Every read is the simulator's <c>ELEVATOR TRIM POSITION</c>, 0.4 of the
    /// cockpit's trim: it is compared and spoken as the cockpit's (<see cref="A330PitchTrim.ToCockpit"/>).
    /// <paramref name="before"/> is that value before the write, when the call-out had one.</summary>
    private async Task ConfirmPitchTrimAsync(double target, double? before, A330PanelIo io, ScreenReaderAnnouncer announcer, int generation)
    {
        try
        {
            double? last = null;
            int still = 0;
            bool moved = false;   // from where it was before the write, or between two reads
            for (int i = 0; i < PitchTrimMaxReads && still < PitchTrimStillReads; i++)
            {
                await io.Delay(PitchTrimPollMs);
                if (_pitchTrimGeneration != generation) return;
                double? read = await io.ReadFresh(A330PitchTrim.SetKey, CancellationToken.None);
                if (_pitchTrimGeneration != generation) return;
                if (read is not double r || !double.IsFinite(r)) { still++; continue; }   // unread: no sign of moving
                if (A330PitchTrim.Reached(A330PitchTrim.ToCockpit(r), target))
                {
                    announcer.Announce($"Pitch trim set to {A330PitchTrim.Describe(target)}");   // the Fenix's sentence
                    return;
                }
                bool same = Math.Abs(r - (last ?? before ?? r)) < PitchTrimMoveDegrees;
                if (!same) moved = true;
                still = last is not null && same ? still + 1 : 0;
                last = r;
            }
            if (last is double got)
            {
                TrimSaidHere(got, announcer);
                string reads = $"Pitch trim not set: it reads {A330PitchTrim.Describe(A330PitchTrim.ToCockpit(got))}";
                announcer.AnnounceImmediate(moved ? reads : $"{reads}. {PitchTrimNeedsPressure}");
            }
            else
                announcer.AnnounceImmediate("Pitch trim not confirmed.");
        }
        catch (Exception ex)
        {
            Log.Error("A330", $"Pitch trim read-back failed: {ex.Message}");
        }
    }

    /// <summary>Tells the shared trim call-out (Output Shift+T) that the field has just said the trim at
    /// <paramref name="simulatorDegrees"/> (the simulator's value, as <c>MON_ElevatorTrim</c> delivers it),
    /// with no wait after it: the note the typed trim made at its write is replaced by this trim, and the value is
    /// delivered to the call-out as its arrival, which it takes silently and which ends its wait for a typed trim. So the
    /// trim is not said twice, and a later move (the hydraulic pressure coming on) is said as any change; a note alone
    /// would keep every move silent for another 20 s, and the typed trim's own note would hide its late arrival.</summary>
    private void TrimSaidHere(double simulatorDegrees, ScreenReaderAnnouncer announcer)
    {
        NoteElevatorTrimAnnounced(A330PitchTrim.ToCockpit(simulatorDegrees));   // the call-out's own scale
        base.ProcessSimVarUpdate(ElevatorTrimKey, simulatorDegrees, announcer);
    }

    /// <summary>The newest active-frequency entry per radio (1, 2): a newer one cancels an older one still settling.</summary>
    private readonly int[] _comGeneration = new int[3];

    /// <summary>"COM n Active Frequency": the standby set, then the swap only once the aircraft's standby reads the typed
    /// frequency, confirmed by the active it then reads. MainForm's generic path swaps 100 ms after the set, before
    /// the A330 has applied it, which swapped the old standby in and said the typed frequency all the same.</summary>
    private void SetActiveFrequency(int n, double mhz, SimVarDefinition varDef, A330PanelIo io, ScreenReaderAnnouncer announcer)
    {
        if (!double.IsFinite(mhz) || mhz < 118.0 || mhz > 136.975)
        {
            announcer.AnnounceImmediate("Invalid COM frequency. Range: 118.000 to 136.975 MHz");
            _writeRefused = true;
            return;
        }
        if (!io.CanCalc())
        {
            announcer.AnnounceImmediate($"{varDef.DisplayName} unavailable: the MobiFlight module is not responding.");
            _writeRefused = true;
            return;
        }
        long hz = (long)Math.Round(mhz * 1_000_000);
        io.Calc($"{hz.ToString(CultureInfo.InvariantCulture)} (>K:{(n == 1 ? "COM_STBY_RADIO_SET_HZ" : "COM2_STBY_RADIO_SET_HZ")})");
        int generation = ++_comGeneration[n];
        _ = SwapWhenStandbyReadsAsync(n, hz / 1000.0, io, announcer, generation);
    }

    private async Task SwapWhenStandbyReadsAsync(int n, double kHz, A330PanelIo io, ScreenReaderAnnouncer announcer, int generation)
    {
        string freq = FormatFrequency(kHz);
        try
        {
            bool landed = false;
            for (int i = 0; i < ComSettleTries; i++)
            {
                double? read = await io.ReadFresh($"A330_COM{n}_STANDBY", CancellationToken.None);
                if (_comGeneration[n] != generation) return;
                if (read is double v && Math.Abs(v - kHz) < 0.5) { landed = true; break; }
                await io.Delay(ComSettlePollMs);
                if (_comGeneration[n] != generation) return;
            }
            if (!landed)
            {
                announcer.AnnounceImmediate($"COM {n} active frequency not set: the standby did not change to {freq}.");
                return;
            }
            io.Calc($"(>K:COM{n}_RADIO_SWAP)");
            double? active = null;
            for (int i = 0; i < ComSettleTries; i++)
            {
                await io.Delay(ComSettlePollMs);
                if (_comGeneration[n] != generation) return;
                active = await io.ReadFresh($"A330_COM{n}_ACTIVE", CancellationToken.None);
                if (_comGeneration[n] != generation) return;
                if (active is double a && Math.Abs(a - kHz) < 0.5)
                {
                    announcer.Announce($"Active frequency set to {freq}");
                    return;
                }
            }
            announcer.AnnounceImmediate(active is double got ? $"COM {n} active: {FormatFrequency(got)}" : $"COM {n} active frequency not confirmed.");
        }
        catch (Exception ex)
        {
            Log.Error("A330", $"COM {n} active set failed: {ex.Message}");
        }
    }

    /// <summary>Waits the settle time, then resyncs the row with one fresh read. The row's combo follows that
    /// delivery, which the screen reader reads once and which is silent when the pick landed (WinForms ignores
    /// a same-index set); a window has no combo, so its press says the real position once when it did not land.</summary>
    private async Task ReadBackAsync(string key, SimVarDefinition varDef, double target, A330PanelIo io, ScreenReaderAnnouncer announcer, bool fromWindow, int generation)
    {
        try
        {
            await io.Delay(ReadBackDelayMs);
            if (_pickGeneration[key] != generation) return;   // a newer pick is settling: it resyncs the row
            double? now = fromWindow ? await io.ReadFresh(key, CancellationToken.None) : null;
            if (_pickGeneration[key] != generation) return;   // a pick came in while the fresh read was out
            _pendingPick.Remove(key);   // read back: the row's cache is the aircraft's again
            io.Request(key);
            if (now is double read && double.IsFinite(read) && Math.Abs(varDef.DescriptionKeyFor(read) - target) > 0.01)   // a reading snaps to its step first
                announcer.Announce(A330Write.PositionSentence(varDef, read));
        }
        catch (Exception ex)
        {
            if (_pickGeneration[key] == generation) _pendingPick.Remove(key);   // never leave the cache distrusted
            Log.Error("A330", $"{key}: read-back failed: {ex.Message}");
        }
    }

    partial void HandlePanelSet(string varKey, double value, SimVarDefinition varDef, SimConnectManager sim, ScreenReaderAnnouncer announcer, ref bool handled)
    {
        _writeRefused = false;
        var io = IoFor(sim);
        double? cur = io.Cached(varKey);
        switch (varKey)
        {
            case "COM_ACTIVE_FREQUENCY_SET:1":
            case "COM_ACTIVE_FREQUENCY_SET:2":
                SetActiveFrequency(varKey.EndsWith(":2", StringComparison.Ordinal) ? 2 : 1, value, varDef, io, announcer);
                handled = true; return;
            case A330PitchTrim.SetKey:
                SetPitchTrim(value, varDef, io, announcer);
                handled = true; return;
            case A330SharedKeys.Flaps:
                if (Can(sim, announcer, "Flaps"))
                    Write(sim, $"{Num(Math.Round(Math.Clamp(Math.Round(value), 0, FlapDetents.Length - 1) * 16383.0 / (FlapDetents.Length - 1)))} (>K:FLAPS_SET)");
                handled = true; return;
            case "A330_SPDBRK":
                if (!io.CanCalc())
                {
                    announcer.AnnounceImmediate("Speedbrake unavailable: the MobiFlight module is not responding.");
                    _writeRefused = true;
                }
                else
                {
                    io.Calc($"{Num(Math.Round(Math.Clamp(value, 0, 1) * 16383))} (>K:SPOILERS_SET)");
                    // the pilot's own pick (not a First Officer write, which is Suppressed) was said by the screen reader:
                    // the lever's travel to it is not spoken band by band
                    if (!announcer.Suppressed) _speedbrakePick = (BandOf(value), NowMs() + SpeedbrakePickQuietMs);
                    else _speedbrakePick = null;
                }
                handled = true; return;
            case "A330_SPLR_ARM":
                if (Can(sim, announcer, "Ground spoilers"))
                    Write(sim, value > 0.5 ? "(>K:SPOILERS_ARM_ON)" : "(>K:SPOILERS_ARM_OFF)");
                handled = true; return;
            case A330SharedKeys.Gear:
                if (Can(sim, announcer, "Gear"))
                    Write(sim, value > 0.5 ? "(>K:GEAR_DOWN)" : "(>K:GEAR_UP)");
                handled = true; return;
            case "A330_PARKBRK":
                SendPick(varKey, varDef, value > 0.5 ? 1 : 0, A330Write.ParkingBrake(PlanFrom(varKey, toggle: false, io), value > 0.5), io, announcer);
                handled = true; return;
            case A330SharedKeys.Autobrake:
                SetAutobrake(sim, (int)Math.Round(value), cur);
                handled = true; return;
        }

        if (!_controlsByKey.TryGetValue(varKey, out var c)) return;
        // an "rpn" control writes its own calculator code; every other mode drives an input event
        if (c.Mode != "rpn" && string.IsNullOrEmpty(c.Event) && string.IsNullOrEmpty(c.Rpn)) return;
        switch (c.Mode)
        {
            case "toggle":
                PickSelector(varKey, varDef, value, A330Write.ToPosition(c, PlanFrom(varKey, toggle: true, io), value), io, announcer);
                handled = true; return;
            case "push" when string.IsNullOrEmpty(c.Event):
                return;
            case "push" when c.Kind == "button":
            case "rpn" when c.Kind == "button":
                SendPress(varKey, c, varDef, value, io, announcer);
                handled = true; return;
            case "push":
                if (Can(sim, announcer, c.Label)) PushEvent(sim, c.Event, c.HoldMs ?? DefaultPushMs);
                handled = true; return;
            case "rpn":
                if (!string.IsNullOrWhiteSpace(c.Rpn) && Can(sim, announcer, c.Label))
                    Write(sim, c.Rpn.Replace("{value}", Num(value)));
                handled = true; return;
            default:
                if (string.IsNullOrEmpty(c.Event)) return;
                if (c.Kind == "continuous" && c.Unit == null)
                {
                    // a slider writes its own value; its read-back is sub-step 4's
                    if (!SetInputEvent(sim, announcer, c.Label, c.Event, value)) _writeRefused = true;
                }
                else PickSelector(varKey, varDef, value, A330Write.ToPosition(c, PlanFrom(varKey, toggle: false, io), value), io, announcer);
                handled = true; return;
        }
    }

    /// <summary>A selector's pick. A copy's pick that wrote marks its first row's change as that pick's echo, which the
    /// screen reader said for the copy's combo ([CORE-7]); the first row's own pick is MainForm's echo (its own combo). An
    /// automated pick (announcer suppressed) is not the pilot's: nothing was said, so nothing is muted here; the First
    /// Officer, which says its own pick, arms the echo itself (FoSet's MarkFoEcho).</summary>
    private void PickSelector(string key, SimVarDefinition varDef, double value, A330WritePlan plan, A330PanelIo io, ScreenReaderAnnouncer announcer)
    {
        if (SendPick(key, varDef, value, plan, io, announcer) && plan.Outcome == A330WriteOutcome.Writes
            && !announcer.Suppressed && _sharedReadFirst.TryGetValue(key, out var first))
            _pressEchoUntil[first] = NowMs() + 2L * ReadBackDelayMs;
    }

    partial void ProcessPanelUpdate(string varName, double value, ScreenReaderAnnouncer announcer, ref bool handled)
    {
        // a row a key's state names: the definition announces it itself, with a baseline of its own that every
        // delivery moves (an echo included), so a change back after a press is still a change; MainForm's generic
        // gate is never reached, so it is never a second voice (the row's display followed in MainForm already). The
        // first row of a shared variable is said the same way: a copy's pick marks its change as that pick's echo.
        if (StateRowKeys.Contains(varName) || _sharedReadFirsts.Contains(varName))
        {
            bool echo = IsPressEcho(varName);
            bool seen = _stateBaseline.TryGetValue(varName, out double old);
            _stateBaseline[varName] = value;
            handled = true;
            // a definition that was never reset (a fresh one after an aircraft switch) starts its quiet time here
            if (_quietUntil == long.MinValue) _quietUntil = NowMs() + StartGraceMs;
            if (echo || !seen || Math.Abs(old - value) <= 0.001 || NowMs() < _quietUntil) return;
            if (!GetVariables().TryGetValue(varName, out var row) || !row.IsAnnounced || announcer.Suppressed) return;
            // the generic gate's sentence and call (MainForm.Announcers.cs, the description it builds, then Announce)
            announcer.Announce(row.ValueDescriptions.TryGetValue(row.DescriptionKeyFor(value), out var described)
                ? $"{row.DisplayName}: {described}"
                : FormattableString.Invariant($"{row.DisplayName}: {value}"));
            return;
        }
        switch (varName)
        {
            case "A330_SPDBRK":
            {
                // as the A32NX says its handle (FlyByWireA320Definition.ProcessSimVarUpdate, A32NX_SPOILERS_HANDLE_POSITION):
                // 10 % bands, "Spoilers retracted" / "Spoilers 30 percent" / "Spoilers full", the first reading silent.
                // A muted row (Suppressed) says nothing but still moves the band.
                int band = BandOf(value);
                bool first = _lastSpoilerBand < 0;
                int before = _lastSpoilerBand;
                _lastSpoilerBand = band;
                handled = true;
                bool ownPick = false;
                if (_speedbrakePick is { } pick)
                {
                    // the pilot's own pick is travelling: band changes are silent until the lever reaches the picked
                    // band (the screen reader said the pick) or the quiet runs out
                    if (NowMs() >= pick.until) _speedbrakePick = null;
                    else
                    {
                        ownPick = true;
                        if (band == pick.band) _speedbrakePick = null;
                    }
                }
                if (first || band == before || ownPick || announcer.Suppressed) return;
                announcer.Announce(band == 0 ? "Spoilers retracted"
                    : band == 10 ? "Spoilers full"
                    : $"Spoilers {band * 10} percent");
                return;
            }
            case A330SharedKeys.Flaps:
            {
                int idx = (int)Math.Round(value);
                if (_lastFlapIndex < 0 || idx == _lastFlapIndex) { _lastFlapIndex = idx; handled = true; return; }
                _lastFlapIndex = idx;
                if (idx >= 0 && idx < FlapDetents.Length) announcer.Announce(FlapDetents[idx]);
                handled = true; return;
            }
        }
    }

    partial void FormatPanelDisplay(string varKey, double value, ref string? text)
    {
        switch (varKey)
        {
            case A330SharedKeys.FlapAngle: case A330SharedKeys.SlatAngle: text = $"{value:0} degrees"; return;
            case "A330_GEAR_POS": text = $"{value:0} percent down"; return;
            case A330SharedKeys.Trim: text = FormatTrim(A330PitchTrim.ToCockpit(value)); return;
            case "A330_RUD_TRIM_POS": text = FormatRudderTrim(value); return;
            case "A330_ISIS_BARO": text = FormatStandbyBaro(value); return;
            case "A330_COM1_ACTIVE": case "A330_COM1_STANDBY": case "A330_COM2_ACTIVE": case "A330_COM2_STANDBY":
                text = FormatFrequency(value); return;
            case "A330_XPDR_CODE": text = FormatSquawk(value); return;
            case "A330_LDG_ELEV_FT": text = $"{value:0} feet"; return;
        }
    }

    partial void ResetPanelBaselines(bool contextReset)
    {
        _lastFlapIndex = -1;
        _lastSpoilerBand = -1;
        _speedbrakePick = null;
        _pressEchoUntil.Clear();
        _stateBaseline.Clear();
        _quietUntil = NowMs() + StartGraceMs;
    }
}

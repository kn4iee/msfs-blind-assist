using MSFSBlindAssist.Aircraft;

namespace MSFSBlindAssist.FirstOfficer.IniAirbus;

/// <summary>
/// The control and state keys the iniBuilds A330-200 (MSFS 2024) First Officer uses, kept in one table
/// so the profile, flows and checklists name each control once. The generated map's controls are keyed
/// <c>A330_*</c> (its FS2024 input events, written by position through <c>A330ControlMap.InputFor</c>);
/// the definition's own controls (flaps, spoilers, gear, brakes, autobrake, V-speeds, fuel, altimeter)
/// are the <c>A330_*</c> constants at the bottom.
///
/// Every value below is in the READ domain (what the control's read-back shows), exactly as a panel
/// combo writes it: <c>HandleUIVariableSet</c> translates it into the input the aircraft takes. The
/// values are pinned to the generated map's positions (IniAirbusFoTests pins each one against the map's
/// own label), and every position the First Officer writes is proven in the map, measured by plan 06 where the map is
/// silent (IniAirbusReadBackTests.MeasuredMapWrites, dated), or listed, with its reason, in
/// IniAirbusReadBackTests.AwaitingProof for Task 4 to prove. A continuous row (landing elevation and the four lighting
/// scene knobs) has no positions, so it has no position to prove, and that is why the proof gate passes its writes.
///
/// Left to the Captain, so with no write key here at all: the fire handles and agents, gear,
/// parking brake. (The ADIRS mode selectors are the First Officer's since plan 06: <see cref="IrsModeReads"/>.)
///
/// FIRE TESTS: the APU and engine fire tests are the First Officer's, as the Fenix's are. Measured 2026-11-30 on the
/// ground (plan 06, the owner's run): each key's _Push held lit its test (<see cref="EngFireTestRead"/>,
/// <see cref="ApuFireTestRead"/>) with the master warning and its ECAM page, and its _Release cleared them. Each is held
/// for the map's hold, as the panel's own press holds it, and read back on its test's state during the hold
/// (<see cref="StateReads"/>).
///
/// GROUND SPOILERS AND FLAP LEVER: the arm and the disarm (<see cref="SpoilersArmed"/>) and the flap lever
/// (<see cref="Flaps"/>) are the First Officer's. Measured 2026-11-30 on the ground (plan 06 Task 4) through the First
/// Officer's own route, the definition's calculator SPOILERS_ARM_ON / _OFF and FLAPS_SET: each set INI_SPOILERS_ARMED or
/// FLAPS HANDLE INDEX within 2 s (the lever at every detent, 0 to 4), and the executor reads the write back there. The
/// flap schedule waits on its gates (<see cref="FlapWriteMeasured"/>, <see cref="FlapSpeedsMeasured"/>).
///
/// ENGINE MASTERS AND MODE SELECTOR (2026-10-28): the First Officer starts and shuts down the engines.
/// Measured 2026-11-19 on the ground: the masters' input event takes the position by value (1 ON, 0 OFF
/// on INI_MIXTURE_RATIOn_HANDLE), the selector's 2 / 1 is IGN START / NORM, and an engine 2 start on APU
/// bleed with these writes reached ENGINE_2_AVAIL (tools/a330-gen). A master is still pressed only when
/// INI_MIXTURE_RATIOn_HANDLE differs. The First Officer's own start flow is not yet flown. Every master
/// and selector write is read back, and one that does not take stops the flow.
/// </summary>
public sealed class IniAirbusKeys
{
    public required string Title { get; init; }

    /// <summary>
    /// The automatic flap schedule's first gate (spec D6, the "Auto-manage flaps" setting): the flap lever's write
    /// measured through the First Officer's route and read back. True: measured 2026-11-30 on the ground (plan 06
    /// Task 4), the panel's calculator FLAPS_SET moved FLAPS HANDLE INDEX to 1 at once and back to 0 within 2 s, and to
    /// 2, 3 and 4 within 2 s that evening. The schedule's second gate is <see cref="FlapSpeedsMeasured"/>; with either
    /// false the automation manager writes nothing, whatever the setting, and the speeds are not polled. After Start's
    /// take-off flaps and After Landing's flaps up write the lever whatever this says: the gate is the schedule's alone.
    /// </summary>
    public bool FlapWriteMeasured { get; private set; } = true;

    /// <summary>These keys with <see cref="FlapWriteMeasured"/> set (the tests' pure-logic run of the flag on).</summary>
    internal IniAirbusKeys WithFlapWriteMeasured(bool measured)
    {
        var copy = (IniAirbusKeys)MemberwiseClone();
        copy.FlapWriteMeasured = measured;
        return copy;
    }

    /// <summary>
    /// The automatic flap schedule's second gate, spec D6's other condition: whether the F, S and green dot speeds it turns
    /// on (<see cref="FSpeed"/>, <see cref="SSpeed"/>, <see cref="GreenDot"/>: FCPC_F_SPEED, FCPC_S_SPEED, FMGEC_GD_SPD) are
    /// live in flight. False: they read 147, 173 and 209 kt on the ground (plan 04's evidence), and plan 11 measures them in
    /// flight. The automation manager moves the lever only with the setting on and both this and
    /// <see cref="FlapWriteMeasured"/> true, and the speeds are not polled until then.
    /// </summary>
    public bool FlapSpeedsMeasured { get; private set; }

    /// <summary>These keys with <see cref="FlapSpeedsMeasured"/> set (the tests' pure-logic run of the gate on).</summary>
    internal IniAirbusKeys WithFlapSpeedsMeasured(bool measured)
    {
        var copy = (IniAirbusKeys)MemberwiseClone();
        copy.FlapSpeedsMeasured = measured;
        return copy;
    }

    /// <summary>
    /// The registered key that reads VFE next (the VFE of the next flap configuration), or null where none is known.
    /// Null on this aircraft: plan 10 finds its variable. The flap schedule's extension holds while VFE next is
    /// unread, as the FlyByWire managers' does, so with null the approach extends nothing.
    /// </summary>
    public string? VfeNextRead { get; private set; }

    /// <summary>These keys with <see cref="VfeNextRead"/> set (the tests' stand-in read).</summary>
    internal IniAirbusKeys WithVfeNextRead(string? key)
    {
        var copy = (IniAirbusKeys)MemberwiseClone();
        copy.VfeNextRead = key;
        return copy;
    }

    // ---- Engines ----
    /// <summary>The engine masters, index 0 = engine 1 (1 On, 0 Off).</summary>
    public required IReadOnlyList<string> EngineMasters { get; init; }
    /// <summary>The engine mode / start selector (0 Crank, 1 Norm, 2 IGN START).</summary>
    public required string EngineModeSelector { get; init; }
    /// <summary>The aircraft's own ENGINE_n_AVAIL reads, index 0 = engine 1 (1 = the E/WD's green AVAIL).</summary>
    public required IReadOnlyList<string> EngineAvail { get; init; }
    /// <summary>The order the First Officer starts the engines in, one at a time.</summary>
    public required IReadOnlyList<int> StartOrder { get; init; }

    public const int ModeCrank = 0, ModeNorm = 1, ModeIgnStart = 2;

    /// <summary>The predictive windshear switch's positions (measured in flight 2026-11-22: 1 shows the E/WD memo PRED W/S OFF).</summary>
    public const int PwsAuto = 0, PwsOff = 1;

    /// <summary>The pressurization MODE SEL pushbutton's positions, read from its own INI_CABIN_MAN_PRESS (measured
    /// 2026-11-28: one press moved it 0 to 1, MANUAL, the next back to 0). It toggles, so it is pressed only when
    /// its read is known and differs.</summary>
    public const int PressAuto = 0, PressManual = 1;

    /// <summary>The dome lights' CTL TOGGLE (0 On, 1 Off: both proven 2026-11-29, the simulator's dome lights at 100 and
    /// 0), and DOME LTS at Bright (<see cref="DomeLtsBright"/>, 1: the dome lights at 100) and at Dim (<see cref="DomeLtsDim"/>,
    /// 2: the dome lights at 30), both proven 2026-11-29.</summary>
    public const int DomeOn = 0, DomeOff = 1, DomeLtsBright = 1, DomeLtsDim = 2;

    // ---- Electrical ----
    public required IReadOnlyList<string> Batteries { get; init; }          // 1 = Auto (on), 0 = Off
    /// <summary>The external power pushbuttons, A and B: the First Officer switches both ON at power-up when external power is
    /// available (each on its own step), and all OFF.</summary>
    public required IReadOnlyList<string> ExtPower { get; init; }           // 1 = On, 0 = Off
    /// <summary>The external power AVAIL lamp (1 lit).</summary>
    public required string ExtPowerAvailLamp { get; init; }

    // ---- APU ----
    public required string ApuMaster { get; init; }                          // 1 On, 0 Off
    public required string ApuStart { get; init; }                           // a press
    public required string ApuAvailLamp { get; init; }                       // INI_APU_AVAILABLE, 1 lit
    public required string ApuBleed { get; init; }                           // 1 On, 0 Off

    // ---- Fuel ----
    /// <summary>Every fuel pump pushbutton, with its read in ON and OFF: the wing pumps read their L:var
    /// (1 On, 0 Off), but the two centre-tank pumps move no L:var and are read from their own input
    /// event, where 0 = On and 1 = Off (measured, the map).</summary>
    public required IReadOnlyList<(string Key, int On, int Off)> FuelPumps { get; init; }

    // ---- Air ----
    public required IReadOnlyList<string> Packs { get; init; }               // 1 On
    public required string CrossBleed { get; init; }                         // 0 Shut, 1 Auto, 2 Open
    public required string PackFlow { get; init; }                           // 0 Low, 1 Normal, 2 High
    public required IReadOnlyList<string> HotAir { get; init; }              // 1 On
    /// <summary>The pressurization mode pushbutton (PressAuto, PressManual).</summary>
    public required string PressMode { get; init; }

    // ---- ADIRS / oxygen ----
    /// <summary>The IRS mode selectors (0 Off, 1 Nav). The First Officer's since plan 06, as the Fenix's: NAV by value measured
    /// 2026-11-19 through the calculator (AwaitingProof until BA's own route is seen); each reads its own INI_IRSn_STATE.</summary>
    public required IReadOnlyList<string> IrsModeReads { get; init; }
    public required string CrewOxygen { get; init; }                         // 1 On, 0 Off

    // ---- Lights and signs ----
    public required string Strobe { get; init; }                             // 0 On, 1 Auto, 2 Off
    public required string Beacon { get; init; }                             // 1 On
    public required string WingLights { get; init; }                         // 1 On
    public required string NavLogo { get; init; }                            // 1 = system 1 on, 2 Off
    public required string RunwayTurnoff { get; init; }                      // 1 On
    public required string NoseLight { get; init; }                          // 0 T.O, 1 Taxi, 2 Off
    /// <summary>The landing lights: one switch for both (1 On, 0 Off).</summary>
    public required string LandingLight { get; init; }
    public required string SeatBelts { get; init; }                          // 1 On, 0 Off
    public required string NoSmoking { get; init; }                          // 0 On, 1 Auto, 2 Off
    public required string EmerExit { get; init; }                           // 0 On, 1 Armed, 2 Off
    /// <summary>The dome lights' switch, the aircraft's CTL TOGGLE (<see cref="DomeOn"/>, <see cref="DomeOff"/>; 2 has no
    /// name and leaves them off too). Their brightness is <see cref="DomeLts"/>'s.</summary>
    public required string Dome { get; init; }
    /// <summary>DOME LTS, the dome lights' brightness (0 Storm, 1 Bright, 2 Dim; Bright and Dim proven 2026-11-29).</summary>
    public required string DomeLts { get; init; }
    public required string AnnLights { get; init; }                          // 0 Test, 1 Bright, 2 Dim
    public required string StbyCompassLight { get; init; }                   // 1 On
    public required IReadOnlyList<string> Wipers { get; init; }              // 0 Off

    // ---- Cockpit setup checks (Preflight) ----
    /// <summary>The two engine FADEC ground power switches, index 0 = engine 1 (0 Off, 1 On). READ ONLY: each sits under a
    /// guard that BA's writes never open, so the First Officer only checks them and reminds the Captain (never in
    /// <see cref="WriteKeys"/>).</summary>
    public required IReadOnlyList<string> FadecGroundPower { get; init; }
    /// <summary>The landing elevation knob, a continuous row (0 = AUTO, up to 100): written with 0 by its input event.</summary>
    public required string LdgElev { get; init; }
    public const int LdgElevAuto = 0;
    /// <summary>The trim tank MODE push-button (0 Auto, 1 Forward); it toggles, so it is pressed only when its read differs.</summary>
    public required string TrimTankMode { get; init; }
    /// <summary>The trim tank FEED selector (0 Isolation, 1 Auto, 2 Open). READ ONLY: it moves only with its guard open
    /// (INI_TRIM_TANK_SELECTOR_GUARD reads 1) and BA's writes never open guards, so it is a Captain reminder.</summary>
    public required string TrimTankFeed { get; init; }
    public const int TrimTankFeedAuto = 1;
    /// <summary>The anti-skid and nose wheel steering switch (0 Off, 1 On).</summary>
    public required string AntiSkid { get; init; }
    /// <summary>The switching panel's selectors with the position each has at Norm (the map's own labels: the captain's EFIS DMC
    /// selector puts Norm at 0 and the first officer's at 2, and the ECAM DMC selector's centre is Auto).</summary>
    public required IReadOnlyList<(string Key, int Norm)> SwitchingPanel { get; init; }

    // ---- Reads that cannot show a write ----
    /// <summary>
    /// The controls the First Officer writes whose read cannot show that a write landed: the two centre tank pumps read
    /// their own input event (the last value written, whether the switch moved or not). (The first officer's wiper reads
    /// FO_WIPER_SWITCH, which follows the switch, and altitude reporting reads its own input event because the aircraft
    /// models no other state for it: both measured 2026-12-01, and both read back.) A write to one is
    /// never read back: it is said "sent, not confirmed", and the evaluator reads the control as unread, so nothing is
    /// "Already set" and no checklist line is ticked from it. Neither has a read elsewhere in the app yet (the FUEL
    /// page).
    /// </summary>
    public required IReadOnlyList<string> EchoReads { get; init; }

    // ---- Controls not every aircraft has ----
    /// <summary>
    /// The controls the First Officer writes that not every aircraft this profile flies has: the two centre tank pumps.
    /// Measured 2026-12-03: the A330-300 (RR) listed no input event for either (AIRLINER_FUEL_CTR_L, AIRLINER_FUEL_CTR_R;
    /// its six wing pumps are there), while the A330-200 lists both. On an aircraft whose complete list of input events
    /// lacks one (<c>IniA330Definition.IsFitted</c>), a write to it sends nothing, says nothing and counts as done, the
    /// pump lines read from the other pumps alone, and a flow step that writes nothing else passes without a word.
    /// ONLY a control named here may ever be left out like that (<see cref="LeftOut"/>). Any other control whose input
    /// event is missing is refused aloud as before, so an event renamed by an aircraft update is never passed over in
    /// silence: a control joins this list only once an aircraft is measured without it.
    /// </summary>
    public required IReadOnlyList<string> VariantControls { get; init; }

    /// <summary>
    /// True when <paramref name="key"/> is to be left out: it is declared in <see cref="VariantControls"/> and the loaded
    /// aircraft does not have it (<paramref name="fitted"/>, asked of nothing else). The one rule the executor, the
    /// evaluator and the flows share.
    /// </summary>
    public bool LeftOut(string key, Func<string, bool> fitted) => VariantControls.Contains(key) && !fitted(key);

    // ---- Reads elsewhere ----
    /// <summary>
    /// The controls the First Officer writes whose state is read on another registered key, write key to read key: the
    /// key's map read is no read of the switch (recorder ground control's is its own input event), and the aircraft keeps
    /// the state elsewhere. The evaluator reads the control there (<see cref="IniAirbusStateEvaluator"/>), so a step is
    /// "Already set" and a line ticks from that state, and the executor reads a write of it back there; a held test key's
    /// (the fire tests') during its hold, lit at 1. Each is a First Officer read, OnRequest and silent, polled by the
    /// window. Measured 2026-11-30 on the ground (plan 06, the owner's run): INI_GND_CTL followed recorder ground control
    /// both ways within 2 s; INI_ENG_FIRE_TEST and INI_APU_FIRE_TEST read 1 while their key was held and 0 once released.
    /// </summary>
    public required IReadOnlyDictionary<string, string> StateReads { get; init; }

    /// <summary>The key a write of <paramref name="key"/> is read back on: its state read (<see cref="StateReads"/>), or the
    /// control's own row.</summary>
    public string ReadKeyOf(string key) => StateReads.TryGetValue(key, out var read) ? read : key;

    /// <summary>The read a write of <paramref name="value"/> to <paramref name="key"/> is read back on, and the value that read
    /// must show: the control's own read at the value written (<see cref="ReadKeyOf"/>), but for the cockpit door switch, whose
    /// write is read back on the DOOR (<see cref="CockpitDoorOpen"/>): Lock is done when the door reads Closed (0) and Unlock
    /// when it reads Open (1). The switch itself may spring back to Norm by itself, which only the owner's sim check can tell,
    /// so reading it could fail a write that worked. The door moves after its switch, so its read is waited for in a window
    /// of its own (<see cref="IniAirbusActionExecutor.DoorReadBackMs"/>).</summary>
    public (string Read, double Wanted) ReadBackOf(string key, int value) =>
        key == CockpitDoorLock && value == DoorLockPosition ? (CockpitDoorOpen, 0)
        : key == CockpitDoorLock && value == DoorUnlockPosition ? (CockpitDoorOpen, 1)
        : (ReadKeyOf(key), value);

    // ---- Cockpit door ----
    /// <summary>The cockpit door switch (0 Unlock, 1 Norm, 2 Lock: both written positions proven 2026-11-29: a set of 2 closed
    /// the door, a set of 0 opened it, and Norm left it as it was).</summary>
    public required string CockpitDoorLock { get; init; }
    public const int DoorUnlockPosition = 0, DoorLockPosition = 2;
    /// <summary>The cockpit door's own state (INI_COCKPIT_DOOR_OPEN: 0 Closed, 1 Open, proven; read only).</summary>
    public const string CockpitDoorOpen = "A330_CKPT_DOOR_OPEN";

    // ---- Cockpit lighting scenes ----
    /// <summary>The integral light knobs (the main knob and the FCU's), continuous rows, 0 to 100.</summary>
    public required IReadOnlyList<string> IntegralKnobs { get; init; }
    /// <summary>The flood light knobs (the main panel's and the pedestal's), continuous rows, 0 to 100.</summary>
    public required IReadOnlyList<string> FloodKnobs { get; init; }

    /// <summary>The A32NX First Officer's four lighting scenes (FbwA320ActionExecutor.CockpitLightScene), by the step each
    /// belongs to.</summary>
    public enum LightScene { DayPrep, DimFlight, ParkingBright, Off }

    /// <summary>The integral and flood levels of a scene: the A32NX's (its own code calls them tunable in-sim).</summary>
    public static (int Integral, int Flood) SceneLevels(LightScene scene) => scene switch
    {
        LightScene.DayPrep => (100, 50),
        LightScene.DimFlight => (50, 30),
        LightScene.ParkingBright => (100, 50),
        _ => (0, 0),
    };

    /// <summary>A scene's writes, in order: the integral knobs at its integral level, then the flood knobs at its flood
    /// level. The annunciator, dome and compass lights have their own steps.</summary>
    public IReadOnlyList<(string Key, int Value)> SceneWrites(LightScene scene)
    {
        var (integral, flood) = SceneLevels(scene);
        return IntegralKnobs.Select(k => (k, integral)).Concat(FloodKnobs.Select(k => (k, flood))).ToList();
    }

    /// <summary>INI_GND_CTL, recorder ground control's own state (0 Auto, 1 On), the First Officer's read of
    /// <see cref="CvrGndCtl"/>.</summary>
    public const string GndCtlRead = IniA330Definition.FoGndCtlKey;

    // ---- Recorders ----
    /// <summary>RCDR GND CTL (0 Auto, 1 On). Its map read is its own input event; the First Officer reads the switch on
    /// <see cref="GndCtlRead"/> (<see cref="StateReads"/>).</summary>
    public required string CvrGndCtl { get; init; }

    // ---- Anti-ice ----
    /// <summary>Engine anti-ice, index 0 = engine 1 (1 On).</summary>
    public required IReadOnlyList<string> EngAntiIce { get; init; }
    public required string WingAntiIce { get; init; }

    // ---- EFIS / FCU ----
    public required string CaptFd { get; init; }                             // 1 On
    public required string FoFd { get; init; }
    public required string CaptLs { get; init; }                             // 1 On
    public required string FoLs { get; init; }
    /// <summary>The captain's altimeter unit (0 inches, 1 hectopascals).</summary>
    public required string CaptBaroUnit { get; init; }
    /// <summary>The FCU's speed, heading and altitude knob pushes (the definition's own FCU buttons, plan 05: each pulses
    /// its press flag through the calculator). Before Start pushes them, as the Headwind A330 does.</summary>
    public required string FcuSpeedPush { get; init; }
    public required string FcuHeadingPush { get; init; }
    public required string FcuAltitudePush { get; init; }

    /// <summary>
    /// The momentary keys whose result the app reads nothing of yet: the FCU's knob pushes. Of plan 05's managed reads
    /// only the speed's is registered (A330_M_SPD_MANAGED, INI_SPEED_MANAGED, the FMA's); the heading and the altitude have
    /// none. Measured 2026-11-30 on the ground before any take-off speeds were in (plan 06 Task 4): the speed push moved
    /// nothing readable (INI_SPEED_MANAGED, INI_FCU_SPD_DOT, INI_FCU_SPD_DASHED and INI_managed_speed read 0 before and
    /// after), as a managed-speed push has nothing to manage then. So a press of one is said "sent, not confirmed", as a
    /// write to an <see cref="EchoReads"/> control is, never "set". The fire tests are read back on their test's state
    /// during their hold (<see cref="StateReads"/>). The other momentary keys (APU START, T.O CONFIG, CALL ALL, the rudder
    /// trim reset) are the step itself, as on the other Airbus profiles.
    /// </summary>
    public required IReadOnlyList<string> PressesNotReadBack { get; init; }

    // ---- Transponder / weather ----
    public required string XpdrMode { get; init; }                           // 0 Stby, 1 Auto, 2 On
    public required string TcasMode { get; init; }                           // 0 Stby, 1 TA, 2 TA/RA
    public required string TcasTraffic { get; init; }                        // 1 All
    public required string AltReporting { get; init; }                       // 1 On
    public required string WxSystem { get; init; }                           // 0 system 1, 1 Off, 2 system 2
    public required string Pws { get; init; }                                // 0 Auto, 1 Off (PwsAuto, PwsOff)

    // ---- ECAM ----
    /// <summary>The system display's page read (INI_ECAM_ACTIVE_PAGE).</summary>
    public required string EcamPageRead { get; init; }
    /// <summary>Page key prefix: the ECP keys (<c>A330_ECAM_DOOR</c>, pushed).</summary>
    public required string EcamKeyPrefix { get; init; }

    // ---- Tests and calls ----
    /// <summary>The T.O CONFIG key: an ECAM-panel key in the probed set, so the First Officer's.</summary>
    public required string TakeoffConfigTest { get; init; }
    /// <summary>The cabin CALL ALL push key.</summary>
    public required string CabinCallAll { get; init; }
    /// <summary>The engine fire test key: ONE on this aircraft (INI_ENG1_FIRE_TEST and INI_ENG2_FIRE_TEST stayed 0 while it
    /// was held, 2026-11-30).</summary>
    public required string EngFireTest { get; init; }
    /// <summary>The APU fire test key (AIRLINER_APU_AGENT_TEST).</summary>
    public required string ApuFireTest { get; init; }
    /// <summary>INI_ENG_FIRE_TEST and INI_APU_FIRE_TEST, each 1 while its test runs: the First Officer's reads of
    /// <see cref="EngFireTest"/> and <see cref="ApuFireTest"/>.</summary>
    public const string EngFireTestRead = IniA330Definition.FoEngFireTestKey, ApuFireTestRead = IniA330Definition.FoApuFireTestKey;
    /// <summary>The rudder trim's RESET push key (plan 04's Trim Reset: one set of its press value through its input
    /// event; the trim angle follows it with the hydraulics on, measured 2026-11-29).</summary>
    public required string RudderTrimReset { get; init; }

    /// <summary>What INI_AUTOBRAKE_LEVEL reads at MAX (0 off, 1 low, 2 medium, 3 max).</summary>
    public const int AutobrakeMax = 3;

    // ---- The definition's own controls ----
    /// <summary>FLAPS HANDLE INDEX, 0 Up .. 4 Full: the First Officer writes it through the definition's calculator
    /// FLAPS_SET and reads it back here (every detent measured 2026-11-30; After Start writes the plan's take-off flaps,
    /// After Landing 0).</summary>
    public const string Flaps = "A330_FLAPS";
    /// <summary>INI_SPOILERS_ARMED, 1 armed (the stock SPOILERS ARMED stays 0): the First Officer writes it through the
    /// definition's calculator SPOILERS_ARM_ON / _OFF and reads it back here (measured 2026-11-30).</summary>
    public const string SpoilersArmed = "A330_SPLR_ARM";
    public const string SpeedBrake = "A330_SPDBRK";           // INI_SPOILERS_HANDLE_POSITION, 0 retracted to 1 full (read only)
    public const string GearLever = "A330_GEAR";            // INI_GEAR_HANDLE_STATUS 1 Down (read only)
    public const string GearNose = "A330_GEAR_POS";           // GEAR CENTER POSITION, percent
    public const string GearLeft = IniA330Definition.FoGearLeftKey;
    public const string GearRight = IniA330Definition.FoGearRightKey;
    public const string ParkingBrake = "A330_PARKBRK";        // INI_PARKING_BRAKE_STATUS 1 Set (read only)
    public const string Autobrake = "A330_AUTOBRAKE";         // INI_AUTOBRAKE_LEVEL (see AutobrakeMax)
    public const string V1 = IniA330Definition.TakeoffV1Key, VR = IniA330Definition.TakeoffVrKey, V2 = IniA330Definition.TakeoffV2Key;
    public const string FuelTotalLb = "A330_FUEL_TOTAL_LB";
    public const string WeightMetric = "A330_IS_METRIC";      // INI_IS_METRIC, 1 kilograms
    public const string BaroMb = "A330_BARO_FRESH";           // KOHLSMAN SETTING MB:1
    public const string BaroMode = "A330_BARO_MODE_FRESH";    // XMLVAR_Baro1_Mode, 2/3 = STD
    public const string Eng1Avail = IniA330Definition.FoEng1AvailKey, Eng2Avail = IniA330Definition.FoEng2AvailKey;
    /// <summary>The simulator's engine covers (A:COVER ON:1, 1 = on): read only; the Engine Start flow stops while they read on.</summary>
    public const string EngineCovers = IniA330Definition.FoEngineCoversKey;
    public const string ApuFlap = IniA330Definition.FoApuFlapKey;
    /// <summary>The flap schedule's F, S and green dot speeds (knots; 0 where the aircraft has none).</summary>
    public const string FSpeed = IniA330Definition.FoFSpeedKey, SSpeed = IniA330Definition.FoSSpeedKey,
        GreenDot = IniA330Definition.FoGreenDotKey;

    /// <summary>The key of a system-display page (ENG, APU, DOOR, STS).</summary>
    public string EcamKey(string page) => EcamKeyPrefix + page;

    /// <summary>Engine <paramref name="n"/>'s master key (1-based).</summary>
    public string Master(int n) => EngineMasters[n - 1];

    /// <summary>The system-display pages the First Officer selects. The number INI_ECAM_ACTIVE_PAGE reads for each is the
    /// map's, as its key selects it (<c>IniA330Definition.FoEcamPage</c>); the map names none for STS, so its press is
    /// read back by its measured page, <see cref="EcamStatusPage"/> (<see cref="MeasuredEcamPage"/>).</summary>
    public static readonly IReadOnlyList<string> EcamPages = new[] { "ENG", "APU", "DOOR", "STS" };

    /// <summary>What INI_ECAM_ACTIVE_PAGE reads with the status page showing: 14, measured 2026-11-30 on the ground (plan 06
    /// Task 4): AIRLINER_ECAM_STS pushed and released took it from 11 (door) to 14, the number the page row names Status.
    /// The generated map (plan 04's) names no page for that key, and stays as it is.</summary>
    public const int EcamStatusPage = 14;

    /// <summary>The page measured for an ECAM key the generated map names no page for (STS: <see cref="EcamStatusPage"/>),
    /// or null. Only where the map is silent: the map's own page always comes first.</summary>
    public static int? MeasuredEcamPage(string page) => page == "STS" ? EcamStatusPage : null;

    private static string[] Of(params string[] s) => s.Select(x => "A330_" + x).ToArray();

    public static readonly IniAirbusKeys A330 = new()
    {
        Title = "First Officer — iniBuilds A330",
        // measured on the ground 2026-11-19; the First Officer's start flow not yet flown (see the class summary)
        EngineMasters = Of("ENG1_MASTER", "ENG2_MASTER"),
        EngineModeSelector = "A330_ENG_MODE",
        EngineAvail = new[] { Eng1Avail, Eng2Avail },
        // engine 1 first, as the simulator's engines start and every other Airbus First Officer
        StartOrder = new[] { 1, 2 },
        Batteries = Of("BAT1", "BAT2", "APU_BAT"),
        ExtPower = Of("EXT_A", "EXT_B"),
        ExtPowerAvailLamp = "A330_EXT_A_LAMP1",
        ApuMaster = "A330_APU_MASTER",
        ApuStart = "A330_APU_START",
        // APU START's lamps are START (1) and AVAILABLE (2)
        ApuAvailLamp = "A330_APU_START_LAMP2",
        ApuBleed = "A330_APU_BLEED",
        FuelPumps = Of("FUEL1L1", "FUEL1L2", "FUEL1LSTBY", "FUEL2R1", "FUEL2R2", "FUEL2RSTBY").Select(x => (x, 1, 0))
            .Concat(Of("FUEL_CTR_L", "FUEL_CTR_R").Select(x => (x, 0, 1))).ToArray(),
        Packs = Of("PACK1", "PACK2"),
        CrossBleed = "A330_XBLEED",
        PackFlow = "A330_PACK_FLOW",
        HotAir = Of("HOT_AIR1", "HOT_AIR2"),
        PressMode = "A330_PRESS_MODE",
        IrsModeReads = Of("IRS1_MODE", "IRS2_MODE", "IRS3_MODE"),
        CrewOxygen = "A330_CREW_OXY",
        Strobe = "A330_STROBE",
        Beacon = "A330_BEACON",
        WingLights = "A330_WING_LT",
        NavLogo = "A330_NAV_LOGO",
        RunwayTurnoff = "A330_RWY_TURNOFF",
        NoseLight = "A330_NOSE_LT",
        LandingLight = "A330_LANDING_LT",
        SeatBelts = "A330_SEAT_BELTS",
        NoSmoking = "A330_NO_SMOKING",
        EmerExit = "A330_EMER_EXIT_LT",
        Dome = "A330_DOME",
        DomeLts = "A330_STORM_LT",
        AnnLights = "A330_ANN_LT",
        StbyCompassLight = "A330_STBY_COMPASS_LT",
        CockpitDoorLock = "A330_CKPT_DOOR_LOCK",
        IntegralKnobs = Of("INTEG_LT", "FCU_INTEG_LT"),
        FloodKnobs = Of("MAIN_PNL_FLOOD_LT", "PED_FLOOD_LT"),
        FadecGroundPower = Of("FADEC1", "FADEC2"),
        LdgElev = "A330_LDG_ELEV",
        TrimTankMode = "A330_FUEL_TRIM_MODE",
        TrimTankFeed = "A330_TRIM_TANK_FEED",
        AntiSkid = "A330_ANTISKID",
        SwitchingPanel = new[]
        {
            ("A330_ATT_HDG", 1), ("A330_AIR_DATA", 1), ("A330_AUDIO_SW", 1), ("A330_FM_SW", 1), ("A330_ECAM_ND_XFR", 1),
            ("A330_EFIS_DMC", 0), ("A330_FO_EFIS_DMC", 2), ("A330_ECAM_DMC", 1),
        },
        Wipers = Of("CPT_WIPER", "FO_WIPER"),
        // the first officer's wiper reads FO_WIPER_SWITCH, which follows the switch (measured 2026-12-01 on the ground: Slow
        // took it 0 to 1 and started WIPER_ANIMATION_FO, Off took it back and stopped it): read back there, no echo
        // Altitude reporting (A330_XPDR_ALT_RPTG) is no echo read although its map read is its own input event
        // (B:AIRLINER_TCAS_ALT): measured 2026-12-01 on the ground, powered, with the transponder On, TRANSPONDER STATE:1 read
        // 4 (ALT) and switching altitude reporting Off changed no L:var at all and left TRANSPONDER STATE at 4. The aircraft
        // models nothing else for the switch (the transponder reports ALT whatever it says), so that input value is the only
        // state it has, and the First Officer reads it as the Fenix reads its own switch.
        EchoReads = Of("FUEL_CTR_L", "FUEL_CTR_R"),
        // measured 2026-12-03: the A330-300 (RR) lists neither centre pump's input event
        VariantControls = Of("FUEL_CTR_L", "FUEL_CTR_R"),
        StateReads = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // measured 2026-11-30 on the ground (plan 06, the owner's run)
            ["A330_CVR_GND_CTL"] = GndCtlRead,
            ["A330_ENG_FIRE_TEST"] = EngFireTestRead,
            ["A330_APU_FIRE_TEST"] = ApuFireTestRead,
        },
        CvrGndCtl = "A330_CVR_GND_CTL",
        EngAntiIce = Of("ENG1_ANTI_ICE", "ENG2_ANTI_ICE"),
        WingAntiIce = "A330_WING_ANTI_ICE",
        CaptFd = "A330_CPT_FD",
        FoFd = "A330_FO_FD",
        CaptLs = "A330_CPT_LS",
        FoLs = "A330_FO_LS",
        CaptBaroUnit = "A330_CPT_BARO_UNIT",
        FcuSpeedPush = "A330_SPD_PUSH",
        FcuHeadingPush = "A330_HDG_PUSH",
        FcuAltitudePush = "A330_ALT_PUSH",
        PressesNotReadBack = Of("SPD_PUSH", "HDG_PUSH", "ALT_PUSH"),
        XpdrMode = "A330_XPDR_MODE",
        TcasMode = "A330_TCAS_MODE",
        TcasTraffic = "A330_TCAS_TRAFFIC",
        AltReporting = "A330_XPDR_ALT_RPTG",
        WxSystem = "A330_WX_SYS",
        Pws = "A330_WX_PWS",
        EcamPageRead = "A330_ECAM_PAGE",
        EcamKeyPrefix = "A330_ECAM_",
        // T.O CONFIG (AIRLINER_ECAM_TOCONFIG) is an ECAM-panel key, in the probed set (the not-probed list is masters,
        // start selector, ADIRS, IR/ADR, fire handles and agents, IDG, RAT, gear, parking brake). The fire tests,
        // AIRLINER_ENGINE_FIRE_TEST and AIRLINER_APU_AGENT_TEST, are in the family the generator never probed: plan 06
        // measured them on 2026-11-30 (each held press lit its test and nothing more, and its release cleared it), so
        // they are the First Officer's (the class summary).
        TakeoffConfigTest = "A330_TO_CONFIG",
        CabinCallAll = "A330_CALL_ALL",
        EngFireTest = "A330_ENG_FIRE_TEST",
        ApuFireTest = "A330_APU_FIRE_TEST",
        RudderTrimReset = "A330_RUD_TRIM_RESET",
    };

    /// <summary>Every key the First Officer may WRITE (IniAirbusFoTests: each is a registered, writable
    /// control of the definition).</summary>
    public IEnumerable<string> WriteKeys()
    {
        foreach (var k in EngineMasters) yield return k;
        yield return EngineModeSelector;
        foreach (var k in IrsModeReads) yield return k;
        foreach (var k in Batteries) yield return k;
        foreach (var k in ExtPower) yield return k;
        yield return ApuMaster; yield return ApuStart; yield return ApuBleed;
        foreach (var f in FuelPumps) yield return f.Key;
        foreach (var k in Packs) yield return k;
        yield return CrossBleed; yield return PackFlow;
        foreach (var k in HotAir) yield return k;
        yield return PressMode;
        yield return CrewOxygen;
        yield return Strobe; yield return Beacon; yield return WingLights; yield return NavLogo;
        yield return RunwayTurnoff; yield return NoseLight; yield return LandingLight;
        yield return SeatBelts; yield return NoSmoking; yield return EmerExit;
        yield return Dome; yield return DomeLts; yield return AnnLights; yield return StbyCompassLight;
        yield return CockpitDoorLock;
        foreach (var k in IntegralKnobs) yield return k;
        foreach (var k in FloodKnobs) yield return k;
        foreach (var k in Wipers) yield return k;
        // the setup checks: the guarded FADEC switches and the trim tank feed are read only, never written
        yield return LdgElev; yield return TrimTankMode; yield return AntiSkid;
        foreach (var (k, _) in SwitchingPanel) yield return k;
        yield return CvrGndCtl;
        foreach (var k in EngAntiIce) yield return k;
        yield return WingAntiIce;
        yield return CaptFd; yield return FoFd; yield return CaptLs; yield return FoLs;
        yield return FcuSpeedPush; yield return FcuHeadingPush; yield return FcuAltitudePush;
        yield return XpdrMode; yield return TcasMode; yield return TcasTraffic; yield return AltReporting;
        yield return WxSystem; yield return Pws;
        foreach (var page in EcamPages) yield return EcamKey(page);
        yield return TakeoffConfigTest;
        yield return EngFireTest; yield return ApuFireTest;
        yield return CabinCallAll;
        yield return RudderTrimReset;
        yield return Autobrake;
        yield return SpoilersArmed;
        yield return Flaps;
    }
}

using MSFSBlindAssist.FirstOfficer.Airbus;
using MSFSBlindAssist.FirstOfficer.Models;

namespace MSFSBlindAssist.FirstOfficer.IniAirbus;

using Item = Models.ChecklistItem<IniAirbusActionExecutor, IniAirbusStateEvaluator>;
using Group = Models.ChecklistGroup<IniAirbusActionExecutor, IniAirbusStateEvaluator>;
using CheckFn = System.Func<IniAirbusActionExecutor, IniAirbusStateEvaluator, System.Threading.Tasks.Task>;
using S = IniAirbusStateEvaluator;

/// <summary>
/// iniBuilds A330-200 First Officer checklists: the action groups that mirror
/// <see cref="IniAirbusFlowDefinitions"/> (a line's CheckAction fires the SAME write its flow step
/// does, through <see cref="IniAirbusActionExecutor"/>), interleaved with the action-free read-backs
/// (<c>*_CL</c>, FO-3).
///
/// READ-BACK SOURCE: the Airbus normal checklist — the A320-family card of November 2021, which Airbus
/// harmonised with the A330 card line for line (Cockpit Preparation, Before Start, After Start, Taxi with
/// the T.O memo, Line-up, Approach, Landing with the LDG memo, After Landing, Parking, Securing) — in the
/// exact ids, order and words the Headwind A330 / A32NX / Fenix profiles carry (FOA-8,
/// docs/invariants/first-officer-airbus.md, with the owner's choices recorded there). A line the pilot sets
/// and confirms stays a Reminder (rudder trim, engine mode, minimums), with the setting read as its live
/// value where the First Officer reads it (the engine mode selector).
///
/// An action or state line says the FlyByWire A32NX First Officer's words (the owner, 2026-12-03): the words of the A32NX
/// checklist's line with the same id (FbwA320ChecklistDefinitions), which are not always its flow step's ("Cockpit lights:
/// dome bright" where the step says "Dome light: bright"); a line whose id the A32NX's checklist lacks says its flow
/// step's words; so do the leave-alone lines that name a control. The panels keep the aircraft's own labels
/// (IniAirbusA320ParityTests). The read-backs keep the card's words (FOA-8).
///
/// ORDER: an action group lists its lines in the A32NX checklist's order (the owner, 2026-12-03), which is its flow's but
/// for the gear lever, listed after nav and logo; a line the A32NX's checklist lacks sits where its flow step sits
/// (IniAirbusA320ParityTests).
/// </summary>
public static class IniAirbusChecklistDefinitions
{
    public static List<Group> Build(IniAirbusKeys k) => new()
    {
        BuildElectricalPowerUp(k),
        BuildPreflight(k),
        BuildCockpitPrepCL(k),
        BuildBeforeStart(k),
        BuildBeforeStartCL(k),
        BuildEngineStart(k),
        BuildAfterStart(k),
        BuildAfterStartCL(k),
        BuildTaxi(k),
        BuildTaxiCL(k),
        BuildLineup(k),
        BuildLineupCL(k),
        BuildAfterTakeoff(k),
        BuildDescent(k),
        BuildApproach(k),
        BuildApproachCL(k),
        BuildLanding(k),
        BuildLandingCL(k),
        BuildAfterLanding(k),
        BuildAfterLandingCL(k),
        BuildShutdown(k),
        BuildParkingCL(k),
        BuildSecure(k),
        BuildSecuringCL(k),
    };

    // An item or a run of items (one per engine).
    private static List<Item> Items(params object[] items) =>
        items.SelectMany(o => o switch { Item it => new[] { it }, Item[] many => many, _ => Array.Empty<Item>() }).ToList();

    /// <summary>One item per engine, engine 1 first.</summary>
    private static Item[] PerEngine(Func<int, Item> item) => new[] { item(1), item(2) };

    // A line that sets several switches is a group, as its flow step is: a switch it could not press is named
    // (IniAirbusActionExecutor.SetGroupAsync), never left for the revert's "Unable to complete" alone.
    private static CheckFn SetAll(IEnumerable<string> keys, int value) =>
        (e, _) => e.SetGroupAsync(keys.Select(key => (key, value)).ToList());

    private static CheckFn SetPumps(IniAirbusKeys k, bool on) =>
        (e, _) => e.SetGroupAsync(k.FuelPumps.Select(p => (p.Key, on ? p.On : p.Off)).ToList());

    /// <summary>The dome lights bright, as the flow does it: the dome on and DOME LTS at Bright.</summary>
    private static CheckFn SetDomeBright(IniAirbusKeys k) =>
        (e, _) => e.SetGroupAsync(new[] { (k.Dome, IniAirbusKeys.DomeOn), (k.DomeLts, IniAirbusKeys.DomeLtsBright) });

    /// <summary>The dome bright, in the A32NX checklist's words (its EPU_DOME and SD_DOME lines); the flow steps say the
    /// A32NX flow's (<see cref="IniAirbusFlowDefinitions.DomeBrightStepLabel"/>).</summary>
    internal const string DomeBrightLineLabel = "Cockpit lights: dome bright";

    // -----------------------------------------------------------------------
    private static Group BuildElectricalPowerUp(IniAirbusKeys k) => new()
    {
        Id = "ELEC_POWER_UP", Name = "Electrical Power Up",
        Items = Items(
            // the A32NX checklist's order (IniAirbusA320ParityTests), its flow's but for the gear lever, which it lists after
            // nav and logo. The safety checks it has no line for sit where their flow steps sit, before the batteries.
            // Cold and dark: a tick switches a master off only on the ground with every engine stopped
            PerEngine(n => LeaveAlone(Auto($"EPU_CHK_MASTER{n}", "ELEC_POWER_UP", $"Engine {n} master: OFF", k.Master(n), v => v < 0.5,
                    (e, _) => e.Set(k.Master(n), 0)),
                s => NotOnGround(s) || EnginesNotStopped(s), "Left as it is: not on the ground with every engine stopped.")),
            Auto("EPU_CHK_MODE", "ELEC_POWER_UP", "Engine mode selector: NORM", k.EngineModeSelector,
                v => Math.Abs(v - IniAirbusKeys.ModeNorm) < 0.5, (e, _) => e.Set(k.EngineModeSelector, IniAirbusKeys.ModeNorm)),
            Auto("EPU_CHK_WIPERS", "ELEC_POWER_UP", "Wipers: OFF", S.WipersOff, v => v > 0.5, SetAll(k.Wipers, 0)),
            Auto("EPU_CHK_WXR", "ELEC_POWER_UP", "Weather radar: OFF", k.WxSystem,
                v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.WxSystem, 1)),
            Auto("EPU_CHK_PARK", "ELEC_POWER_UP", "Parking brake: ON", IniAirbusKeys.ParkingBrake, v => v > 0.5, null),
            Auto("EPU_BATS", "ELEC_POWER_UP", "Batteries: AUTO", S.BatteriesOn, v => v > 0.5, SetAll(k.Batteries, 1)),
            // the line stands for both buttons (the A32NX's one): done with A and B on, a tick writes both
            LeaveAlone(Auto("EPU_EXTPWR", "ELEC_POWER_UP", "External power: ON (if available)", S.ExtPowerBothOn, v => v > 0.5,
                    SetAll(k.ExtPower, 1)),
                IniAirbusFlowDefinitions.ExtPowerUnavailable,
                "No external power available. External power left off."),
            Auto("EPU_NAVLOGO", "ELEC_POWER_UP", "Nav and logo lights: ON", k.NavLogo, v => v < 1.5,
                (e, _) => e.Set(k.NavLogo, 1)),
            Auto("EPU_CHK_GEAR", "ELEC_POWER_UP", "Gear lever: DOWN", IniAirbusKeys.GearLever, v => v > 0.5, null),
            // the annunciator lights bright, the A32NX's EPU_COCKPITLT line (its words and id)
            Auto("EPU_COCKPITLT", "ELEC_POWER_UP", "Cockpit lights: annunciator bright", k.AnnLights,
                v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.AnnLights, 1)),
            Auto("EPU_DOME", "ELEC_POWER_UP", DomeBrightLineLabel, S.DomeBright, v => v > 0.5, SetDomeBright(k)),
            Auto("EPU_STBYCOMPASS", "ELEC_POWER_UP", "Standby compass light: ON", k.StbyCompassLight,
                v => v > 0.5, (e, _) => e.Set(k.StbyCompassLight, 1)),
            // the A32NX's EPU_LTSCENE line (its words and id), DayPrep: acts through the flow step's own write
            Scene("EPU_LTSCENE", "ELEC_POWER_UP", k, IniAirbusKeys.LightScene.DayPrep))
    };

    // -----------------------------------------------------------------------
    private static Group BuildPreflight(IniAirbusKeys k) => new()
    {
        Id = "PREFLIGHT", Name = "Preflight",
        Items = Items(
            // the A32NX checklist's order, as the flow: recorder ground control, the IRS, the crew oxygen, the fire tests and
            // the door page, the air conditioning, the exterior lights and signs, the transponder and the flight directors.
            // The Headwind A330's line, ticked from the recorder's own state, INI_GND_CTL (IniAirbusKeys.StateReads, measured
            // 2026-11-30), never from the switch's input event
            Auto("PF_GNDCTL", "PREFLIGHT", "Recorder ground control: ON", k.CvrGndCtl, v => v > 0.5, (e, _) => e.Set(k.CvrGndCtl, 1)),
            // ADIRS, the First Officer's as the Fenix's: a tick sets the three selectors to Nav, read back as the flow's step does
            Auto("PF_IRS", "PREFLIGHT", "IRS 1, 2 and 3: NAV", S.IrsNav, v => v > 0.5, SetAll(k.IrsModeReads, 1)),
            Auto("PF_OXY", "PREFLIGHT", "Crew oxygen supply: ON", k.CrewOxygen, v => v > 0.5, (e, _) => e.Set(k.CrewOxygen, 1)),
            // the fire tests: action lines, as the Fenix's (measured 2026-11-30); a tick holds the key and reads the test lit,
            // as the flow does
            ActionManual("PF_FIRE_APU", "PREFLIGHT", "APU fire test", (e, _) => e.Set(k.ApuFireTest, 1)),
            // one line for the A32NX's PF_FIRE_ENG1 and PF_FIRE_ENG2, as the flow (one engine fire test key), in its step's words
            ActionManual("PF_FIRE_ENG", "PREFLIGHT", "Engine fire test", (e, _) => e.Set(k.EngFireTest, 1)),
            EcamPage("PF_ECAMDOOR", "PREFLIGHT", "ECAM page: door", "DOOR"),
            Auto("PF_PACKS", "PREFLIGHT", "Packs 1 and 2: ON", S.PacksOn, v => v > 0.5, SetAll(k.Packs, 1)),
            Auto("PF_XBLEED", "PREFLIGHT", "Crossbleed: AUTO", k.CrossBleed, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.CrossBleed, 1)),
            Auto("PF_PACKFLOW", "PREFLIGHT", "Pack flow: NORMAL", k.PackFlow, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.PackFlow, 1)),
            Auto("PF_HOTAIR", "PREFLIGHT", "Hot air: ON", S.HotAirOn, v => v > 0.5, SetAll(k.HotAir, 1)),
            Auto("PF_PRESSMODE", "PREFLIGHT", "Cabin pressure mode: AUTO", k.PressMode,
                v => Math.Abs(v - IniAirbusKeys.PressAuto) < 0.5, (e, _) => e.Set(k.PressMode, IniAirbusKeys.PressAuto)),
            Auto("PF_STROBE", "PREFLIGHT", "Strobes: AUTO", k.Strobe, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.Strobe, 1)),
            Auto("PF_WING_LT", "PREFLIGHT", "Wing lights: OFF", k.WingLights, v => v < 0.5, (e, _) => e.Set(k.WingLights, 0)),
            Auto("PF_NOSMOKE", "PREFLIGHT", "No smoking: AUTO", k.NoSmoking, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.NoSmoking, 1)),
            Auto("PF_EMEREXIT", "PREFLIGHT", "Emergency exit lights: ARM", k.EmerExit, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.EmerExit, 1)),
            Auto("PF_ALTRPTG", "PREFLIGHT", "Altitude reporting: ON", k.AltReporting, v => v > 0.5, (e, _) => e.Set(k.AltReporting, 1)),
            Auto("PF_TCASTRAFFIC", "PREFLIGHT", "TCAS traffic: ALL", k.TcasTraffic, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.TcasTraffic, 1)),
            // the A32NX's checklist has no flight director line: its flow step's words, where its flow step sits
            Auto("PF_FDS", "PREFLIGHT", "Flight directors 1 and 2: ON", S.FdsOn, v => v > 0.5, SetAll(new[] { k.CaptFd, k.FoFd }, 1)),
            Reminder("PF_BARO", "PREFLIGHT", "Set QNH on both altimeters and the standby altimeter"),
            Reminder("PF_FCUALT", "PREFLIGHT", "Set the initial cleared altitude on the FCU"),
            Reminder("PF_SQUAWK", "PREFLIGHT", "Set the squawk code"),
            // the A32NX's words, as the flow's: the A330's EFB window imports SimBrief from its Dashboard as the flyPad does
            Reminder("PF_EFB", "PREFLIGHT", "EFB setup — import SimBrief, load fuel and payload"),
            Reminder("PF_MCDU", "PREFLIGHT", "MCDU setup — INIT, flight plan, and PERF pages"))
    };

    // -----------------------------------------------------------------------
    private static Group BuildBeforeStart(IniAirbusKeys k) => new()
    {
        Id = "BEFORE_START", Name = "Before Start",
        Items = Items(
            EcamPage("BS_ECAMAPU", "BEFORE_START", "ECAM page: APU", "APU"),
            Auto("BS_APU", "BEFORE_START", "APU: ON and available", k.ApuAvailLamp,
                IniAirbusActionExecutor.IsApuAvailable, (e, s) => e.StartApuAsync(s)),
            Auto("BS_APUBLEED", "BEFORE_START", "APU bleed: ON", k.ApuBleed, v => v > 0.5, (e, _) => e.Set(k.ApuBleed, 1)),
            Auto("BS_FUELPUMPS", "BEFORE_START", "Fuel pumps: ALL ON", S.FuelPumpsOn, v => v > 0.5, SetPumps(k, on: true)),
            // never onto the batteries: a tick switches external power off only with the APU available
            LeaveAlone(Auto("BS_EXTPWR_OFF", "BEFORE_START", "External power: OFF", S.ExtPowerOff, v => v > 0.5,
                    SetAll(k.ExtPower, 0)),
                s => !IniAirbusActionExecutor.IsApuAvailable(s.GetValue(k.ApuAvailLamp)),
                "External power left on: the APU is not available."),
            Auto("BS_SEATBELTS", "BEFORE_START", "Seatbelt signs: ON", S.SeatBeltsOn, v => v > 0.5, (e, _) => e.SetSeatbeltSign(true)),
            Auto("BS_BEACON", "BEFORE_START", "Beacon: ON", k.Beacon, v => v > 0.5, (e, _) => e.Set(k.Beacon, 1)),
            // the Headwind A330's FCU lines: each push is said sent, nothing reads it back yet
            ActionManual("BS_FCUSPD", "BEFORE_START", "FCU speed: managed", (e, _) => e.Set(k.FcuSpeedPush, 1)),
            ActionManual("BS_FCUHDG", "BEFORE_START", "FCU heading: managed", (e, _) => e.Set(k.FcuHeadingPush, 1)),
            Reminder("BS_ALT", "BEFORE_START", "Set cleared altitude on the FCU"),
            ActionManual("BS_FCUALT", "BEFORE_START", "FCU altitude: pushed", (e, _) => e.Set(k.FcuAltitudePush, 1)),
            // the A32NX's BS_COCKPITDOOR line (its words and id), the flow step's write. It reads the DOOR (Closed is LOCKED), never
            // the switch: right whether or not the switch springs back to Norm by itself (only the owner's sim check can tell)
            Auto("BS_COCKPITDOOR", "BEFORE_START", "Cockpit door: LOCKED", IniAirbusKeys.CockpitDoorOpen,
                v => Math.Abs(v) < 0.5, (e, _) => e.Set(k.CockpitDoorLock, IniAirbusKeys.DoorLockPosition)),
            Reminder("BS_DOORS", "BEFORE_START", "Close doors and remove ground services on the EFB"),
            Reminder("BS_THRLEVERS", "BEFORE_START", "Confirm thrust levers idle"),
            // the fleet's Before Start tail: ACARS, then the clearance (FoChecklistRefinementTests)
            Reminder("BS_ACARS", "BEFORE_START", "Start ACARS"),
            Reminder("BS_CLEARANCE", "BEFORE_START", "Obtain pushback and start clearance"))
    };

    // -----------------------------------------------------------------------
    private static Group BuildEngineStart(IniAirbusKeys k) => new()
    {
        Id = "ENGINE_START", Name = "Engine Start",
        Items = Items(
            EcamPage("ES_ECAMENG", "ENGINE_START", "ECAM page: engine", "ENG"),
            LeaveAlone(Auto("ES_MODE", "ENGINE_START", "Engine mode selector: IGN START", k.EngineModeSelector,
                    v => Math.Abs(v - IniAirbusKeys.ModeIgnStart) < 0.5, (e, _) => e.Set(k.EngineModeSelector, IniAirbusKeys.ModeIgnStart)),
                NotOnGround, NotOnGroundText),
            // one engine at a time, as the flow runs: master, that engine running, then the next master (defect 13)
            k.StartOrder.SelectMany(StartLines(k)).ToArray())
    };

    /// <summary>
    /// One engine's two lines, master then running, in the start order. A master tick opens fuel only on the ground with
    /// the selector at IGN START, over an engine not already running (a toggling master pressed there would cut it); and a
    /// master after the first waits until the engine before it reads running (the aircraft's own ENGINE_n_AVAIL, N2 while
    /// that is unread; unread counts as not running), so the two masters never open together. The running lines read the
    /// aircraft's own engine AVAIL.
    /// </summary>
    private static Func<int, Item[]> StartLines(IniAirbusKeys k) => n =>
    {
        int at = k.StartOrder.ToList().IndexOf(n);
        int? before = at > 0 ? k.StartOrder[at - 1] : null;
        string text = before is { } b
            ? $"Engine {n} master left as it is: engine {b} is not running yet, the engine mode selector is not at IGN START, the engine is running, or the aircraft is not on the ground."
            : $"Engine {n} master left as it is: the engine mode selector is not at IGN START, the engine is running, or the aircraft is not on the ground.";
        return new[]
        {
            // the master in the A32NX's words, never the panel's "Master Cutoff" (the owner, 2026-12-01 and 2026-12-03)
            LeaveAlone(Auto($"ES_ENG{n}", "ENGINE_START", $"Engine {n} master: ON", k.Master(n), v => v > 0.5,
                    (e, _) => e.Set(k.Master(n), 1)),
                s => NotOnGround(s) || !s.IsPosition(k.EngineModeSelector, IniAirbusKeys.ModeIgnStart)
                    || !(s.GetValue(S.RunningField(n)) < 0.5)
                    || (before is { } prior && !(s.GetValue(S.RunningField(prior)) > 0.5)),
                text),
            Auto($"ES_ENG{n}_RUN", "ENGINE_START", $"Engine {n}: running", S.RunningField(n), v => v > 0.5, null),
        };
    };

    // -----------------------------------------------------------------------
    private static Group BuildAfterStart(IniAirbusKeys k) => new()
    {
        Id = "AFTER_START", Name = "After Start",
        Items = Items(
            Auto("AS_MODE_NORM", "AFTER_START", "Engine mode selector: NORM", k.EngineModeSelector,
                v => Math.Abs(v - IniAirbusKeys.ModeNorm) < 0.5, (e, _) => e.Set(k.EngineModeSelector, IniAirbusKeys.ModeNorm)),
            Auto("AS_APUBLEED_OFF", "AFTER_START", "APU bleed: OFF", k.ApuBleed, v => v < 0.5, (e, _) => e.Set(k.ApuBleed, 0)),
            Auto("AS_APUMASTER_OFF", "AFTER_START", "APU master: OFF", k.ApuMaster, v => v < 0.5, (e, _) => e.Set(k.ApuMaster, 0)),
            // a tick arms as the flow does, as the Fenix's line (measured 2026-11-30); on the ground only, as the flow (its
            // ground guard): an A330 difference from the Fenix, on purpose
            LeaveAlone(Auto("AS_SPOILERS_ARM", "AFTER_START", "Ground spoilers: ARMED", IniAirbusKeys.SpoilersArmed, v => v > 0.5,
                    (e, _) => e.Set(IniAirbusKeys.SpoilersArmed, 1)),
                NotOnGround, NotOnGroundText),
            ActionManual("AS_RUDDERTRIM", "AFTER_START", "Rudder trim: RESET", (e, _) => e.Set(k.RudderTrimReset, 1)),
            // a take-off lever (1-3) ticks it; a tick sets the plan's take-off flaps, as the Fenix's line does. With no plan the
            // tick writes nothing, so it reverts with "Unable to complete" unless the pilot sets the lever within the grace
            // (FO-9). Every detent measured 2026-11-30. On the ground only, as the arm above
            LeaveAlone(Auto("AS_FLAPS", "AFTER_START", "Flaps: takeoff setting", IniAirbusKeys.Flaps, S.IsTakeoffFlaps,
                    async (e, s) =>
                    {
                        int f = s.TakeoffFlapsLeverIndex();
                        if (f >= 1) await e.Set(IniAirbusKeys.Flaps, f);
                    }),
                NotOnGround, NotOnGroundText),
            Auto("AS_NOSE_TAXI", "AFTER_START", "Nose light: TAXI", k.NoseLight, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.NoseLight, 1)),
            // after the nose light, as the A32NX checklist's and the flow
            Reminder("AS_ANTIICE", "AFTER_START", "Set engine and wing anti-ice as required"),
            Reminder("AS_PITCHTRIM", "AFTER_START", "Set pitch trim per the loadsheet"),
            // the annunciator lights dim, the A32NX's AS_COCKPITLT line (its words and id)
            Auto("AS_COCKPITLT", "AFTER_START", "Cockpit lights: annunciator dim", k.AnnLights, v => Math.Abs(v - 2) < 0.5, (e, _) => e.Set(k.AnnLights, 2)),
            // the dome light dim, the A32NX's AS_DOME line (its words and id), as its flow step: the dome on, DOME LTS at Dim
            Auto("AS_DOME", "AFTER_START", "Cockpit lights: dome dim", S.DomeDim, v => v > 0.5,
                (e, _) => e.SetGroupAsync(new[] { (k.Dome, IniAirbusKeys.DomeOn), (k.DomeLts, IniAirbusKeys.DomeLtsDim) })),
            // the A32NX's AS_STBYCOMPASS and AS_LTSCENE lines (their words and ids): the compass light on again, the DimFlight scene
            Auto("AS_STBYCOMPASS", "AFTER_START", "Standby compass light: ON", k.StbyCompassLight,
                v => v > 0.5, (e, _) => e.Set(k.StbyCompassLight, 1)),
            Scene("AS_LTSCENE", "AFTER_START", k, IniAirbusKeys.LightScene.DimFlight),
            // the status page reads its measured 14 (2026-11-30), as the other page lines read the map's
            EcamPage("AS_ECAMSTS", "AFTER_START", "ECAM page: status", "STS"))
    };

    // -----------------------------------------------------------------------
    private static Group BuildTaxi(IniAirbusKeys k) => new()
    {
        Id = "TAXI", Name = "Taxi",
        Items = Items(
            // MAX toggles: a tick presses only over a level read and not already MAX
            LeaveAlone(Auto("TX_AUTOBRAKE", "TAXI", "Autobrake: MAX", S.AutobrakeMax,
                    v => v > 0.5, (e, _) => e.Set(IniAirbusKeys.Autobrake, IniAirbusKeys.AutobrakeMax)),
                s => double.IsNaN(s.GetValue(IniAirbusKeys.Autobrake)),
                "Autobrake left as it is: set MAX yourself."),
            Auto("TX_WXR", "TAXI", "Weather radar: SYSTEM 1", k.WxSystem, v => Math.Abs(v) < 0.5, (e, _) => e.Set(k.WxSystem, 0)),
            Auto("TX_PWS", "TAXI", "Predictive windshear: AUTO", k.Pws, v => Math.Abs(v - IniAirbusKeys.PwsAuto) < 0.5, (e, _) => e.Set(k.Pws, IniAirbusKeys.PwsAuto)),
            Auto("TX_XPDRAUTO", "TAXI", "Transponder: AUTO", k.XpdrMode, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.XpdrMode, 1)),
            ActionManual("TX_CONFIG", "TAXI", "Takeoff config test", (e, _) => e.Set(k.TakeoffConfigTest, 1)))
    };

    // -----------------------------------------------------------------------
    private static Group BuildLineup(IniAirbusKeys k) => new()
    {
        Id = "LINEUP", Name = "Line-up",
        Items = Items(
            // the A32NX checklist's order, as the flow
            ActionManual("LU_CABIN", "LINEUP", "Advise the cabin crew for takeoff (call all)", (e, _) => e.Set(k.CabinCallAll, 1)),
            Auto("LU_TCAS", "LINEUP", "TCAS: TA/RA", k.TcasMode, v => Math.Abs(v - 2) < 0.5, (e, _) => e.Set(k.TcasMode, 2)),
            Auto("LU_STROBE", "LINEUP", "Strobes: ON", k.Strobe, v => Math.Abs(v) < 0.5, (e, _) => e.Set(k.Strobe, 0)),
            Auto("LU_TURNOFF", "LINEUP", "Runway turn-off lights: ON", k.RunwayTurnoff, v => v > 0.5, (e, _) => e.Set(k.RunwayTurnoff, 1)),
            Auto("LU_NOSE_TO", "LINEUP", "Nose light: TAKEOFF", k.NoseLight, v => Math.Abs(v) < 0.5, (e, _) => e.Set(k.NoseLight, 0)),
            Auto("LU_LANDING_LT", "LINEUP", "Landing lights: ON", k.LandingLight, v => v > 0.5,
                (e, _) => e.SetLandingLights(true)),
            Reminder("LU_CLEARANCE", "LINEUP", "Obtain takeoff clearance"))
    };

    // -----------------------------------------------------------------------
    private static Group BuildAfterTakeoff(IniAirbusKeys k) => new()
    {
        Id = "AFTER_TAKEOFF", Name = "After Takeoff",
        Items = Items(
            // a tick disarms as the flow does, as the Fenix's line (measured 2026-11-30)
            Auto("AT_SPOILERS_DISARM", "AFTER_TAKEOFF", "Ground spoilers: DISARM", IniAirbusKeys.SpoilersArmed, v => v < 0.5,
                (e, _) => e.Set(IniAirbusKeys.SpoilersArmed, 0)),
            Auto("AT_PACKS", "AFTER_TAKEOFF", "Packs 1 and 2: ON", S.PacksOn, v => v > 0.5, SetAll(k.Packs, 1)),
            Auto("AT_TURNOFF_OFF", "AFTER_TAKEOFF", "Runway turn-off lights: OFF", k.RunwayTurnoff, v => v < 0.5,
                (e, _) => e.Set(k.RunwayTurnoff, 0)))
    };

    // -----------------------------------------------------------------------
    private static Group BuildDescent(IniAirbusKeys k) => new()
    {
        Id = "DESCENT", Name = "Descent",
        Items = Items(
            Reminder("DC_AUTOBRAKE", "DESCENT", "Set the landing autobrake — Main Instrument Panel section, Brakes panel"),
            Auto("DC_SEATBELTS", "DESCENT", "Seatbelt signs: ON", S.SeatBeltsOn, v => v > 0.5, (e, _) => e.SetSeatbeltSign(true)),
            Reminder("DC_MCDU", "DESCENT",
                "Descent preparation: MCDU PERF APPR set — QNH, temperature, wind and minimums; landing configuration reviewed"))
    };

    // -----------------------------------------------------------------------
    private static Group BuildApproach(IniAirbusKeys k) => new()
    {
        Id = "APPROACH", Name = "Approach",
        Items = Items(
            // one line for the A32NX's AP_LS1 and AP_LS2, in its flow step's words
            Auto("AP_LS", "APPROACH", "LS captain and first officer: ON", S.LsOn, v => v > 0.5, SetAll(new[] { k.CaptLs, k.FoLs }, 1)),
            Auto("AP_SEATBELTS", "APPROACH", "Seat belts: ON", S.SeatBeltsOn, v => v > 0.5, (e, _) => e.SetSeatbeltSign(true)),
            ActionManual("AP_CABIN", "APPROACH", "Notify the cabin crew for landing (call all)", (e, _) => e.Set(k.CabinCallAll, 1)),
            Reminder("AP_BARO", "APPROACH", "Set the altimeters to the local QNH when cleared"),
            Reminder("AP_MINIMUMS", "APPROACH", "Check minimums set on the MCDU approach page"),
            Reminder("AP_ENGMODE", "APPROACH", "Set engine mode selector as required"),
            // the flow's two A330 switches (the simulator's A330 checklist, 27 Intermediate/Final Approach), each with its
            // line since the owner's ruling of 2026-12-04, so ticking this checklist instead of running the flow sets them
            // too (on the flight of 2026-12-04 it left the turn-off lights off); the flow's writes, by value
            Auto("AP_TURNOFF", "APPROACH", "Runway turn-off lights: ON", k.RunwayTurnoff, v => v > 0.5,
                (e, _) => e.Set(k.RunwayTurnoff, 1)),
            Auto("AP_WING_ANTIICE_OFF", "APPROACH", "Wing anti-ice: OFF", k.WingAntiIce, v => Math.Abs(v) < 0.5,
                (e, _) => e.Set(k.WingAntiIce, 0)))
    };

    // -----------------------------------------------------------------------
    private static Group BuildLanding(IniAirbusKeys k) => new()
    {
        Id = "LANDING", Name = "Landing",
        Items = Items(
            // a tick arms as the flow does (the First Officer's, measured 2026-11-30), and leaves an extended speed brake
            // alone (FOA-11), as the Fenix's line does
            LeaveAlone(Auto("LD_SPOILERS_ARM", "LANDING", "Ground spoilers: ARMED", IniAirbusKeys.SpoilersArmed, v => v > 0.5,
                    (e, _) => e.Set(IniAirbusKeys.SpoilersArmed, 1)),
                IniAirbusFlowDefinitions.SpeedBrakeExtended, AirbusGroundSpoilers.LeaveAloneText))
    };

    // -----------------------------------------------------------------------
    private static Group BuildAfterLanding(IniAirbusKeys k) => new()
    {
        Id = "AFTER_LANDING", Name = "After Landing",
        Items = Items(
            // a tick disarms as the flow does, as the Fenix's AL_SPOILERS (measured 2026-11-30); on the ground only, as the flow
            // (its ground guard): an A330 difference from the Fenix, on purpose
            LeaveAlone(Auto("AL_SPOILERS", "AFTER_LANDING", "Ground spoilers: DISARM", IniAirbusKeys.SpoilersArmed, v => v < 0.5,
                    (e, _) => e.Set(IniAirbusKeys.SpoilersArmed, 0)),
                NotOnGround, NotOnGroundText),
            // a tick sets the lever up as the flow does, as the Fenix's AL_FLAPS_UP (measured 2026-11-30); FLAPS HANDLE INDEX 0
            // is Up. On the ground only, as the disarm above
            LeaveAlone(Auto("AL_FLAPS_UP", "AFTER_LANDING", "Flaps: UP", IniAirbusKeys.Flaps, v => v < 0.5,
                    (e, _) => e.Set(IniAirbusKeys.Flaps, 0)),
                NotOnGround, NotOnGroundText),
            // the A32NX checklist's order, as the flow: the radar and predictive windshear, then the strobes, the landing
            // lights and the nose light
            Auto("AL_WXR_OFF", "AFTER_LANDING", "Weather radar: OFF", k.WxSystem, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.WxSystem, 1)),
            Auto("AL_PWS_OFF", "AFTER_LANDING", "Predictive windshear: OFF", k.Pws, v => Math.Abs(v - IniAirbusKeys.PwsOff) < 0.5, (e, _) => e.Set(k.Pws, IniAirbusKeys.PwsOff)),
            Auto("AL_STROBE_AUTO", "AFTER_LANDING", "Strobes: AUTO", k.Strobe, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.Strobe, 1)),
            Auto("AL_LANDING_OFF", "AFTER_LANDING", "Landing lights: OFF", k.LandingLight, v => v < 0.5,
                (e, _) => e.SetLandingLights(false)),
            Auto("AL_NOSE_TAXI", "AFTER_LANDING", "Nose light: TAXI", k.NoseLight, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.NoseLight, 1)),
            Auto("AL_APU", "AFTER_LANDING", "APU: ON and available", k.ApuAvailLamp,
                IniAirbusActionExecutor.IsApuAvailable, (e, s) => e.StartApuAsync(s)),
            Auto("AL_ANTIICE_OFF", "AFTER_LANDING", "Engine and wing anti-ice: OFF", S.AntiIceOff, v => v > 0.5,
                SetAll(k.EngAntiIce.Append(k.WingAntiIce), 0)))
    };

    // -----------------------------------------------------------------------
    private static Group BuildShutdown(IniAirbusKeys k) => new()
    {
        Id = "SHUTDOWN", Name = "Shutdown",
        Items = Items(
            Reminder("SD_PARKBRAKE_CAPT", "SHUTDOWN", "Parking brake: SET"),
            // read only (the brake is the Captain's here), in the A32NX's words
            Auto("SD_PARKBRAKE", "SHUTDOWN", "Parking brake: ON", IniAirbusKeys.ParkingBrake, v => v > 0.5, null),
            Auto("SD_APUBLEED_ON", "SHUTDOWN", "APU bleed: ON", k.ApuBleed, v => v > 0.5, (e, _) => e.Set(k.ApuBleed, 1)),
            // a master tick cuts fuel only on the ground with the parking brake read SET and the APU or
            // external power on the buses (the flow's SD_POWER_SOURCE wait); an unread power state holds
            PerEngine(n => LeaveAlone(Auto($"SD_ENG{n}_OFF", "SHUTDOWN", $"Engine {n} master: OFF", k.Master(n), v => v < 0.5,
                    (e, _) => e.Set(k.Master(n), 0)),
                s => NotOnGround(s) || !s.IsOn(IniAirbusKeys.ParkingBrake) || !s.IsOn(S.ApuOrExtPower),
                $"Engine {n} master left on: not on the ground with the parking brake set and the APU or external power on.")),
            // the A32NX checklist's order, as the flow: the transponder, TCAS and the LS right after the masters, then the seat
            // belts
            Auto("SD_XPDR_STBY", "SHUTDOWN", "Transponder: STANDBY", k.XpdrMode, v => v < 0.5, (e, _) => e.Set(k.XpdrMode, 0)),
            Auto("SD_TCAS_STBY", "SHUTDOWN", "TCAS: STANDBY", k.TcasMode, v => v < 0.5, (e, _) => e.Set(k.TcasMode, 0)),
            // one line for the A32NX's SD_LS1 and SD_LS2, in its flow step's words
            Auto("SD_LS_OFF", "SHUTDOWN", "LS captain and first officer: OFF", S.LsOff, v => v > 0.5, SetAll(new[] { k.CaptLs, k.FoLs }, 0)),
            Auto("SD_SEATBELTS_OFF", "SHUTDOWN", "Seatbelt signs: OFF", S.SeatBeltsOff, v => v > 0.5, (e, _) => e.SetSeatbeltSign(false)),
            // the A32NX's checklist has no engines-stopped line: its flow step's words, where its flow step sits, just before
            // the beacon
            Auto("SD_ENGINES_OFF", "SHUTDOWN", "Engines stopped", S.EnginesOff, v => v > 0.5, null),
            // beacon and fuel pumps off on a tick only once both engines read stopped (FO-25)
            LeaveAlone(Auto("SD_BEACON_OFF", "SHUTDOWN", "Beacon: OFF", k.Beacon, v => v < 0.5, (e, _) => e.Set(k.Beacon, 0)),
                EnginesNotStopped, EnginesRunningText),
            Auto("SD_WING_LT_OFF", "SHUTDOWN", "Wing lights: OFF", k.WingLights, v => v < 0.5, (e, _) => e.Set(k.WingLights, 0)),
            // ...and the fuel pumps never airborne either: engines out in flight, they feed a relight
            LeaveAlone(Auto("SD_FUELPUMPS_OFF", "SHUTDOWN", "Fuel pumps: ALL OFF", S.FuelPumpsOff, v => v > 0.5, SetPumps(k, on: false)),
                s => NotOnGround(s) || EnginesNotStopped(s), "Fuel pumps left on: not on the ground with every engine stopped."),
            Auto("SD_NOSE_OFF", "SHUTDOWN", "Nose light: OFF", k.NoseLight, v => Math.Abs(v - 2) < 0.5, (e, _) => e.Set(k.NoseLight, 2)),
            Auto("SD_TURNOFF_OFF", "SHUTDOWN", "Runway turn-off lights: OFF", k.RunwayTurnoff, v => v < 0.5, (e, _) => e.Set(k.RunwayTurnoff, 0)),
            // the A32NX's SD_COCKPITDOOR line (its words and id), the flow step's write: Unlock, which opens the door. Reads the
            // DOOR (Open is UNLOCKED), as Before Start's line does
            Auto("SD_COCKPITDOOR", "SHUTDOWN", "Cockpit door: UNLOCKED", IniAirbusKeys.CockpitDoorOpen,
                v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.CockpitDoorLock, IniAirbusKeys.DoorUnlockPosition)),
            // the annunciator lights bright, the A32NX's SD_COCKPITLT line (its words and id)
            Auto("SD_COCKPITLT", "SHUTDOWN", "Cockpit lights: annunciator bright", k.AnnLights, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.AnnLights, 1)),
            Auto("SD_DOME", "SHUTDOWN", DomeBrightLineLabel, S.DomeBright, v => v > 0.5, SetDomeBright(k)),
            // the A32NX's SD_STBYCOMPASS and SD_LTSCENE lines (their words and ids): the compass light on, the ParkingBright scene
            Auto("SD_STBYCOMPASS", "SHUTDOWN", "Standby compass light: ON", k.StbyCompassLight,
                v => v > 0.5, (e, _) => e.Set(k.StbyCompassLight, 1)),
            Scene("SD_LTSCENE", "SHUTDOWN", k, IniAirbusKeys.LightScene.ParkingBright),
            EcamPage("SD_ECAMDOOR", "SHUTDOWN", "ECAM page: door", "DOOR"))
    };

    // -----------------------------------------------------------------------
    private static Group BuildSecure(IniAirbusKeys k) => new()
    {
        Id = "SECURE", Name = "Securing",
        Items = Items(
            // the A32NX checklist's order, as the flow: the IRS, the crew oxygen, the emergency exit lights and no smoking,
            // the APU, external power, then the batteries.
            // The IRS off on a tick only on the ground with both engines stopped (FO-25), as the flow's guards
            LeaveAlone(Auto("SC_ADIRS", "SECURE", "IRS 1, 2 and 3: OFF", S.IrsOff, v => v > 0.5, SetAll(k.IrsModeReads, 0)),
                s => NotOnGround(s) || EnginesNotStopped(s), "IRS left on: not on the ground with every engine stopped."),
            LeaveAlone(Auto("SC_OXY", "SECURE", "Crew oxygen supply: OFF", k.CrewOxygen, v => v < 0.5, (e, _) => e.Set(k.CrewOxygen, 0)),
                NotOnGround, NotOnGroundText),
            LeaveAlone(Auto("SC_EMEREXIT", "SECURE", "Emergency exit lights: OFF", k.EmerExit, v => Math.Abs(v - 2) < 0.5,
                    (e, _) => e.Set(k.EmerExit, 2)),
                NotOnGround, NotOnGroundText),
            Auto("SC_NOSMOKE", "SECURE", "No smoking: OFF", k.NoSmoking, v => Math.Abs(v - 2) < 0.5, (e, _) => e.Set(k.NoSmoking, 2)),
            Auto("SC_APUBLEED", "SECURE", "APU bleed: OFF", k.ApuBleed, v => v < 0.5, (e, _) => e.Set(k.ApuBleed, 0)),
            LeaveAlone(Auto("SC_APUMASTER", "SECURE", "APU master: OFF", k.ApuMaster, v => v < 0.5, (e, _) => e.Set(k.ApuMaster, 0)),
                NotOnGround, NotOnGroundText),
            // like the flow (FOA-10): the APU flap closes on APU or external power, so the tick waits for it
            // (150 s, then carries on as the flow does) before switching external power off
            Auto("SC_EXTPWR_OFF", "SECURE", "External power: OFF", S.ExtPowerOff, v => v > 0.5, async (e, s) =>
            {
                for (int waited = 0; waited < ApuFlapWaitMs && !(s.GetValue(IniAirbusKeys.ApuFlap) < 0.05); waited += 1000)
                    await Task.Delay(1000);
                await SetAll(k.ExtPower, 0)(e, s);
            }),
            // batteries off on a tick only on the ground with both engines stopped (FO-25)
            LeaveAlone(Auto("SC_BATS", "SECURE", "Batteries: OFF", S.BatteriesOff, v => v > 0.5, SetAll(k.Batteries, 0)),
                s => !s.IsPosition("SIM_ON_GROUND", 1) || EnginesNotStopped(s),
                "Batteries left on: not on the ground with every engine stopped."),
            // after the batteries, as the flow: the annunciator lights bright for the next power-up, the A32NX's SC_COCKPITLT
            // line (its words and id), SD_COCKPITLT's write
            Auto("SC_COCKPITLT", "SECURE", "Cockpit lights: annunciator bright", k.AnnLights, v => Math.Abs(v - 1) < 0.5, (e, _) => e.Set(k.AnnLights, 1)),
            Auto("SC_DOME", "SECURE", "Cockpit lights: dome off", k.Dome, v => Math.Abs(v - IniAirbusKeys.DomeOff) < 0.5,
                (e, _) => e.Set(k.Dome, IniAirbusKeys.DomeOff)),
            Auto("SC_STBYCOMPASS", "SECURE", "Standby compass light: OFF", k.StbyCompassLight, v => v < 0.5,
                (e, _) => e.Set(k.StbyCompassLight, 0)),
            // the A32NX's SC_LTSCENE line (its words and id): the Off scene
            Scene("SC_LTSCENE", "SECURE", k, IniAirbusKeys.LightScene.Off))
    };

    // -----------------------------------------------------------------------
    // Read-backs: the Airbus normal checklist (FOA-8 ids, order and words; FO-3 action-free)
    // -----------------------------------------------------------------------

    private static Group BuildCockpitPrepCL(IniAirbusKeys k) => new()
    {
        Id = "COCKPIT_PREP_CL", Name = "Cockpit Preparation Checklist",
        Items = Items(
            Reminder("CPC_PINS", "COCKPIT_PREP_CL", "Gear pins and covers: REMOVED"),
            Reminder("CPC_FUEL", "COCKPIT_PREP_CL", "Fuel quantity: CHECKED", s => s.FuelText()),
            Auto("CPC_SEATBELTS", "COCKPIT_PREP_CL", "Seat belts: ON", S.SeatBeltsOn, v => v > 0.5, null),
            Auto("CPC_ADIRS", "COCKPIT_PREP_CL", "ADIRS: NAV", S.IrsNav, v => v > 0.5, null),
            Reminder("CPC_BARO", "COCKPIT_PREP_CL", "Baro reference: SET", s => s.BaroText()))
    };

    private static Group BuildBeforeStartCL(IniAirbusKeys k) => new()
    {
        Id = "BEFORE_START_CL", Name = "Before Start Checklist",
        Items = Items(
            Reminder("BSC_PARKBRK", "BEFORE_START_CL", "Parking brake: SET",
                s => AirbusReadbackFormat.OnOff(s.GetValue(IniAirbusKeys.ParkingBrake))),
            Reminder("BSC_TOSPEEDS", "BEFORE_START_CL", "Takeoff speeds and thrust: SET",
                s => AirbusReadbackFormat.TakeoffSpeeds(s.GetValue(IniAirbusKeys.V1), s.GetValue(IniAirbusKeys.VR),
                    s.GetValue(IniAirbusKeys.V2), double.NaN)),
            Reminder("BSC_WINDOWS", "BEFORE_START_CL", "Windows: CLOSED"),
            Auto("BSC_BEACON", "BEFORE_START_CL", "Beacon: ON", k.Beacon, v => v > 0.5, null),
            Reminder("BSC_ACARS", "BEFORE_START_CL", "Start ACARS"))
    };

    private static Group BuildAfterStartCL(IniAirbusKeys k) => new()
    {
        Id = "AFTER_START_CL", Name = "After Start Checklist",
        Items = Items(
            Reminder("ASC_ANTIICE", "AFTER_START_CL", "Anti-ice: SET",
                s => s.AntiIceText()),
            Reminder("ASC_ECAMSTS", "AFTER_START_CL", "ECAM status: CHECKED"),
            Reminder("ASC_PITCH", "AFTER_START_CL", "Pitch trim: SET"),
            // the pilot confirms it, as on the Fenix; the After Start flow's reset (AS_RUDDERTRIM) is linked to it, so a reset
            // not sent leaves it unticked
            Reminder("ASC_RUDDER", "AFTER_START_CL", "Rudder trim: NEUTRAL"))
    };

    private static Group BuildTaxiCL(IniAirbusKeys k) => new()
    {
        Id = "TAXI_CL", Name = "Taxi Checklist",
        Items = Items(
            Reminder("TXC_FCTEST", "TAXI_CL", "Flight controls: CHECKED"),
            Reminder("TXC_FLAPS", "TAXI_CL", "Flaps setting: SET",
                s => AirbusReadbackFormat.FlapsLever(s.GetValue(IniAirbusKeys.Flaps))),
            Auto("TXC_WXR", "TAXI_CL", "Radar and predictive windshear: ON and AUTO", S.WxrOnAuto, v => v > 0.5, null),
            Reminder("TXC_ENGMODE", "TAXI_CL", "Engine mode selector: SET", EngineModeText(k)),
            Auto("TXC_MEMO_AUTOBRK", "TAXI_CL", "Autobrake: MAX", S.AutobrakeMax, v => v > 0.5, null),
            Auto("TXC_MEMO_SIGNS", "TAXI_CL", "Seat belts: ON", S.SignsOn, v => v > 0.5, null),
            Auto("TXC_MEMO_SPLRS", "TAXI_CL", "Spoilers: ARMED", IniAirbusKeys.SpoilersArmed, v => v > 0.5, null),
            Auto("TXC_MEMO_FLAPS", "TAXI_CL", "Flaps: T.O", IniAirbusKeys.Flaps, S.IsTakeoffFlaps, null),
            Reminder("TXC_MEMO_TOCFG", "TAXI_CL", "T.O config: NORMAL"))
    };

    private static Group BuildLineupCL(IniAirbusKeys k) => new()
    {
        Id = "LINEUP_CL", Name = "Line-up Checklist",
        Items = Items(
            Reminder("LUC_RUNWAY", "LINEUP_CL", "Takeoff runway: CONFIRMED"),
            Reminder("LUC_CABIN", "LINEUP_CL", "Cabin: READY"),
            Auto("LUC_TCAS", "LINEUP_CL", "TCAS: TA/RA", k.TcasMode, v => Math.Abs(v - 2) < 0.5, null,
                live: s => AirbusReadbackFormat.Tcas(s.GetValue(k.TcasMode))),
            Reminder("LUC_PACKS", "LINEUP_CL", "Packs 1 and 2: SET",
                s => AirbusReadbackFormat.Packs(s.GetValue(k.Packs[0]), s.GetValue(k.Packs[1]))))
    };

    private static Group BuildApproachCL(IniAirbusKeys k) => new()
    {
        Id = "APPROACH_CL", Name = "Approach Checklist",
        Items = Items(
            Reminder("APC_BARO", "APPROACH_CL", "Baro reference: SET", s => s.BaroText()),
            Auto("APC_SEATBELTS", "APPROACH_CL", "Seat belts: ON", S.SeatBeltsOn, v => v > 0.5, null),
            Reminder("APC_MINIMUM", "APPROACH_CL", "Minimum: SET"),
            Reminder("APC_AUTOBRAKE", "APPROACH_CL", "Autobrake: SET",
                s => s.AutobrakeText()),
            Reminder("APC_ENGMODE", "APPROACH_CL", "Engine mode selector: SET", EngineModeText(k)))
    };

    /// <summary>"Engine mode selector: SET"'s live value: where the selector is, in the words the FlyByWire A32NX's, the
    /// Fenix's and the Headwind A330's lines say it ("crank", "normal", "ignition start"), never the panel's ("Norm", "Ign
    /// Start"): the A330 selector keeps the A320 family's encoding (0 Crank, 1 Norm, 2 Ign Start). A read between two
    /// positions is said as the nearer one (the formatter rounds), so only an unread or out-of-range read gives no value.</summary>
    private static Func<S, string?> EngineModeText(IniAirbusKeys k) => s => AirbusReadbackFormat.EngineMode(s.GetValue(k.EngineModeSelector));

    private static Group BuildLandingCL(IniAirbusKeys k) => new()
    {
        Id = "LANDING_CL", Name = "Landing Checklist",
        Items = Items(
            Auto("LDC_MEMO_GEAR", "LANDING_CL", "Landing gear: DOWN", S.GearDown, v => v > 0.5, null,
                live: s => IniAirbusGearConfirmation.DownLiveText(s.GetValue)),
            Auto("LDC_MEMO_SIGNS", "LANDING_CL", "Seat belts: ON", S.SeatBeltsOn, v => v > 0.5, null),
            Reminder("LDC_MEMO_CABIN", "LANDING_CL", "Cabin: READY"),
            Auto("LDC_MEMO_SPLRS", "LANDING_CL", "Spoilers: ARMED", IniAirbusKeys.SpoilersArmed, v => v > 0.5, null),
            Auto("LDC_MEMO_FLAPS", "LANDING_CL", "Flaps: SET", S.LdgFlapsSet, v => v > 0.5, null,
                live: s => AirbusReadbackFormat.FlapsLever(s.GetValue(IniAirbusKeys.Flaps))))
    };

    private static Group BuildAfterLandingCL(IniAirbusKeys k) => new()
    {
        Id = "AFTER_LANDING_CL", Name = "After Landing Checklist",
        Items = Items(
            Auto("ALC_WXR", "AFTER_LANDING_CL", "Radar and predictive windshear: OFF", S.WxrPwsOff, v => v > 0.5, null))
    };

    private static Group BuildParkingCL(IniAirbusKeys k) => new()
    {
        Id = "PARKING_CL", Name = "Parking Checklist",
        Items = Items(
            Reminder("PKC_PARKBRK", "PARKING_CL", "Parking brake or chocks: SET",
                s => AirbusReadbackFormat.OnOff(s.GetValue(IniAirbusKeys.ParkingBrake))),
            Auto("PKC_ENGINES", "PARKING_CL", "Engines: OFF", S.EnginesOff, v => v > 0.5, null),
            Auto("PKC_WINGLT", "PARKING_CL", "Wing lights: OFF", k.WingLights, v => v < 0.5, null),
            Auto("PKC_FUELPUMPS", "PARKING_CL", "Fuel pumps: OFF", S.FuelPumpsOff, v => v > 0.5, null))
    };

    private static Group BuildSecuringCL(IniAirbusKeys k) => new()
    {
        Id = "SECURING_CL", Name = "Securing Checklist",
        Items = Items(
            Auto("SCC_OXY", "SECURING_CL", "Oxygen: OFF", k.CrewOxygen, v => v < 0.5, null),
            Auto("SCC_EMEREXIT", "SECURING_CL", "Emergency exit lights: OFF", k.EmerExit, v => Math.Abs(v - 2) < 0.5, null),
            Reminder("SCC_EFBS", "SECURING_CL", "EFBs: OFF"),
            Auto("SCC_BAT", "SECURING_CL", "Batteries: OFF", S.BatteriesOff, v => v > 0.5, null))
    };

    // -----------------------------------------------------------------------
    // Item builders
    // -----------------------------------------------------------------------

    private static Item Auto(string id, string groupId, string label, string field, Func<double, bool> condition,
        CheckFn? action, Func<S, string?>? live = null) => new()
    {
        Id = id, GroupId = groupId, Label = label,
        Type = ChecklistItemType.AutoDetectable,
        AutoCompleteAllowed = true,
        ManualCompletionAllowed = true,
        StateFieldName = field,
        StateCondition = condition,
        RevertBehavior = RevertBehavior.RevertToState,
        CheckAction = action,
        LiveValue = live,
    };

    /// <summary>
    /// An ECAM page line (ENG, APU, DOOR, STS): it presses the page key, as its flow step does, and is judged by whether the
    /// page shows (<see cref="S.EcamPageShowsField"/>: the number the map's key selects, or STS's measured 14), so a hand
    /// tick whose page never shows reverts and says "Unable to complete" (FO-9), and a tick over the page already showing
    /// presses nothing (FO-12; a second press would return the display to automatic).
    /// </summary>
    private static Item EcamPage(string id, string groupId, string label, string page) =>
        Auto(id, groupId, label, S.EcamPageShowsField(page), v => v > 0.5,
            (e, _) => e.Set(IniAirbusActionExecutor.EcamPagePrefix + page, 1));

    private static Item ActionManual(string id, string groupId, string label, CheckFn action) => new()
    {
        Id = id, GroupId = groupId, Label = label,
        Type = ChecklistItemType.Actionable,
        ManualCompletionAllowed = true,
        CheckAction = action,
    };

    /// <summary>A cockpit lighting scene line, the A32NX's of the same id in its words: a manual line whose tick writes the four
    /// brightness knobs in one group, as the flow's step does (<see cref="IniAirbusKeys.SceneWrites"/>).</summary>
    private static Item Scene(string id, string groupId, IniAirbusKeys k, IniAirbusKeys.LightScene scene) =>
        ActionManual(id, groupId, IniAirbusFlowDefinitions.SceneLabel, (e, _) => e.SetGroupAsync(k.SceneWrites(scene)));

    private static Item Reminder(string id, string groupId, string text, Func<S, string?>? live = null) => new()
    {
        Id = id, GroupId = groupId, Label = text,
        Type = ChecklistItemType.CaptainReminder,
        ManualCompletionAllowed = true,
        ReminderText = text,
        LiveValue = live,
    };

    private static Item LeaveAlone(Item item, Func<S, bool> when, string text)
    {
        item.LeaveAloneWhen = when;
        item.LeaveAloneText = text;
        return item;
    }

    /// <summary>True unless every engine reads stopped (unread counts as running).</summary>
    internal static bool EnginesNotStopped(S s) => !(s.GetValue(S.EnginesOff) > 0.5);

    internal const string EnginesRunningText = "Left as it is: the engines do not read stopped.";

    /// <summary>True unless the aircraft reads on the ground (unread counts as airborne).</summary>
    internal static bool NotOnGround(S s) => !s.IsPosition("SIM_ON_GROUND", 1);

    internal const string NotOnGroundText = "Left as it is: the aircraft is not on the ground.";

    /// <summary>The Securing flow's APU-flap wait, in the tick.</summary>
    internal const int ApuFlapWaitMs = 150_000;
}

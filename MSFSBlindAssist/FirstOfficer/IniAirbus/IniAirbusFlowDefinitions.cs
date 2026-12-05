using MSFSBlindAssist.FirstOfficer.Airbus;
using MSFSBlindAssist.FirstOfficer.Models;

namespace MSFSBlindAssist.FirstOfficer.IniAirbus;

using Flow = Models.FlowDefinition<IniAirbusStateEvaluator>;
using Step = Models.FlowStep<IniAirbusStateEvaluator>;
using S = IniAirbusStateEvaluator;

/// <summary>
/// iniBuilds A330-200 (MSFS 2024) First Officer flows — the Airbus phases of the other Airbus profiles
/// (FBWA320/HWA330: Electrical Power Up through Securing), built from <see cref="IniAirbusKeys"/>.
///
/// ORDER: the FlyByWire A32NX First Officer's (the owner, 2026-12-03): each flow keeps the A32NX flow's order for the
/// steps both have (FbwA320FlowDefinitions), and an A330 step the A32NX lacks sits beside the A32NX step nearest in
/// purpose. One place is kept against it: Shutdown keeps the beacon on until every engine reads stopped, as the beacon
/// line's tick does, where the A32NX switches it off before its engines-stopped wait. Securing waits for the APU flap
/// before external power goes, as the A32NX's (FOA-10). The engines start 1 then 2 (<see cref="IniAirbusKeys.StartOrder"/>),
/// and After Start, not Engine Start, sets the selector back to NORM, as on the A32NX. IniAirbusA320ParityTests pins
/// the order, flows and checklists alike.
///
/// WORDS: the FlyByWire A32NX First Officer's (the owner, 2026-12-03): each step says the words of the A32NX flow's step
/// with the same id (FbwA320FlowDefinitions), and so does every line beside it that names a control (leave-alone,
/// dependency and wait lines, Captain reminders). The panels keep the aircraft's own labels; only what the First Officer
/// says is the A32NX's. A step with no A32NX id, or with other words on purpose, is pinned with its reason in
/// IniAirbusA320ParityTests.
///
/// ENGINE START AND SHUTDOWN are the First Officer's (2026-10-28, owner): start selector IGN START (read
/// back, Stop), then each master ON (read back, Stop) and a wait for that engine to read STARTED — its
/// own ENGINE_n_AVAIL held, with N2 steady, for 3 s (Stop on a 180 s timeout, the master left ON for the
/// Captain to judge) — before the next. After Start then sets the selector NORM (AS_MODE_NORM, read back in
/// the same start window). Shutdown cuts the masters only on the ground, with the parking brake read SET and
/// the APU or ground power on the buses, and waits for every engine to read stopped before the beacon and the
/// fuel pumps go off. The master and selector writes are measured on the ground (2026-11-19: an engine 2 start
/// with them reached AVAIL); this flow itself is not yet flown (IniAirbusKeys).
///
/// WHAT THE FIRST OFFICER DOES NOT DO HERE, and why (each is a Captain reminder, never a write):
/// <list type="bullet">
/// <item>Parking brake: its write direction is listed unverified in docs/ini-a330.md.</item>
/// <item>Altimeter STD/QNH: the STD presses are untested (docs/ini-a330.md), so the phase monitor speaks
/// the transition reminders instead.</item>
/// </list>
/// The ADIRS are the First Officer's, as the Fenix's: IRS NAV by value was measured 2026-11-19 through the calculator (all three
/// aligned); BA's own route is measured in the owner's live run (plan 06 Task 4). Preflight sets the three to Nav and Securing,
/// behind its ground and engines-stopped guards (FO-25), to Off, each read back on INI_IRSn_STATE.
/// The APU and engine fire tests are the First Officer's, as the Fenix's: plan 06 measured them on 2026-11-30 (each held
/// key lit its test, and its release cleared it), so Preflight holds each for the panel's own hold and reads the test lit.
/// The ground spoilers and the flap lever are the First Officer's, as on the Fenix: plan 06's Task 4 measured the
/// arm, the disarm and every flap detent on 2026-11-30, so After Start arms and sets the plan's take-off flaps, After
/// Takeoff and After Landing disarm, Landing re-arms and After Landing sets the flaps up, each read back. After Start
/// and After Landing open with the ground guard, and their spoiler and flap lines are left alone off the ground: an A330
/// difference from the Fenix, on purpose, since these writes move real controls.
/// Engine running is read from the aircraft's own ENGINE_n_AVAIL (N2 when that is unread), and every
/// engine, fuel and battery cut is behind a read-only guard (FO-25).
/// </summary>
public static class IniAirbusFlowDefinitions
{
    public static List<Flow> Build(IniAirbusKeys k) => new()
    {
        BuildElectricalPowerUp(k),
        BuildPreflight(k),
        BuildBeforeStart(k),
        BuildEngineStart(k),
        BuildAfterStart(k),
        BuildTaxi(k),
        BuildLineup(k),
        BuildAfterTakeoff(k),
        BuildDescent(k),
        BuildApproach(k),
        BuildLanding(k),
        BuildAfterLanding(k),
        BuildShutdown(k),
        BuildSecure(k),
    };

    // -----------------------------------------------------------------------
    private static Flow BuildElectricalPowerUp(IniAirbusKeys k) => new()
    {
        Id = "ELECTRICAL_POWER_UP", Name = "Electrical Power Up",
        Description = "Safety checks, batteries AUTO, external power A and B if available, nav and logo lights, then the cockpit, dome and standby compass lights, then the panel and integral brightness.",
        RelatedChecklistGroupIds = new[] { "ELEC_POWER_UP" },
        Steps = Steps(
            EnginesStoppedGuard("EPU_ENGINES_STOPPED"),
            // ...and never airborne (FO-25), as its master ticks require: with both engines out in flight
            // the masters are what a relight needs. Links no line (the Headwind A330's EPU_ON_GROUND).
            OnGroundGuard("EPU_ON_GROUND"),
            // the A32NX's order (IniAirbusA320ParityTests). Cold and dark only (behind the guards above): every master OFF
            // and the selector NORM
            Masters(n => Done(Skip(SW($"EPU_CHK_MASTER{n}", $"Engine {n} master: OFF", k.Master(n), 0),
                s => s.IsPosition(k.Master(n), 0)), $"EPU_CHK_MASTER{n}")),
            Done(Skip(SW("EPU_CHK_MODE", "Engine mode selector: NORM", k.EngineModeSelector, IniAirbusKeys.ModeNorm),
                s => s.IsPosition(k.EngineModeSelector, IniAirbusKeys.ModeNorm)), "EPU_CHK_MODE"),
            // read only: the lever is the Captain's to move
            Done(Skip(WaitForField("EPU_CHK_GEAR", "Gear lever: DOWN", IniAirbusKeys.GearLever, v => v > 0.5, 5),
                s => s.GetValue(IniAirbusKeys.GearLever) > 0.5), "EPU_CHK_GEAR"),
            // the wipers, one group step as the Fenix's: both read back on their own switch (CPT_WIPER_SWITCH and
            // FO_WIPER_SWITCH, the latter measured to follow its switch 2026-12-01), a wiper that never moves named by the
            // executor; already set when both read Off
            Done(Skip(Multi("EPU_CHK_WIPERS", "Wipers: OFF", k.Wipers.Select(w => (w, (int?)0)).ToArray()),
                s => s.GetValue(S.WipersOff) > 0.5), "EPU_CHK_WIPERS"),
            Done(Skip(SW("EPU_CHK_WXR", "Weather radar: OFF", k.WxSystem, 1),
                s => s.IsPosition(k.WxSystem, 1)), "EPU_CHK_WXR"),
            // read only, after the radar as the A32NX's: the brake is the Captain's to set
            Done(Skip(WaitForField("EPU_CHK_PARK", "Parking brake: ON", IniAirbusKeys.ParkingBrake, v => v > 0.5, 5),
                s => s.GetValue(IniAirbusKeys.ParkingBrake) > 0.5), "EPU_CHK_PARK"),
            Done(Skip(Multi("EPU_BATS", "Batteries: AUTO", k.Batteries.Select(b => (b, (int?)1)).ToArray()),
                s => s.GetValue(S.BatteriesOn) > 0.5), "EPU_BATS"),
            // external power only when its AVAIL lamp reads lit; left alone (said so) when it reads dark. "External power
            // A": the A330 has two external power buttons, A and B
            // Each step skips on its own button (A's on A alone, B's on B alone: S.ExtPowerOn reads A or B, so with B on A
            // would never come on). The GPU feeds both buttons, so both are left alone on the one availability read.
            Done(LeaveAlone(Skip(SW("EPU_EXTPWR", "External power A: ON", k.ExtPower[0], 1),
                    s => s.IsOn(k.ExtPower[0])),
                ExtPowerUnavailable, "No external power available. External power A left off."), "EPU_EXTPWR"),
            // Source: the simulator's A330 checklist, 2 Preliminary Cockpit Prep, "EXT B: AUTO". Right after A (the owner's ruling of
            // 2026-12-03, plan 06's record); the line EPU_EXTPWR stands for both buttons, so both steps link it (FO-6)
            Done(LeaveAlone(Skip(SW("EPU_EXTPWR_B", "External power B: ON", k.ExtPower[1], 1),
                    s => s.IsOn(k.ExtPower[1])),
                ExtPowerUnavailable, "No external power available. External power B left off."), "EPU_EXTPWR"),
            // the nav and logo lights right after external power, as the A32NX's
            Done(Skip(SW("EPU_NAVLOGO", "Nav and logo lights: ON", k.NavLogo, 1),
                s => s.GetValue(k.NavLogo) < 1.5), "EPU_NAVLOGO"),
            // the annunciator lights bright, the A32NX's EPU_COCKPITLT (its words and id)
            Done(Skip(SW("EPU_COCKPITLT", "Cockpit lights: set", k.AnnLights, 1),
                s => s.IsPosition(k.AnnLights, 1)), "EPU_COCKPITLT"),
            Done(Skip(DomeBright("EPU_DOME", k), s => s.GetValue(S.DomeBright) > 0.5), "EPU_DOME"),
            Done(Skip(SW("EPU_STBYCOMPASS", "Standby compass light: ON", k.StbyCompassLight, 1),
                s => s.IsOn(k.StbyCompassLight)), "EPU_STBYCOMPASS"),
            // the A32NX's EPU_LTSCENE (its words and id), DayPrep: the integral and flood knobs
            Done(Scene("EPU_LTSCENE", k, IniAirbusKeys.LightScene.DayPrep), "EPU_LTSCENE"))
    };

    // -----------------------------------------------------------------------
    private static Flow BuildPreflight(IniAirbusKeys k) => new()
    {
        Id = "PREFLIGHT", Name = "Preflight",
        Description = "Cockpit preparation: recorder ground control, IRS, crew oxygen, APU and engine fire tests, ECAM door page, packs, crossbleed, pack flow, hot air, cabin pressure mode, landing elevation AUTO, exterior lights and signs, then the cockpit setup checks: FADEC ground power OFF, trim tank mode AUTO, trim tank feed AUTO, anti-skid and nose wheel steering ON, switching panel NORM (FADEC ground power and the trim tank feed are guarded: a Captain reminder when wrong); altitude reporting, TCAS traffic, flight directors, then the Captain's setup.",
        RelatedChecklistGroupIds = new[] { "PREFLIGHT" },
        Steps = Steps(
            // the A32NX's order (IniAirbusA320ParityTests): recorder ground control, the IRS and the crew oxygen, the fire
            // tests and the door page, the air conditioning and the cabin pressure, the exterior lights and signs, the
            // transponder and the flight directors, then the Captain's items.
            // Recorder ground control, as the Headwind A330's: read on its own state, INI_GND_CTL (IniAirbusKeys.StateReads,
            // measured 2026-11-30), so already set when it reads On, and the write read back there
            Done(Skip(SW("PF_GNDCTL", "Recorder ground control: ON", k.CvrGndCtl, 1),
                s => s.IsPosition(k.CvrGndCtl, 1)), "PF_GNDCTL"),
            // ADIRS, the First Officer's as the Fenix's: the three mode selectors to Nav, each read back on its own state
            // (INI_IRSn_STATE) by the executor, one that never moves named; already set when all three read Nav
            Done(Skip(Multi("PF_IRS", "IRS 1, 2 and 3: NAV", k.IrsModeReads.Select(i => (i, (int?)1)).ToArray()),
                s => s.GetValue(S.IrsNav) > 0.5), "PF_IRS"),
            Done(Skip(SW("PF_OXY", "Crew oxygen supply: ON", k.CrewOxygen, 1),
                s => s.IsOn(k.CrewOxygen)), "PF_OXY"),
            // The fire tests together after the oxygen, as the A32NX's. The APU fire test, the First Officer's as the Fenix's
            // (measured 2026-11-30: its key held lit INI_APU_FIRE_TEST with the master warning and the ECAM APU page, and its
            // release cleared them): held for the panel's own hold, done once the test reads lit during it
            // (IniAirbusActionExecutor)
            Done(SW("PF_FIRE_APU", "APU fire test", k.ApuFireTest, 1), "PF_FIRE_APU"),
            // the engine fire test, as the APU's (measured the same day: INI_ENG_FIRE_TEST, the ECAM ENG page). ONE key on this
            // aircraft (INI_ENG1_FIRE_TEST and INI_ENG2_FIRE_TEST stayed 0), so one step where the A32NX has one per engine
            Done(SW("PF_FIRE_ENG", "Engine fire test", k.EngFireTest, 1), "PF_FIRE_ENG"),
            // the door page after the fire tests, as the A32NX's
            Done(SW("PF_ECAMDOOR", "ECAM page: door", IniAirbusActionExecutor.EcamPagePrefix + "DOOR", 1), "PF_ECAMDOOR"),
            // the air conditioning, crossbleed after the packs as the A32NX's, then the cabin pressure
            Done(Skip(Multi("PF_PACKS", "Packs 1 and 2: ON", k.Packs.Select(p => (p, (int?)1)).ToArray()),
                s => s.GetValue(S.PacksOn) > 0.5), "PF_PACKS"),
            Done(Skip(SW("PF_XBLEED", "Crossbleed: AUTO", k.CrossBleed, 1),
                s => s.IsPosition(k.CrossBleed, 1)), "PF_XBLEED"),
            Done(Skip(SW("PF_PACKFLOW", "Pack flow: NORMAL", k.PackFlow, 1),
                s => s.IsPosition(k.PackFlow, 1)), "PF_PACKFLOW"),
            Done(Skip(Multi("PF_HOTAIR", "Hot air: ON", k.HotAir.Select(h => (h, (int?)1)).ToArray()),
                s => s.GetValue(S.HotAirOn) > 0.5), "PF_HOTAIR"),
            Done(Skip(SW("PF_PRESSMODE", "Cabin pressure mode: AUTO", k.PressMode, IniAirbusKeys.PressAuto),
                s => s.IsPosition(k.PressMode, IniAirbusKeys.PressAuto)), "PF_PRESSMODE"),
            // Source: the simulator's A330 checklist, 3 Cockpit Preparation, "LDG ELEV: AUTO" (the owner's ruling of 2026-12-03,
            // plan 06's record); the A32NX has no step. The knob is a continuous row (0 = AUTO), written by its input event
            // with 0 (the First Officer's write path takes a continuous row) and read back on INI_LDG_ELEV_KNOB. After the
            // cabin pressure mode, silent when it already reads AUTO. No checklist line: the A32NX has none
            Skip(SW("PF_LDG_ELEV", "Landing elevation: AUTO", k.LdgElev, IniAirbusKeys.LdgElevAuto),
                s => s.IsPosition(k.LdgElev, IniAirbusKeys.LdgElevAuto)),
            // the exterior lights and signs after the cabin pressure, as the A32NX's
            Done(Skip(SW("PF_STROBE", "Strobes: AUTO", k.Strobe, 1),
                s => s.IsPosition(k.Strobe, 1)), "PF_STROBE"),
            Done(Skip(SW("PF_WING_LT", "Wing lights: OFF", k.WingLights, 0),
                s => s.IsPosition(k.WingLights, 0)), "PF_WING_LT"),
            Done(Skip(SW("PF_NOSMOKE", "No smoking: AUTO", k.NoSmoking, 1),
                s => s.IsPosition(k.NoSmoking, 1)), "PF_NOSMOKE"),
            Done(Skip(SW("PF_EMEREXIT", "Emergency exit lights: ARM", k.EmerExit, 1),
                s => s.IsPosition(k.EmerExit, 1)), "PF_EMEREXIT"),
            // The cockpit setup checks after the emergency exit lights (the owner's ruling of 2026-12-03, plan 06's record). Each
            // is normally right from cold and dark and says nothing beyond "Already set"; the A32NX has no step for any of
            // them and the A32NX's checklist no line, so none ticks a checklist line. The source of each is the simulator's
            // A330 checklist.
            // 2 Preliminary Cockpit Prep, "ENGINE 1, 2 FADEC GROUND POWER: OFF". GUARDED: BA's writes never open a guard, so a
            // read-only check and a Captain reminder when either reads On or unread (the shutdown parking brake's pattern). The
            // reminder names where BA's panels put the switches, section then panel, as the landing autobrake's does, and the
            // switches by their own rows' names (never "GND PWR", which a screen reader spells out)
            Skip(CaptainAt("PF_FADEC_GND_PWR", "FADEC ground power: OFF",
                    "FADEC ground power: OFF. Overhead section, Engine Start panel, FADEC Engine 1 and 2, under their guards"),
                s => k.FadecGroundPower.All(f => s.IsPosition(f, 0))),
            // 3 Cockpit Preparation, "TRIM TANK MODE: AUTO": a push-button that toggles, pressed once when it reads Forward
            Skip(SW("PF_TRIM_TANK_MODE", "Trim tank mode: AUTO", k.TrimTankMode, 0),
                s => s.IsPosition(k.TrimTankMode, 0)),
            // 3 Cockpit Preparation, "TRIM TANK FEED: AUTO". GUARDED with an interlock: it moves only while its guard reads
            // open (INI_TRIM_TANK_SELECTOR_GUARD 1) and BA's writes never open guards, so a read-only check and a Captain reminder,
            // naming the place and the selector as FADEC ground power's does
            Skip(CaptainAt("PF_TRIM_TANK_FEED", "Trim tank feed: AUTO",
                    "Trim tank feed: AUTO. Overhead section, Fuel panel, Trim Tank Feed Selector: open its guard first"),
                s => s.IsPosition(k.TrimTankFeed, IniAirbusKeys.TrimTankFeedAuto)),
            // 3 Cockpit Preparation, "A/SKID & N/W STEERING SWITCH: ON"
            Skip(SW("PF_ANTISKID", "Anti-skid and nose wheel steering: ON", k.AntiSkid, 1),
                s => s.IsPosition(k.AntiSkid, 1)),
            // 3 Cockpit Preparation, "SWITCHING PANEL: NORM", "DMC SELECTOR: AUTO", "ECAM/ND SELECTOR: NORM": one group step, as
            // the wipers' EPU_CHK_WIPERS; each selector to its own Norm (the two EFIS DMC selectors put Norm at different values)
            Skip(Multi("PF_SWITCHING_PANEL", "Switching panel: NORM", k.SwitchingPanel.Select(p => (p.Key, (int?)p.Norm)).ToArray()),
                s => k.SwitchingPanel.All(p => s.IsPosition(p.Key, p.Norm))),
            // a normal step as the Fenix's: its read is its own input event, the only state the aircraft keeps for the switch
            // (measured 2026-12-01: switching it Off changed no L:var and the transponder kept reporting ALT), so it is already
            // set when that reads On, done once it reads On after the write, and failed otherwise
            Done(Skip(SW("PF_ALTRPTG", "Altitude reporting: ON", k.AltReporting, 1),
                s => s.IsOn(k.AltReporting)), "PF_ALTRPTG"),
            Done(Skip(SW("PF_TCASTRAFFIC", "TCAS traffic: ALL", k.TcasTraffic, 1),
                s => s.IsPosition(k.TcasTraffic, 1)), "PF_TCASTRAFFIC"),
            // both flight directors in one step, where the A32NX has PF_FD1 and PF_FD2
            Done(Skip(Multi("PF_FDS", "Flight directors 1 and 2: ON", (k.CaptFd, 1), (k.FoFd, 1)),
                s => s.GetValue(S.FdsOn) > 0.5), "PF_FDS"),
            Captain("PF_BARO", "Set QNH on both altimeters and the standby altimeter"),
            Captain("PF_FCUALT", "Set the initial cleared altitude on the FCU"),
            Captain("PF_SQUAWK", "Set the squawk code"),
            // the A32NX's words: the A330's EFB window imports SimBrief from its Dashboard as the flyPad does (plan 07, the
            // Dashboard and Payload imports through BA's window, 2026-11-29)
            Captain("PF_EFB", "EFB setup — import SimBrief, load fuel and payload"),
            Captain("PF_MCDU", "MCDU setup — INIT, flight plan, and PERF pages"))
    };

    // -----------------------------------------------------------------------
    private static Flow BuildBeforeStart(IniAirbusKeys k) => new()
    {
        Id = "BEFORE_START", Name = "Before Start",
        Description = "ECAM APU page, APU start, APU bleed, fuel pumps, external power off, seatbelt signs, beacon, FCU managed modes with the Captain's altitude reminder, the cockpit door closed and locked (its step waits up to 10 s for the door to read closed), then the Captain's items before pushback.",
        RelatedChecklistGroupIds = new[] { "BEFORE_START" },
        Steps = Steps(
            Done(SW("BS_ECAMAPU", "ECAM page: APU", IniAirbusActionExecutor.EcamPagePrefix + "APU", 1), "BS_ECAMAPU"),
            // APU: master, dwell, START, wait for AVAIL. A timeout STOPS the flow here, before external
            // power is switched off below — never a silent transfer to the batteries. The AVAIL wait, not
            // the master write, completes "APU: ON and available" (FO-6/FO-11).
            Skip(SW("BS_APU_MASTER", "APU master: ON", k.ApuMaster, 1),
                s => s.IsOn(k.ApuMaster) || IniAirbusActionExecutor.IsApuAvailable(s.GetValue(k.ApuAvailLamp))),
            Skip(Wait("BS_APU_DWELL", "Waiting before APU start", 3),
                s => IniAirbusActionExecutor.IsApuAvailable(s.GetValue(k.ApuAvailLamp))),
            Skip(SW("BS_APU_START", "APU start", k.ApuStart, 1),
                s => IniAirbusActionExecutor.IsApuAvailable(s.GetValue(k.ApuAvailLamp))),
            Done(WaitForField("BS_APU_AVAIL", "Waiting for APU available", k.ApuAvailLamp, v => v > 0.5, 180,
                onTimeout: FlowStepFailurePolicy.Stop), "BS_APU"),
            Done(Skip(SW("BS_APUBLEED", "APU bleed: ON", k.ApuBleed, 1),
                s => s.IsOn(k.ApuBleed)), "BS_APUBLEED"),
            // the wing pumps are read back; the centre pumps read their own input event (EchoStep). Only the centre step
            // carries the line, after the wing step, so the line is ticked only once both are done. On an aircraft with no
            // centre pumps the centre step passes without a word (NotFittedPasses), and the line ticks from its own state.
            // Two steps for the A32NX's one BS_FUELPUMPS, in its words: "Fuel pumps", "Center tank pumps"
            Skip(Multi("BS_FUELPUMPS_WING", "Fuel pumps: ON", WingPumps(k).Select(p => (p.Key, (int?)p.On)).ToArray()),
                s => WingPumps(k).All(p => s.IsPosition(p.Key, p.On))),
            Done(NotFittedPasses(EchoStep(Multi("BS_FUELPUMPS", "Center tank pumps: ON", CentrePumps(k).Select(p => (p.Key, (int?)p.On)).ToArray()),
                "BS_FUELPUMPS_WING", "Center tank pumps ON")), "BS_FUELPUMPS"),
            Done(Skip(Multi("BS_EXTPWR_OFF", "External power: OFF", k.ExtPower.Select(e => (e, (int?)0)).ToArray()),
                s => s.GetValue(S.ExtPowerOff) > 0.5), "BS_EXTPWR_OFF"),
            Done(Skip(SW("BS_SEATBELTS", "Seatbelt signs: ON", k.SeatBelts, 1),
                s => s.GetValue(S.SeatBeltsOn) > 0.5), "BS_SEATBELTS"),
            Also(Done(Skip(SW("BS_BEACON", "Beacon: ON", k.Beacon, 1),
                s => s.IsOn(k.Beacon)), "BS_BEACON"), "BSC_BEACON"),
            // the FCU managed pushes, as the Headwind A330's (and the Fenix's and the A32NX's): nothing reads a push back yet,
            // so each is said sent (IniAirbusKeys.PressesNotReadBack)
            Done(SW("BS_FCUSPD", "FCU speed: managed", k.FcuSpeedPush, 1), "BS_FCUSPD"),
            Done(SW("BS_FCUHDG", "FCU heading: managed", k.FcuHeadingPush, 1), "BS_FCUHDG"),
            Captain("BS_ALT", "Set cleared altitude on the FCU"),
            Done(SW("BS_FCUALT", "FCU altitude: pushed", k.FcuAltitudePush, 1), "BS_FCUALT"),
            // the A32NX's BS_COCKPITDOOR (its words and id): the door switch to Lock, closing the door (measured 2026-11-29: a
            // set of 2 closed it). No skip and no Norm write: the switch's own read is no state of the door, so the write is
            // read back on the DOOR (IniAirbusKeys.ReadBackOf), right whether or not the switch springs back to Norm by itself,
            // which only the owner's sim check can tell. That read-back waits up to 10 s for the door to read Closed
            // (IniAirbusActionExecutor.DoorReadBackMs) and is the door's one confirmation: the flow goes on to the Captain's
            // items, as the A32NX's does, with no wait of its own after it
            Done(SW("BS_COCKPITDOOR", "Cockpit door: closed and locked", k.CockpitDoorLock, IniAirbusKeys.DoorLockPosition), "BS_COCKPITDOOR"),
            Captain("BS_DOORS", "Close doors and remove ground services on the EFB"),
            Captain("BS_THRLEVERS", "Confirm thrust levers idle"),
            // the fleet's Before Start tail: ACARS, then the clearance (FoChecklistRefinementTests)
            Captain("BS_ACARS", "Start ACARS"),
            Captain("BS_CLEARANCE", "Obtain pushback and start clearance"))
    };

    // -----------------------------------------------------------------------
    private static Flow BuildEngineStart(IniAirbusKeys k)
    {
        string order = string.Join(", ", k.StartOrder.Take(k.StartOrder.Count - 1)) + " then " + k.StartOrder[^1];
        var steps = new List<object>
        {
            // the First Officer starts engines on the ground only (an airborne relight is the Captain's)
            OnGroundGuard("ES_ON_GROUND"),
            // read-only, Stop: with the simulator's engine covers on an engine start holds N2 at 0 for a minute (measured),
            // so the flow says so and stops before any write, never a silent wait. Only a cover definitely read on stops it:
            // an unread cover is not a cut guard (FO-25), covers on only make a start slow. 0 s: read once, no wait.
            WaitForField("ES_COVERS", "Engine covers: OFF", S.EngineCoversOff, v => v > 0.5, 0,
                onTimeout: FlowStepFailurePolicy.Stop),
            Done(SW("ES_ECAMENG", "ECAM page: engine", IniAirbusActionExecutor.EcamPagePrefix + "ENG", 1), "ES_ECAMENG"),
            // STOPS the flow when the selector does not read IGN START: a master opened with the selector
            // at NORM gets fuel with no start sequence, and a selector that never moved would leave every
            // master refused and a long wait on nothing. Read back by the executor, in the start window
            // (IniAirbusActionExecutor.StartReadBackMs), never the shared flow's 2.6 s verify.
            Stop(Done(Skip(SW("ES_MODE", "Engine mode selector: IGN START", k.EngineModeSelector, IniAirbusKeys.ModeIgnStart),
                s => s.IsPosition(k.EngineModeSelector, IniAirbusKeys.ModeIgnStart)), "ES_MODE")),
        };
        foreach (int n in k.StartOrder)
        {
            string master = k.Master(n);
            // a master that does not read ON (the executor's read-back, in the start window) stops the flow, never a
            // wait on a dead start; skipped (never pressed) over an engine already running, so a toggling master is
            // never pressed OFF
            // the master in the A32NX's words, never the panel's "Master Cutoff" (the owner, 2026-12-01 and 2026-12-03)
            steps.Add(Requires(Stop(Done(Skip(SW($"ES_ENG{n}", $"Engine {n} master: ON", master, 1),
                    s => s.IsOn(master) || s.GetValue(S.RunningField(n)) > 0.5), $"ES_ENG{n}")),
                "ES_MODE", $"Engine mode selector not at IGN START, so engine {n} master stays off."));
            // 180 s, Stop on a timeout (nothing latched): the engine must read started — its AVAIL held
            // with N2 steady — before the next one is started
            steps.Add(Done(WaitForField($"ES_ENG{n}_WAIT", StartWaitLabel(n), S.StartedField(n), v => v > 0.5, 180,
                onTimeout: FlowStepFailurePolicy.Stop), $"ES_ENG{n}_RUN"));
        }
        // the flow ends with the engines running, as the A32NX's: After Start sets the selector back to NORM (AS_MODE_NORM)
        return new Flow
        {
            Id = "ENGINE_START", Name = "Engine Start",
            Description = $"On the ground only, with the engine covers off: ECAM engine page, engine mode selector IGN START, "
                + $"then engines {order}, one at a time, each master on and waited until the engine runs steadily.",
            RelatedChecklistGroupIds = new[] { "ENGINE_START" },
            Steps = Steps(steps.ToArray()),
        };
    }

    /// <summary>
    /// The engine-start wait's words: the A32NX's ES_ENGn_N2 wait, with the A330's warning after it, in the A32NX's words
    /// (the owner, 2026-12-03). The First Officer never cuts fuel on a start it cannot judge, so a failed
    /// start leaves the master ON for the Captain. FlowManager speaks a wait's label as it starts, on a timeout and in
    /// "flow stopped. Unable to complete: …".
    /// </summary>
    internal static string StartWaitLabel(int engine) =>
        $"Engine {engine} starting — waiting for the engine to stabilize. If the start fails, engine {engine} master stays ON; "
        + "Captain, set it OFF.";

    // -----------------------------------------------------------------------
    private static Flow BuildAfterStart(IniAirbusKeys k) => new()
    {
        Id = "AFTER_START", Name = "After Start",
        Description = "On the ground only: engine mode selector NORM, APU bleed off, APU master off, ground spoilers armed, rudder trim reset, takeoff flaps from the plan, nose light taxi, anti-ice and pitch trim for the Captain, cockpit lights dim, dome light dim, standby compass light on, panel and integral brightness dim, ECAM status page.",
        RelatedChecklistGroupIds = new[] { "AFTER_START" },
        Steps = Steps(
            // on the ground only, read only, Stop: the arm and the take-off flaps below move real controls (an A330
            // difference from the Fenix, on purpose). Links no line
            OnGroundGuard("AS_ON_GROUND"),
            // the A32NX's order (IniAirbusA320ParityTests). The selector back to NORM after the start, as the A32NX's: the
            // Engine Start flow ends with the engines running. Read back by the executor in the start window, which goes by
            // the key (IniAirbusActionExecutor.ReadBackWindowMs)
            Done(Skip(SW("AS_MODE_NORM", "Engine mode selector: NORM", k.EngineModeSelector, IniAirbusKeys.ModeNorm),
                s => s.IsPosition(k.EngineModeSelector, IniAirbusKeys.ModeNorm)), "AS_MODE_NORM"),
            Done(Skip(SW("AS_APUBLEED_OFF", "APU bleed: OFF", k.ApuBleed, 0),
                s => s.IsPosition(k.ApuBleed, 0)), "AS_APUBLEED_OFF"),
            Done(Skip(SW("AS_APUMASTER_OFF", "APU master: OFF", k.ApuMaster, 0),
                s => s.IsPosition(k.ApuMaster, 0)), "AS_APUMASTER_OFF"),
            // the ground-spoiler arm, the Fenix's and the A32NX's AS_SPOILERS_ARM (no leave-alone, as theirs has none): the
            // First Officer's since Task 4 measured it on 2026-11-30 (the definition's calculator SPOILERS_ARM_ON set
            // INI_SPOILERS_ARMED to 1 within 2 s), read back by the executor
            Done(Skip(SW("AS_SPOILERS_ARM", "Ground spoilers: ARMED", IniAirbusKeys.SpoilersArmed, 1),
                s => s.IsOn(IniAirbusKeys.SpoilersArmed)), "AS_SPOILERS_ARM"),
            // the rudder trim reset, where the Headwind A330's is: a press, the step itself; it completes the After Start
            // Checklist's "Rudder trim: NEUTRAL" too, as theirs does, so a reset not sent keeps that line out of the latch (FO-6)
            Also(Done(SW("AS_RUDDERTRIM", "Rudder trim: RESET", k.RudderTrimReset, 1), "AS_RUDDERTRIM"), "ASC_RUDDER"),
            // the take-off flaps from the SimBrief plan, as the Fenix's and the A32NX's AS_FLAPS: the plan's 1, 2 or 3, read
            // back on the lever; no plan (or a setting out of range) is FO-20's silent skip. Every detent measured 2026-11-30
            // (the definition's calculator FLAPS_SET moved FLAPS HANDLE INDEX to each, plan 06 Task 4)
            Done(Provider("AS_FLAPS", "Flaps: takeoff setting", IniAirbusKeys.Flaps,
                s => { int f = s.TakeoffFlapsLeverIndex(); return f >= 1 ? f : (int?)null; }), "AS_FLAPS"),
            // the Captain sets them unless the lever already reads a take-off position (1-3), keyed on the LEVER, never on
            // the plan, as the Fenix's: with no plan the step above skips quietly, and a write that did not take leaves the
            // lever where it was. Unread is not set
            Skip(Captain("AS_FLAPS_CAPT", "Flaps: set for takeoff"), s => S.IsTakeoffFlaps(s.GetValue(IniAirbusKeys.Flaps))),
            Done(Skip(SW("AS_NOSE_TAXI", "Nose light: TAXI", k.NoseLight, 1),
                s => s.IsPosition(k.NoseLight, 1)), "AS_NOSE_TAXI"),
            // the anti-ice after the nose light, as the A32NX's
            Captain("AS_ANTIICE", "Set engine and wing anti-ice as required"),
            Captain("AS_PITCHTRIM", "Set pitch trim per the loadsheet"),
            // the annunciator lights dim, the A32NX's AS_COCKPITLT (its words and id)
            Done(Skip(SW("AS_COCKPITLT", "Cockpit lights: dim", k.AnnLights, 2),
                s => s.IsPosition(k.AnnLights, 2)), "AS_COCKPITLT"),
            // the dome light dim, the A32NX's AS_DOME (its words and id): the dome on and DOME LTS at Dim, never off
            Done(Skip(Multi("AS_DOME", "Dome light: dim", (k.Dome, IniAirbusKeys.DomeOn), (k.DomeLts, IniAirbusKeys.DomeLtsDim)),
                s => s.GetValue(S.DomeDim) > 0.5), "AS_DOME"),
            // the standby compass light on again and the DimFlight scene, the A32NX's AS_STBYCOMPASS and AS_LTSCENE (their words
            // and ids); the compass step is EPU_STBYCOMPASS's, a no-op skipped when it already reads on
            Done(Skip(SW("AS_STBYCOMPASS", "Standby compass light: ON", k.StbyCompassLight, 1),
                s => s.IsOn(k.StbyCompassLight)), "AS_STBYCOMPASS"),
            Done(Scene("AS_LTSCENE", k, IniAirbusKeys.LightScene.DimFlight), "AS_LTSCENE"),
            // read back at the status page's measured 14 (2026-11-30); left alone while it already shows
            Done(SW("AS_ECAMSTS", "ECAM page: status", IniAirbusActionExecutor.EcamPagePrefix + "STS", 1), "AS_ECAMSTS"))
    };

    // -----------------------------------------------------------------------
    private static Flow BuildTaxi(IniAirbusKeys k) => new()
    {
        Id = "TAXI", Name = "Taxi",
        Description = "Autobrake MAX, weather radar and predictive windshear, transponder AUTO, a check of the takeoff memo items, then the takeoff config test.",
        RelatedChecklistGroupIds = new[] { "TAXI" },
        Steps = Steps(
            // MAX is the HI press, a toggling key: never pressed over MAX or over an unread level
            Also(Done(LeaveAlone(Skip(SW("TX_AUTOBRAKE", "Autobrake: MAX", IniAirbusKeys.Autobrake, IniAirbusKeys.AutobrakeMax),
                    s => s.GetValue(S.AutobrakeMax) > 0.5),
                s => double.IsNaN(s.GetValue(IniAirbusKeys.Autobrake)),
                "Autobrake left as it is."),
                "TX_AUTOBRAKE"), "TXC_MEMO_AUTOBRK"),
            Done(Skip(SW("TX_WXR", "Weather radar: SYSTEM 1", k.WxSystem, 0),
                s => s.IsPosition(k.WxSystem, 0)), "TX_WXR"),
            Done(Skip(SW("TX_PWS", "Predictive windshear: AUTO", k.Pws, IniAirbusKeys.PwsAuto),
                s => s.IsPosition(k.Pws, IniAirbusKeys.PwsAuto)), "TX_PWS"),
            Done(Skip(WaitForField("TX_WXR_PWS_CHECK", "Radar and predictive windshear: ON and AUTO", S.WxrOnAuto, v => v > 0.5, 5),
                s => s.GetValue(S.WxrOnAuto) > 0.5), "TXC_WXR"),
            Done(Skip(SW("TX_XPDRAUTO", "Transponder: AUTO", k.XpdrMode, 1),
                s => s.IsPosition(k.XpdrMode, 1)), "TX_XPDRAUTO"),
            Also(Done(Skip(WaitForField("TX_MEMO_CHECK", "Spoilers, flaps and seat belts: set for takeoff", S.TaxiMemoOk, v => v > 0.5, 5),
                s => s.GetValue(S.TaxiMemoOk) > 0.5), "TXC_MEMO_SPLRS"),
                "TXC_MEMO_FLAPS", "TXC_FLAPS", "TXC_MEMO_SIGNS"),
            Also(Done(SW("TX_CONFIG", "Takeoff config test", k.TakeoffConfigTest, 1), "TX_CONFIG"), "TXC_MEMO_TOCFG"))
    };

    // -----------------------------------------------------------------------
    private static Flow BuildLineup(IniAirbusKeys k) => new()
    {
        Id = "LINEUP", Name = "Line-up",
        Description = "Cabin call, TCAS TA/RA, strobes on, runway turn-off lights on, nose light takeoff, landing lights on, then the takeoff clearance reminder.",
        RelatedChecklistGroupIds = new[] { "LINEUP" },
        Steps = Steps(
            // the A32NX's order (IniAirbusA320ParityTests): the cabin call, as the A32NX's Call All, then TCAS, the strobes,
            // the runway turn-off lights, the nose light and the landing lights
            Also(Done(SW("LU_CABIN", "Advise the cabin crew for takeoff (call all)", k.CabinCallAll, 1), "LU_CABIN"), "LUC_CABIN"),
            Also(Done(Skip(SW("LU_TCAS", "TCAS: TA/RA", k.TcasMode, 2),
                s => s.IsPosition(k.TcasMode, 2)), "LU_TCAS"), "LUC_TCAS"),
            Done(Skip(SW("LU_STROBE", "Strobes: ON", k.Strobe, 0),
                s => s.IsPosition(k.Strobe, 0)), "LU_STROBE"),
            Done(Skip(SW("LU_TURNOFF", "Runway turn-off lights: ON", k.RunwayTurnoff, 1),
                s => s.IsOn(k.RunwayTurnoff)), "LU_TURNOFF"),
            Done(Skip(SW("LU_NOSE_TO", "Nose light: TAKEOFF", k.NoseLight, 0),
                s => s.IsPosition(k.NoseLight, 0)), "LU_NOSE_TO"),
            Done(Skip(SW("LU_LANDING_LT", "Landing lights: ON", k.LandingLight, 1),
                s => s.IsOn(k.LandingLight)), "LU_LANDING_LT"),
            Captain("LU_CLEARANCE", "Obtain takeoff clearance"))
    };

    // -----------------------------------------------------------------------
    private static Flow BuildAfterTakeoff(IniAirbusKeys k) => new()
    {
        Id = "AFTER_TAKEOFF", Name = "After Takeoff",
        Description = "Ground spoilers disarmed, packs, runway turn-off lights off; ends by confirming the gear is up.",
        RelatedChecklistGroupIds = new[] { "AFTER_TAKEOFF" },
        Steps = Steps(
            // the disarm, the Fenix's and the A32NX's AT_SPOILERS_DISARM: the First Officer's since Task 4 measured it on
            // 2026-11-30 (the definition's calculator SPOILERS_ARM_OFF set INI_SPOILERS_ARMED to 0 within 2 s), read back by
            // the executor, so its line is ticked only once the spoilers read disarmed
            Done(Skip(SW("AT_SPOILERS_DISARM", "Ground spoilers: DISARM", IniAirbusKeys.SpoilersArmed, 0),
                s => s.IsPosition(IniAirbusKeys.SpoilersArmed, 0)), "AT_SPOILERS_DISARM"),
            Done(Skip(Multi("AT_PACKS", "Packs 1 and 2: ON", k.Packs.Select(p => (p, (int?)1)).ToArray()),
                s => s.GetValue(S.PacksOn) > 0.5), "AT_PACKS"),
            Done(Skip(SW("AT_TURNOFF_OFF", "Runway turn-off lights: OFF", k.RunwayTurnoff, 0),
                s => s.IsPosition(k.RunwayTurnoff, 0)), "AT_TURNOFF_OFF"),
            // read-only (FO-13): lever up and every leg retracted
            Skip(WaitForField("AT_GEAR_UP_CHECK", "Landing gear: UP", S.GearUp, v => v > 0.5, 20),
                s => s.GetValue(S.GearUp) > 0.5))
    };

    // -----------------------------------------------------------------------
    private static Flow BuildDescent(IniAirbusKeys k) => new()
    {
        Id = "DESCENT", Name = "Descent",
        Description = "The landing autobrake for the Captain, seatbelt signs on, then the descent preparation for the Captain.",
        RelatedChecklistGroupIds = new[] { "DESCENT" },
        Steps = Steps(
            // FO-14: the landing autobrake is always the Captain's
            Captain("DC_AUTOBRAKE", "Set the landing autobrake — Main Instrument Panel section, Brakes panel"),
            Done(Skip(SW("DC_SEATBELTS", "Seatbelt signs: ON", k.SeatBelts, 1),
                s => s.GetValue(S.SeatBeltsOn) > 0.5), "DC_SEATBELTS"),
            Captain("DC_MCDU",
                "Descent preparation: MCDU PERF APPR set — QNH, temperature, wind and minimums; landing configuration reviewed"))
    };

    // -----------------------------------------------------------------------
    private static Flow BuildApproach(IniAirbusKeys k) => new()
    {
        Id = "APPROACH", Name = "Approach",
        Description = "LS captain and first officer on, seat belts on, notify the cabin crew for landing, then the Captain's altimeters, minimums and engine mode selector, then runway turn-off lights on and wing anti-ice off.",
        RelatedChecklistGroupIds = new[] { "APPROACH" },
        Steps = Steps(
            // both LS in one step, where the A32NX has AP_LS1 and AP_LS2
            Done(Skip(Multi("AP_LS", "LS captain and first officer: ON", (k.CaptLs, 1), (k.FoLs, 1)),
                s => s.GetValue(S.LsOn) > 0.5), "AP_LS"),
            Also(Done(Skip(SW("AP_SEATBELTS", "Seat belts: ON", k.SeatBelts, 1),
                s => s.GetValue(S.SeatBeltsOn) > 0.5), "AP_SEATBELTS"), "APC_SEATBELTS"),
            Done(SW("AP_CABIN", "Notify the cabin crew for landing (call all)", k.CabinCallAll, 1), "AP_CABIN"),
            Captain("AP_BARO", "Set the altimeters to the local QNH when cleared"),
            Captain("AP_MINIMUMS", "Check minimums set on the MCDU approach page"),
            Captain("AP_ENGMODE", "Set engine mode selector as required"),
            // Source: the simulator's A330 checklist, 27 Intermediate/Final Approach, "RWY TURN OFF: ON" (the owner's ruling of
            // 2026-12-03, plan 06's record). The line-up's write, copied: set by value, 0 Off and 1 On. Its own line in the
            // Approach checklist since the owner's ruling of 2026-12-04, which the step ticks (FO-6)
            Done(Skip(SW("AP_TURNOFF", "Runway turn-off lights: ON", k.RunwayTurnoff, 1),
                s => s.IsOn(k.RunwayTurnoff)), "AP_TURNOFF"),
            // Source: the same checklist, 27, "WING ANTI-ICE: OFF" (item 3). A write, not a reminder (the owner): skipped when
            // it already reads Off. After Landing's AL_ANTIICE_OFF writes the same toggle. Its own line too (2026-12-04)
            Done(Skip(SW("AP_WING_ANTIICE_OFF", "Wing anti-ice: OFF", k.WingAntiIce, 0),
                s => s.IsPosition(k.WingAntiIce, 0)), "AP_WING_ANTIICE_OFF"))
    };

    // -----------------------------------------------------------------------
    private static Flow BuildLanding(IniAirbusKeys k) => new()
    {
        Id = "LANDING", Name = "Landing",
        Description = "Ground spoilers armed, then a check of the landing memo and the gear.",
        RelatedChecklistGroupIds = new[] { "LANDING" },
        Steps = Steps(
            // the ground-spoiler arm (FOA-11), as the Fenix's, through AirbusGroundSpoilers: After Takeoff disarmed them. The
            // First Officer's since Task 4 measured it on 2026-11-30 (the definition's calculator SPOILERS_ARM_ON set
            // INI_SPOILERS_ARMED to 1 within 2 s); read back by the executor, it ticks its own line and the Landing
            // Checklist's "Spoilers: ARMED". An extended speed brake (INI_SPOILERS_HANDLE_POSITION,
            // IniAirbusKeys.SpeedBrake) is left alone, said in the shared words, and both lines stay open for the pilot
            LeaveAlone(Also(Done(Skip(SW("LD_SPOILERS_ARM", "Ground spoilers: ARMED", IniAirbusKeys.SpoilersArmed, 1),
                    s => s.IsOn(IniAirbusKeys.SpoilersArmed)), "LD_SPOILERS_ARM"), "LDC_MEMO_SPLRS"),
                SpeedBrakeExtended, AirbusGroundSpoilers.LeaveAloneText),
            Also(Done(Skip(WaitForField("LD_MEMO_CHECK", "Seat belts and flaps: set for landing", S.LdgMemoOk, v => v > 0.5, 5),
                s => s.GetValue(S.LdgMemoOk) > 0.5), "LDC_MEMO_SIGNS"), "LDC_MEMO_FLAPS"),
            // LAST (FO-13): the gear confirmed down, read only
            Done(Skip(WaitForField("LD_GEAR_DOWN_CHECK", "Landing gear: DOWN", S.GearDown, v => v > 0.5, 20),
                s => s.GetValue(S.GearDown) > 0.5), "LDC_MEMO_GEAR"))
    };

    /// <summary>True while the speed brake lever reads extended; unread is not extended.</summary>
    internal static bool SpeedBrakeExtended(S s) => AirbusGroundSpoilers.FbwSpeedBrakeExtended(s.GetValue(IniAirbusKeys.SpeedBrake));

    // -----------------------------------------------------------------------
    private static Flow BuildAfterLanding(IniAirbusKeys k) => new()
    {
        Id = "AFTER_LANDING", Name = "After Landing",
        Description = "Clean up after vacating, on the ground only: ground spoilers disarm, flaps up, weather radar and predictive windshear off, strobes AUTO, landing lights off, nose light taxi, engine mode selector NORM, APU start, engine and wing anti-ice off.",
        RelatedChecklistGroupIds = new[] { "AFTER_LANDING" },
        Steps = Steps(
            // on the ground only, read only, Stop: started in flight, the disarm and the flaps up below would move real
            // controls (an A330 difference from the Fenix, on purpose). Links no line
            OnGroundGuard("AL_ON_GROUND"),
            // the disarm, the Fenix's and the A32NX's AL_SPOILERS, as After Takeoff's (measured 2026-11-30), read back
            Done(Skip(SW("AL_SPOILERS", "Ground spoilers: DISARM", IniAirbusKeys.SpoilersArmed, 0),
                s => s.IsPosition(IniAirbusKeys.SpoilersArmed, 0)), "AL_SPOILERS"),
            // the flap lever up, the Fenix's and the A32NX's AL_FLAPS_UP: the First Officer's since Task 4 measured the lever
            // on 2026-11-30 (the definition's calculator FLAPS_SET moved FLAPS HANDLE INDEX, 0 Up, back from 1 within 2 s),
            // read back by the executor
            Done(Skip(SW("AL_FLAPS_UP", "Flaps: UP", IniAirbusKeys.Flaps, 0),
                s => s.IsPosition(IniAirbusKeys.Flaps, 0)), "AL_FLAPS_UP"),
            // the A32NX's order (IniAirbusA320ParityTests): the radar and predictive windshear, then the strobes, the landing
            // lights and the nose light, then the APU and the anti-ice
            Done(Skip(SW("AL_WXR_OFF", "Weather radar: OFF", k.WxSystem, 1),
                s => s.IsPosition(k.WxSystem, 1)), "AL_WXR_OFF"),
            Done(Skip(SW("AL_PWS_OFF", "Predictive windshear: OFF", k.Pws, IniAirbusKeys.PwsOff),
                s => s.IsPosition(k.Pws, IniAirbusKeys.PwsOff)), "AL_PWS_OFF"),
            Done(Skip(WaitForField("AL_WXR_PWS_CHECK", "Radar and predictive windshear: OFF", S.WxrPwsOff, v => v > 0.5, 5),
                s => s.GetValue(S.WxrPwsOff) > 0.5), "ALC_WXR"),
            Done(Skip(SW("AL_STROBE_AUTO", "Strobes: AUTO", k.Strobe, 1),
                s => s.IsPosition(k.Strobe, 1)), "AL_STROBE_AUTO"),
            Done(Skip(SW("AL_LANDING_OFF", "Landing lights: OFF", k.LandingLight, 0),
                s => s.IsPosition(k.LandingLight, 0)), "AL_LANDING_OFF"),
            Done(Skip(SW("AL_NOSE_TAXI", "Nose light: TAXI", k.NoseLight, 1),
                s => s.IsPosition(k.NoseLight, 1)), "AL_NOSE_TAXI"),
            // Source: the simulator's A330 checklist, 33 After Landing Procedure, "ENG START SELECTOR: NORM" (the owner's ruling
            // of 2026-12-03, plan 06's record), before the APU steps. The write After Start's AS_MODE_NORM makes (measured 2026-11-19); the approach's
            // Captain reminder AP_ENGMODE stays
            Skip(SW("AL_MODE_NORM", "Engine mode selector: NORM", k.EngineModeSelector, IniAirbusKeys.ModeNorm),
                s => s.IsPosition(k.EngineModeSelector, IniAirbusKeys.ModeNorm)),
            Skip(SW("AL_APU_MASTER", "APU master: ON", k.ApuMaster, 1),
                s => s.IsOn(k.ApuMaster) || IniAirbusActionExecutor.IsApuAvailable(s.GetValue(k.ApuAvailLamp))),
            Skip(Wait("AL_APU_DWELL", "Waiting before APU start", 3),
                s => IniAirbusActionExecutor.IsApuAvailable(s.GetValue(k.ApuAvailLamp))),
            Skip(SW("AL_APU_START", "APU start", k.ApuStart, 1),
                s => IniAirbusActionExecutor.IsApuAvailable(s.GetValue(k.ApuAvailLamp))),
            Done(WaitForField("AL_APU_AVAIL", "Waiting for APU available", k.ApuAvailLamp, v => v > 0.5, 180), "AL_APU"),
            Done(Skip(Multi("AL_ANTIICE_OFF", "Engine and wing anti-ice: OFF",
                    k.EngAntiIce.Append(k.WingAntiIce).Select(a => (a, (int?)0)).ToArray()),
                s => s.GetValue(S.AntiIceOff) > 0.5), "AL_ANTIICE_OFF"))
    };

    // -----------------------------------------------------------------------
    private static Flow BuildShutdown(IniAirbusKeys k) => new()
    {
        Id = "SHUTDOWN", Name = "Shutdown",
        Description = "On the ground only: parking brake, APU bleed on, the engine masters off once the APU or external power is on, transponder and TCAS standby, LS off, seatbelt signs off; then, once every engine reads stopped, beacon, wing lights and fuel pumps off, nose and runway turn-off lights off, the cockpit door unlocked, cockpit lights and dome light bright, standby compass light on, panel and integral brightness bright, ECAM door page.",
        RelatedChecklistGroupIds = new[] { "SHUTDOWN" },
        Steps = Steps(
            OnGroundGuard("SD_ON_GROUND"),
            Skip(Captain("SD_PARKBRAKE_CAPT", "Parking brake: SET"), s => s.IsOn(IniAirbusKeys.ParkingBrake)),
            Done(Skip(WaitForField("SD_PARKBRAKE", "Parking brake: ON", IniAirbusKeys.ParkingBrake, v => v > 0.5, 20),
                s => s.IsOn(IniAirbusKeys.ParkingBrake)), "SD_PARKBRAKE"),
            Done(Skip(SW("SD_APUBLEED_ON", "APU bleed: ON", k.ApuBleed, 1),
                s => s.IsOn(k.ApuBleed)), "SD_APUBLEED_ON"),
            // the buses need the APU or external power before the engine generators go (stop otherwise)
            Skip(WaitForField("SD_POWER_SOURCE", "APU or external power available", S.ApuOrExtPower, v => v > 0.5, 120,
                    onTimeout: FlowStepFailurePolicy.Stop),
                s => s.GetValue(S.EnginesOff) > 0.5),
            // the masters: the First Officer's, on the ground (the guard above) with the parking brake read SET
            // (SD_PARKBRAKE) and the buses powered (SD_POWER_SOURCE stops the flow otherwise)
            Masters(n => Requires(Done(Skip(SW($"SD_ENG{n}_OFF", $"Engine {n} master: OFF", k.Master(n), 0),
                    s => s.IsPosition(k.Master(n), 0)), $"SD_ENG{n}_OFF"),
                "SD_PARKBRAKE", $"Parking brake not read set, so engine {n} master stays on.")),
            // the A32NX's order (IniAirbusA320ParityTests): the transponder, TCAS and the LS right after the masters, then
            // the seat belts
            Done(Skip(SW("SD_XPDR_STBY", "Transponder: STANDBY", k.XpdrMode, 0),
                s => s.IsPosition(k.XpdrMode, 0)), "SD_XPDR_STBY"),
            Done(Skip(SW("SD_TCAS_STBY", "TCAS: STANDBY", k.TcasMode, 0),
                s => s.IsPosition(k.TcasMode, 0)), "SD_TCAS_STBY"),
            // both LS in one step, where the A32NX has SD_LS1 and SD_LS2
            Done(Skip(Multi("SD_LS_OFF", "LS captain and first officer: OFF", (k.CaptLs, 0), (k.FoLs, 0)),
                s => s.GetValue(S.LsOff) > 0.5), "SD_LS_OFF"),
            Done(Skip(SW("SD_SEATBELTS_OFF", "Seatbelt signs: OFF", k.SeatBelts, 0),
                s => s.GetValue(S.SeatBeltsOff) > 0.5), "SD_SEATBELTS_OFF"),
            // nothing below runs until every engine reads stopped (FO-25): the beacon and the fuel pumps go off only then.
            // The one place kept against the A32NX, which switches its beacon off before this wait: the beacon line's tick is
            // left alone until the engines read stopped (IniAirbusChecklistDefinitions), so the flow and the tick agree
            Done(WaitForField("SD_ENGINES_OFF", "Engines stopped", S.EnginesOff, v => v > 0.5, 120,
                onTimeout: FlowStepFailurePolicy.Stop), "SD_ENGINES_OFF"),
            Done(Skip(SW("SD_BEACON_OFF", "Beacon: OFF", k.Beacon, 0),
                s => s.IsPosition(k.Beacon, 0)), "SD_BEACON_OFF"),
            // the wing lights off beside the beacon: the A330's own, from the simulator's parking procedure (the A32NX has none)
            Done(Skip(SW("SD_WING_LT_OFF", "Wing lights: OFF", k.WingLights, 0),
                s => s.IsPosition(k.WingLights, 0)), "SD_WING_LT_OFF"),
            // as Before Start's: the wing pumps read back, then the centre pumps, which alone carry the line
            Skip(Multi("SD_FUELPUMPS_OFF_WING", "Fuel pumps: OFF", WingPumps(k).Select(p => (p.Key, (int?)p.Off)).ToArray()),
                s => WingPumps(k).All(p => s.IsPosition(p.Key, p.Off))),
            Done(NotFittedPasses(EchoStep(Multi("SD_FUELPUMPS_OFF", "Center tank pumps: OFF", CentrePumps(k).Select(p => (p.Key, (int?)p.Off)).ToArray()),
                "SD_FUELPUMPS_OFF_WING", "Center tank pumps OFF")), "SD_FUELPUMPS_OFF"),
            Done(Skip(SW("SD_NOSE_OFF", "Nose light: OFF", k.NoseLight, 2),
                s => s.IsPosition(k.NoseLight, 2)), "SD_NOSE_OFF"),
            Done(Skip(SW("SD_TURNOFF_OFF", "Runway turn-off lights: OFF", k.RunwayTurnoff, 0),
                s => s.IsPosition(k.RunwayTurnoff, 0)), "SD_TURNOFF_OFF"),
            // the A32NX's SD_COCKPITDOOR (its words and id): the door switch to Unlock, which opens the door (measured 2026-11-29:
            // a set of 0 opened it), as the owner wants. No skip and no Norm write, read back on the door as Before Start's
            Done(SW("SD_COCKPITDOOR", "Cockpit door: unlocked", k.CockpitDoorLock, IniAirbusKeys.DoorUnlockPosition), "SD_COCKPITDOOR"),
            // the annunciator lights bright, the A32NX's SD_COCKPITLT (its words and id)
            Done(Skip(SW("SD_COCKPITLT", "Cockpit lights: set", k.AnnLights, 1),
                s => s.IsPosition(k.AnnLights, 1)), "SD_COCKPITLT"),
            Done(Skip(DomeBright("SD_DOME", k), s => s.GetValue(S.DomeBright) > 0.5), "SD_DOME"),
            // the standby compass light on and the ParkingBright scene, the A32NX's SD_STBYCOMPASS and SD_LTSCENE (their words and ids)
            Done(Skip(SW("SD_STBYCOMPASS", "Standby compass light: ON", k.StbyCompassLight, 1),
                s => s.IsOn(k.StbyCompassLight)), "SD_STBYCOMPASS"),
            Done(Scene("SD_LTSCENE", k, IniAirbusKeys.LightScene.ParkingBright), "SD_LTSCENE"),
            Done(SW("SD_ECAMDOOR", "ECAM page: door", IniAirbusActionExecutor.EcamPagePrefix + "DOOR", 1), "SD_ECAMDOOR"))
    };

    // -----------------------------------------------------------------------
    private static Flow BuildSecure(IniAirbusKeys k) => new()
    {
        Id = "SECURE", Name = "Securing",
        Description = "On the ground with every engine stopped: IRS off, crew oxygen off, emergency exit lights and no smoking off, strobes off, nav and logo lights off, APU bleed and APU master off, a wait for the APU flap, external power off, batteries off, then the annunciator lights bright, the dome and standby compass lights off, and the panel and integral brightness off.",
        RelatedChecklistGroupIds = new[] { "SECURE", "SECURING_CL" },
        Steps = Steps(
            OnGroundGuard("SC_ON_GROUND"),
            EnginesStoppedGuard("SC_ENGINES_STOPPED"),
            // the A32NX's order (IniAirbusA320ParityTests), behind the guards: the IRS, the crew oxygen, the emergency exit
            // lights and no smoking, the APU bleed and master, the APU flap wait, external power (after the flap, FOA-10),
            // then the batteries
            Done(Skip(Multi("SC_ADIRS", "IRS 1, 2 and 3: OFF", k.IrsModeReads.Select(i => (i, (int?)0)).ToArray()),
                s => s.GetValue(S.IrsOff) > 0.5), "SC_ADIRS"),
            Also(Done(Skip(SW("SC_OXY", "Crew oxygen supply: OFF", k.CrewOxygen, 0),
                s => s.IsPosition(k.CrewOxygen, 0)), "SC_OXY"), "SCC_OXY"),
            Also(Done(Skip(SW("SC_EMEREXIT", "Emergency exit lights: OFF", k.EmerExit, 2),
                s => s.IsPosition(k.EmerExit, 2)), "SC_EMEREXIT"), "SCC_EMEREXIT"),
            Done(Skip(SW("SC_NOSMOKE", "No smoking: OFF", k.NoSmoking, 2),
                s => s.IsPosition(k.NoSmoking, 2)), "SC_NOSMOKE"),
            // Source: the simulator's A330 checklist, 37 Securing Aircraft, "EXTERIOR LIGHTS: OFF" (the owner's ruling of
            // 2026-12-03, plan 06's record): the strobe at Off (2), then nav and logo at Off (2), both behind the guards above. Shutdown leaves them on, as the
            // parking procedure says "other exterior lights as required"
            Skip(SW("SC_STROBE_OFF", "Strobes: OFF", k.Strobe, 2),
                s => s.IsPosition(k.Strobe, 2)),
            Skip(SW("SC_NAVLOGO_OFF", "Nav and logo lights: OFF", k.NavLogo, 2),
                s => s.IsPosition(k.NavLogo, 2)),
            Done(Skip(SW("SC_APUBLEED", "APU bleed: OFF", k.ApuBleed, 0),
                s => s.IsPosition(k.ApuBleed, 0)), "SC_APUBLEED"),
            Done(Skip(SW("SC_APUMASTER", "APU master: OFF", k.ApuMaster, 0),
                s => s.IsPosition(k.ApuMaster, 0)), "SC_APUMASTER"),
            // FOA-10: the APU air intake flap closes on APU or external power, so it is waited for before
            // external power goes. Instant when the APU never ran (reads 0); unread, it times out and the
            // flow carries on.
            WaitForField("SC_APU_WAIT", "APU flap to close", IniAirbusKeys.ApuFlap, v => v < 0.05, 150),
            Done(Skip(Multi("SC_EXTPWR_OFF", "External power: OFF", k.ExtPower.Select(e => (e, (int?)0)).ToArray()),
                s => s.GetValue(S.ExtPowerOff) > 0.5), "SC_EXTPWR_OFF"),
            Also(Done(Skip(Multi("SC_BATS", "Batteries: OFF", k.Batteries.Select(b => (b, (int?)0)).ToArray()),
                s => s.GetValue(S.BatteriesOff) > 0.5), "SC_BATS"), "SCC_BAT"),
            // after the batteries go off, as SC_DOME and SC_STBYCOMPASS: the annunciator lights bright for the next power-up, the
            // A32NX's SC_COCKPITLT (its words and id), SD_COCKPITLT's write, a no-op skipped when it already reads bright
            Done(Skip(SW("SC_COCKPITLT", "Cockpit lights: annunciator bright", k.AnnLights, 1),
                s => s.IsPosition(k.AnnLights, 1)), "SC_COCKPITLT"),
            Done(Skip(SW("SC_DOME", "Dome light: off", k.Dome, IniAirbusKeys.DomeOff),
                s => s.IsPosition(k.Dome, IniAirbusKeys.DomeOff)), "SC_DOME"),
            Done(Skip(SW("SC_STBYCOMPASS", "Standby compass light: OFF", k.StbyCompassLight, 0),
                s => s.IsPosition(k.StbyCompassLight, 0)), "SC_STBYCOMPASS"),
            // the Off scene, the A32NX's SC_LTSCENE (its words and id): the integral and flood knobs at 0
            Done(Scene("SC_LTSCENE", k, IniAirbusKeys.LightScene.Off), "SC_LTSCENE"))
    };

    // -----------------------------------------------------------------------
    // Step builders
    // -----------------------------------------------------------------------

    // A step or a run of steps (one per engine).
    private static List<Step> Steps(params object[] steps) =>
        steps.SelectMany(o => o switch { Step st => new[] { st }, Step[] many => many, _ => Array.Empty<Step>() }).ToList();

    private static Step SW(string id, string label, string eventName, int target) => new()
    {
        Id = id, Label = label,
        ActionType = FlowStepActionType.SetSwitch,
        EventName = eventName,
        TargetValue = target,
        FailurePolicy = FlowStepFailurePolicy.Skip,
    };

    /// <summary>A switch step whose target is resolved just before it is sent (the plan's take-off flaps); a null target
    /// is FO-20's silent skip.</summary>
    private static Step Provider(string id, string label, string eventName, Func<S, int?> provider) => new()
    {
        Id = id, Label = label,
        ActionType = FlowStepActionType.SetSwitch,
        EventName = eventName,
        TargetValueProvider = provider,
        FailurePolicy = FlowStepFailurePolicy.Skip,
    };

    /// <summary>A cockpit lighting scene, the A32NX's step of the same id in its words: the four brightness knobs written in one
    /// group at the scene's levels (<see cref="IniAirbusKeys.SceneWrites"/>); no skip, as the A32NX's. Each knob is a continuous
    /// row with a unit (percent, step 10), so the panel's selector planner takes it: a knob already within half a step of
    /// its level gets no send, and the executor reads each knob back on its own L:var within that same half step
    /// (<see cref="IniAirbusActionExecutor.ReadBackTolerance"/>). Not as landing elevation, a continuous row with no unit,
    /// which the panel sends as it is.</summary>
    private static Step Scene(string id, IniAirbusKeys k, IniAirbusKeys.LightScene scene) =>
        Multi(id, SceneLabel, k.SceneWrites(scene).Select(w => (w.Key, (int?)w.Value)).ToArray());

    /// <summary>The scene steps' and lines' words, the A32NX's.</summary>
    internal const string SceneLabel = "Panel and integral brightness: SET";

    private static Step Multi(string id, string label, params (string EventName, int? TargetValue)[] actions) => new()
    {
        Id = id, Label = label,
        ActionType = FlowStepActionType.SetSwitchMultiple,
        MultiActions = actions.ToList(),
        FailurePolicy = FlowStepFailurePolicy.Skip,
    };

    /// <summary>True while external power definitely reads unavailable (its AVAIL lamp dark); unread is not unavailable.</summary>
    internal static bool ExtPowerUnavailable(S s) => s.GetValue(S.ExtPowerAvailable) is var a && !double.IsNaN(a) && a < 0.5;

    /// <summary>The dome light bright, in the A32NX flow's words (its EPU_DOME and SD_DOME): on the A330 the dome on (its CTL
    /// TOGGLE) and DOME LTS at Bright, which sets how bright it is. The checklist lines say the A32NX checklist's words
    /// (<see cref="IniAirbusChecklistDefinitions.DomeBrightLineLabel"/>).</summary>
    internal const string DomeBrightStepLabel = "Dome light: bright";

    private static Step DomeBright(string id, IniAirbusKeys k) =>
        Multi(id, DomeBrightStepLabel, (k.Dome, IniAirbusKeys.DomeOn), (k.DomeLts, IniAirbusKeys.DomeLtsBright));

    private static Step Wait(string id, string label, int seconds) => new()
    {
        Id = id, Label = label,
        ActionType = FlowStepActionType.WaitSeconds,
        WaitSeconds = seconds,
    };

    private static Step WaitForField(string id, string label, string field, Func<double, bool> condition, int timeoutSec,
        FlowStepFailurePolicy onTimeout = FlowStepFailurePolicy.Skip) => new()
    {
        Id = id, Label = label,
        ActionType = FlowStepActionType.WaitForCondition,
        ConditionFieldName = field,
        Condition = condition,
        TimeoutSeconds = timeoutSec,
        FailurePolicy = onTimeout,
    };

    /// <summary>
    /// A step that writes only controls whose read cannot show a write (<see cref="IniAirbusKeys.EchoReads"/>). Where any
    /// of those reads already shows the position wanted, the panel would send nothing and nothing shows where the
    /// control is: the step is the Captain's to check, through FlowManager's leave-alone (nothing sent, the check said
    /// in a Captain reminder's words, the step's lines unticked and out of the latch), neither failed nor done. Never a
    /// forced send: if these controls toggle, one that is right would flip. Otherwise the executor sends them, says
    /// "sent, not confirmed", and the step ticks its line. <paramref name="requires"/>: the readable part of the same
    /// line, written first; when it did not complete, this part is the Captain's too, so the line is never ticked over
    /// a readable switch that failed.
    /// </summary>
    private static Step EchoStep(Step step, string? requires, string what)
    {
        var writes = step.ActionType == FlowStepActionType.SetSwitchMultiple
            ? step.MultiActions.Select(a => (Key: a.EventName, Value: a.TargetValue ?? 1)).ToArray()
            : new[] { (Key: step.EventName!, Value: step.TargetValue ?? 1) };
        string check = IniAirbusActionExecutor.CaptainCheckSentence(what);
        step.LeaveAloneWhen = s => writes.Any(w => s.EchoShows(w.Key, w.Value));
        step.LeaveAloneText = check;
        if (requires != null)
        {
            step.RequiresStepId = requires;
            step.RequiresStepSkipText = check;
        }
        return step;
    }

    /// <summary>
    /// A step that writes only controls not every aircraft has (<see cref="IniAirbusKeys.VariantControls"/>: the centre
    /// tank pumps, which the A330-300 (RR) did not list on 2026-12-03). On an aircraft with none of the controls it
    /// writes, the step passes without a word, before any of its other rules is asked (FlowStep.NotFittedWhen): nothing
    /// is sent, and nothing is said, not its label and not a Captain check of pumps that are not there. Its line is not
    /// ticked by the step and stays out of the latch, so it ticks from its own state, which reads the pumps the aircraft
    /// has (FO_FUEL_PUMPS_ON, FO_FUEL_PUMPS_OFF), and never over a wing pump that did not move. With even one of its
    /// controls fitted the step runs, and the executor leaves the others out.
    /// </summary>
    private static Step NotFittedPasses(Step step)
    {
        var keys = step.ActionType == FlowStepActionType.SetSwitchMultiple
            ? step.MultiActions.Select(a => a.EventName).ToArray()
            : new[] { step.EventName! };
        step.NotFittedWhen = s => keys.All(s.NotFitted);
        return step;
    }

    /// <summary>The fuel pumps whose read follows them (the wing pumps), and those read from their own input event (the
    /// centre pumps, <see cref="IniAirbusKeys.EchoReads"/>).</summary>
    private static (string Key, int On, int Off)[] WingPumps(IniAirbusKeys k) => k.FuelPumps.Where(p => !k.EchoReads.Contains(p.Key)).ToArray();
    private static (string Key, int On, int Off)[] CentrePumps(IniAirbusKeys k) => k.FuelPumps.Where(p => k.EchoReads.Contains(p.Key)).ToArray();

    /// <summary>One step per engine, engine 1 first.</summary>
    private static Step[] Masters(Func<int, Step> step) => new[] { step(1), step(2) };

    private static Step Stop(Step step)
    {
        step.FailurePolicy = FlowStepFailurePolicy.Stop;
        return step;
    }

    private static Step Requires(Step step, string stepId, string skipText)
    {
        step.RequiresStepId = stepId;
        step.RequiresStepSkipText = skipText;
        return step;
    }

    private static Step Captain(string id, string label) => new()
    {
        Id = id, Label = label,
        ActionType = FlowStepActionType.CaptainReminder,
        ReminderText = label,
    };

    /// <summary>A Captain reminder whose spoken text says where the control is (<paramref name="reminder"/>), the step's own
    /// <paramref name="label"/> staying the A330 step's words.</summary>
    private static Step CaptainAt(string id, string label, string reminder)
    {
        var step = Captain(id, label);
        step.ReminderText = reminder;
        return step;
    }

    private static Step Skip(Step step, Func<S, bool> cond)
    {
        step.SkipCondition = cond;
        return step;
    }

    private static Step Done(Step step, string checklistItemId)
    {
        step.CompletesChecklistItemId = checklistItemId;
        return step;
    }

    private static Step Also(Step step, params string[] alsoCompletes)
    {
        step.AlsoCompletesChecklistItemIds = alsoCompletes;
        return step;
    }

    private static Step LeaveAlone(Step step, Func<S, bool> when, string text)
    {
        step.LeaveAloneWhen = when;
        step.LeaveAloneText = text;
        return step;
    }

    /// <summary>Stops a flow unless every engine reads stopped (FO_ENGINES_OFF; unread fails the guard).</summary>
    private static Step EnginesStoppedGuard(string id) =>
        WaitForField(id, "Engines stopped", S.EnginesOff, v => v > 0.5, 5, onTimeout: FlowStepFailurePolicy.Stop);

    /// <summary>Stops a flow unless the aircraft reads on the ground (stock SIM ON GROUND; unread fails).</summary>
    private static Step OnGroundGuard(string id) =>
        WaitForField(id, "On the ground", "SIM_ON_GROUND", v => v > 0.5, 5, onTimeout: FlowStepFailurePolicy.Stop);
}

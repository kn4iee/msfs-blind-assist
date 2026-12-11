# A330 First Officer Implementation Plan (plan 06, early)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. Task 0, the claim, is the controller's own, done before Task 1 is dispatched.

**Goal:** The A330's First Officer has what the other Airbus profiles have, passes every test that sweeps all profiles, runs its flows and checklists in the simulator's own procedure order, naming each control as the panels do, and never reports a step done that it did not see take effect. Every write it makes is measured, and the engine start and shutdown flows have run end to end.

**Changed on 2026-12-03 by the owner's ruling (the execution record quotes it):** the First Officer runs the FlyByWire A32NX First Officer's steps, in its order, in its words. The Goal's "simulator's own procedure order" and "naming each control as the panels do", and Task 5's two rules that say the same, are dropped.

**Architecture:** First a written sweep of every flow step against what it writes and what it reads back, which finds false "done" and false "failed" reports before anything is added. Then the profile joins the cross-profile tests, and each failure is a real gap to close. The missing pieces (gear confirmation, ground-spoiler re-arm, take-off configuration verdict, the exit-light sequence, a working automation manager) reuse the shared First Officer classes the Fenix and FlyByWire profiles use. Last, the flows and checklists are laid against the simulator's own procedures.

**Tech Stack:** C# 13 / .NET 10, xUnit; the shared First Officer framework under `FirstOfficer/`.

**Spec:** `docs/a330/spec.md` sections 2.4, 3 (R13), 5 (D6, Q2), 6 (M6, M8); `docs/first-officer.md`; rules `.claude/rules/first-officer*.md` (FO-1 to FO-26, FOA-1 to FOA-14), [INI-1].

## Global Constraints

- Spec section 4 and the index's "Shared conventions" apply. The First Officer writes only through `IniA330Definition.HandleUIVariableSet` and the routes in `IniA330Definition.FirstOfficer.cs`, never a write of its own.
- Owned files: `FirstOfficer/IniAirbus/**`, `Aircraft/IniA330Definition.FirstOfficer.cs`, tests `tests/MSFSBlindAssist.Tests/FirstOfficer/IniAirbus*.cs`; by the index's named exception, the A330's rows in the cross-profile First Officer tests; `docs/ini-a330.md` "First Officer"; `docs/a330/evidence/06-first-officer.md` (new).
- The yardstick is the Fenix A320 and FlyByWire A32NX profiles (the app's other Airbus First Officers). A difference from them is closed, or kept with its reason written in the record.
- (Dropped on 2026-12-03 by the owner's ruling: the order and words are the A32NX First Officer's; the simulator's procedures stay the source of an A330-only step.) A flow's items and their order come from the simulator's own procedures (spec section 4, "Sources"); a step the simulator's procedure does not have is kept only if the other Airbus profiles have it and the aircraft has the control.
- The ADIRS, the flaps, the spoilers, the parking brake and the altimeters stay the Captain's unless a measurement in Task 4 shows the write is safe and read back; what stays the Captain's is a reminder, said once.
- Automatic flaps if they can be done (spec D6, the owner's answer of 2026-11-20): Task 3's automation manager builds the schedule the FlyByWire profiles have (`FbwA320FOAutoManager`, `FbwA380FOAutoManager`), behind the same "Auto-manage flaps" setting, once Task 4 has measured the flap lever's write and read on this aircraft. The speeds it turns on (F, S, green dot) are the aircraft's own (`INI_F_SPEED`, `INI_S_SPEED`, `INI_GREENDOT_SPEED`), which read 0 on the ground: plan 11's flight says whether they are live in flight. Until both are measured the schedule is written and tested but switched off, and the setting stays hidden for this aircraft; if either cannot be had, the record says which.
- Control keys are plan 04's and never change under this plan.

## Measured on 2026-11-20

- **Task 4 (M8), measured:** the parking brake's input event is 0 = set, 1 = released
  (`B:AIRLINER_PARKINGBRAKE`; `BRAKE PARKING POSITION` followed both ways, chocks in); the ADIRS mode
  selectors take 1 = NAV by value and all three aligned (the E/WD counted down from "IR IN ALIGN 6 MN";
  the MCDU's IRS INIT page then read ALIGNED ON GPS for each). Flaps and spoilers are still to measure.
- **Task 5 (M6) has its source:** the simulator's 38 procedures, 669 items, in order (plan 04's block).
  Their names, for matching flows: PREFLIGHT WALK-AROUND, PRELIMINARY COCKPIT PREP, COCKPIT PREPARATION,
  BEFORE PUSHBACK OR START, BEFORE ENGINES START (three parts), ENGINES START, AFTER ENGINES START, AFTER
  START CHECKLIST, TAXI OUT, BEFORE TAKEOFF (two parts) with RUNWAY LINEUP between, TAKEOFF, AFTER
  TAKEOFF, CLIMB (three parts), FL100 CLIMB, TOP-OF-CLIMB/CRUISE, DESCENT PREPARATION, DESCENT, FL100
  DESCENT, APPROACH, INITIAL APPROACH, INTERMEDIATE/FINAL APPROACH, ILS, RNAV and NON-PRECISION APPROACH,
  LANDING, GO-AROUND, AFTER LANDING (procedure and checklist), PARKING (procedure and checklist),
  SECURING AIRCRAFT (procedure and checklist).
- **The Preflight flow's switches, written once each and read back** (through the calculator's `_Set`,
  not the app's own write, so each is a lead, not a verdict): nav and logo lights, annunciator lights,
  standby compass light, crew oxygen, crossbleed, pack flow, strobes, wing lights, no smoking, emergency
  exit lights, TCAS traffic and both flight directors read as wanted. **Pack 1, pack 2, hot air 1 and
  hot air 2 toggled**: the value meant to switch them on switched them off, and the same again switched
  them on. The cabin pressure MODE SEL's read (`INI_CABIN_PRESS_MODE`) stayed 0 whatever was sent. Task
  1's sweep measures these five first through `HandleUIVariableSet`: a step that sets one of them must
  read first and write only when the read differs, as the engine masters do.
- The tablet's "Send to FMS" on its Take Off page uplinks the take-off data; the MCDU then needs
  `CONFIRM TO DATA*` (6R on PERF TAKE OFF) before the speeds are in. A Captain reminder, never a First
  Officer step ([FO-2]).
- The aircraft publishes its flight phase (`INI_flight_phase`, 1 at the gate): a flow gate can read it
  once plan 11 has its values.
- On batteries only the E/WD shows four cautions (VENT EXTRACT FAULT, FUEL FCMC 2 FAULT, DATALINK ATSU
  FAULT, DOOR POS DET 1 + 2 FAULT) that go when external power comes on: Electrical Power Up must not
  report them as faults of its own steps.
- (2026-11-22) "Read as wanted" above means the write landed, not that the position's name is right: a
  read of the control's own variable passes a swapped name (plan 04's proof rule). Each of those
  switches is still to be proven by plan 04's sweep.

## Measured on 2026-11-22 (in flight)

- **The First Officer switches predictive windshear OFF for take-off and ON after landing.** The Taxi
  flow's `TX_PWS` writes `A330_WX_PWS` = 1 and the Taxi checklist's "Predictive windshear: AUTO" reads 1
  as done; After Landing's `AL_PWS_OFF` writes 0 and reads 0 as done (`IniAirbusFlowDefinitions.cs`
  `TX_PWS`, `AL_PWS_OFF`; `IniAirbusChecklistDefinitions.cs` the same ids, at 7113f8803). Measured in
  flight: 1 is OFF and 0 is AUTO (plan 04's 2026-11-22 block: the E/WD's PRED W/S OFF memo showed at 1
  and went at 0). Both the write and the tick are wrong, and the read-back agrees with them.
- `IniAirbusKeys`' summary calls its values "the generated map's measured positions". The 2026-10-16
  probe measured which variable moved, not which position a value is, so these values are only as good
  as the map's names: plan 04 counts 79 selectors and 23 push-buttons named by convention.

## Found by a code review on 2026-11-22 (read in code, not run in the sim)

Each is a step below; each claim is checked against the code before its fix.

- **Electrical Power Up can switch the engine masters off in flight.** It opens with
  `EnginesStoppedGuard("EPU_ENGINES_STOPPED")` and then writes both masters OFF, with no on-ground guard
  (`IniAirbusFlowDefinitions.cs`, `BuildElectricalPowerUp`): with both engines flamed out in the air it
  cuts the masters a relight needs. The Headwind A330's has `EPU_ON_GROUND`; the flow's own checklist
  tick already refuses this case. Task 2 Step 0.
- **The weather radar system selector rests on the same kind of name as windshear:**
  `direct("1", "Off", "2")` on `INI_WX_SYS_SWITCH`, unproven. Electrical Power Up's "Weather radar: OFF"
  writes 1, Taxi's "SYSTEM 1" writes 0, After Landing's "OFF" writes 1; if 0 and 1 are swapped, each
  does the opposite and both radar checks read backwards. Task 4 Step 1.
- **The transponder and TCAS selectors may be crossed** (plan 04's block): Taxi's "Transponder: AUTO"
  writes 1 and Line-up's "TCAS: TA/RA" writes 2; crossed, the aircraft would take off with TCAS in TA
  ONLY and the transponder ON, while the line reads done. Task 4 Step 1.
- **Push-buttons nobody checked for toggling, written as groups:** both external power buttons, the APU
  master and bleed, the three batteries, the eight fuel pumps, the anti-ice buttons, both LS buttons. A
  multi-switch step (`Multi`) and the checklist's `SetAll`/`SetPumps` write every key of the group when
  any one differs, and a `set` control never reads first, so a toggling button that was already right
  flips (Before Start's and Securing's "External power: OFF" also write EXT B, which the First Officer
  never switched on). Task 1 Step 3.
- **Only three writes are ever read back** (`ES_MODE`, `ES_ENGn`, `ES_MODE_NORM`); every other switch step
  is done when sent. Reads that echo their own input event read done even when the aircraft ignored the
  write: both centre tank pumps (inside "Fuel pumps: ALL ON / OFF" and the Parking line), both wipers,
  altitude reporting. The ECAM page presses never re-read `INI_ECAM_ACTIVE_PAGE`. The start flow's
  verifies give up after 2.6 s, against a measured lag of a few seconds. Task 1 Step 3.
- **Three Captain lines are ticked with nothing read:** After Takeoff's "Ground spoilers: DISARM", After
  Landing's "Ground spoilers: DISARM" and "Flaps: UP" are plain reminders, ticked and latched when the
  flow ends ([FO-7]), though the spoilers and the flaps can each be read; After Start does it right (a reminder, then a
  read-only check). Task 3 Step 7.
- **What the Headwind A330's flows have and this profile lacks:** recorder ground control ON (the map has
  `A330_CVR_GND_CTL`), the Before Start FCU managed pushes (the developer doc names the FCU's managed
  pulses); the CVR test, the cockpit door, the rudder trim reset and the cockpit lighting scene have no
  control on this aircraft. The Taxi and Approach "Engine mode selector: SET" lines give no live value,
  though the First Officer reads the selector. Task 3 Step 7.
- **The Landing reminder says ARM over an extended speed brake** ([FOA-11]): it never reads `A330_SPDBRK`,
  which the definition registers. Task 3, the spoiler step.
- **The engine start checklist lets both masters open together:** master 2, master 1, then running 2,
  running 1; a master's tick checks only the selector, the ground and its own engine. The Headwind A330
  interleaves master and running lines. Task 6 Step 1.
- **What Task 2 will see** (inferred, not run): `FoCutGuardSweepTests` fails on Electrical Power Up;
  `A320FamilyLandingFlowTests` fails (no `LD_SPOILERS_ARM` write), exempt with its reason until Task 4
  measures the arm; `A320FamilyReadbackLinkTests`' latched lines differ by the three Captain lines above.

**The First Officer's writes that rest on a convention name** (beside packs, hot air and windshear,
already listed; the masters, the start selector and APU START are measured):

| Control | Steps and values | Risk |
|---|---|---|
| Weather radar system | EPU_CHK_WXR 1, TX_WXR 0, AL_WXR_OFF 1 | High (same panel and naming as windshear) |
| Transponder and TCAS mode | TX_XPDRAUTO 1, LU_TCAS 2, the shutdown steps 0 | Medium-high (names may be crossed) |
| Centre tank pumps | BS_FUELPUMPS 0, SD_FUELPUMPS_OFF 1 | Medium (read is its own event) |
| External power A and B | EPU_EXTPWR 1, BS_EXTPWR_OFF and SC_EXTPWR_OFF 0 | Medium (toggle risk) |
| APU bleed | BS 1, SD 1, AS 0, SC 0 | Medium (the engine bleeds use the other convention) |
| Wing fuel pumps | BS 1, SD 0 | Medium |
| LS buttons | AP_LS 1, SD_LS_OFF 0 | Medium (the flight directors use the other convention) |
| Landing lights | LU 1, AL 0, the 10,000 ft lights | Medium (position words listed unverified) |
| Altitude reporting | PF_ALTRPTG 1 | Medium (read is its own event) |
| Engine and wing anti-ice | AL_ANTIICE_OFF 0 | Low-medium |
| Runway turn-off lights, dome light, wipers, seat belts, beacon, nose light, APU master, batteries | as their steps | Low |

## Review Focus

- A write that worked reported as failed, because the read-back key lags or reads another encoding ([INI-1]: a push-button's read is the opposite of its input): Task 1's table has the read-back and its settle time for every step.
- A step reported done because the write was sent, with nothing read back: each such step either gains a read-back or says "sent", never "set" (Task 1).
- Engine start with the simulator's engine covers on holds N2 at 0 for a minute (measured): the start flow checks the covers first and says so, never a silent wait (Task 6).
- A flow run twice, or resumed after an aircraft switch: no step fires twice (the cross-profile dependency tests, Task 2).
- The gear call with one gear not down (FO-13): the confirmation names it (Task 3).
- A value the First Officer writes whose position name is unproven in the map (plan 04's review focus): the profile's values are pinned to the map's labels (`IniAirbusFoTests`), so a swapped name in the map becomes a wrong First Officer action that reads back as done (predictive windshear, 2026-11-22). Task 1 lists each write's proof status; once plan 04's sweep has landed, a write to an unproven position fails a test (Task 1 Step 2).
- A cut in flight: every flow that writes the engine masters, fuel, IRS or batteries off has the guards [FO-25] names, and the profile is in `FoCutGuardSweepTests` (Task 2 Step 0).

---

### Task 0 [controller]: Claim this plan

As plan 01's Task 0, with this file's path and `docs(a330): claim plan 06` (`Plan: 06`). Branch from the base commit the index records for early plans.

### Task 1a: Predictive windshear, measured inverted (no sim)

Done in one commit with plan 04's Task 2a (the map's fix), by whichever plan is claimed first, who tells the other plan's claimant.

- [ ] **Step 1:** Steps 1-5: `IniAirbusKeys` gains named positions as the Fenix's flows have (`PwsAuto = 0`, `PwsOff = 1`, citing this plan's 2026-11-22 block); `TX_PWS` writes `PwsAuto` and its checklist line is done at `PwsAuto`; `AL_PWS_OFF` writes `PwsOff` and is done at `PwsOff`. Tests `Taxi_sets_predictive_windshear_to_auto_0`, `After_landing_sets_predictive_windshear_off_1`, and `IniAirbusFoTests` pinned against plan 04's corrected label. Commit with plan 04's Task 2a as `fix(a330): the Weather Radar predictive windshear`.

### Task 1: The written sweep: what every step writes and reads back

**Files:** the evidence file (the table); fixes in `FirstOfficer/IniAirbus/IniAirbusFlowDefinitions.cs`, `IniAirbusStateEvaluator.cs`, `IniAirbusActionExecutor.cs`, `IniAirbusKeys.cs`; test `tests/MSFSBlindAssist.Tests/FirstOfficer/IniAirbusReadBackTests.cs`.

- [ ] **Step 1:** One table in the evidence file, a row a flow step and a row a checklist item: the control key, the route (`FoWriteRoute`: calculator, input event, toggle, hold), the value sent for the wanted position (`FoPositionValue`), the map's name for that value and its proof status (proven, unproven, or read is its own variable: plan 04's Task 4), the key and value the evaluator reads to call it done, and whether a write that worked could read as failed or a write that did nothing as done. Read the code; no sim needed. A value whose name is unproven and whose step makes aviation sense only the other way round is flagged for plan 04's sweep first.
- [ ] **Steps 1-5 per defect found:** a test in `IniAirbusReadBackTests` that shows it on an in-memory map (`A_pushbutton_that_went_on_reads_done`, `A_step_with_no_read_back_says_sent_not_set`, one test a defect), the fix, commit `fix(a330-fo): <the step>`.
- [ ] **Step 2 (after plan 04's Task 4 has landed):** Steps 1-5 for `An_fo_write_to_an_unproven_position_fails` (every flow step's and checklist action's value is a position plan 04 marks `proven`) and, where a control's proof is a variable (a lamp, a simulator variable), `A_step_is_done_by_its_proof` (the evaluator reads the proof, not the control's own variable). Each step the test catches is fixed, proven by plan 04, or becomes a Captain reminder until it is; each is listed in the record. The settle times of plan 04's `lagged` verdicts set that step's read-back wait ([FO-10], [FO-11]). Commit.
- [ ] **Step 3, the review's read-back findings:** Steps 1-5 per item, one commit each. (a) Every push-button the First Officer writes is driven through `HandleUIVariableSet` twice from each state (plan 04's sweep gives the verdicts); one that toggles becomes a `toggle` control in plan 04's curation, never a workaround here, and a group step (`Multi`, `SetAll`, `SetPumps`) writes only the keys whose own read differs: `A_group_step_leaves_a_switch_that_is_already_right_alone`. (b) The external power OFF steps write only the buttons that read on. (c) Every switch step reads back: through its proof where plan 04 names one, else its read, else its line says "sent", never "set" (`A_step_with_no_read_back_says_sent_not_set`); the echo reads (centre tank pumps, wipers, altitude reporting) are named in Task 1's table and gain a downstream read where one exists (the FUEL page, the ND). (d) An ECAM page press verifies `INI_ECAM_ACTIVE_PAGE`. (e) The start flow's verify window comes from Task 4's measured settle time, not 2.6 s.

### Task 2: The profile in every cross-profile test

**Files:** the cross-profile tests (`FoCutGuardSweepTests`, `FoDepartureGroupsTests`, and every other test under `tests/MSFSBlindAssist.Tests/FirstOfficer/` that lists profiles: find them with `git grep -n -l "Fenix" tests/MSFSBlindAssist.Tests/FirstOfficer`); fixes in `FirstOfficer/IniAirbus/**`.

- [ ] **Step 0 ([FO-25]):** Steps 1-5: Electrical Power Up gains `OnGroundGuard("EPU_ON_GROUND")` after its engines guard, as the Headwind A330's has, and the profile joins `FoCutGuardSweepTests` (the A320 family list, and the cold-and-dark and securing guard lists) in the same commit: `fix(a330-fo): Electrical Power Up never cuts the masters in the air`.
- [ ] **Step 1:** Add the A330's profile to each list (a helper `IniAirbus()` like the other profiles' in each test). Run them. `A320FamilyLandingFlowTests` keeps the A330 out with its reason (no `LD_SPOILERS_ARM` write) until Task 4 measures the arm.
- [ ] **Step 2:** Each failure fixed at its cause in the profile, one commit a cause: `fix(a330-fo): <what the sweep found>`. A test that cannot apply to this aircraft (it has no such control) keeps the A330 out with the reason in a comment and in the record.

### Task 3: What the other Airbus profiles have

**Files:** Create `FirstOfficer/IniAirbus/IniAirbusGearConfirmation.cs`; modify `IniAirbusFOAutoManager.cs`, `IniAirbusFlowDefinitions.cs`, `IniAirbusChecklistDefinitions.cs`, `IniAirbusStateEvaluator.cs`, `IniAirbusFoProfile.cs`; tests `IniAirbusGearConfirmationTests.cs`, `IniAirbusAutoManagerTests.cs`, `IniAirbusLandingFlowTests.cs`, `IniAirbusTakeoffConfigTests.cs`.

- [ ] **Steps 1-5, gear confirmation ([FO-13]):** modelled on the Fenix's and the FlyByWire's `*GearConfirmation`; tests `Three_green_is_confirmed`, `A_gear_in_transit_is_named`, `An_unread_gear_is_not_confirmed`; the evaluator's own `GearFrom` goes; commit.
- [ ] **Steps 1-5, the automation manager:** `IniAirbusFOAutoManager` becomes a working manager as the Fenix's (what it automates there, less anything this aircraft lacks), plus the flap schedule of the FlyByWire managers (D6): the schedule is a pure step (`IniAirbusFlapSchedule.Decide(phase, speed, F, S, greenDot, flapHandle)` giving the handle to select or none), with one test a transition, named for it, and tests that it gives nothing when a speed reads 0 or the handle is unread; `AutoFlapsEnabled` acts only when `FlapWriteMeasured` is true (Task 4 sets it), otherwise the setting is hidden for this aircraft as the Fenix's profile does; [FO-15]'s line gains this aircraft in plan 12 once it is switched on; commit.
- [ ] **Steps 1-5, the Landing flow re-arms the ground spoilers ([FOA-11]):** through the shared `AirbusGroundSpoilers`; tests as the Fenix's; commit. Until the arm is the First Officer's, the Landing reminder reads `A330_SPDBRK` and speaks `AirbusGroundSpoilers.LeaveAloneText` while the speed brake reads extended (`The_arm_reminder_warns_over_an_extended_speed_brake`).
- [ ] **Steps 1-5, the take-off configuration verdict and the exit-light sequence:** each as the Fenix's or FlyByWire's profile has it, if the aircraft has the control (the T.O CONFIG key is in the ECAM panel; the EMER EXIT LT switch in Signs): tests named for each; commit. One the aircraft cannot support is recorded with the reason.
- [ ] **Step 6:** Center tank pumps: say in the record whether this aircraft needs what `CenterFuelPumpAutomation` does on the others (its fuel panel and the simulator's procedures decide), and add it or record why not.
- [ ] **Step 7, the review's parity findings:** Steps 1-5 per item. (a) After Takeoff's and After Landing's "Ground spoilers: DISARM" and After Landing's "Flaps: UP" become a Captain reminder followed by a read-only check, as After Start's lines are, until Task 4 makes the writes the First Officer's (`A_captain_line_is_ticked_only_when_its_state_reads_true`). (b) The Headwind A330's Preflight "Recorder ground control: ON" (`A330_CVR_GND_CTL`) and Before Start FCU managed pushes, through plan 04's and plan 05's controls. (c) The CVR test, the cockpit door, the rudder trim reset and the cockpit lighting scene have no control on this aircraft: each stays a reminder, recorded with "no control". (d) The Taxi and Approach "Engine mode selector: SET" lines take the selector as their live value. Commit a phase at a time.

### Task 4 [sim]: The writes nobody measured (M8)

**Files:** the evidence file; `FirstOfficer/IniAirbus/IniAirbusKeys.cs`, `IniAirbusFlowDefinitions.cs`, `IniAirbusFlightPhaseMonitor.cs`, `Aircraft/IniA330Definition.FirstOfficer.cs` as found.

- [ ] **Step 1:** On the ground, engines off, with the owner's go-ahead for each, through the First Officer's own routes, read back after 2 s and put back: the three IRS selectors to NAV and back (measured 2026-11-19 through the calculator: input 1 gives NAV on all three); flaps 1 and back; ground spoilers armed and disarmed; the parking brake set and released (its direction is listed unverified); the seat belt and no-smoking signs; each fire test; the APU master and start. Then, each judged by its proof and never by its own variable: the weather radar system selector's three positions (the ND's radar picture) with Task 1a's windshear, and the transponder and TCAS mode selectors' positions (the ND's TA ONLY, the E/WD's TCAS STBY memo, `TRANSPONDER STATE:1`); a crossed pair is fixed in plan 04's curation and this profile's values follow.
- [ ] **Step 2:** Each step whose comment says "never probed", "nothing measured" or "unverified" loses the comment and gains its measurement's date, or is fixed test-first. `AltimeterWritesVerified` follows plan 05's Task 6: true only for the sides it measured.

### Task 5: The flows and checklists against the simulator's own procedures (M6)

Superseded on 2026-12-03: the owner's ruling replaced Steps 2 and 3's order and names with the A32NX First Officer's order and words (the execution record). What follows is the task as it was done.

**Prerequisite:** plan 04's Task 6 Step 1 has landed (`tools/a330-gen/data/procedure_order.json`).

**Files:** `FirstOfficer/IniAirbus/IniAirbusFlowDefinitions.cs`, `IniAirbusChecklistDefinitions.cs`; fixture `tests/MSFSBlindAssist.Tests/A330/Fixtures/p06_procedure_order.json` (a copy of the order file, so no test reads the generator's folder); test `IniAirbusProcedureOrderTests.cs`; the evidence file.

- [ ] **Step 1 (with the private reference):** Someone with access lays each flow beside the simulator's procedure for the same phase (Electrical Power Up and Preflight against the preliminary and cockpit preparation; Before Start; Engine Start; After Start; Taxi; Line-up; After Takeoff; Descent; Approach; Landing; After Landing; Shutdown; Securing), and each checklist beside the simulator's checklist. The side-by-side with the simulator's words stays in the private reference. In this plan's evidence file, by control key and place only: a control the simulator's procedure acts on and the flow does not; one the flow acts on and the procedure does not; an order that differs.
- [ ] **Step 2:** Steps 1-5: `Each_flows_steps_follow_the_simulators_order` (a flow's steps whose control is in the order file appear in the file's order), `Each_checklists_items_follow_the_simulators_order`; reorder; add the missing steps the aircraft has a control for (plan 04's new controls included once it has landed them); an item's spoken name is its control's name in the panels (plan 04), so the two always agree; commit a phase at a time.
- [ ] **Step 3 [owner]:** The differences that remain are the owner's to rule on (a step kept because the other Airbus profiles have it).

### Task 6 [sim] [owner present]: Engine start and shutdown, end to end

- [ ] **Step 1:** On the ground with the APU running and its bleed on: the Before Start flow, then Engine Start (the masters and the start selector are measured: the master's input event takes the position by value, the selector's 2 is IGN START and 1 NORM), After Start, then Shutdown and Securing. Record each step's result and time. The start flow first reads the simulator's engine covers (`A:COVER ON:1`) and says "Engine covers are on" instead of starting. The engine start checklist's lines interleave as the flow runs (master 2, engine 2 running, master 1, engine 1 running), and the second master's tick is left alone until the first engine reads started (`The_second_master_waits_for_the_first_engine`).
- [ ] **Step 2:** Each miss fixed test-first; the "not yet flown" comments go.

## In-sim checks (owner)

1. A cold aircraft at the gate: Shift+C, run Electrical Power Up to After Start with the First Officer; every step it reports is true in the cockpit.
2. Landing: "gear down" is confirmed with three greens, and the ground spoilers are armed.
3. Plan 11 flies the rest (the whole flight with the First Officer).
4. After the Taxi flow the E/WD shows no PRED W/S OFF memo; after the After Landing flow it does (Task 1a).
5. The panel's echo (2026-12-04): each flow step is heard once, in the First Officer's words, with no panel line after it, the ECAM status page included; with "Speak flow progress" unticked the panel's lines come back; a hand tick still hears the panel say the switch moved. Listen at the cockpit door, the batteries from cold and the lighting scene knobs. Two questions for the owner: should the automations' lines ("Above ten thousand. Landing lights off.", "Below ten thousand. Seat belt signs on.") silence the panel's line after them; and with "Speak flow progress" unticked, should the panel's lines stay quiet too (the evidence file, "The panel's echo of the First Officer's switch moves").
6. The owner's flight of 2026-12-04's fixes: with the autobrake already at MAX, run Taxi, or tick "Autobrake: MAX", and it stays MAX with nothing pressed; with it at LO, MAX is pressed once. Tick the Approach checklist instead of running its flow, and "Runway turn-off lights: ON" and "Wing anti-ice: OFF" set them (the evidence file, "The owner's flight of 2026-12-04").

## Handoff to plan 12

- **Pilot-facing:** the First Officer's new pieces; flows in the A32NX First Officer's order and words (the simulator's own order until the owner's ruling of 2026-12-03). Guide: `guide/first-officer.md` and the A330's chapter; `docs/first-officer.md`'s profile list. Changelog `improvement`.
  - Added 2026-11-30, what a pilot now hears: every switch step is read back, and a step whose switch cannot be read says "sent, not confirmed"; a switch the First Officer cannot read and that already shows the wanted position is handed to the Captain to check; a group step names the switches it could not press; the flows ran in the simulator's own procedure order and the flow and action items said the panels' names, both superseded on 2026-12-03 (below; the read-back checklists keep the Airbus card's words); the Engine Start flow stops when the engine covers are on; the engine start checklist opens one master at a time; the Landing gear line says which gear is not down ("Three green" when all are); the Landing flow leaves the spoilers alone over an extended speed brake; recorder ground control, the FCU managed pushes before start and the rudder trim reset after start are new steps.
  - Added 2026-12-04, what a pilot now hears after the owner's ruling of 2026-12-03: the First Officer says the FlyByWire A32NX First Officer's words and runs its order, not the panels' names or the simulator's procedure order ("Transponder: AUTO", "Engine mode selector: NORM", "Dome light: bright", "Weather radar: OFF", "Ground spoilers: DISARM"), and its sentences name a control the same way ("Engine fire test did not light", "External power B not pressed"); the read-back checklists keep the Airbus card's words, the engine mode in them as "normal" and "ignition start"; the engines start 1 then 2, each master said "Engine n master: ON" with the wait "Engine n starting — waiting for the engine to stabilize" and its warning that a failed start leaves the master ON for the Captain; After Start, not Engine Start, sets the selector back to NORM; the dome goes dim after start; new steps: external power B at power-up, the cockpit door locked before start and unlocked at shutdown (each read back on the door for up to 10 s), the standby compass light again after start and at shutdown, the cockpit lighting scenes (panel and integral brightness set at power-up, after start, at shutdown and at securing), Preflight's setup checks (landing elevation, trim tank mode, anti-skid and nose wheel steering and the switching panel put right; FADEC ground power and trim tank feed only checked, with a Captain reminder naming the guard), runway turn-off lights on and wing anti-ice off on approach, the start selector back to NORM after landing, the strobe and nav and logo lights off at securing and the annunciator bright there. Guide: the First Officer chapters; changelog `improvement`.
  - Added 2026-12-04, after the owner's ruling of that day: a switch a flow step moves is said once, in the First Officer's words; the panel no longer says the same change again in its own ("CTL Toggle: On" after "Dome light: bright"). With "Speak flow progress" unticked, and for a checklist line ticked by hand or the automatic lights and signs, the panel's line still speaks, since it is then the only word that the switch moved. Guide: the First Officer chapter's "Speak flow progress"; changelog `improvement`.
  - Added 2026-12-04, from the owner's flight that day: the First Officer never presses the autobrake's MAX over MAX (a second press turns it off): it reads the autobrake just before the press, and with no answer it presses nothing and the step says it could not; the Approach checklist has the flow's two A330 lines, "Runway turn-off lights: ON" and "Wing anti-ice: OFF", so ticking the checklist sets them as the flow does. Guide: the A330 First Officer's Taxi and Approach; changelog `fix`.
- **Rule proposals:** as found; a measured trap (the covers before a start) proposes its line.
  - Proposed 2026-11-30 (one line each; full text in `docs/a330/evidence/06-first-officer.md`, "Rulings and deviations"): (1) the A330 First Officer's start flow reads `A:COVER ON:1` first and stops on a definite "covers on"; an unread cover proceeds. (2) An A330 control whose read is its own input event (`IniAirbusKeys.EchoReads`) is never ticked from that read: its write says "sent, not confirmed", and an echo already at the wanted position is the Captain's to check. (3) Every A330 First Officer write is to a position the map marks proven or is on `IniAirbusReadBackTests.AwaitingProof` with its reason; a new unproven write fails the suite. (4) The A330's read-back after a write lives in `IniAirbusActionExecutor` with its own windows, never in the shared `FlowManager` verify.
  - Proposed 2026-12-04 (one line): (5) the A330 First Officer takes the A32NX First Officer's steps, order and words, plus the A330's own controls (the owner's ruling of 2026-12-03), held by `IniAirbusA320ParityTests`; a cockpit door write is read back on the door's state (`IniAirbusKeys.ReadBackOf`), never the switch's.
- **Frozen files:** the cross-profile tests' rows (done here by exception).
  - Requests for shared files (2026-11-30): a `FlowStep` timeout-text hook, so the A330's 20 s gear wait names the gear not down when it times out (`IniAirbusGearConfirmation.NotUpText` and its down twin are ready); a per-aircraft way to hide "Auto-manage flaps" (`IFoProfile` or the settings panel), since the A330's is stored and ignored until plan 11 measures the flap speeds in flight (the flap lever itself was measured 2026-11-30); the window's Captain action box could show a Captain check too.
  - Requests for shared files (2026-12-04): hand the A330 definition MainForm's echo gate (`MainForm.SuppressUiEcho`) through the First Officer window's factory or the profile, in place of `IniA330Definition.MarkMainFormEcho`'s search of the open forms (MainForm and `FirstOfficerWindows` are not plan 06's); and add the A330 First Officer's flow step, which silences the panel's echo of its own write while its line is spoken (`IniA330Definition.FoSet`), to CLAUDE.md's list of announcement cases beside [CORE-7].
- **For plan 11:** M8's list: the flows from After Takeoff to After Landing in flight.
  - Added 2026-11-30: whether `FCPC_F_SPEED`, `FCPC_S_SPEED` and `FMGEC_GD_SPD` are live in flight (the flap schedule's speeds; the plan's `INI_*` names are absent and read 0).
- **For plan 13:** found on the owner's flight of 2026-12-04: the Brakes panel's Autobrake list presses every level it passes (LO, MED and MAX within half a second, arrowing to MAX), and a press of the level already armed turns it off (`IniA330Definition.SetAutobrake`, Panels.cs).
- **For plan 05:** found on the same flight, and being fixed in plan 05's own work: the FCU window's APPR armed nothing in six presses, where the simulator's own approach command did at once; the altimeter window, asked for 1017.6 with Standard selected, said "shows 1013 hectopascals, not 1018", never that Standard was still selected.
- **For plan 10:** a VFE-next read (until there is one, the flap schedule never extends on approach, even once switched on) and the CONF 3 landing read (until then a landing is taken as FULL, as FlyByWire does with an unread CONF 3).

## Execution record

Kept in this file only, so no other plan's push ever touches it.

- **Status:** waiting on owner: every task that needs no simulator is done and reviewed (Tasks 1, 2, 3, 5 Steps 1 and 2, and Task 6's code), and the owner's ruling of 2026-12-03 is built in code and records (the A32NX's order and words, below; the in-sim test plan and two sim checks wait on the owner); it also answered Task 5 Step 3, which waits on nothing now. Task 4 is part done (the spoilers, the flap lever, the status page and the speed push, measured and made the First Officer's on 2026-11-30); the rest of Task 4 and Task 6's run wait on the owner (below).
- **Claimed by:** wolfman1360
- **Worked by:** wolfman1360, with Claude (subagent-driven development: an implementer and a review a task, a whole-plan review)
- **Started:** 2026-11-30, from 15e1478a5 (the branch tip, plans 01 to 04 and 07 landed); rebased the same day onto dcb3e91b5 (the branch with main merged).
- **Landed:**
- **Tests at landing:** not landed yet. On the rebased code after Task 4's part (2026-11-30, 131cd0723, filter `FullyQualifiedName!~ClaudeRulesHookTests`): 28,576 passed, 1 failed, `SceneryPackageCensusTests.An_addon_folder_that_cannot_be_listed_makes_the_answer_short`, an artifact of how the suite was run, not of the code: it was run from an elevated Git Bash, whose runtime switches on the Windows backup privilege, and that lets a listing through the deny rule the test sets. Run from PowerShell, all 19 of that class's tests pass (checked 2026-11-30); no build warning from this plan's files. Before the push of 2026-12-04 (caa36e522, on the branch's eecb820a9, the whole suite from PowerShell): 28,973 passed, 1 failed, `ClaudeRulesHookTests.Shell_guard_resolves_git_bash_paths`, which fails on this machine's checkout path (two spaces in a folder name) and touches nothing of this plan's. The same code merged with plan 05's unpushed work: 29,135 passed, the same one failed.
- **Outside this plan's files** (pushed 2026-12-04 at the word of the owner, who claims plan 13 too): comments only in plan 13's `Aircraft/IniA330Definition.Panels.cs`, `A330PanelButtonTests.cs` and `A330PanelKindsTests.cs`, which said the First Officer's presses arm no echo, untrue since 5585b390e; and in the plan index (`00-index.md`), plan 06's row and the "Shared conventions" rule's scope, as the owner's ruling of 2026-12-03 needed (14920de26).
- **Tasks:**
  - Task 0, the claim: 0cb564105.
  - Task 1a: done by plan 04 at 302fdad9d, with plan 04's Task 2a.
  - Task 1, the written sweep 18eb7b6fb (15 defects); Step 2, the proof gate fadb0aa62, and defects 2, 8, 9 and 15 af477a07c to c747d3aaa; Step 3, the read-backs, f5808575a to 9129b4e88. Each reviewed: approved.
  - Task 2, the cross-profile tests: 46423ebb0 (Electrical Power Up's on-ground guard) to ea60d4908. Reviewed: approved.
  - Task 3: gear bd57edfb9, c3b5c1c47; spoilers and the Captain's lines dbbf5fb84, 4a545afef; the automation manager and flap schedule (off) beb251264; the parity items 7a82a0b13 to bc6b6ab6e. Each reviewed: approved.
  - Task 5 Steps 1 and 2: the order e879af74c to c429a1d4e; the names e5b714106 to 0b31177e0. Each reviewed: approved.
  - Task 6's code (the covers guard, one master at a time): c61db371f, fca8072fa. Reviewed: approved.
  - The whole-plan review: ready "with fixes" (three Important: the Landing spoilers' timeout over an extended speed brake, the "sent" result silenced with flow progress off, the rulings only in the ledger); one fix wave b38573f62 to 5574a644c; its re-review: all addressed, nothing new.
  - Task 4, part: the measurements 2b5e41a40 (with the owner's go-ahead for each write); Step 2 for them 975c31c85 to 131cd0723: the Landing flow re-arms the spoilers, After Takeoff and After Landing disarm them, After Start arms them, take-off flaps from the plan, After Landing flaps up, the status page read back as 14, the automatic flaps behind a second gate for the in-flight speeds; After Start and After Landing gained an on-ground guard (an A330 difference from the Fenix, on purpose). Reviewed: one Important (the ground guard), fixed, re-reviewed.
  - The owner's ruling of 2026-12-03, the A32NX's order and words (2026-12-03 and 2026-12-04; 830bd6129 and 39f359707 were its earlier masters' wording): 8e40e616b (the engines start 1 then 2); 62bed59ab, db2fdfe74, eef226cd3, 266d14d42 and c5ff0007b (every word the A32NX's: the steps, the checklist lines, the executor's sentences, the engine mode read-back); 1c1129fce and 98be9e948 (the simulator's procedure order test retired, every flow and state checklist in the A32NX's order, `ES_MODE_NORM` dropped), 12261e4f0 (the A330-only steps' places pinned); ed28939c6 (external power B, each button on its own skip); 6430fcd55 and 9fb46b87c (runway turn-off lights and wing anti-ice on approach, NORM after landing, the strobe and nav and logo off at securing); 6d2fc3d6e (the dome dim after start); d22b5650d (Preflight's setup checks); 4901df31c (the cockpit door, the standby compass, the Securing annunciator, the lighting scenes). The records: `docs/a330/evidence/06-first-officer.md`, "The owner's ruling of 2026-12-03".
  - The final review of the ruling's work (2026-12-04): approved with fixes; one fix wave: b2934aa8c (the door write read back on the door for up to 10 s, Before Start's separate door wait dropped), 57a59d46f (the lighting knobs read back within half their map step, as the panel plans them), 98f0adb3f (the guarded reminders name their place as BA's panels do), bccfa9f4d and 5494cb7ef (Preflight's description in the steps' order, stale comments), and these records.
  - The owner's ruling of 2026-12-04, the panel's echo silenced: 5585b390e; its review found one Important (a hand tick lost its only confirmation), fixed in 4c73cbdf8 (only a flow step whose line is spoken marks the echo). Its re-review: nothing Important; the ECAM status page's echo, a test of the flow's setting reaching the executor and the records fixed in the commit after it.
  - The owner's flight of 2026-12-04, its two First Officer problems fixed at the owner's word that evening, in the commit after 7b4ce57f7: the autobrake read fresh before its press (`IniAirbusActionExecutor.AutobrakeLeftAsIs`, `IniAirbusAutobrakePressTests`), and the Approach checklist's two lines (`AP_TURNOFF`, `AP_WING_ANTIICE_OFF`), ticked by their flow steps.
- **Waiting on the owner:**
  - Task 4 [sim], the rest, with the owner's go-ahead for each write: the IRS selectors, the parking brake, the signs, the fire tests, the APU master and start; the 77 positions on `AwaitingProof`; the masters' and start selector's settle time (5 s, provisional; with Task 6); recorder ground control and the rudder trim reset through the First Officer's route; the FCU managed pushes once take-off speeds are in; the autobrake's press; the centre tank pumps and the first officer's wiper (their reads are their own events). Plan 11 measures the flap speeds in flight, the last gate on the automatic flaps.
  - Task 6's run [sim] [owner present], then its Step 2; add the dome and standby compass read-backs after the batteries go off to the Securing check.
  - (Superseded by the owner's ruling of 2026-12-03; nothing waits.) Task 5 Step 3 asked about the list "For the owner (Task 5 Step 3)" in the evidence file, kept there as the record of what was asked: the panel names, the masters, the orders kept against the simulator's, the six Captain reminders placed by the control they name, the cockpit door. The ruling answered each: the First Officer says the A32NX's words (every master line the A32NX's "Engine n master"), runs the A32NX's order, and has the A32NX's two door steps with their lines.
  - The in-sim checks 1, 2, 4, 5 and 6 above. In-sim check 5's two questions are answered by the owner's ruling of 2026-12-11, quoted: "everything should mirror the fenix as much as possible. Any rulings should be treated as superior": whether the automations' lines silence the panel's line after them, and whether unticking "Speak flow progress" quiets the panel's lines too, both go as the Fenix's First Officer does. The earlier rulings stand above it, that of 2026-12-03 (the A32NX's order and words) among them. Not built yet: this plan's to compare with the Fenix and build.
  - After the owner's ruling of 2026-12-03, one sim session, one write at a time, each put back: the cockpit door switch (does it spring back to NORM after Lock and Unlock; how long the door takes, against the door's 10 s read-back window; if the switch stays at Lock or Unlock instead of springing back, a door moved another way leaves the switch already at the wanted position, the panel's planner then sends nothing, and the door step fails on every run: the fix would then be a NORM write first, or lines that read the switch) and the transponder system selector (switch system 1 to 2 and back, look for anything else that moves; `PF_XPDR_SYS` waits on it). Also: the landing elevation knob following a raw 0; the four scene knobs' reads (0 to 100) and the panel lights at each scene; whether the annunciator, dome, compass and scene reads still move after the batteries go off at securing; then the in-sim test plan, four scenarios (cold and dark at the gate with ground power, line-up, approach and landing, shutdown and securing), listed in the evidence file.
- **In-sim results:** 2026-11-30, on the ground (MSFS 2024 1.9.24.0): the spoiler arm and disarm, the flap lever at every detent, the status key (page 14) and the FCU speed push (no change before take-off speeds), each through BA's own write and put back (`docs/a330/evidence/06-first-officer.md`, "Measured on 2026-11-30"). The in-sim checks 1 to 4 are still to run.
- **Changed from the plan:** Task 5's two rules, the simulator's procedure order and the panels' names, are dropped by the owner's ruling of 2026-12-03: the flows and checklists are the A32NX's order and the First Officer says the A32NX's words (the executor too), with the steps Task 5 recorded as not added now added where the ruling asked (the evidence file lists each with its commit). `IniAirbusProcedureOrderTests`, its fixture and `IniAirbusPanelNamesTests` are retired; `IniAirbusA320ParityTests` replaces them. Task 1a was plan 04's. Task 2 ran before Task 1's fixes, so the cross-profile tests guarded them. Task 1 Step 2: unproven writes stay the First Officer's on a listed gate, not Captain reminders. The read-back lives in the A330's executor, not the shared verify. The flap schedule's speeds are `FCPC_F_SPEED`, `FCPC_S_SPEED`, `FMGEC_GD_SPD`. "Auto-manage flaps" is stored and ignored, not hidden. The covers stop speaks the guard sentence, not "Engine covers are on". The gear naming is the gear line's live value, not the wait's timeout. Until the owner's ruling of 2026-12-03 the read-back checklists kept the Airbus card's words ([FOA-8]) over Task 5's names sentence; the ruling dropped that sentence, and the read-backs alone still keep the card's words. Until that ruling, Task 5's missing steps were recorded, not added (the order file has no positions); the ruling added them. Task 6's code was done before its run. Task 4's measured writes are the First Officer's as the Fenix's are, except that After Start and After Landing open with an on-ground guard the Fenix's lack. Plan 06 changed plan 04's curation and generated map once: the engine and APU fire test keys hold 3 s, not 5 s, at the owner's word (92e0022a6). Each with its reason: the evidence file's "Rulings and deviations (2026-11-30)".
- **Rulings made while working:** Claude's, each the owner's to reverse, listed with reasons and costs in `docs/a330/evidence/06-first-officer.md`, "Rulings and deviations (2026-11-30)" and "Decisions taken while building" (2026-12-04).
  - The owner's ruling of 2026-12-03, quoted: the A330 First Officer is the A32NX First Officer, the same steps, in the same order, said in the same words, and on top of that come the A330's own controls and the added items. The simulator's checklist is no longer the authority for order or words, since it says things no Airbus pilot says. The owner's other answers of the day: no chrono step; the First Officer switches wing anti-ice OFF on final; the cockpit door is unlocked at shutdown; the guarded switches are read-only checks with a Captain reminder; the engines start 1 then 2.
  - Taken while building it (2026-12-04), Claude's, each the owner's to reverse (the evidence file's "Decisions taken while building"):
    - `PF_EFB` says the A32NX's "import SimBrief", because the A330's EFB window imports SimBrief from its Dashboard.
    - The executor names each centre pump on its own.
    - The A330-only flow steps' places are pinned by the step each must follow.
    - The door lines and the door write's read-back go by the door's state (Closed for locked, Open for unlocked), since the switch may spring back to NORM; no NORM write is added.
    - The door write is read back on the door for up to 10 s, a window of its own (a switch's is 4 s), at Lock and Unlock alike; Before Start's separate read-only wait for the door is dropped, since the lock step's own read-back waits for the door. One confirmation, as the A32NX's step: never "Skipping" said before the wait passed, a wait line over a door already closed, or a failure said twice. The 10 s is provisional until the owner's door check.
    - The index's "Shared conventions" rule is scoped so the First Officer may name the A32NX step it copies as the source of a name, as the owner's ruling requires; anywhere else, no add-on is named as a name's source.
    - Taxi's and Landing's descriptions equal the A32NX's where they list exactly the A330's steps.
    - `PF_XPDR_SYS` is not added until the owner's sim measurement.
  - The owner's ruling of 2026-12-04, on NVDA reading the panel's "CTL Toggle: On" after the First Officer's "Dome light: bright": "Yes, silence it." Taken while building it, Claude's, each the owner's to reverse (the evidence file's "The panel's echo of the First Officer's switch moves"):
    - Only a flow step's write is silenced, and only while "Speak flow progress" is on: otherwise no line of the First Officer says the move, and the panel's line is its only word.
    - A hand tick's write is never silenced: no line says a write that landed.
    - The automations' writes are never silenced either. Their lines ("Above ten thousand. Landing lights off.", "Below ten thousand. Seat belt signs on.", and "Flaps 1." once the flap schedule is on) are said when the write is asked for, not when it lands, so the panel's line is the only proof it landed. The cost: each is heard twice. In-sim check 5 asks the owner.
    - An ECAM page step also marks the page row, since the status key names no state row of its own.
    - A row the definition announces itself is quiet for 3 s after the write, the window a pilot's press already arms, so a change of that row made another way in those 3 s is silent too.
  - The owner's word of 2026-12-04, after the flight, on the two First Officer problems found in its log: "make sure that you incorporate all of the FO fixes too". It reverses the ruling of 2026-12-03 in one point: the approach's runway turn-off lights and wing anti-ice now have checklist lines. Taken while building it, Claude's, each the owner's to reverse (the evidence file's "The owner's flight of 2026-12-04"):
    - Only the autobrake is read fresh before its press: the map's toggles are planned from the cache as before, so no other step waits longer. A fresh read that does not answer presses nothing and fails the step, as an unread level is already refused.

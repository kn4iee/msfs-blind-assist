# A330 Panel Parity with the Fenix Implementation Plan (plan 13, after 04)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. Task 0, the claim, is the controller's own, done before Task 1 is dispatched.

**Goal:** The A330's panels are as complete as the Fenix A320's wherever the A330's own cockpit has the control: every Fenix panel control is accounted for as on the A330, on the A330 in another panel, missing from BA although the cockpit has it (a gap, fixed here or handed to the plan owning it), or absent from this aircraft by design. The owner asked for this on 2026-12-01 ("the panels are still incomplete next to the Fenix's; there is no pitch trim").

**Architecture:** An audit first (Task 1): the Fenix's panels, control by control, against the A330's map and the definition's own rows, and the A330's input-event catalogue, which says what the aircraft has. Each gap BA can close with no simulator is a small change in plan 04's files, which this plan takes over; a gap that needs a write or a read in the simulator is a [sim] task waiting on the owner; a gap that is a ruling of plan 04 the owner may reverse is an [owner] question.

**Tech Stack:** C# 13 / .NET 10, xUnit; Python 3 standard library (`tools/a330-gen`).

**Spec:** `docs/a330/spec.md` sections 2.2, 3 (R8-R11), 4 ("Sources for names and order"); plan 04 (its rulings and its left-out list); `docs/ini-a330.md` "Panel layout"; CLAUDE.md "Before changing behaviour"; rules [INI-1], [INI-2], [VAR-1], [VAR-5], [CORE-7], [CORE-17].

## Global Constraints

- Spec section 4 and the index's "Shared conventions" apply. [INI-2]: the map is generated, never hand-edited. Plan 04's Global Constraints apply to every map change here: a key never changes or disappears (`keys.txt`, additions only), names come from the aircraft's own strings or an override with its reason, a pairing is proven only by an indication the control does not write itself.
- Owned files (plan 04's, taken over: 04 → 13): `Aircraft/IniA330Definition.cs`, `Aircraft/IniA330Definition.Panels.cs`, `Aircraft/A330/A330ControlMap.cs`, `Resources/a330_control_map.json`, `tools/a330-gen/**`; new `Aircraft/A330/A330PitchTrim.cs`; tests `tests/MSFSBlindAssist.Tests/A330/A330ControlMapTests.cs`, `A330Panel*Tests.cs`, `tools/a330-gen/test_*.py`; `docs/ini-a330.md` "Panel layout" and its controls bullets; `docs/a330/evidence/13-panel-parity.md` (new).
- The A330 is another type: a difference in the aircraft's systems is not a gap (CLAUDE.md "Before changing behaviour"). A control is a gap only where the A330's own catalogue (`tools/a330-gen/data/input_events.tsv`) or a measurement shows the cockpit has it. How the app presents a control (a typed field, a read-out, the words) is compared across all aircraft.
- Plan 04's order rule stands: where the Fenix's layout and the A330's own order differ, the A330's order wins unless the owner rules otherwise.
- Gaps in another plan's files go to that plan as a note below (For other plans), never as an edit: 05 the FCU, autopilot and altimeter; 06 the First Officer (claimed); 08 the ECAM displays; 09 the PFD, ND, ISIS and DCDU; 10 the hotkey read-outs.
- Writes go through the definition's own paths ([INI-1]): a calculator line through `Write` (sequence-prefixed), numbers invariant-formatted ([VAR-5]); a typed number through `NumberParsing.TryParseTyped` (MainForm's typed field does this, [CORE-17]).

## Measured on 2026-12-01 (by the owner's session, on the ground, both engines running)

The record is in `docs/a330/evidence/13-panel-parity.md`. In short:

- The A330 ignores the stock `ELEV_TRIM_UP` event, through the calculator and as a SimConnect event; `B:AIRLINER_ELEVATORTRIM_Inc` moved nothing.
- `n (>B:AIRLINER_ELEVATORTRIM_Set)` sets the stabiliser at once. n is the nose-up share of 16384 of the 14 degree up limit (`ELEVATOR TRIM UP LIMIT`): 5149 gave 4.3998 degrees, and it held. The aircraft followed: `FBW_THS_ORDER` read -4.3998 (negative is nose up).
- `ELEVATOR TRIM POSITION` (degrees, nose up positive) equals the MCDU PERF page's THS (`FMGS_THS_PERF`).
- Measured later the same day against the lower ECAM's F/CTL page (evidence file, "the pitch trim against the cockpit's own read-out"): the line above does not hold. The cockpit shows 2.5 times `ELEVATOR TRIM POSITION` (1.76025 at 4.4 UP), so n is the share of 16384 of 35 of the cockpit's degrees: 5149 set 11.0 UP, 2060 set 4.4 UP. Nose down is the same scale (-234: 0.5 DN); the stops are 2.0 DN and 14.0 UP; exactly 0 is ignored and 1 gives 0.0.
- Not measured: nose down (a negative n, against the 2 degree down limit, `ELEVATOR TRIM DOWN LIMIT`).
- Plan 04 had left `AIRLINER_ELEVATORTRIM` out on 2026-11-28 ("moved nothing measurable"); that day's conditions are not in its record. The rudder trim, measured 2026-11-29, ran only with hydraulic pressure.

## Review Focus

- A typed nose-down trim written on an unmeasured scale: refused aloud until Task 4 measures it (test).
- A typed trim the aircraft did not follow (no hydraulic pressure, a refused write) reported as set: the sentence is said only from the read-back (test).
- The pitch trim's arrival spoken twice, by the field and by the shared trim call-out (Output Shift+T): the field notes the trim it announced (`NoteElevatorTrimAnnounced`) before the write (test).
- A calculator line with a comma decimal or an exponent under de-DE or sv-SE ([VAR-5]): the trim's input is a whole number formatted invariantly (test under sv-SE).
- A new map row whose key or label breaks plan 04's guards (keys only added, an override with its reason, no two rows of a panel alike): the generator's tests and `A330ControlMapTests`.
- Plan 01's frozen test that lists every typed field: changed only by a named exception, recorded in the handoff.

---

### Task 0 [controller]: Claim this plan

As plan 01's Task 0, with this file's path and `docs(a330): claim plan 13` (`Plan: 13`). Branch from the branch's tip (plan 04 landed); record the commit under "Started".

### Task 1: The audit (no sim)

**Files:** `docs/a330/evidence/13-panel-parity.md`.

- [x] **Step 1:** Each Fenix panel (`FenixA320Definition.BuildPanelControls` and `AddVariantPanelControls`) against the A330's map, its own rows (`OwnPlacedControls`, the FCU panel) and its catalogue: on the A330, on it in another panel, a gap, or not on this aircraft. Written as lists in the evidence file, one a Fenix panel.
- [x] **Step 2:** For each gap, the plan that owns it: this plan's tasks below, or a note for plans 05, 08, 09, 10 (For other plans).

### Task 2: Pitch trim, a typed field (no sim for nose up)

The Fenix's Flight Controls panel has "Pitch Trim", a typed field in degrees (`FenixA320ElevatorTrim`); the A330 has only the "Stabilizer trim" read-out in Flaps and Speedbrake. The A330's own pitch trim input is `AIRLINER_ELEVATORTRIM`, left out by plan 04 and measured working on 2026-12-01.

**Files:** Create `Aircraft/A330/A330PitchTrim.cs`; modify `Aircraft/IniA330Definition.Panels.cs`, `tools/a330-gen/curation.json` (the event's `left_out` reason); test `tests/MSFSBlindAssist.Tests/A330/A330PanelPitchTrimTests.cs`; by a named exception, plan 01's `tests/MSFSBlindAssist.Tests/A330/IniA330DefinitionTests.cs` (its typed-field list gains the pitch trim key).

- [x] **Steps 1-5, the scale (pure):** `A330PitchTrim.TryToInput(degrees, out input, out error)`: the typed degrees rounded to the tenth the MCDU shows, nose up positive; input = round(tenths / 14 × 16384), at most 16383; NaN refused ("Invalid number format"); above 14 refused with the range; below 0 refused until Task 4 ("Pitch trim down not available yet"). `Describe` says "up 4.4" / "down 0.8", the Fenix's words. Tests: `Four_point_four_up_is_the_measured_5149`, `A_tenth_is_the_smallest_step`, `Nose_down_is_refused_until_measured`, `Above_fourteen_is_out_of_range`, `NaN_is_an_invalid_number`, `Describe_says_what_the_Fenix_says` (pinned against `FenixA320ElevatorTrim.Describe`).
- [x] **Steps 1-5, the field:** "Pitch Trim" (`A330_PITCH_TRIM_SET`, "_SET" makes MainForm render a typed field) first in Pedestal, Flight Controls, as the Fenix places it beside its rudder trim; its help text says degrees nose up and Enter. A typed value: refused aloud when out of range; refused aloud when the calculator path is down; else the shared trim call-out is told (`NoteElevatorTrimAnnounced`), one calculator line `<input> (>B:AIRLINER_ELEVATORTRIM_Set)` is sent, and the trim is read back (the field's own on-request row of `ELEVATOR TRIM POSITION`, answered within a frame, every 250 ms, until it reaches the target, stands still for 2 s, or the shared call-out's 20 s wait for a typed trim is over): "Pitch trim set to up 4.4" (the Fenix's sentence) when it arrives; "Pitch trim not set: it reads up 0.0" when it does not, the call-out then told that trim with no wait after it, so a later move is said; "Pitch trim not confirmed." when it cannot be read. A newer entry cancels an older one's read-back. Tests: `A_typed_trim_writes_one_calculator_line`, `The_trim_is_said_once_it_reads_back`, `A_trim_the_aircraft_did_not_follow_says_where_it_is`, `A_refused_value_writes_nothing`, `The_shared_trim_callout_is_told_before_the_write`, `A_newer_entry_cancels_the_older_read_back`, `The_line_is_invariant_under_sv_SE`, `The_field_is_first_in_flight_controls`. The left-out reason of `AIRLINER_ELEVATORTRIM` says what drives it now. Commit `feat(a330): pitch trim, a typed field in Flight Controls`.

### Task 3: The cockpit door's state, a read-out (no sim)

The Fenix's Cockpit Door panel says the door "Closed" or "Open"; the A330's has only its lock switch, and the lock opens or closes the door (plan 04, measured 2026-11-29: `INI_COCKPIT_DOOR_OPEN` 0 closed, 1 open, following the door).

**Files:** `tools/a330-gen/curation.json`, `tools/a330-gen/keys.txt`, `Resources/a330_control_map.json` (regenerated), `tools/a330-gen/test_generate_a330_map.py`; test `tests/MSFSBlindAssist.Tests/A330/A330PanelDoorTests.cs`.

- [x] **Steps 1-5:** a status read-out `A330_CKPT_DOOR_OPEN` in Overhead, Cockpit Door, "Cockpit Door: Closed" / "Open" (the Fenix's words; the aircraft has no string for a read-out, so the label and positions are overrides with that reason), read `INI_COCKPIT_DOOR_OPEN`, proven by the 2026-11-29 measurement, tier 2, last in the panel's `control_order`; said when the door moves, with its Ctrl+M row. Tests: Python `test_the_cockpit_door_read_out_is_in_the_map`; C# `The_door_read_out_shows_in_the_cockpit_door_panel`, `The_door_read_out_says_closed_and_open`, `The_door_read_out_has_a_ctrl_m_row`. Commit `feat(a330): the cockpit door's state in its panel`.

### Task 4 [sim]: Pitch trim, nose down and the in-sim check

- [x] **Step 1** (done 2026-12-01, evening: -234 gave 0.5 DN and -4000 the down stop, 2.0 DN, on the up scale; read on the F/CTL page, not the MCDU, whose THS is only what was typed)**:** On the ground with hydraulic pressure (the 2026-12-01 conditions: engines running): write one small negative n (for example -2048) through `(>B:AIRLINER_ELEVATORTRIM_Set)` and read `ELEVATOR TRIM POSITION`, `FBW_THS_ORDER` and the MCDU's THS: is the down scale the 2 degree down limit (-2048 gives 0.25 down) or the up scale (-2048 gives 1.75 down)? Put the trim back. Record it in the evidence file.
- [x] **Step 2** (done 2026-12-01, with the scale corrected to the cockpit's degrees)**:** Steps 1-5: the measured down scale in `A330PitchTrim`, the refusal gone, the range "down 2.0 to up 14.0"; tests on the measured values. Commit.
- [ ] **Step 3** (measured 2026-12-01 with the simulator's own trim axis, not yet with the aircraft's input: no pump and the green electric pump alone left the stabiliser where it was, blue or yellow moved it within a second; the field says so when the trim did not move)**:** With hydraulic pressure off (external power only), one nose-up write: does the trim move? Record it; if not, the field's "not set" sentence stands as the pilot's cue, and the plan's guide line says the trim needs hydraulic pressure.

### Task 5 [owner]: Plan 04's rulings the Fenix differs from

Each is plan 04's ruling, the owner's to keep or reverse. For each "offer it": a [sim] measurement of the positions (the differential method of plan 04's Task 5), then the curation entry, as plan 04 offered its controls.

- [ ] **Step 1, the thrust levers:** `ENGINE_THROTTLE_1` and `_2` are left out ("the pilot's own throttle hardware drives them"). The Fenix offers each lever and both together as detent picks (Reverse, Idle, CL, FLX/MCT, TOGA), and so do the FlyByWire A32NX and the Headwind A330 through stock events. Offer them?
- [ ] **Step 2, the cockpit furniture:** 29 events are left out as furniture (seats' armrests, blinds, windows, visors, trays, footrests, foot warmers, air vents) and the two oxygen mask stowage doors. The Fenix offers each pilot's seat and armrests, the sunshades and blinds, the jumpseat and the mask covers. Offer some or all?
- [ ] **Step 3, the engine mode selector's panel:** `A330_ENG_MODE` sits in Overhead, Engine Start; the Fenix has its engine mode selector in Pedestal, Engines, with the masters (the A330's are in Pedestal, Engine Masters). Move it (its key stays; the First Officer finds it by key)?

### Task 6 [sim]: The standby baro knob, measured again

- [x] `AIRLINER_ISIS_BARO_OUTER` (the aircraft's BUGS/QNH VALUE SELECTION KNOB) moved nothing on 2026-11-28, as the pitch trim did before it was measured with the engines running. With the standby instrument powered: set it by value and through `_Inc`/`_Dec`, read the ISIS's QNH (the display reader's ISIS frame, plan 09's, or an `INI_ISIS_*` variable found by name); if it moves the setting, offer it in Standby Instrument the way the Fenix offers its ISIS baro (the Fenix: "ISIS Baro Inc" and "Dec" keys), else keep it left out with the new date.
  - **Done 2026-12-01, in flight** (evidence file): the knob's own `_Inc` and `_Dec` both lower the standby setting one step; the aircraft's `INI_ISIS_BARO_PLUS_COMMAND` and `INI_ISIS_BARO_MINUS_COMMAND` raise and lower it one step (0.3125 hPa), read from `KOHLSMAN SETTING MB:3`. Offered on the commands: "ISIS Baro Inc", "ISIS Baro Dec" (each says "pressed") and the read-out "ISIS Baro" ("1021 hPa, 30.15 inHg"), after the baro key in Standby Instrument; the knob's event stays left out with that reason. Tests: Python `test_the_standby_baro_is_stepped_by_the_aircrafts_own_commands`; C# `A330PanelStandbyBaroTests`. By-value sets of the knob's event were not tried: the altimeter window already sets the standby altimeter by value.

### Task 7 [sim]: The clock's times

- [ ] The Fenix's Clock panel shows the chronometer and the elapsed time (`N_MIP_CLOCK_CHRONO`, `N_MIP_CLOCK_ELAPSED`); the A330 says only the chrono's state (Running, Stopped, Reset). Read-only: search the aircraft's variables by name (`CLOCK`, `CHRONO`, `ET`, `UTC`) and read the candidates while the chrono runs; offer each one that follows as a read-out in Main Instrument Panel, Clocks, in the clock's own format. Reads only, but the owner is asked first while flying.
  - **Done 2026-12-01, in flight** (evidence file): the names are listed, and with the elapsed time running (the owner's pick in BA) no variable counts or holds a start time. The aircraft publishes whether its clock's timers run, never their values, so there is no clock time to offer: not a gap BA can close. What the snapshots did prove: Clock Run's Run (0) and Stop (1), by the aircraft's `INI_ET_RUNNING` (the curation's proof; test `test_the_clock_run_selector_is_proven_by_the_elapsed_time`).

### Task 7a [sim]: The clock's Chronometer key

- [x] **Done 2026-12-01, in flight** (evidence file): both keys ignore `_Push` and `_Release`; one set of the key's event presses it (Chronometer: start, then stop; Reset: reset). Both carry `press` 1 now; Chronometer reads back "Running" or "Stopped" from the new read-out "Chronometer State" (`A330_CLOCK_CHR_STATE`, `INI_CHRONO_RUNNING`); Reset says "pressed". Tests: Python `test_the_clocks_chronometer_keys_take_one_set`; C# `A330PanelClockTests`, and the two keys in the measured one-set lists. The task as written:
- Found by Task 7: after the owner pressed Chronometer in BA's Clocks panel, `INI_CHRONO_RUNNING` and `INI_CHRONO_STARTED` still read 0. The key (`A330_CLOCK_CHR`) is pressed by `_Push` and `_Release` and was never proven. With the owner's go-ahead (it starts the cockpit clock's stopwatch, nothing else): press it by `_Push` and `_Release`, then by one set of its input event, then by the aircraft's `INI_CHR_START_COMMAND`, reading `INI_CHRONO_RUNNING` after each; give the key the press that works and a `state` (Running, Stopped), as the glareshield chronos have; the same for Reset (`A330_CLOCK_RST`, `INI_CHR_RESET_COMMAND`). Put the chronometer back to stopped and reset.

### Task 7b [sim]: The other keys never proven

Task 7a's finding generalises. The map has 85 push keys still pressed by `_Push` and `_Release`; 72 of them have no `state`, so they say "pressed" whatever the aircraft does, and plan 04's sweep skipped them (a key with no state has nothing to read). The clock's two were among them and were dead. Some are measured to work (the ECAM page keys, the clock's Date/Set key); the rest are unknown.

- **Part done 2026-12-01, in flight** (evidence file): of the harmless keys, plan 04's survey had already measured fifteen; the twelve left were pressed and read. Four were dead and are fixed (ISIS LS, ISIS Bugs, both PFD/ND transfer keys: Off / On rows now, pressed by one set, eed8dc2bb); four work as built (ECAM STS and RCL, the DFDR event, the captain's PA); four could not be judged (both ECAM CLR keys and the captain's ATC message, with nothing to clear or acknowledge; ISIS Reset, whose set only raises a flag the aircraft did not consume in flight). Left: the keys of the last bullet below, on the ground, and the four not judged when there is something for them to act on.
- [ ] For each of the 72 (the map's `kind: button`, `mode: push`, no `press`, no `state`): a snapshot of every L:var before and after its `_Push` and `_Release`; where nothing moves, the same around one set of its event; record what moved. A key the set alone moves gets `press` 1; a key with a readable result gets a `state`; a key nothing moves is listed as unproven by variables (its effect may be a sound or a display).
- Safe in flight, with the owner's go-ahead: the standby instrument's keys (LS, Bugs, plus, minus, reset), the ECAM's STS, RCL and CLR keys, the temperature preselect, the rain repellents, the ATC message keys, the DFDR event, the printer's keys, the PA transmit keys, the PFD/ND transfer keys, the tiller disconnects.
- On the ground only, one at a time with the owner's go-ahead, or never: the fire agents and tests, the IDG disconnects, the emergency generator test and MAN ON, the RAT, the masks' manual on, the evacuation command and horn, the calls and the emergency call, the cargo agents and smoke test, the N1 mode keys, the maintenance resets, the A/THR disconnects, T.O. CONFIG, EMER CANC, and TCAS IDENT (it transmits on a network).

### Task 8: The panel layout and the handoff

- [x] `docs/ini-a330.md` "Panel layout": the pitch trim field and the door read-out, the left-out line for the pitch trim wheel corrected, the counts. The handoff below filled in. (Again after Tasks 4 to 7, for what they change.)

## For other plans (gaps in their files, not changed here)

- **Plan 05 (FCU, autopilot, altimeter; claimed in another session on 2026-12-01, so this plan touches none of its files):** the Fenix's EFIS panels have the baro STD (pull) and QNH (push) keys and the baro setting's steps; the A330's EFIS panels have only the baro unit, and the STD and QNH presses and the setting are reachable only in the altimeter window (Ctrl+B). Whether the EFIS panels should offer the Standard press and a typed baro setting is plan 05's (its files hold the presses, `BaroPresses`, and the window). The FCU's knob steps (the Fenix's "FCU Speed Inc" and the like) are a typed value on the A330, by design (the value windows).
- **Plan 06 (First Officer, claimed):** the pitch trim field's key is `A330_PITCH_TRIM_SET` (Task 2), should the First Officer set the take-off trim from the MCDU's THS one day; it writes the trim through the definition's handler, in the cockpit's degrees, down 2.0 to up 14.0 (the simulator's `ELEVATOR TRIM POSITION` is 0.4 of them: `A330PitchTrim.ToCockpit`).
- **Plan 09 (ISIS):** Task 6 offers the standby baro's steps, so the ISIS window's keys gain `A330_ISIS_BARO_INC` and `A330_ISIS_BARO_DEC` (pressed through `PressFromWindow`, each says "pressed") and the read-out `A330_ISIS_BARO`.
- **Plan 05, seen in flight on 2026-12-01:** all three altimeters were on QNH 1021 in cruise at 40,000 ft indicated (evidence file). Whether Standard was never pressed or a press did not take is not known; plan 05 holds the Standard press ("unproven in a climb").
- **Plans 08 and 10:** no gap found in their scope by this audit.

## In-sim checks (owner)

1. On the ground with the engines running, in Flight Controls, type 4.4 in Pitch Trim and press Enter: "Pitch trim set to up 4.4"; the lower ECAM's F/CTL page shows PITCH TRIM 4.4 UP, and Stabilizer trim in Flaps and Speedbrake reads 4.4 up. Type 0 and Enter: "Pitch trim set to up 0.0". Type -0.5 and Enter: "Pitch trim set to down 0.5". (The exact lines these write were measured on 2026-12-01: 2060, 1 and -234.)
2. In Cockpit Door, set the Cockpit Door Switch to Unlock: "Cockpit Door: Open" is said; to Lock: "Cockpit Door: Closed".
3. In Standby Instrument, press ISIS Baro Inc three times, then read ISIS Baro: the setting is 1 hPa higher (three steps of 0.31); ISIS Baro Dec three times brings it back.
4. In Clocks, press Chronometer: "Running"; again: "Stopped"; Reset: "Reset pressed".
5. In Standby Instrument, set ISIS LS to On, then Off, and ISIS Bugs to On, then Off; in Captain EFIS, set Captain PFD/ND to On, then Off: each row keeps the pick (it used to do nothing).

## Handoff to plan 12

- **Pilot-facing:** Flight Controls gains a typed Pitch Trim field, first in the panel (in degrees as the MCDU writes the THS, 4.4 for up 4.4 and -0.5 for down 0.5, down 2 to up 14; "Pitch trim set to up 4.4" once the trim reads it; "Pitch trim not set: it reads up 4.0. On the ground the stabilizer needs blue or yellow hydraulic pressure." when it did not move, which an electric pump or a running engine gives; the Stabilizer trim read-out and the trim call-out now say the cockpit's degrees, where they said 0.4 of them, "1.6 up" for 4.0 UP); Cockpit Door gains the door's state, "Cockpit Door: Closed" or "Open", said when the door moves, with its Ctrl+M row; Standby Instrument gains "ISIS Baro Inc" and "ISIS Baro Dec" (one step of the standby altimeter's setting a press, about 0.3 hPa; each says "pressed") and the read-out "ISIS Baro" ("1021 hPa, 30.15 inHg"); in Clocks, the Chronometer and Reset keys now work (they did nothing), Chronometer saying "Running" or "Stopped", with the read-out "Chronometer State"; ISIS LS, ISIS Bugs, Captain PFD/ND and First Officer PFD/ND now work too (they did nothing), each an Off / On row that shows its state. Guide (CORE-19): needed, the A330 panels chapter (`guide/airbus-aircraft.md`: the pitch trim field and what it says, the door read-out, the standby baro's steps and that Ctrl+B sets all three altimeters by value, the clock's keys and that the aircraft gives no clock time to read). Changelog: `feature`, and `fix` for the clock's keys.
- **Rule proposal:** an INI rule for the pitch trim: "The A330's pitch trim is set only by `A330PitchTrim.SetLine` through the calculator (`(>B:AIRLINER_ELEVATORTRIM_Set)`, n the share of 16384 of 35 of the cockpit's degrees), never the stock trim keys, which it ignores; `ELEVATOR TRIM POSITION` is 0.4 of the trim the cockpit shows, so nothing speaks or compares it without `A330PitchTrim.ToCockpit`; its read-back reads the field's own on-request row, never a once-a-second subscription." Full text: this plan's evidence file, 2026-12-01.
- **Frozen files (named exceptions, each a test list widened by one key):**
  - plan 01's `tests/MSFSBlindAssist.Tests/A330/IniA330DefinitionTests.cs`: `Only_the_COM_and_squawk_fields_render_as_a_text_entry` became `Only_the_COM_squawk_and_pitch_trim_fields_render_as_a_text_entry` (the list gains `A330_PITCH_TRIM_SET`), as plan 04's exception there was.
  - the Fenix's `tests/MSFSBlindAssist.Tests/FenixA320ElevatorTrimTests.cs`: the all-aircraft test `A_typed_field_says_that_enter_sets_it_on_every_aircraft` allowed only the Fenix's pitch trim a help text of its own; it now allows the A330's too (still: it must say "Press Enter to set"). No Fenix code changed.
- **For plan 12's sections of `docs/ini-a330.md`:** the top's "548 controls" and "Unverified"'s "715 of the map's 766 positions" are now 552 controls and 768 positions (715 still unproven); "Panel layout" says so.
- **A base-class request, not needed now:** the read-back ends the shared trim call-out's wait with the public `ProcessSimVarUpdate` (`TrimSaidHere`, `IniA330Definition.Panels.cs`). A protected `BaseAircraftDefinition` helper that sets the last-announced trim with no wait would say it more plainly; `BaseAircraftDefinition.cs` is frozen on this branch, so it is left as is.

## Execution record

Kept in this file only, so no other plan's push ever touches it.

- **Status:** waiting on owner: Tasks 1, 2, 3, 6, 7, 7a and 8 are done (6, 7 and 7a measured in flight on 2026-12-01 at the owner's word; 7 found the aircraft publishes no clock time, 7a that the clock's two keys were dead and how to press them); Task 7b is part done (twelve harmless keys measured in flight, four more dead keys fixed; the rest need the ground); Task 4 needs the aircraft on the ground and Task 5 the owner's rulings ("Waiting on the owner"). Pushed to the shared branch on 2026-12-01 at the owner's word ("Download all the latest changes to the 330 branch then push, yes"): the plan's addition alone, then the claim, then the rest, each a fast-forward, after a rebase onto the branch's one new commit (plan 05's claim, 37a8ff710). The private push check could not run on this machine; the diff and the commit messages were re-read against spec section 4 instead (no location of the private reference, nothing on how the display reader works, no local paths).
- **Status (2026-12-01, evening):** the pitch trim field corrected at the owner's word ("I'm back in the sim now. Test as needed and finish this out", after a pilot's report that the take-off trim could not be set), by kn4iee with Claude, in this plan's files. Measured against the lower ECAM's F/CTL page (evidence file): the cockpit shows 2.5 times `ELEVATOR TRIM POSITION`, so the field as landed set 11.0 UP for a typed 4.4 and confirmed it, and the read-out and the trim call-out said 0.4 of the cockpit's trim. Now the field takes the cockpit's degrees (n = degrees / 35 × 16384; 1 for 0), nose down is in (Task 4 Steps 1 and 2: measured), the read-back, the "Stabilizer trim" row and the call-out say the cockpit's degrees, and a trim that did not move is said with what the stabiliser needs. `A330PanelPitchTrimTests` rewritten on the measured values (five tests added, the two range tests made one); one line of `A330ControlMapTests` brought in line. The whole suite with no filter: 28,883 passed, 0 failed. Left of Task 4: Step 3 with the aircraft's own input, and the owner's check by ear.
- **Claimed by:** wolfman1360
- **Worked by:** wolfman1360, with Claude (test-first; one independent review of the code commits)
- **Started:** 2026-12-01, from 3bb416199 (the branch tip; plan 04 landed); rebased onto 37a8ff710 before the push, so the commits below are the rebased ones
- **Tests at the push:** on the rebased code (the same tree plus plan 05's claim, a docs line), from PowerShell: the solution builds with no error; 28,656 passed, 0 failed (filter `FullyQualifiedName!~ClaudeRulesHookTests`); the generator's 110 Python tests pass, and it leaves the committed map unchanged.
- **Landed:**
- **Tests at landing:** on 2c62fc560, from PowerShell: 28,635 passed, 0 failed (filter `FullyQualifiedName!~ClaudeRulesHookTests`); the generator's 106 Python tests pass (104 at the start).
- **Tasks:**
  - Plan added f94e61dc7; claim 4aefff930; Task 1, the audit and the 2026-12-01 measurements, 2b97440f4.
  - Task 2, the pitch trim field, 7dabf21dc; the review's two findings fixed in 2c62fc560 (the read-back read a once-a-second row, so "not set" took about 16 s; its "not set" note held the shared trim call-out silent 20 s more).
  - Task 3, the cockpit door read-out, 22aac28e9 (reviewed: nothing to fix).
  - Task 8, the panel layout and this record, 94b8b8596; again after Task 6, at this record's commit.
  - Task 7, the clock: no time is published; Clock Run's Run and Stop proven, 7231d0e6a.
  - Task 7b, part: twelve keys measured in flight; ISIS LS, ISIS Bugs and both PFD/ND transfer keys made toggles, eed8dc2bb (not yet reviewed by a second reader). Tests on it: the generator's 110 pass; the whole suite, 28,656 passed, 0 failed (same filter, from PowerShell).
  - Task 7a, the clock's Chronometer and Reset keys pressed by one set, with the chronometer's state, 7079263ca (not yet reviewed by a second reader). Tests on it: the generator's 109 pass; the whole suite, 28,648 passed, 0 failed (same filter, from PowerShell).
  - Task 6, the standby baro's steps and read-out, 608d23162 (measured in flight the same day; not yet reviewed by a second reader). Tests on it: the generator's 107 pass; the whole suite, 28,642 passed, 0 failed (same filter, from PowerShell).
- **Waiting on the owner:**
  - Pushing: done on 2026-12-01 at the owner's word (the plan's addition f94e61dc7 alone, the claim 4aefff930, then the rest).
  - A build of this plan for the owner's in-sim checks exists on the owner's PC (plan 13 with plan 06's engine-master wording fix, not yet on the branch); it had not been run in the simulator when this was pushed.
  - Task 4 [sim], with the engines running (hydraulic pressure): the nose-down scale (one small negative n), then the field enabled for nose down; and one nose-up write with hydraulic pressure off.
  - Task 5 [owner]: the thrust levers, the cockpit furniture, the engine mode selector's panel: keep plan 04's rulings or offer them (each "offer" is then a [sim] measurement). Answered on 2026-12-11, the owner: "everything should mirror the fenix as much as possible. Any rulings should be treated as superior so for panels and engine controls those should be what are in": plan 04's rulings are kept for all three, nothing is offered, and Task 5 waits on nothing.
  - Task 7b [sim], the rest: the keys for the ground (one at a time, each with the owner's go-ahead), and the four not judged in flight.
  - For plans 09 and 06: `A330_ISIS_LS`, `A330_ISIS_BUGS`, `A330_CPT_PFD_ND_XFR` and `A330_FO_PFD_ND_XFR` keep their keys but are selectors now (Off, On), not buttons: a window or a flow presses them with the position it wants.
  - The plan's in-sim checks 1 to 5 (they need a build of this plan running).
- **In-sim results:** 2026-12-01, in flight (MSFS 2024 1.9.24.0, A330-200 (RR), cruise, at the owner's word "Reads plus standby baro"; evidence file): the trim read nose up 2.59 with the aircraft's order matching it (no trim write in flight); the clock's variable names listed; the standby baro knob measured with ten writes, each read back, and the setting put back exactly (1020.996 hPa before and after; the captain's and first officer's never moved). The 2026-12-01 pitch trim measurements on the ground are the owner's session's.
- **Changed from the plan:** the pitch trim's read-back reads the field's own on-request row and ends on arrival, on a trim standing still for 2 s, or after the call-out's 20 s wait (the plan said "polled until it reaches the target or 4 s pass": a read of the streaming row waits a second each, the review found); the field's help text needed the all-aircraft help-text test widened (a second named exception, Handoff).
- **Rulings made while working** (Claude's; the owner may reverse any): the worktree moved onto the branch tip before any commit (it had been cut from `main`); the pitch trim written by the measured calculator line, not `SetInputEvent` (the input-event route for this event is unmeasured); nose down refused aloud rather than written on an unmeasured scale; the field first in Flight Controls (the definition's own rows come first in a panel, as the COM and squawk fields do); the "Stabilizer trim" read-out left where it is (Flaps and Speedbrake); the door read-out's Closed and Open marked proven by plan 04's 2026-11-29 measurement of the lock; the gaps that are plan 04's rulings (thrust levers, furniture) and the engine mode selector's panel put to the owner, not changed. In flight: no trim write (it moves the stabiliser of a flying aircraft); the standby baro's steps on the aircraft's plus and minus commands, since the knob's own event lowers on both of its steps; the steps named as the Fenix's ("ISIS Baro Inc", "Dec") and stateless ("pressed", as the rudder trim's nudges), tier 2 after the baro key; the read-out in both units, as the instrument draws its setting.

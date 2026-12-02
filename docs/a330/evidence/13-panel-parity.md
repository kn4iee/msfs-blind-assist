# Plan 13 evidence: the A330's panels against the Fenix A320's

## Measured on 2026-12-01 (pitch trim)

By the owner's session, live, on the ground with both engines running. The simulator's version and the A330 variant were not recorded with the measurement; the next [sim] task records them.

- The stock `ELEV_TRIM_UP` event moved nothing, sent through the calculator and as a SimConnect event.
- `B:AIRLINER_ELEVATORTRIM_Inc` moved nothing.
- `5149 (>B:AIRLINER_ELEVATORTRIM_Set)` set the stabiliser at once to 4.3998 degrees nose up, and it held. 5149 is 16384 × 4.3998 / 14, and 14 is `ELEVATOR TRIM UP LIMIT`: n is the nose-up share of 16384 of the up limit.
- The aircraft followed the write: `FBW_THS_ORDER` read -4.3998 (negative is nose up).
- `ELEVATOR TRIM POSITION` (degrees, nose up positive) equals the MCDU PERF page's THS (`FMGS_THS_PERF`). (Not so, measured later the same day: that value was the 4.4 typed on the PERF page, and the write had been made to match it. The cockpit shows 2.5 times `ELEVATOR TRIM POSITION`: the next section.)
- Not measured: a negative n (nose down, against the 2 degree `ELEVATOR TRIM DOWN LIMIT`), and a write without hydraulic pressure.
- Before this, plan 04 had left `AIRLINER_ELEVATORTRIM` out ("the pitch trim wheel: moved nothing measurable (2026-11-28)"); its record does not give that day's hydraulic state. The rudder trim ran only with hydraulic pressure (plan 04, 2026-11-29).

## Measured on 2026-12-01, later: the pitch trim against the cockpit's own read-out

A pilot's report from a flight on the branch: "couldn't set pitch trim and it seemed way high in the perf page, like 4.4". Two sittings the same day at the owner's word ("Feel free to turn on hydraulics and do what you need to do to measure"; in the evening "I'm back in the sim now. Test as needed"), MSFS 2024 1.9.24.0, the A330-300 (GE) on the ground, MSFSBA closed. Writes by calculator code, one at a time; each read on the lower ECAM's F/CTL page (PITCH TRIM, through the display reader's frames) and on the simulator's `ELEVATOR TRIM POSITION`.

**The cockpit shows 2.5 times the simulator's value.**

| F/CTL page | `ELEVATOR TRIM POSITION` |
| --- | --- |
| 14.0 UP (the up stop) | 5.6 |
| 12.8 UP | 5.127 |
| 11.0 UP | 4.39978 |
| 4.4 UP | 1.76025 |
| 4.0 UP (where the aircraft rested at the gate) | 1.600 |
| 2.9 UP (where the evening's flight had it) | 1.15818 |
| 0.0 UP | 0.00085 |
| 0.5 DN | -0.19995 |
| 2.0 DN (the down stop) | -0.787 |

So the "Stabilizer trim" row and the shared trim call-out, which spoke the simulator's value as it is, said "1.6 up" beside a cockpit showing 4.0 UP and an MCDU asking for 4.4; and 4.4 is not high for this aircraft, which rests at 4.0 UP (on 2026-11-20 its tablet gave 4.3 UP for a centre of gravity of 26.3 %).

**The aircraft's own input, the evening, both engines running** (`n (>B:AIRLINER_ELEVATORTRIM_Set)`, each read at once):

| n | F/CTL page | `ELEVATOR TRIM POSITION` |
| --- | --- | --- |
| 5149 (what the field wrote for a typed 4.4) | 11.0 UP | 4.39978 |
| 2060 | 4.4 UP | 1.76025 |
| -234 | 0.5 DN | -0.19995 |
| -4000 | 2.0 DN | -0.787 |
| 0 | no move (2.0 DN stayed) | -0.787 |
| 1 | 0.0 UP | 0.00085 |
| 16383 | 14.0 UP | 5.6 |
| 1355 (to put it back) | 2.9 UP | 1.15784 |

So n is the share of 16384 of 35 of the cockpit's degrees (14 of the simulator's), nose down on the same scale; the aircraft stops at 2.0 DN and 14.0 UP; exactly 0 is ignored and 1 gives 0.0. The field as first landed took the simulator's degrees for the cockpit's: a typed 4.4 set 11.0 UP and was confirmed as "Pitch trim set to up 4.4".

**The simulator's own trim axis, the afternoon, at the gate on external power** (`n (>K:AXIS_ELEV_TRIM_SET)`, the blue and yellow electric pumps on): the same scale and stops (234: 0.5 UP, -234: 0.5 DN, 1: 0.0, 1872: 4.0 UP, 2059: 4.4 UP, 6000: 12.8 UP, 6553 and 9000: 14.0 UP, -936 and -4000: 2.0 DN, exactly 0: nothing). `ELEVATOR_TRIM_SET` did the same. Five, ten and thirty `ELEV_TRIM_UP` in a row moved nothing, with the pumps and without.

**Hydraulic pressure** (the axis, one electric pump at a time, each on for 8 s before the set, the F/CTL page read about every 0.2 s): the yellow pump alone, and the blue pump alone: the new trim on the page at the first look, 1.0 s after the set. The green pump alone: 4.0 UP stayed. No pump (20 s after the last one went off): 4.0 UP stayed, and a set made then was not kept for later. `ELEVATOR TRIM POSITION` itself was at the new value at the first read after a set (the yellow pump on: 1.76025 at once; no pump: three reads of 1.59961). NOT measured: the aircraft's own input without hydraulic pressure (the evening's flight had its engines running); in flight (the aircraft trims itself there).

What the app does with it (2026-12-01, `A330PitchTrim`, `IniA330Definition.SetPitchTrim`): the field takes the cockpit's degrees, down 2.0 to up 14.0, and writes n = degrees / 35 × 16384 (1 for 0); the read-back, the "Stabilizer trim" row and the trim call-out say the simulator's value times 2.5; a trim that did not move from where it was before the write is said with "On the ground the stabilizer needs blue or yellow hydraulic pressure." (judged against the call-out's reading before the write, since a read after it already shows the new value).

Put back each time: the trim where it was (4.0 UP at the gate; 2.9 UP in the evening, read back as 1.15784 against 1.15818 before), the electric pumps off and their guards closed, the lower ECAM on its own page.

## Measured on 2026-12-01, in flight (the owner's go-ahead: "Reads plus standby baro")

MSFS 2024 1.9.24.0, A330-200 (RR), in cruise at 40,000 ft indicated, both engines running, the owner flying with MSFSBA open. Reads: every L:var with its value through FSUIPC's WASM client (5,740 variables a snapshot; it only reads), and stock values through SimConnect. Writes: the calculator path, one at a time, each read back.

**Trim (reads only).** `ELEVATOR TRIM POSITION` 2.590 degrees; `FBW_THS_ORDER` and `FBW_ELEV_TRIM_OUTPUT` -2.5818 (negative is nose up, as on the ground); `ELEVATOR TRIM PCT` 0.18499, which is the position over the 14 degree up limit; `ELEVATOR TRIM UP LIMIT` 14.0, `ELEVATOR TRIM DOWN LIMIT` 2.0; `FMGS_THS_PERF` 4.4 (the take-off THS still on the PERF page). The trim stayed nose up, so the nose-down scale is still unmeasured, and nothing was written to the trim in flight.

**The clock (reads only).** The aircraft's clock variables by name: `INI_CHRONO_RUNNING`, `INI_CHRONO_STARTED`, `INI_CHR_START_COMMAND`, `INI_CHR_RESET_COMMAND`, `INI_ET_RUNNING`, `INI_ET_STARTED`, `INI_CLOCK_RUN_STATE` (1), `INI_CLOCK_GPS_STATE` (2), `INI_CLOCK_DATE_BUTTON`, `INI_CLOCK_FAILURE`, and the ND chronos' `INI_CPT_CHRONO`, `INI_FO_CHRONO`, `INI_ND_CHRONO_RUNNING_CPT` and `_FO`. None is named as a time, and with the chrono and the elapsed time stopped all read 0. Which of them counts (or holds a start time) needs a snapshot with them running: Task 7's next step.

**The clock, running (reads only, about 16:00).** The owner pressed Chronometer and picked Clock Run: Run in BA's Clocks panel, then three snapshots 5.6 s apart:

- `INI_CLOCK_RUN_STATE` went 1 to 0 and the aircraft's `INI_ET_RUNNING` and `INI_ET_STARTED` 0 to 1. So Clock Run's 0 is Run and its 1 Stop, by a variable the selector does not write itself: both proven. Reset (2) was not picked.
- No variable counts with the elapsed time: across the three snapshots nothing that was steady before changed, and no name with CLOCK, CHR, ET, ELAPSED or UTC holds a time. `INI_ET_STARTED` is a flag (1), not a start time. The aircraft publishes whether the clock's timers run, never their values, so BA has no clock time to show (the Fenix publishes its own, `N_MIP_CLOCK_CHRONO` and `N_MIP_CLOCK_ELAPSED`).
- The clock's chronometer did not show as running: `INI_CHRONO_RUNNING` and `INI_CHRONO_STARTED` read 0 in all three snapshots, after the owner's press of BA's Chronometer key (`A330_CLOCK_CHR`, pressed by `_Push` and `_Release`, never proven: the sweep skips a key with no state). Either the press does nothing, as the radio keys' `_Push` did before plan 04 gave them one set of their event, or these two variables are not the clock's chronometer. Not settled: it needs a write (the key's one set, or the aircraft's `INI_CHR_START_COMMAND`), which the owner had not approved.

**The clock's Chronometer and Reset keys (writes, at the owner's word "Yes, test it", about 16:07; left as found).** Read from snapshots after each write:

| Step | Write | `INI_CHRONO_RUNNING`, `INI_CHRONO_STARTED` |
|---|---|---|
| start | none | 0, 0 |
| 1 | `(>B:AIRLINER_CLOCK_CHR_Push)`, then `_Release` | 0, 0 |
| 2 | `1 (>B:AIRLINER_CLOCK_CHR_Set)` | 1, 1 |
| 3 | the same set again | 0, 1 |
| 4 | `(>B:AIRLINER_CLOCK_RST_Push)`, then `_Release` | 0, 1 |
| 5 | `1 (>B:AIRLINER_CLOCK_RST_Set)` | 0, 0 |

- Both keys ignore `_Push` and `_Release`, the press BA sent, which is why the owner's press started nothing. One set of the key's event presses it: the first set of Chronometer starts the chronometer, the second stops it (started stays 1: the time is held), and one set of Reset resets it.
- The elapsed time (`INI_ET_RUNNING` 1) was not touched by any of it.
- Left as found: the chronometer stopped and reset (0, 0).
- Not tried: Reset while the chronometer runs, and the aircraft's `INI_CHR_START_COMMAND` and `INI_CHR_RESET_COMMAND` flags (not needed: the keys' own events work).
- So both keys carry `press` 1; Chronometer reads back the new read-out "Chronometer State" (`INI_CHRONO_RUNNING`: Stopped, Running; unproven, since the clock's own display was not seen), and Reset says "pressed".

**Twelve keys never proven (writes, at the owner's word "Yes, the harmless ones", 16:19 to 16:26; left as found).** Of the 72 push keys with no state (Task 7b), plan 04's 2026-11-29 survey had already measured the ISIS brightness keys, the rain repellents and the first officer's and third panel's PA keys (they work by `_Push` and `_Release`), and the printer's keys, the tiller disconnects, the temperature preselect and the first officer's ATC message key (nothing moves either way). The twelve left among the harmless ones, each read from a snapshot of every L:var before and after:

| Key | `_Push` and `_Release` | One set of 1 | Verdict |
|---|---|---|---|
| ISIS LS | nothing, held and after release | `INI_ISIS_LS_ACTIVE` 0 to 1; a second set back | dead as built; a toggle |
| ISIS Bugs | nothing, held and quick | `INI_ISIS_PAGE` 0 to 1; a second set back | dead as built; a toggle |
| Captain PFD/ND | nothing | `INI_CPT_PFD_ND_TFR` 0 to 1; a second set back | dead as built; a toggle |
| First officer PFD/ND | nothing | `INI_FO_PFD_ND_TFR` 0 to 1; a second set back | dead as built; a toggle |
| ECAM STS | the page logic answered (`INI_ECAM_PREVIOUS_PAGE` 1 to 14, status normal) | not tried | works as built |
| ECAM RCL | `PUSH_ECAM_RCL` 1 while held | not tried | works as built |
| DFDR event | `DFDR_EVENT_BUTTON` 1 while held | not tried | works as built |
| Captain PA | `INI_PA_CPT` 1 while held | not tried | works as built |
| ECAM CLR | nothing (`PUSH_ECAM_CLR` stayed 0 while held) | nothing | not judged: nothing was there to clear |
| ECAM CLR (the second key) | nothing while held | not tried | not judged, as the first |
| Captain ATC message | nothing | nothing | not judged: no message was pending |
| ISIS Reset | nothing | `INI_ISIS_RST_COMMAND` 0 to 1, and it stayed | not fixed: see below |

- ISIS Reset: after the set, the command flag stayed 1 for a minute in level cruise. A set of 0, the key's `_Release` and a second set of 1 did not clear it, so the aircraft was not consuming it. It was put back by writing the flag to 0. What the key needs (a hold, the ground, an alignment state) is not known; its press is left as it is.
- Put back: every toggle by its second set; the held keys released; the events set for a test set back to 0. The last snapshot differs from the first only in the ECAM's own `INI_ECAM_PREVIOUS_PAGE` (14, from the STS press) and in the owner's sidestick noise. The captain's transmit channel stayed VHF 1 throughout.
- So the four dead keys become Off / On rows that read their own state and are pressed by one set (the radio panels' toggle keys' kind). Left for the ground or never, untested: the other keys Task 7b lists.

**The standby baro knob (writes, all put back).** Plan 04's "moved nothing measurable" compared L:var snapshots; the standby altimeter's setting is the stock `KOHLSMAN SETTING MB:3`, which no L:var snapshot holds. Read there, in order:

| Step | Write | Setting after, hPa |
|---|---|---|
| start | none | 1020.996 |
| 1 | `(>B:AIRLINER_ISIS_BARO_OUTER_Inc)` | 1020.684 |
| 2 | the same `_Inc` again | 1020.371 |
| 3 | `(>B:AIRLINER_ISIS_BARO_OUTER_Dec)` | 1020.059 |
| 4 | `1 (>L:INI_ISIS_BARO_PLUS_COMMAND)` | 1020.371 |
| 5 | the `_Dec` again | 1020.059 |
| 6 | `1 (>L:INI_ISIS_BARO_MINUS_COMMAND)` | 1019.746 |
| 7 to 10 | the plus command, four times | 1020.059, 1020.371, 1020.684, 1020.996 |

- A step is 0.3125 hPa (about 0.01 inHg). The knob's own `_Inc` and `_Dec` both LOWER the setting, twice each; the aircraft's plus command raises it and its minus command lowers it, one step a pulse, and the flag is consumed.
- Only the standby altimeter moved: `KOHLSMAN SETTING MB:1` and `:2` stayed at 1020.996 throughout, and `INDICATED ALTITUDE:3` followed the setting (39,999.6 ft at the start, 39,982.6 ft two steps down, 39,999.6 ft at the end).
- The setting did not drift between writes (read twice with no write between: the same).
- The input event's own value read 0 before and after (a calculator read, which is not trusted here).
- No L:var that names the standby baro changed in the snapshots around step 1 (the command flags read 0 again by then).
- Put back: exactly, 1020.99609375 hPa at the start and at the end.
- So Standby Instrument offers the two steps on the aircraft's commands (`A330_ISIS_BARO_INC`, `A330_ISIS_BARO_DEC`) and the setting as a read-out (`A330_ISIS_BARO`); the knob's event stays left out, with this reason. A typed standby setting already exists: the altimeter window (Ctrl+B) sets all three altimeters by value.

**Seen in passing, for the owner and plan 05.** All three altimeters were on QNH 1021 in cruise (`XMLVAR_Baro1_Mode`, `_2` and `_3` all 0, which plan 05 measured as QNH; pressure altitude 39,789 ft against 40,000 ft indicated): the aircraft was level at 40,000 ft on QNH, about 210 ft below flight level 400. Whether Standard was never pressed or a press did not take is not known.

## The audit (2026-12-01, no sim)

Each Fenix A320 panel (`FenixA320Definition.BuildPanelControls`, `AddVariantPanelControls`), its controls against the A330's: the generated map (`Resources/a330_control_map.json`), the definition's own rows (`IniA330Definition.Panels.cs`, `OwnPlacedControls`; the FCU panel, `IniA330Definition.Fcu.cs`) and the aircraft's catalogue (`tools/a330-gen/data/input_events.tsv`, 649 events), which says what the A330 has. "Not on the A330" means its catalogue has no such event; the A330 is another type, so that is by design, not a gap.

### Overhead

- **Electrical:** on the A330 (batteries, generators, external power, bus tie, AC ESS feed, IDGs, galley, commercial, emergency generator test and MAN ON with their guards); the APU master and start in the A330's APU panel. Not on the A330: the Fenix's Emergency Gen 1 Line.
- **ADIRS:** the IR mode selectors, IR and ADR push-buttons on the A330. Not on the A330: the ADIRS keypad and the data and system display selectors.
- **Air Conditioning and Pressurization:** on the A330, split into Air Conditioning, Bleed Air, Pressurization and Ventilation. The Fenix's temperatures and landing elevation are its raw knob positions; the A330's are 0 to 100 knob positions with a hint; neither says degrees C or feet (the FlyByWire A32NX does). Not on the A330: Blower (the A330 has Ground Cool and Extract).
- **Fire:** on the A330 (fire handles, agents, the APU's; one engine fire test key for both engines).
- **Hydraulic, Fuel, Anti-Ice, Signs, Exterior Lights, Interior Lights, Flight Control Computers, Oxygen, Evacuation, Calls, Wipers, Cargo Smoke, GPWS, Engine, Maintenance:** on the A330, with its own systems' controls. Not on the A330: the Fenix's separate left, right and both landing lights (the A330 has one landing light switch), GPWS Landing Flap 3, CVR Erase and Test, Oxygen High Altitude Landing.
- **Voice Recorder:** the A330's Recorders panel (Ground CTL, DFDR Event).
- **Cockpit Door:** the A330 has the lock switch and the two video keys. **Gap:** the Fenix says the door's state, Closed or Open; the A330's panel does not, though `INI_COCKPIT_DOOR_OPEN` follows the door (plan 04, measured 2026-11-29). Task 3.

### Pedestal

- **Engines:** the masters on the A330 (Engine Masters). The engine mode selector is on the A330 in Overhead, Engine Start: an owner question (Task 5 Step 3).
- **Weather Radar:** on the A330. Not on the A330: GCS and Multiscan.
- **ECAM:** on the A330 (every page key, T.O. CONFIG, ALL, STS, CLR, RCL, EMER CANC); the brightness knobs in Display Brightness.
- **Flight Controls:** on the A330: the rudder trim (left, right, reset, read-out), the AP and A/THR disconnects, and in their own panels the flaps, speedbrake and parking brake. **Gap:** pitch trim, no control at all (Task 2; nose down, Task 4). **Plan 04's ruling:** the thrust levers are left out (Task 5 Step 1).
- **ATC TCAS:** on the A330 (both mode selectors, ATC system, altitude reporting, traffic, IDENT, the typed squawk). Its keypad and CLR are left out: the typed squawk replaces them.
- **Radio Management Panel, Audio Control Panel:** on the A330 (three radio panels, three audio panels, typed COM 1 and 2 frequencies; COM 3 is the data radio and takes no stock tuning). Not on the A330: ACP RESET and VOICE.

### Main Instrument Panel

- **Auto Brakes:** on the A330, one Autobrake row (Off, LO, MED, MAX) as the A32NX has it, in Brakes with the brake fan and anti-skid.
- **Landing Gear:** on the A330 (gear lever, gravity extension).
- **Console Floor Lights:** the A330's Captain and First Officer Console Light, in Interior Lights.
- **ISIS:** on the A330 (Standby Instrument: bugs, LS, plus, minus, reset, baro STD, brightness). **Gap, closed 2026-12-01:** the Fenix's ISIS baro steps; the A330's standby baro knob was left out as moving nothing (2026-11-28), and is offered since the in-flight measurement above (Task 6).
- **GPWS/Terrain:** Terrain on ND is on the A330 in each EFIS panel. Not on the A330: the GPWS G/S visual alert keys.
- **Warnings/Messages, Autoland:** on the A330 (Warnings: master warning and caution, ATC message, chrono, autoland).
- **Main Instrument Lights, Audio:** on the A330 (Interior Lights, Display Brightness; the loudspeakers in the audio panels). Not on the A330: the chart lights.
- **Switching:** on the A330 (Instrument Switching: ATT HDG, AIR DATA, the DMC selectors, ECAM/ND XFR; PFD/ND XFR in each EFIS panel).
- **Clock (a Fenix variant panel):** the keys on the A330 (Clocks). **Not on the A330 (measured 2026-12-01):** the Fenix shows the chrono and elapsed time; the A330 publishes no clock time, only whether its timers run (Task 7). **Gap, closed 2026-12-01:** the clock's Chronometer and Reset keys did nothing when pressed from BA; both now take the one set that works, and Chronometer says Running or Stopped (Task 7a).

### Glareshield

- **EFIS Left, EFIS Right:** on the A330 (ND mode and range, NAV 1 and 2, the ND option keys, FD, LS, baro unit). For plan 05: the baro STD and QNH presses and the setting are in the altimeter window only.
- **FCU:** on the A330 as the FCU panel and the value windows (typed values, not knob steps; plan 05). Not on the A330: EXPED.

### Cockpit (Fenix section)

- **Cockpit Door (the door itself), Captain Seat, First Officer Seat, Windows and Shades, Cockpit Other:** **Plan 04's ruling:** the A330's seat armrests, blinds, windows, visors, trays and the mask stowage doors are left out as furniture (Task 5 Step 2).
- **Standby Instruments:** the Fenix's standby compass and attitude cage; the A330 has its Standby Compass Light only.

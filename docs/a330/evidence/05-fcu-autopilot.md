# Plan 05 evidence: the FCU, the autopilot and the altimeter

What it is: the facts behind plan 05's FCU words, measured in MSFS 2024 with the A330; dates per entry.

Where the facts come from: the measurements of 2026-11-19 and 2026-11-20 are those the plan and `docs/ini-a330.md`
already recorded; the simulator's version was not recorded with them. Nothing was measured in the simulator while
plan 05's code was written (2026-12-01): each section says what is still to measure. What another aircraft says is
read from its code in this repository, not heard in the simulator.

## Managed and selected: the sentences

The A330's FCU follows the Fenix A320 (owner, 2026-11-21): the same name and the same words for the same event. The
FlyByWire A32NX's words are listed for comparison. The A330 has no managed vertical speed, so the V/S window has no row.

| Window | A330 | Fenix A320 | FlyByWire A32NX |
| --- | --- | --- | --- |
| Speed | FCU SPEED Mode: Managed / Selected | FCU SPEED Mode: Managed / Selected | Managed speed / Selected speed |
| Heading | FCU HEADING Mode: Managed / Selected | FCU HEADING Mode: Managed / Selected | Managed heading mode / Select heading mode |
| Altitude | FCU ALTITUDE MODE: Managed / Selected | FCU ALTITUDE MODE: Managed / Selected | Managed altitude / Selected Altitude |

The A330's windows and panel rows say the state in one phrase: "Heading 270, selected", "Altitude 5000 feet, managed",
"Speed managed" (dashes with the dot lit), "V/S dashes".

How the variables are read (one place to correct, `A330FcuState.IsManaged` and `IsDashed`): `INI_FCU_SPD_DOT`,
`INI_FCU_HDG_DOT` and `INI_FCU_ALT_DOT` at 1 mean the managed dot is lit; `INI_FCU_SPD_DASHED`, `INI_FCU_HDG_DASHED`
and `INI_FCU_VS_DASHED` at 1 mean the window shows dashes. Measured 2026-11-20 at the gate: flight director off, all
0 (values shown); captain's flight director on with a flight plan and V2, speed and heading dashed 1 and dot 1,
altitude dot 0, V/S dashed 1.

## Still to measure (Task 2 Step 1)

Not measured yet: what each variable reads after a knob press in the air. With the owner's go-ahead, in flight with
autopilot and autothrust engaged:

- Push and pull each knob (speed, heading, altitude, V/S), and note for each window whether the value is shown or
  dashed and whether the managed dot is lit, beside what `INI_FCU_*_DOT` and `INI_FCU_*_DASHED` read before and after.
- Confirm that a speed push sets `INI_FCU_SPD_DOT` to 1 and a pull sets it to 0, and the same for heading and altitude.
- Confirm the dashes read 1 only while the window shows dashes (for example the speed window in managed speed).
- Snapshot the other `INI_*` variables whose names contain FCU, MANAGED, DASH or DOT before and after, and record what
  moved.
- Managed speed has two sources today: `INI_SPEED_MANAGED` (read by `SpeedManaged()`: the speed window's hint, and
  another plan's read-outs) and `INI_FCU_SPD_DOT` (read by the panel row, the autopilot window and the call-out). Note
  whether the two agree after a speed push and a pull; if they do not, the one that follows the FCU's dot is right.
- When the aircraft is powered up, note whether the FCU's dial variables jump (`INI_HEADING_DIAL`,
  `INI_ALTITUDE_DIAL`, `INI_VVI_DIAL`): a jump there would be called out as a knob turn.
- With the FCU panel open in the app, press a knob so that only a dot or the dashes change: the row follows at the
  list's next refresh, not at once (it did the same before this plan; the row repaints when its own value arrives).

If a reading differs from the table above, correct `A330FcuState.IsManaged` or `IsDashed` and this file.

## Autopilot and autothrust: the sentences

The A330's autopilot and autothrust announcements take the Fenix A320's name and words for the same event (the FCU
follows the Fenix, owner, 2026-11-21). The keys stay as they were (`A330_AP1_ON`, `A330_AP2_ON`, `A330_ATHR_ON`). A
disconnect is said as the Fenix says it: the same variable's "Off". The sentence is the generic announcement form,
"name: words". The FlyByWire A32NX's column is what its definition registers (`A32NX_AUTOPILOT_1_ACTIVE`,
`A32NX_AUTOPILOT_2_ACTIVE`, `A32NX_AUTOTHRUST_STATUS`), name and words as the code spells them.

| Event | A330 | Fenix A320 | FlyByWire A32NX |
| --- | --- | --- | --- |
| Autopilot 1 on | FCU AUTOPILOT 1: Activated | FCU AUTOPILOT 1: Activated | name "Autopilot 1", words "Autopilot 1 on" |
| Autopilot 1 off | FCU AUTOPILOT 1: Off | FCU AUTOPILOT 1: Off | name "Autopilot 1", words "Autopilot 1 off" |
| Autopilot 2 on | FCU AUTOPILOT 2: Activated | FCU AUTOPILOT 2: Activated | name "Autopilot 2", words "Autopilot 2 on" |
| Autopilot 2 off | FCU AUTOPILOT 2: Off | FCU AUTOPILOT 2: Off | name "Autopilot 2", words "Autopilot 2 off" |
| Autothrust on | FCU ATHR: Activated | FCU ATHR: Activated | name "Autothrust", words "Active" (0 Disengaged, 1 Armed, 2 Active) |
| Autothrust off | FCU ATHR: Off | FCU ATHR: Off | name "Autothrust", words "Disengaged" |

Before this change the A330 said "Autopilot 1: Engaged", "Autopilot 2: Engaged", "Autothrust: Engaged", and "Off" for
each when it went dark. The Ctrl+P window's row words ("engaged", "off") are the window's own and did not change.

## A knob turned on hardware: the sentences

For the owner to rule on. The A330 says its own value words, the same words its value windows' read-back and its
panel rows use (`A330FcuEntry.Say`), once the knob has stopped turning. The FlyByWire A32NX's column is what
`FcuValuePhrases` builds for the same value; the A330's speed, Mach and altitude sentences equal it (a test pins
them). The Fenix A320 has no knob call-out of its own: its FCU value variables (`N_FCU_HEADING`, `N_FCU_SPEED`,
`N_FCU_ALTITUDE`, `N_FCU_VS`) are plain announced variables, said in the generic "name: value" form. Its own code
comment gives the altitude's sentence as "FCU ALTITUDE: 7000", and its V/S is signed and whole (`SpokenNumberFormat`
"+0;-0;0"). How its other numbers are said (whole or with a decimal; a Mach) was not checked in the simulator, so the
Fenix column below gives the form, not a sentence that was heard.

| Knob | A330 | FlyByWire A32NX | Fenix A320 (the form) |
| --- | --- | --- | --- |
| Heading | Heading 270 | Heading 270 degrees | FCU HEADING: 270 |
| Track | Track 270 | Heading 270 degrees (one source for both modes) | FCU HEADING: 270 |
| Speed | Speed 250 knots | Speed 250 knots | FCU SPEED: 250 |
| Mach | Mach 0.82 | Mach 0.82 | FCU SPEED: the Mach number |
| Altitude | Altitude 5000 feet | Altitude 5000 feet | FCU ALTITUDE: 5000 |
| Vertical speed | Vertical speed -700 feet per minute | Vertical speed -700 feet per minute | FCU VERTICAL SPEED: -700 |
| Flight path angle | Flight path angle -2.5 degrees | FPA -2.5 degrees | no flight path angle variable |

When it is said: a window's value is said once it has read the same for two whole samples in a row (the app samples
the aircraft once a second), so a knob turned one click a second is said once, at the end, with the final value. That
is about two to four seconds after the last click. A window showing dashes says nothing. A value BA itself wrote (a
value window's set, a speed or heading push or pull, the HDG-V/S / TRK-FPA key) is not said again: those have their
own read-back or call-out. A V/S push or pull and the SPD/MACH key are said by the knob call-out, since nothing else
says the value. Each knob has a Ctrl+M row: speed, heading (covering track), altitude, and vertical speed (covering
the flight path angle).

## The altimeter: Standard and the QNH read-back

### What was measured

- 2026-11-19, on the ground, powered, the captain's knob: the input event `AIRLINER_CPT_BARO_SET_PULL` pressed by value
  (set 1, then 0) turned `XMLVAR_Baro1_Mode` from 0 to 3 (Standard); `AIRLINER_CPT_BARO_SET_PUSH` the same way turned it
  from 3 to 0 (QNH).
- 2026-11-19: the same event's own `_Push`/`_Release` action did nothing.
- 2026-11-20, the first officer's knob: `AIRLINER_FO_BARO_SET_PULL` and `_PUSH` pressed by value turned
  `XMLVAR_Baro2_Mode` to 3 and to 0.
- The third altimeter has `XMLVAR_Baro3_Mode`.
- The `INI_CPT_ALTIMETER_*_COMMAND` and `INI_FO_ALTIMETER_*_COMMAND` L:var presses were never measured.

### Which presses were kept

The Standard button presses each knob once, by value, towards one target: the captain's mode at the start decides it
(Standard now: both pushed for QNH; otherwise both pulled for Standard). Kept: `AIRLINER_CPT_BARO_SET_PULL` / `_PUSH`
and `AIRLINER_FO_BARO_SET_PULL` / `_PUSH`, each by value, the only presses measured to work.

Deleted: the event's own `_Push`/`_Release` action (measured to do nothing) and the `INI_*_ALTIMETER_STD_COMMAND` and
`INI_*_ALTIMETER_PULL_COMMAND` L:var pulses (never measured). Both were fallbacks tried one after another until the mode
changed; a press that was never shown to work is not sent.

After the presses, both sides' modes are read back (`XMLVAR_Baro1_Mode`, `XMLVAR_Baro2_Mode`; 2 or more is Standard)
and a side that did not change, or did not report, is named:

| Read back | Said |
| --- | --- |
| Both followed, to Standard | Altimeter standard |
| Both followed, to QNH | Altimeter 1013 hectopascals, 29.92 inches |
| The first officer's did not change | Altimeter standard. First officer's altimeter did not change. |
| The captain's did not change (to QNH) | Altimeter 1020 hectopascals, 30.12 inches. Captain's altimeter did not change. (the first officer's own setting) |
| Neither changed | Altimeter did not change. Altimeter 1013 hectopascals, 29.92 inches |
| The first officer's did not report | Altimeter standard. First officer's altimeter did not report back. |
| Neither reported | Altimeter did not report back |

### The typed QNH: all three read back

The altimeter window (Ctrl+B) writes a typed QNH to altimeters 1, 2 and 3 (`KOHLSMAN_SET` by index), then reads back
`KOHLSMAN SETTING MB:1`, `:2` and `:3`. The captain's sentence comes first, with its own cases; the first officer's
and the standby's are named only when one differs from what was typed by more than 0.6 hectopascals or did not report.
Every number is said in the invariant culture.

| Read back | Said |
| --- | --- |
| All three as typed | Altimeter 1013 hectopascals, 29.91 inches |
| The standby differs | Altimeter 1013 hectopascals, 29.91 inches. Standby altimeter shows 1012 hectopascals, 29.88 inches. |
| The first officer's did not report | Altimeter 1013 hectopascals, 29.91 inches. First officer's altimeter did not report back. |
| The captain's differs | Altimeter shows 1012 hectopascals, not 1013 |
| The captain's in Standard | Altimeter 1013 hectopascals, 29.91 inches set behind standard. Standard is still selected. |
| The captain's did not report | Altimeter sent, it did not report back |

### Still to measure

- Standard in a climb, on both knobs, passing the transition altitude (plan 11 flies it).
- That each deleted fallback is no longer needed: the by-value presses alone set Standard and QNH on both sides in
  flight, so nothing else has to be sent.
- That altimeter index 2 is the first officer's and index 3 the standby's on this aircraft: set a QNH, then compare
  `KOHLSMAN SETTING MB:2` with the first officer's PFD and `KOHLSMAN SETTING MB:3` with the standby instrument. The
  write already assumes it; it is not measured.

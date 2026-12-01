# Plan 05 evidence: the FCU, the autopilot and the altimeter

What it is: the facts behind plan 05's FCU words, measured in MSFS 2024 with the A330; dates per entry.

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

If a reading differs from the table above, correct `A330FcuState.IsManaged` or `IsDashed` and this file.

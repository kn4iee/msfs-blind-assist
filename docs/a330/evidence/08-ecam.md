# Plan 08 evidence: the E/WD and the lower ECAM

Measured on 2026-12-11 in MSFS 2024 (`FlightSimulator2024.exe` 1.9.36.0) with the A330-200 (Rolls-Royce engines),
units LBS, and the display reader 1.0.4 (protocol 1), with the reader program's `capture` command and a snapshot of
the aircraft's variables taken with each capture. On the ground first (external power, APU running, engines off), then
the engines were started and the aircraft taxied and took off; from the moment someone else was flying, nothing more
was written to the simulator and the captures were passive (each display captured every 10 s, kept when its message
lines or its page changed). The coloured captures of 2026-11-20 (A330-200, GE engines, plan 02's) are the colour
evidence: the reader of 2026-12-11 gives the two ECAM displays no colour (spec M14).

Controls written on 2026-12-11, each put back: every lower ECAM page key once (the page left on APU, as found); fuel
pump ENG 1 L 1 off for 6 s with the engines running (no caution followed: `INI_MASTER_CAUTION_ACTIVE` stayed 0); the
APU fire test held for about 4 s.

Not measured (no write once the aircraft was being flown): the E/WD after T.O CONFIG, with the STATUS reminder, and
with a caution on the RR aircraft; DOOR/OXY with a door open; STATUS with an inoperative system; every page with the
GE engines running.

## The E/WD (Task 1)

The display is 780 x 780. Fixtures: `p08_ewd_*.json` (RR: `ground`, `idle`, `takeoff_memo`, `apu_fire`, no colour; GE:
`caution`, `memos`, `batteries` (incomplete), with colour).

| Area | Where | Evidence |
| --- | --- | --- |
| Upper part (engine block, thrust limit, flaps, FOB) | baseline below 530 | the lowest upper text at 505 (`1+F`) |
| Message areas | baseline 530 and below | the first message line at 557 in every capture |
| Left area | x below 400 | every left line starts at x 22 |
| Right area | x 400 and over | every right line starts at x 528 |
| Line pitch | left 30.5 (557, 588, 618, 648, 679, 709, 740), right 28 (563, 591, 618) | all captures |
| Fonts | `A330_ecam_font` size 26.4 for message lines and most values, 28.4 thrust limit and FOB, 24.3 N1, 22.3 units | all captures |

A title and its fault are two texts starting at the same x on one baseline, the fault's text led by spaces
(`FUEL` + `     ZFW ZFCG DISAGREE`, drawing order 48 then 50). Action lines are their own texts, most with a run of dots
(`FMGC VALUES.........CONFIRM`, `APU FIRE P/B...........PUSH`) or led by a space or a dash (` -EXTRACT..............OVRD`,
`-FCMC 2........RESET`); one cyan action line had neither (`ATC COM VOICE ONLY`). The T.O memo draws `T.O` and its
first item on one baseline, the other items led by four spaces. The red warning (APU fire test) draws its title as one
text, `APU FIRE`, and its three action lines; the right area's PARK BRK left the display while it showed.

The master lamps: `INI_MASTER_WARNING_ACTIVE` read 1 while the APU fire test was held and 0 within a second of its
release; `INI_MASTER_CAUTION_ACTIVE` read 1 with the FCMC 2 FAULT caution (2026-11-28).

Colours (2026-11-20, GE): message lines amber (1.0, 0.55, 0.0) for a caution title and fault, cyan (0.4, 0.859, 1.0)
for an action line, green (0.376, 0.804, 0.388) for a memo; the FOB value green, its unit cyan; an engine field with no
value `XX` amber. No red was captured on this display.

The engine block draws no label as text (N1, EGT, EPR and the rest are graphics). The values are named by the label
table (`A330EwdLabels`), each entry proven by a variable that read the same (RR, 2026-12-11, engines at take-off
power on the ground):

| Name | Baseline | x | Drawn | Variable |
| --- | --- | --- | --- | --- |
| Thrust limit | 30, 60 | 600 and over | `FLX`, `1.528`; in the climb `CLB`, `1.466` | `INI_THRUST_FLEX_EPR` 1.5286 |
| Flex temperature | 91 | 600 and over | `49!C` | `INI_FLEX_TEMPERATURE` 49 |
| EPR | 147 | 180-320, 480-620 | `1.052`, `1.048` | `INI_ENGINE1_EPR` 1.0516, `INI_ENGINE2_EPR` 1.0476 |
| EGT | 261 | 180-320, 480-620 | `428`, `424` | `INI_ENG1_EGT` 428.7, `INI_ENG2_EGT` 424.1 |
| FF | 289 | 0-160, 620-780 | `3880`, `3640` | `INI_FUEL_FLOW1` 0.49, `INI_FUEL_FLOW2` 0.46 (kg/s; as lb/h 3889 and 3651, drawn in 20s) |
| N3 | 373 | 0-160, 620-780 | `66.7`, `65.9` | `INI_ENG1_N3` 66.66, `INI_ENG2_N3` 65.92 |
| N1 | 396 | 180-320, 480-620 | `28.8`, `26.9` | `INI_ENGINE1_N1` 28.77, `INI_ENGINE2_N1` 26.87 |
| Flaps | 505 | 420-620 | `1+F` | `FLAPS HANDLE INDEX` 1 |
| FOB | 493 | left of its unit | `141060` `LBS` | `FUEL TOTAL QUANTITY WEIGHT` 141065 lb |

The engine entries hold on the RR layout only, told by its fuel flow unit (`LBS/H` drawn twice at baseline 262, x 71
and 673; the GE layout draws `KG/H` once at x 363, baseline 396). With the engines off the RR fields draw `XX` at the
same places. Not established: the `XX` at baseline 112 (x 216 and 516) with the engines off, the flap letters `S` and
`F` (baseline 455), and every GE engine field: listed as drawn with their place. The ECAM font draws the degree sign
as `!` (`49!C`).

## The lower ECAM (Task 5)

Every page key drew its page within 3 s; the page variable `INI_ECAM_ACTIVE_PAGE` read ENG 1, HYD 2, EL/AC 3, EL/DC 4,
BLEED 5, COND 6, PRESS 7, FUEL 8, APU 9, F/CTL 10, DOOR/OXY 11, WHEEL 12, CRUISE 13 (shown by itself in the climb),
STATUS 14. C/B left the page as it was. STS with nothing to report drew `STATUS` and `NORMAL` (page 14). Titles drawn
(size 35, between baseline 40 and 50, WHEEL's at 115): ENGINE, BLEED, CAB PRESS, ELEC AC, ELEC DC, APU, DOOR/OXY,
WHEEL, F/CTL, FUEL, STATUS, CRUISE; HYD and COND draw none. Some values are drawn at size 34.5 or 35 too (APU N and
EGT, the CAB PRESS page's three big values), so a title is known by its words, never by its size alone.

Normal colours (2026-11-20, GE): values green, titles white, units cyan, a value with no data `XX` amber; the scale
numbers `0` and `350` on the ENG page white.

Every page ends with the same band, proven on three captures (ground, taxi, climb):

| Name | Baseline | x | Drawn | Variable |
| --- | --- | --- | --- | --- |
| TAT | 700 | below 250 | `+6`, `+7`, `+2` | `TOTAL AIR TEMPERATURE` 6.98, 7.x, 2.92 (drawn cut to the degree) |
| SAT | 731 | below 250 | `+6`, `-5` | `AMBIENT TEMPERATURE` 6.98, -5.19 |
| GW | 700 | 500-700, unit at 700 and over | `455220` `LBS` | `TOTAL WEIGHT` 455223 lb |
| UTC | 731 | hour 300-380, minute 390-460 | `12` `51`, `13` `07` | `ZULU TIME` 12:51:13, 13:07:02 |
| CG | 731 | 580 and over | `24.7`, `24.8` | `CG PERCENT` 24.67, 24.78 |

Page values proven by a variable that read the same:

| Page | Name | Baseline | x | Drawn | Variable |
| --- | --- | --- | --- | --- | --- |
| ENG (RR) | N2 | 56 | 150-300, 450-600 | `94.5`, `92.0` | `INI_ENGINE1_N2`, `INI_ENGINE2_N2` |
| ENG (RR) | Fuel used | 115 / 117 | 150-300, 450-600 (unit `LBS` at 133) | `610` `560`, `420` `380` | `INI_ENG1_FUEL_USED`, `INI_ENG2_FUEL_USED` (kg, drawn in lb) |
| ENG (RR) | Oil quantity | 228 | 150-300, 450-600 | `17.6`, `18.9` | `INI_ENG1_OIL_QUANTITY`, `INI_ENG2_OIL_QUANTITY` |
| ENG (RR) | Oil pressure | 312 | 150-300, 450-600 | `99`, `96` | `INI_ENG1_OIL_PRESSURE`, `INI_ENG2_OIL_PRESSURE` |
| ENG (RR) | Oil temperature | 364 | 150-300, 450-600 | `48` `45`, `46` `43` | `INI_ENGINE1_OIL_TEMPERATURE`, `INI_ENGINE2_OIL_TEMPERATURE` |
| ENG (RR) | N1 vibration | 434 | 150-300, 450-600 | `1.3`, `1.1` | `INI_ENG1_VIB_N1`, `INI_ENG2_VIB_N1` |
| ENG (RR) | N2 vibration | 472 | 150-300, 450-600 | `0.9`, `0.8` | `INI_ENG1_VIB_N2`, `INI_ENG2_VIB_N2` |
| ENG (RR) | N3 vibration | 510 | 150-300, 450-600 | `0.8`, `0.7` | `INI_ENG1_VIB_N3`, `INI_ENG2_VIB_N3` |
| APU | APU generator load | 179 | 100-250 | `34` | `INI_APU_GEN_LOAD_NEW` 33 |
| APU | APU generator voltage | 207 | 100-250 | `116` | `INI_APU_GEN_VOLTAGE` 115 |
| APU | APU generator frequency | 234 | 100-250 | `400` | `INI_APU_GEN_FREQ` 400 |
| APU | APU bleed pressure | 237 | 450-650 | `35` | `INI_APU_PSI` 35 |
| APU | APU N | 450 | 150-300 | `100` | `INI_APU_N1` 100 |
| APU | APU EGT | 607 | 150-300 | `450` | `INI_APU_EGT` 452.7 |
| EL/AC | APU generator load, voltage, frequency | 426, 455, 482 | 300-420 | `32`, `116`, `400` | as on the APU page |
| EL/AC | IDG temperature | 565 | below 150, 600 and over | `12`, `12` | `INI_IDG1_TEMPERATURE`, `INI_IDG2_TEMPERATURE` 12 |
| EL/DC | Battery 1 voltage | 248 | 100-250 | `28` | `INI_BATTERY1_CURR_VOLTAGE` 28 |
| EL/DC | Battery 2 voltage | 248 | 300-450 | `28` | `INI_BATTERY2_CURR_VOLTAGE` 28 |
| EL/DC | APU battery voltage | 248 | 500-650 | `27` | `INI_BATTERY3_CURR_VOLTAGE` 26.5 |
| EL/DC | TR 1 current | 581 | below 150 | `63` | `INI_TR1_AMPS` 62.55 |
| EL/DC | TR 2 current | 581 | 400-520 | `75` | `INI_TR2_AMPS` 74.55 |
| BLEED | Pack temperature | 217 | 100-250, 500-650 | `179`, `181` | `INI_PACK1_TEMPERATURE` 179.6, `INI_PACK2_TEMPERATURE` 181.8 |
| PRESS | Landing elevation | 48 | 480-600 (`AUTO` drawn beside it) | `1000` | `INI_LANDING_ELEVATION` |
| PRESS | Cabin altitude | 251 | 560-700 | `360` | `INI_CABIN_ALT` 360 |
| CRUISE | Oil quantity | 251 | 150-300, 450-600 | `17`, `18` | `INI_ENG1_OIL_QUANTITY` 17.55 (drawn cut) |
| CRUISE | N1 vibration | 312 | 150-300, 450-600 | `1.3`, `1.3` | `INI_ENG1_VIB_N1` 1.261, `INI_ENG2_VIB_N1` 1.262 |
| CRUISE | N2 vibration | 342 | 150-300, 450-600 | `0.9`, `0.9` | `INI_ENG1_VIB_N2` 0.877, `INI_ENG2_VIB_N2` 0.877 |
| CRUISE | Landing elevation | 441 | 560-700 (`AUTO` drawn beside it) | `1000` | `INI_LANDING_ELEVATION` 997 |
| CRUISE | Cabin differential pressure | 481 | 300-420 | `2.4` | `INI_DELTA_PSI` 2.409 |
| CRUISE | Cabin vertical speed | 533 | 540-660 | `240` | `INI_CABIN_VVI` 236.4 |
| CRUISE | Cabin altitude | 624 | 540-660 | `1180` | `INI_CABIN_ALT` 1180.3 |
| FUEL | FOB | 621 | 100-250 (unit `LBS` at 623) | `141240` | `FUEL TOTAL QUANTITY WEIGHT` 141246 lb |

Not established, listed as drawn with their place: the ENG page's `XX` at baseline 578 with the engines off and its
white scale numbers at 600; the BLEED page's other values; the PRESS page's cabin vertical speed and differential
pressure (both 0 on the ground: a zero proves nothing); the EL/DC page's other voltages and the current at x 253 (two
variables read 23); the WHEEL page's eight brake temperatures and eight tyre pressures and the nose pair (no variable
reads them: 15 rising to 20 °C while taxiing, 210 and 180); the digits 1 to 6 on the WHEEL and F/CTL pages; the
F/CTL, HYD, COND, DOOR/OXY and STATUS values; the CRUISE page's fuel used and zone temperatures; the FUEL page's tank
quantities; the ENG page on the GE layout (it draws no value at baseline 510, which tells it apart).

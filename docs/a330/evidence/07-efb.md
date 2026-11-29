# Plan 07 evidence: the A330 EFB

Measured by plan 07. Simulator: MSFS 2024, `FlightSimulator2024.exe` file version 1.9.24.0. Aircraft:
iniBuilds A330-200 (GE CF6-80E), at the gate, cold and dark (battery off), MSFSBA closed, tablet view
"VCockpit21 - iniEfbA330". Every page was changed through the shipping agent's own click
(`tools/a330-efb-test`, `capture.js`), never the desktop mouse.

## Measured on 2026-11-29

### The captures and what was changed for them

- Fixtures in `tools/a330-efb-test/fixtures/`, each the tablet root's HTML plus any notice on screen, with
  the sim variables the agent reads (`data-simvars`). At the start: chocks, engine covers and pitot covers
  all on (`A:COVER ON:0`, `:1`, `:2` = 1), `L:IS2024` = 1, on the ground, `L:INI_GPU_AVAIL` = 1.
- Changed and put back: door 1L opened (it reads "moving", then "open" about 10 s later) and closed again;
  the GPU removed (notice "GPU Removed") and reconnected (notice "GPU Available"); the weight unit set to
  Imperial - lbs for `payload-empty-lb` and back to Metric - kgs.
- While the flight was still starting (camera state 32), the whole instrument sat under a hidden `#panel`:
  the agent still listed the Dashboard's content but not the Pages list (its side bar is read only while
  shown). Once the cockpit was showing (camera state 30), the Pages list appeared.
- The tablet's notices are notie toasts appended to `<body>`, outside the tablet root: the capture keeps them.
- Every input under the Options page (`#options`), read with values masked: `simbrief_ident` (text, the
  SimBrief pilot ID, the page's only free-text field, empty today); radio groups `weight`, `irs`, `li`,
  `nws`, `atd`, `zfw`, `tred`; in `#throttlePanel` the radios `roa1`/`roa2` and twelve id-less number boxes
  (the throttle calibration's "Buffer L/R %", all 5). The page has no third-party section beyond the
  SimBrief box, so the capture redacts `simbrief_ident` by id, and every other typed field under
  `#options` unless it sits in `#throttlePanel`.
- The Panel State page's four states are `DIV#panelstate_0` (Cold & Dark), `_3` (On GPU), `_2` (On APU),
  `_1` (Ready for Takeoff), class `card panelstate`, each with an `onclick`; the caption is an `H3` inside.
  None was pressed.

### The yardstick: what each page shows, top to bottom

Read from each fixture's visible elements in page order, not from the agent's listing: text as drawn,
boxes with their value (or the placeholder they show when empty), buttons with their own caption, choices
with the selected one starred. A colour the page uses for state (a door, a piece of equipment, the side
bar's open page) is named where the page's own classes or variables give it. This is what Task 3 holds the
agent's listing against.

Every page carries the same frame: the iniBuilds logo; the LOCAL and ZULU clocks as four digits (1428,
1928); a battery picture (`charge-state`); the side bar of seven page buttons, each a picture and a
caption: Dashboard, OFP, Ground, Payload, Panel State, Take Off, Options, the open one marked by class
`active` (highlighted).

**Dashboard** (`dashboard`)
- Button "SimBrief" (the import).
- Heading "Flight Details", heading "// GE CF6-80E".
- "Flight Number" over "----"; "Alternate" over "----".
- "Departure" and "Arrival" captions, then three "----" boxes with an aircraft picture between departure
  and arrival.
- "----" with an "UPDATE" button (departure weather); "----" with an "UPDATE" button (arrival weather).
- Heading "METAR Search": a box (empty, shows "ICAO"), button "Search", a result "----".

**OFP, no plan** (`ofp-none`)
- Heading "OFP Not Downloaded"; button "Download From SimBrief".

**Ground** (`ground-doors-closed-gpu-on`; `ground-door1l-open`; `ground-gpu-off`; `ground-gpu-on-notice`)
- Heading "Door Control"; a door map picture; eleven door buttons: Door 1L, 1R, 2L, 2R, 3L, 3R, 4L, 4R,
  Front Cargo, Rear Cargo, Rear Bulk. An open door's button caption reads "Door Open" instead of its name
  (door 1L in `ground-door1l-open` and `ground-gpu-off`); its state is also its fill.
- Heading "Configs": buttons "Close All", "Loading Config".
- Heading "CABIN LIGHTS": a slider 0 to 1, at 0.
- Heading "Equipment": buttons "Toggle GPU", "Chocks", "Engine Covers", "Pitot Covers", "Toggle Jetway",
  "Toggle Catering", "Toggle Luggage". The captions never change; the state is only the button's colour,
  read by the page from `L:INI_GPU_AVAIL` and, in MSFS 2024, `A:COVER ON:0`, `:1`, `:2`. GPU connected
  in all but `ground-gpu-off`; chocks and both covers on in all four.
- Heading "Pushback": buttons "LEFT", "STOP", "RIGHT", "AFT".
- `ground-gpu-on-notice`: the notice "GPU Available" (the notice on removal reads "GPU Removed").

**Payload** (`payload-empty-kg`; `payload-empty-lb`, the same page with the unit set to pounds)
- Button "SimBrief" (the import). Heading "Payload"; button "Enter ZFW".
- "PAX", "Max 406"; a slider 0 to 406 at 0; a box 0.
- "Cargo", "Max 18397 kg" (lb: "Max 40558 lb"); a slider 0 to 100 at 0; a box 0; the unit "kg" (lb: "lb").
- "Fuel", "Max 109176 kg" (lb: "Max 240691 lb"); a slider 0 to 100 at 49.999 (lb: 50); a box 54587
  (lb: 120345); the unit.
- Button "Apply Load".
- Heading "Load Sheet": "Live Gross Weight" 170588 kg (376081 lb); "Dry Weight" 116000 kg (255736 lb);
  "Max Weight" 230000 kg (507063 lb).
- Heading "Planned Weight": "ZFW" 116000 kg (255735 lb); "Fuel Wgt" 54587 kg (120345 lb).
- Heading "CG": a CG picture; "27% - 4.0UP".

**Panel State** (`panel-state`)
- Four cards, each a caption only: "Cold & Dark", "On GPU", "On APU", "Ready for Takeoff". Each card is
  pressable (its `onclick`); nothing on the page says what a press does.

**Take Off, before a computation** (`takeoff-before`)
- Heading "Conditions" with a "SYNC" button in it.
- RWY: button "SELECT". TORA: box (empty, shows "----"), "M". HDG: box (shows "---"), "°".
  SURFACE: button "DRY". WIND: box (shows "---/--"). OAT: box (shows "--"), "°C". ALTIMETER: box
  (shows "----"), "hpa".
- Heading "Config": WEIGHT box (shows "---.-"), "T". FLAPS button "CONF 1+F". AIR COND button "ON".
  ANTI-ICE button "OFF". FORCE TOGA button "OFF". Button "CALCULATE >>".
- Heading "Performance", greyed boxes: FLEX ("--", "°C"), V1, VR, V2, MTOW [PERF], GWCG, THS (each "---").
  A message line "---". A runway picture marked V1, VR, V2.

**Options** (`options`)
- Heading "Settings".
- Heading "SimBrief Pilot ID": a box (empty, shows "SimBrief Pilot ID").
- Heading "Units": Metric - kgs (selected) or Imperial - lbs.
- Heading "IRS Align Time": Real (selected), Fast, Instant.
- Heading "Link Instruments": No (selected), CPT & FO, CPT/FO & ISIS.
- Heading "Rudder Controls Tiller": Yes (selected), No.
- Heading "Auto Tiller Disconnect": Yes (selected), No.
- Heading "Use ZFW Entry": Yes, No (selected); "Enter Zero Fuel Weight on payload page instead of PAX and
  Cargo values".
- Heading "Default Thr Red/Acc Alt": 1000AAL, 1500AAL (selected).
- Heading "Reset Brake Temp": button "Tap to Reset".
- Heading "Throttle Settings": button "Open Throttle Settings".

**Options, throttle settings open** (`options-throttle`)
- Heading "Throttle Calibration". Heading "Reverse On Axis": Yes (selected), No. Button "Reset
  Calibration". The warning "You are about to calibrate the throttle axis. ..." (one paragraph).
- Heading "Direct Set", heading "Buffer L/R %": six rows, each a button and two boxes (left and right
  buffer, all 5): "Set TOGA", "Set FLX/MCT", "Set CLB", "Set IDLE", "Set IDLE REV", "Set MAX REV".
- Button "Close".
- The throttle track: MAX REV, IDLE REV, IDLE, CLB, FLX/MCT, TOGA, and "50%" "50%" (the two levers).
- The Settings section stays in the page below the panel.

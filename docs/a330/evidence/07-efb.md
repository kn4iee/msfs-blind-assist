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

### Presses that change the aircraft wholesale (the owner's go-ahead, 2026-11-29)

- **A panel state loads on one press; the tablet asks nothing.** Cold & Dark pressed once (14:39, the
  aircraft already cold and dark): at once the notice "Panel State Set - Cold and Dark"; no question, no
  cancel. Read back after: GPU available, the three covers on, battery off, fuel 54,588 kg, door 1L closed,
  as before. BA has to ask before any panel state load (Task 5).
- **Apply Load empties the aircraft before a speed is chosen.** With 150 passengers typed (14:40): pressing
  "Apply Load" alone set the fuel to 500 kg and the total weight to 116,500 kg, and opened "Preparing
  Aircraft", "Select Loading Speed" with three buttons and no cancel (`payload-load-dialog`). "Load
  realistically" then put the fuel back at once and boarded: "Aircraft Loading", "0:00 FUEL", "9:03 PAYLOAD"
  counting down (`payload-boarding`). So BA's question goes before Apply Load itself (Task 5).
- Put back (14:41): passengers 0, Apply Load, Load instantly: fuel 54,587 kg, total 170,587 kg (start
  170,588). The CG then read "25.5% - 4.8UP" where it read "27% - 4.0UP" at the start; the page offers no way
  to set the CG, so it could not be put back.

### The SimBrief import (the owner's ID typed by the owner in BA's EFB window)

- The ID box then held the owner's ID (never read here). Both SimBrief buttons on the Dashboard and the OFP
  page, and the Payload page's own, read the ID the tablet saved (its DataStore, written by the box's
  `keyup`), not the box.
- Payload's handler, as written in the page: an empty saved ID shows the notice "SimBrief Pilot ID Not Set.
  Check Options Page." and stops; otherwise "SimBrief Weights Requested", then the fetch. The Dashboard's and
  the OFP page's handlers show an error notice the same way (their text is obfuscated in the page; not read
  live), otherwise "SimBrief Plan Requested".
- Timed every 50 ms on the OFP page's download (15:0x): "SimBrief Plan Requested" from 70 ms to about 600 ms,
  "Incorrect Aircraft Type in SimBrief Plan" from 295 ms to 3,588 ms. The owner's latest SimBrief plan was
  for another aircraft type, so the OFP stayed "OFP Not Downloaded" and the Dashboard showed nothing new.
- BA's window polls the agent every 600 ms (1,500 ms idle), so a notice this short can fall between two
  polls: the agent now holds each notice it sees for a few seconds (Task 3a).

### How each field takes a value (Task 4, Step 1)

Each set three ways through the agent, MSFSBA closed, and judged by what the page does with it (the
dependent value or the computation), never by the value showing in the box. Nothing was applied to the
aircraft; every value was put back.

| Field | Value with input and change | Value with keyup | Key events, a character, then Enter | Used by BA |
| --- | --- | --- | --- | --- |
| Payload passengers box (`paxText`) | shown, ignored | acts | acts | keyup (the agent's set) |
| Payload cargo box (`zfwText`) | shown, ignored | acts | acts | keyup |
| Payload fuel box (`fuelText`) | shown, ignored | acts | acts | keyup |
| Payload sliders (`pax`, `zfw`, `fuel`) | moves, ignored | not applicable | not applicable | none works (note 1) |
| Enter a ZFW box (`enterZFWText`) | acts (read on Set) | not tried | not tried | value |
| METAR search box (`wxsearchquery`) | acts (read on Search) | not tried | not tried | value |
| SimBrief pilot ID (`simbrief_ident`) | not tried | acts (saved on keyup) | not tried | keyup |
| Cabin lights slider (`paxLights`) | not tried | not applicable | not applicable | value with mousemove (note 2) |
| Take Off boxes (TORA, heading, wind, OAT, altimeter, weight) | with no runway: Calculate says "Missing Data For Calculation"; with a runway: acts (read on Calculate) | the same | not tried | value (note 3) |
| Options choices (the radio groups) | not applicable | not applicable | not applicable | a click on the radio (note 4) |
| Throttle buffer boxes (`#throttlePanel`) | acts (saved on change) | not tried | not tried | value with change (note 4) |

1. The three Payload sliders run their handler on `mousemove` only while their own "mouse down" flag is
   set; a value with input, change or mousemove changes nothing the page computes, and with a `mousedown`
   first the slider takes the (synthetic) pointer's position instead (it jumped to 0). The box beside each
   slider takes the same value, with its unit.
2. The cabin lights slider's `mousemove` handler writes the aircraft's variable from the slider's value
   with no "mouse down" check (read from the handler; the light was not read back).
3. The Take Off boxes have only focus and blur handlers; Calculate read none of the typed values while the
   runway was unset. The runway picker lists nothing but Cancel with no departure in the FMS (cold and dark,
   `takeoff-runway-list-empty`; `takeoff-missing-data` holds the notice). With the FMS programmed (below,
   "In-sim checks"), the runway list filled, and a take-off weight of 144.2 t typed through BA's window was
   used by Calculate (flex 72, V1 142, VR 144, V2 145), so the boxes are read when Calculate is pressed.
4. Through BA's window: "Use ZFW Entry" set to Yes and back to No, the tablet's own radio followed each time
   and the Payload page switched to its zero fuel weight mode and back. A throttle buffer box set from 5 to 6
   kept 6 when the panel was closed and opened again, then went back to 5; its `change` handler stores the
   value divided by 100 and saves it (read from the handler).

### In-sim checks through BA's window (the owner's go-ahead to configure the aircraft and test without them)

Method: a local build of this branch whose announcer also wrote every announcement to a log (a patch built
to a separate folder and reverted at once, never committed), driven through UI Automation without keys,
mouse or focus changes (the EFB window opened by posting BA's own hotkey messages; its buttons invoked; its
boxes set; its choices picked); what BA said read from that log, where focus went from UI Automation's
focused element, the aircraft read through SimConnect. NVDA's own speech was not recorded.

- Check 3, Panel State: "On GPU" pressed: BA said at once "Load the panel state On GPU? The tablet sets the
  cockpit at once." and focus went to "No, keep the cockpit as it is"; Yes: BA said at once, once, "Panel
  State Set - On Ground Power", focus came back to "On GPU", and the aircraft was on external power (main
  bus 28 V).
- Check 1, the seven pages walked: no nameless button, box or choice; every weight with its unit (kg,
  "tonnes"); the Payload sliders absent; the Options choices named by their headings; "SimBrief pilot ID,
  set".
- Check 2, the whole chain: the Dashboard import (BA said "SimBrief Plan Requested", a notice of about half
  a second, then "SimBrief Plan Loaded"; the flight details then showed the flight, the airports and both
  METARs); the Payload import ("SimBrief Weights Requested", "SimBrief Weights Loaded"; ZFW 132224, fuel
  12480); Apply Load behind BA's question, then Load instantly ("Payload Applied"; the aircraft then held
  12,480 kg of fuel and 144,704 kg, the plan's ZFW plus fuel); the FMS programmed by the MCDU's INIT request
  (FROM/TO, alternate, flight number, cost index 13, FL370; the plan holds no departure runway); on Take
  Off the runway list then listed the departure's ten runways with their lengths, runway 15L picked, "Sync
  conditions from METAR" ("Runway Updated"; wind 130/6, 8 °C, 1008 hPa, the weight 0.0 from an empty INIT
  B), 144.2 t typed, Calculate (flex 72 °C, V1 142, VR 144, V2 145, MTOW 244.3, GW CG 24.4%, trim 5.3 UP,
  "LIMITATIONS - 2nd Segment - Runway Length"), Send to FMS ("Data sent to FMGS"): the MCDU's PERF TAKE OFF
  then offered V1 142, VR 144, V2 145 with "CONFIRM TO DATA*", the same numbers BA read (left unconfirmed).
- Pushback (chocks on, GPU connected): "Pushback left" asked first, focus on "No, do not push back"; Yes:
  BA said the tablet's "Pushback To Left Started", focus came back to "Pushback left" with "Pushback stop"
  the next row; Stop two seconds later: "Pushback Stopped". The aircraft did not move (heading and position
  the same, ground speed 0, the simulator's pushback state 3): the chocks were on.
- Found and fixed (commit a9ace5f), then checked again live: after Yes on Apply Load the tablet's loading
  speed dialog was not said and focus went to the page list's "Dashboard", eight rows above the speeds; now
  BA says "Preparing Aircraft. Select Loading Speed." at once and focus lands on "Load instantly". The Take
  Off page now says where Sync takes each value, and, beside "Send to FMS", that the MCDU must then
  confirm (both measured above, both asked by the plan).
- Left for plan 12 (the frozen shell): the window's own status line reads "Activating <button>" even when
  the press only opened BA's question; after Load instantly focus landed on "OFP" (the shell's idx rule)
  rather than back on Apply Load.
- The aircraft was left as configured, at the owner's word: ground power, the plan in the FMS, its fuel and
  payload, take-off data sent and not confirmed.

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

**Ground, the GPU removed** (`ground-gpu-off-notice`)
- As `ground-gpu-off` (door 1L closed), with the notice "GPU Removed".

**Payload, Apply Load pressed** (`payload-load-dialog`, 150 passengers typed)
- Over the page, first: heading "Preparing Aircraft", heading "Select Loading Speed", buttons "Instant",
  "Fast - upto 5 mins", "Realistic - upto 40 mins". The page below as before, with the box 150, the slider
  at 150, "Live Gross Weight" 116500 kg (the aircraft was just emptied), planned "ZFW" 128750 kg, CG
  "25.2% - 4.9UP".

**Payload, boarding** (`payload-boarding`)
- Over the page, first: heading "Aircraft Loading", heading "0:00 FUEL", heading "8:52 PAYLOAD" (time left
  for each, counting down). The page below as before, "Live Gross Weight" 171116 kg, CG "25.5% - 4.8UP",
  then "ZFWCG 25.3%".

**Payload, Enter ZFW open** (`payload-enter-zfw`)
- Under the "Enter ZFW" button: a button "X" (close), heading "Enter a ZFW", a box (empty), "kg", button
  "Set ZFW". The page below as in `payload-empty-kg`, with CG "25.5% - 4.8UP" and "ZFWCG 25.5%".

**Take Off, the runway list open** (`takeoff-runway-list-empty`; values typed for the test)
- Heading "Select Runway" and nothing else in the list (no departure in the FMS); the page below shows TORA
  3000, HDG 270, WIND 270/10, OAT 15, ALTIMETER 1013, WEIGHT 170.6, the Performance boxes empty, message
  "----".

**Take Off, Calculate with no runway** (`takeoff-missing-data`)
- The same values; the notice "Missing Data For Calculation".

### Task 3: the pages against the EFB checklist

Each cell holds one checklist point (spec section 4, points 1 to 13) for one page, judged from the agent's
listing of that page's fixtures (`listing()`, before Task 3's changes) read against the yardstick above.
A cell says pass, fail, n/a (the point has nothing to apply to on that page) or pending (it waits for
something named in its note). "Fixed" marks a fail this dispatch (Task 3a) fixed, test first. Points 1 and
12 are the C# side, judged by reading the code (note 1).

| Page | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Dashboard | pass | fixed, note 3 | fixed, note 4 | pending, note 6 | n/a | fixed, note 2 | pass | pass | n/a | fixed, note 5 | n/a | pass | pass |
| OFP | pass | fixed, note 7 | fixed, note 4 | n/a | n/a | fixed, note 2 | pass | pass | pass, note 7 | pass, note 7 | n/a | pass | pass, note 7 |
| Ground | pass | pass, note 20 | pass, note 9 | pending, note 6 | n/a | fixed, note 2 | fixed, note 10 | pass | n/a, note 21 | pass, note 22 | n/a | pass | pass, note 23 |
| Payload | pass | fixed, note 11 | fixed, note 13 | pending, note 6 | n/a | fixed, note 2 | pass | pass | fixed, note 12 | fixed, note 24 | n/a | pass | pass, note 25 |
| Panel State | pass | pass | fixed, note 14 | n/a | n/a | fixed, note 2 | pass, note 15 | pass | n/a | pass | n/a | pass | pass, note 27 |
| Take Off | pass | pass, note 26 | pass | pending, note 6 | n/a, note 16 | fixed, note 2 | pass, note 28 | pass | pass, note 16 | fixed, note 26 | n/a | pass | pass, note 29; after a computation pending, note 8 |
| Options | pass | fixed, note 17 | pass | pending, note 6 and 18 | n/a | fixed, note 2 | pass | pass | n/a | fixed, note 18 | fixed, note 19 | pass | pending, note 8 |

Notes:

1. Points 1 and 12, read from `Aircraft/IniA330Definition.Efb.cs` (not changed): `ShowEfb` opens the shared
   shell, `FbwEfbForm`, over one `CoherentPmdgEfbClient.ForIniA330()` and disposes any earlier client before
   it starts one; the window's visibility drives `SetActive`, closing the window disposes its client, and
   `CloseEfb` (the aircraft switched away) disposes it. One connection a view, closed when the aircraft goes.
2. Point 6, every page: notices were read only at scrape time. notie shows one for as little as half a
   second ("SimBrief Plan Requested", measured 2026-11-29; the error "Incorrect Aircraft Type in SimBrief
   Plan" about 3.3 s), shorter than BA's poll (600 ms, 1500 ms idle), so a notice could come and go
   unheard. Fixed in `fix(a330-efb): the tablet's notices are held until read`: the observer copies each
   notice as the page adds it, and a scrape lists it while shown and for 4 s after, one alert per
   appearance (`notices.test.js`). Final review: while the window is hidden nothing scrapes, so no gone
   time was recorded and every notice of that time was read at once on reopen; a notice that has gone is
   now also dropped 9 s after the agent first saw it (`NOTICE_HOLD_MS` plus `NOTICE_SHOWN_MAX_MS`, 5 s
   against the longest measured, about 3.3 s), one still on screen never. "GPU Available" in
   `ground-gpu-on-notice` still lists as before. Errors
   found by structure: the Dashboard's warning card (note 5); no other page shows one in its captures.
3. Dashboard point 2: the seven value boxes (flight number, alternate, departure, arrival, the two weather
   boxes, the METAR search result) each read "----" as a row of its own, apart from its caption, so they
   shared one content key and told apart only by order; a plan import would rebuild each. Fixed: each value
   reads with its caption ("Flight Number: ----", "Departure weather: ----") under a key of its own.
4. Dashboard and OFP point 3: with the SimBrief Pilot ID box on the Options page empty, the Dashboard's
   import seemed to do nothing in BA's window (2026-11-20); its handler and the OFP page's download run the
   same code, which reads the ID the page saved and stops after a short error notice when it is empty (read
   2026-11-29; that notice's text is not captured). Fixed: while the box is empty, a line right after the
   button says "Needs the SimBrief Pilot ID, which is empty on the Options page." The button stays a button,
   not marked unavailable: the handler reads the page's saved ID, not the box, so a button blocked on the box
   alone could stop an import that would run. The ID's value is never listed (tested with a synthetic ID).
5. Dashboard point 10: the red WARNING card (`#assistWarn`, hidden in every capture) that the page shows
   while a simulator assistance function is on would read as a heading and a line, not said at once. Fixed:
   one alert, its bullet list read as a comma list (tested by showing the card in memory).
6. Point 4: how each typed field commits is Task 4's measurement in the simulator: the Dashboard's METAR box,
   the Ground cabin lights slider, the Payload boxes and sliders, every Take Off box, the Options buffer
   boxes. The Options SimBrief Pilot ID commits on `keyup` (Task 4's walk, 2026-11-20).
7. OFP with a plan downloaded (`ofp-plan`, captured 2026-11-29 after the tablet's own download of a plan,
   redacted to its first 53 lines: no route, airports or registration). The page holds the plan in a `pre`
   under `#ofp`, one line a row, with no `<br>`; live it was 1,020 lines and 40,463 characters (the plan
   listed as one row of 33,371 characters, whitespace collapsed). Point 2 failed: it must read in pieces.
   Fixed (`ofp.test.js`: `the_ofp_reads_in_pieces`, `lists_the_ofp_with_a_plan_as_the_tablet_shows_it`):
   one static row a plan line, runs of spaces collapsed, in the plan's order, under the page heading, keyed
   on the line's position and text (`ofp:<line>:<text>`), so an unchanged plan keeps its keys and a repeated
   line never shares one. Rulings (controller, 2026-11-29): an empty line and a line made only
   of punctuation (dashes, equals, plus: the plan's separators) are not listed; the three scroll buttons
   (`#button_scrolldown`, `#button_scrollup`, `#button_scrolltop`, "Top") are not offered, since every line
   is listed and scrolling the tablet's view gives a screen-reader pilot nothing. Point 9: the plan's own
   lines carry their units (KGS), read as the plan writes them; nothing is converted. Point 10: no nameless
   button or alert remains on the page (the two nameless arrows were already dropped; "Top" is now dropped
   too). Point 13: `ofp-none` and `ofp-plan` are captured and tested.
8. Point 13: the page is captured (Ground four ways, Payload in kg and lb, Panel State, Take Off before a
   computation, Options and its throttle panel); its tests come with Task 3b (Ground), 3c (Payload), 3d
   (Panel State, Take Off) and 3e (Options). Still to capture: Take Off after a computation.
9. Ground point 3: Chocks, Engine Covers and Pitot Covers are buttons only through the temporary press
   ([INI-9], untouched here); the GPU, doors, configs, jetway, catering, luggage and pushback buttons each act.
10. Ground point 7: a GPU press was confirmed twice: the row's new state ("GPU: not connected", flagged
    `announceChange`) and the page's own notice ("GPU Removed" / "GPU Available"), both spoken. Fixed (Task
    3b, controller's ruling): the tablet's notice, its own words measured on both presses, is the
    confirmation, so the GPU row carries no `announceChange` (`a_press_is_confirmed_once`). The door rows
    keep it (the tablet shows no notice for a door). The three cover rows are unchanged, `announceChange`
    included: they belong to the temporary press ([INI-9], which did the same on 2026-11-20, "Covers
    Removed"; plan 12 removes it), and their behaviour is pinned (`each_cover_row_presses_its_own_cover`).
11. Payload point 2: the Load Sheet and Planned Weight values are rows apart from their captions ("Live
    Gross Weight", then "170588 kg"), keyed on the value itself, so each change rebuilds the row and the
    pilot cannot tell which number is which without the line before it. Fixed (Task 3c): each caption and
    its value is one row ("Live Gross Weight: 170588 kg", "Dry Weight", "Max Weight", "ZFW", "Fuel Wgt"),
    keyed on the caption (`readout:weight:<caption>`), so a changing value updates the row in place
    (`a_caption_and_its_value_are_one_row`). The boarding card's "0:00 FUEL" and "8:52 PAYLOAD", listed as
    headings, are now text rows keyed on FUEL / PAYLOAD (`a_countdown_is_text_keyed_on_its_caption`). The
    CG line stays under its heading, already keyed.
12. Payload point 9: the Fuel and Cargo sliders were 0 to 100 and read a bare position ("Fuel=49.999") next
    to the box in kg or lb. No way of setting them from the agent works (their handler runs on `mousemove`
    only while their own mouse-down flag is set), and the box beside each takes the value with its unit, so
    the three sliders (`pax`, `zfw`, `fuel`) are no longer offered (`a_slider_with_no_set_path_is_not_offered`;
    the Ground cabin lights slider stays). The boxes, maxima and Load Sheet carry the page's unit in both
    captures, read from the page, never converted (`weights_carry_the_pages_unit`). The ZFW-mode slider
    (`zfwDirect`, shown after the page's own SimBrief import) was measured live 2026-11-29 with the same
    `mousemove` guard, so it is dropped too; the four are dropped only under `#payloadViewer`, a range
    elsewhere with one of those ids stays (`the_four_payload_sliders_are_dropped_and_a_range_elsewhere_is_kept`).
    The owner's max-weight note is built: when planned ZFW plus Fuel Wgt passes the page's Max Weight, one
    row says so in the page's unit ("Planned weight 274796 kg is over the Max Weight 230000 kg"), none
    otherwise (tested from a changed copy in kg and lb, and absent on `payload-imported`: 132224 + 12480 is
    under 230000). The over-the-max case after a real import is not captured.
13. Payload point 3: the page has its own "Import from SimBrief" (`simbriefDlButton`). Its handler reads the
    same saved ID as the Dashboard's and shows "SimBrief Pilot ID Not Set. Check Options Page." when it is
    empty (read 2026-11-29), so it has the same empty-ID line as the Dashboard's, gone once the ID is set,
    the ID never listed (`the_payload_import_says_why_it_cannot_run`). Apply load asks Yes or No first (Task 5, note 30);
    the three loading speeds and the ZFW buttons only click the tablet's own buttons and ask nothing. Two boxes the
    size of the whole screen (the DOM: `#applyingLoad` and `#enterZFWForm`, each 0,0 to the screen's corner
    in its capture) cover the page, so each is listed alone like the runway list: "Preparing Aircraft",
    "Select Loading Speed" and its three buttons; "Enter a ZFW" with its box ("Zero fuel weight (kg)"), "Set
    zero fuel weight" and "Close zero fuel weight entry" for the X. The boarding card (`#isLoading`) is a
    card in the page's flow, so the page stays under it.
14. Panel State point 3 (fixed in Task 5): the four cards (`DIV#panelstate_0` to `_3`) are buttons named by
    their caption as the tablet writes it, "Cold & Dark", "On GPU", "On APU", "Ready for Takeoff", keyed
    `panelstate:<id>`, and every press of one goes through BA's question (note 30), never unconfirmed.
15. Panel State point 7 (Task 5): the card carries no `announceChange`; BA says nothing after Yes. The
    confirmation is what reads back: the tablet's notice "Panel State Set - <state>" (listed as an alert,
    held, as every notice). The capture `panel-state-set-notice` (untracked) holds no notice.
16. Take Off point 5: the greyed Performance boxes are read-outs, listed as text ("V1: ---"), not controls.
    Point 9: TORA (m), heading (degrees), temperature (°C), altimeter (hPa) and weight (T) come from the
    page's own unit cells; no capture in pounds shows whether the weight box follows the Options unit. After
    a computation (not captured): "Send to FMS", the speeds and any error notice.
17. Options point 2, fixed (Task 3e): the twelve buffer boxes were all "Field", told apart only by order.
    Each is now named from its own row in the DOM, the row's button and the box's position in that row
    ("TOGA buffer left (%)", "TOGA buffer right (%)", and so on for FLX/MCT, CLB, IDLE, IDLE REV, MAX REV),
    keyed on row (the button's id) and side. The two lever readings were keyed on their value; they are now
    "Lever 1: 50%" and "Lever 2: 50%", keyed on the lever (`the_buffer_boxes_are_told_apart`,
    `the_lever_readings_are_keyed_on_the_lever_not_the_value`). The only thing in the DOM that says which
    lever is which is the ids `position_percent_1`/`_2` and `throttle_position_1`/`_2`: they give the page
    order, not left or right. Which lever is which is not proven, so the names carry only the number.
18. Options point 10, fixed (Task 3e): the seven Settings choices were named by their radio group ids. Each
    is now named by the heading the page shows above it ("Units", "IRS Align Time", "Link Instruments",
    "Rudder Controls Tiller", "Auto Tiller Disconnect", "Use ZFW Entry", "Default Thr Red/Acc Alt") and that
    heading is no longer a line of its own; keys stay on the radio group name, so a change of selection
    keeps them (`a_choice_is_named_by_its_heading`, `a_choice_keeps_its_key_when_the_selection_changes`).
    The throttle panel is a full overlay: `#throttlePanel` is 0,0 to 2048,1476 in the capture, the whole
    screen, against 120,302 to 1945,1396 for the Options page it sits in. It is listed alone with its Close
    button; the Settings behind it are not (`the_throttle_panel_stands_alone_with_its_close_button`).
    The warning paragraph is listed once, as text. Names kept, not changed: "Reset throttle calibration",
    "Close" (the tablet's captions "Reset Calibration" and "Close" do not say what the press does on their
    own; the names predate plan 07). Point 4 (a buffer box typed into, a choice pressed): not measured live,
    pending the owner's in-sim check; the choices are set by a click on the radio, the way the EFB's own
    touch press reaches it, but no capture proves a changed setting.
19. Options point 11, fixed (Task 3e): the SimBrief Pilot ID box (a type=text box) is masked like the
    password boxes, through the same branch (`A.CREDENTIALS`: `simbrief_ident`, and since the final review
    `simbrief` and `hoppie`, the ids `capture.js` redacts, which no capture shows): "SimBrief pilot
    ID, set" or "SimBrief pilot ID, not set", the value never in the scrape; `setValue` still types into it
    and fires keyup, which saves it (`a_credential_field_is_masked`, `a_credential_field_still_takes_typing`).
20. Ground point 2: the Engine Covers and Pitot Covers buttons share one element id (`groundEquip_COVERS`);
    each row's text, key (`equip:groundEquip_COVERS:Engine Covers` / `:Pitot Covers`) and cover are its own,
    and each state change moves only its own row (`the_two_cover_rows_are_told_apart`).
21. Ground point 9: the door map picture is decoration, confirmed: each door's open or closed state is in
    its own button ("Door 1L: open"), and no capture shows the picture holding anything else. No text row.
22. Ground point 10: names kept, not changed, because the tablet's caption does not say what the press does
    on its own: "LEFT", "STOP", "RIGHT", "AFT" as "Pushback left", "stop", "right", "straight"; "Close All"
    as "Close all doors"; "Loading Config" as "Doors to loading configuration"; "Front Cargo", "Rear
    Cargo", "Rear Bulk" read with the word "door" like the other doors. All predate plan 07.
23. Ground point 13: the four captures are tested whole (`ground.test.js`).
24. Payload point 10: the page's "CG OUT OF LIMITS" line (`#cgerror`, hidden in every capture) would have
    listed as plain text. Fixed (controller's ruling): when shown it is one assertive alert, key
    `alert:cgerror`, spoken once while it stays (`cg_out_of_limits_is_an_alert_when_shown`, tested by
    showing it in memory; no capture shows it). The tablet's own notices after the import ("SimBrief Weights
    Requested", "SimBrief Weights Loaded") list as alerts by the notice holder (note 2).
    After the live run (2026-11-29): the loading-speed dialog is listed alone, with no side bar or header
    buttons before it, opening with ONE assertive alert "Preparing Aircraft. Select Loading Speed.", key
    `alert:loading-speed` (PEFB-6), then its three buttons; so focus lands on "Load instantly". Enter a ZFW
    likewise lists no page list, with no alert (the pilot opened it). `payload-load-dialog` and
    `payload-enter-zfw` moved; no other Payload listing did.
25. Payload point 13: the six captures (kg, lb, the dialog, boarding, Enter a ZFW, and `payload-imported`,
    the page in zero fuel weight mode after its own SimBrief import) are tested whole (`payload.test.js`).
    Nothing waits on a capture except the over-the-max note after a real import (note 12).

26. Take Off points 2 and 10: the runway picker (`#runwayPanel`) lists nothing but Cancel when the FMS holds
    no departure (`takeoff-runway-list-empty`), which read as a heading and a lone button. Fixed (Task
    3d, controller's ruling): one static row "No runways listed." after Cancel, naming no cause, none when
    the list holds a runway (`an_empty_runway_list_says_so`, tested with a runway built in memory). The
    landing page's own picker is not captured and keeps its behaviour. The five cycle toggles (surface,
    flaps, air conditioning, anti-ice, force TOGA) already carry `announceChange` (their label shows the new
    value, [MD11-26]) under a key that does not move with the value
    (`a_cycle_toggle_confirms_its_new_value_under_a_stable_key`); the runway button opens a list and does
    not announce.
    After the live run (2026-11-29): one static row right after "Sync conditions from METAR" says where Sync
    takes each value (key `note:sync-metar`), and, when "Send to FMS" is listed (`takeoff-computed`), one
    after it says the MCDU must then confirm the speeds (key `note:send-to-fms`); none while that button is
    not listed. The Take Off listings gained the Sync row; `takeoff-runway-list-empty` did not move.
27. Panel State point 13: `panel-state` is tested whole (`panel-state.test.js`); in Task 5 its four state
    lines moved from headings to buttons (point 3, note 14); no other fixture's listing moved.
28. Take Off point 7: nothing on the page is confirmed twice; the tablet's own notice ("Missing Data For
    Calculation", `takeoff-missing-data`) lists once as an alert, held by the notice holder (note 2).
29. Take Off point 13 and 9: the four captures are tested whole (`takeoff.test.js`). Units (point 9) are
    the page's own, in `takeoff-before` (m, hPa, T) and `takeoff-before-lb` (ft, inHg, lb), never assumed
    or converted (`units_follow_the_pages_unit_setting`): this answers note 16's open question, the
    weight does follow the Options unit. In pounds the page also shows "x1000" beside the weight (the
    weight is in thousands: the kg box reads 170.6 T for 170,588 kg). A line of its own would be skipped in
    forms mode, so the unit reader takes the multiplier the page shows beside any box (a shown `small`
    "x<number>" right after the box's input group) as part of the unit: "Takeoff weight (lb x1000)", in kg
    "(tonnes)" with no multiplier (the page's "T", which read as the letter until the final review), and no
    separate row (`units_follow_the_pages_unit_setting`; fixed after review). No other capture moved: every other page's "x1000" is hidden. Still pending, named in note 6, note 8 and Task 4: typed values
    (Calculate ignored them with the runway unset; waits for the FMS programmed), the page after a
    computation, and "Send to FMS" (shown only after one); each waits for an owner session with the
    aircraft powered. Names kept, predating plan 07: "SYNC" as "Sync conditions from METAR", "CALCULATE
    >>" as "Calculate", the runway "SELECT" as "Runway: SELECT, choose". Picture: the runway picture marked
    V1, VR, V2 (`#diagram`) sits beside the speed boxes that give the values as text ("V1: ---"):
    decoration, nothing listed; only its message line is read ("Performance messages").
30. Task 5, the rulings (controller, 2026-11-29): which presses ask Yes or No in BA's window first: the four
    Panel State cards, Apply load, and pushback LEFT, RIGHT and AFT; not STOP, not the three loading
    speeds after Apply load (one action, one question), not the chocks and covers rows ([INI-9]). The
    shell is frozen, so the question is in the agent's listing: the press does not click; the next
    scrape lists ONLY the question (modal, after any held notice): one assertive alert ("Load the panel
    state On GPU? The tablet sets the cockpit at once.", "Apply the load? The tablet first empties the
    aircraft, then asks the loading speed.", "Start the pushback to the left?" / "to the right?" /
    "straight?"), then No and Yes, keyed `confirm:question`, `confirm:no`, `confirm:yes`. Yes and No
    are virtual (no element on the tablet's page; the agent resolves their idx before looking for an
    element). Yes presses the original element once, through the normal click path; No drops it; when
    the page the press came from is no longer showing or the element is gone, Yes presses nothing and
    the question is dropped. BA asks for the Panel State cards in every case; a tablet that then shows
    its own `#confirm-box` (an older tablet; no fixture) has it read and answered as before, so on such a
    tablet the pilot answers twice. What the pushback buttons show after a press is not measured. Tests:
    `confirm.test.js`. Listings checked before and after on all 21 fixtures: only `panel-state` moved
    (headings to buttons).
    The final review's rulings (controller, 2026-11-29): the question replaces the page, so the shell's
    focus falls on its first button and NVDA can cut the alert off on that move; Yes came first. No now
    comes first and each answer names its action ("No, keep the cockpit as it is" / "Yes, load Cold &
    Dark"; "No, do not apply the load" / "Yes, apply the load"; "No, do not push back" / "Yes, start the
    pushback to the left", "to the right", "straight"). After either answer the focus fell to Dashboard,
    as no row of the page stayed; the first listing after an answer now stamps the pressed element with
    the answered button's idx, which the shell's rule for a control rebuilt in place follows (the
    browser shell's render, `FbwEfbForm.FocusRowAfterRebuild` in list mode), and a press of it only asks
    again. Yes refuses an element greyed out since the question. No fixture's listing moved (the
    labels show only after a press).

Pictures (Step 2), judged on these two pages and the frame:

- The Dashboard's aircraft picture (`#acicon`) on the bar between departure and arrival: decoration (the
  controller's ruling); nothing listed. Its position is set in its style (`left: 330px` with no plan), so it
  may move along the bar in flight; a capture with a plan in flight would tell.
- The SimBrief logo in the Dashboard's and OFP's SimBrief buttons and the icon in each UPDATE button:
  decoration, the button carries its name.
- The frame: each side bar page icon sits beside its caption, the iniBuilds logo is a word, and the battery
  picture (`#charge-state`) shows a full battery in every capture: decoration, not listed. A battery that
  drains (never seen) would make that picture information.
- The Payload CG indicator picture (`#cgind`, a marker on the CG scale beside the CG text): decoration; its
  figure "27% - 4.0UP" (and "ZFWCG 25.3%" while boarding) is listed as text. The hold map beside it
  (`#doormap`) is empty in every capture.
- Left to their pages: the Ground door map (each door's state is already in its button), the Take Off
  runway picture (after a computation).

The frame, as listed on every page: a "Pages" heading (the agent's, the side bar has no caption) over the
seven page buttons, the open one "(current page)"; the clocks last, "Local time: 14:28" and "Zulu time:
19:28" (the tablet's 1428 LOCAL, 1928 ZULU, read as times).

Names that differ from the tablet's captions, kept as they are in Task 3a, for a ruling (the agent's own
names stand for controls with no caption):

- Dashboard: "SimBrief" lists as "Import from SimBrief", the two "UPDATE" as "Update departure weather" and
  "Update arrival weather", "Search" as "Search METAR".
- OFP: "Download From SimBrief" lists as "Download OFP from SimBrief".
- Ground: "Front Cargo", "Rear Cargo", "Rear Bulk" as "Forward cargo door", "Aft cargo door", "Bulk cargo
  door"; "Close All", "Loading Config" as "Close all doors", "Doors to loading configuration"; "LEFT",
  "STOP", "RIGHT", "AFT" as "Pushback left", "stop", "right", "straight".
- Payload: "PAX" as "Passengers", "Enter ZFW" as "Enter zero fuel weight". Take Off: "SYNC" as "Sync
  conditions from METAR", "CALCULATE >>" as "Calculate". Options: "Reset Calibration" as "Reset throttle
  calibration".

The yardstick's Dashboard line "three '----' boxes with an aircraft picture between departure and arrival"
counts one box too many: the departure and arrival boxes are two; the next "----" is the departure weather.

# iniBuilds A330 (MSFS 2024)

The A330-200 that ships INSIDE Microsoft Flight Simulator 2024, built by iniBuilds (streamed,
encrypted package `fs24-microsoft-aircraft-a330`, titles "A330-200 (RR)" and "A330-200 (GE)").
Aircraft code `INI_A330`, `Aircraft/IniA330Definition*.cs` + `Aircraft/A330/` + `Forms/IniA330/`.
Its autoflight and systems report through iniBuilds' own `INI_*` L:vars; its cockpit switches are
FS2024 input events. Not to be confused with the Headwind A330-900neo (`HeadwindA330Definition`), a
different aircraft built on the FlyByWire A32NX.

## Mechanisms (each measured live, 2026-10-16)

* **Controls are FS2024 input events** (`B:AIRLINER_*`, 649 of them), not writable L:vars. The
  `INI_*` L:vars are the state the WASM reports. Two write forms, measured per control:
  * selectors and latching switches: `SetInputEvent(hash, value)` where the value is the POSITION;
  * momentary keys only react to the calculator form `(>B:NAME_Push)` / `(>B:NAME_Release)` —
    SetInputEvent with 1 then 0 does nothing on them. Except the radio and audio panel keys and master
    warning (measured 2026-11-28): their `_Push` / `_Release` does nothing, and ONE SetInputEvent of 1
    presses them (`press: 1` on a push key in the map, `A330Write.Press`). Master caution takes its
    twin's press, unmeasured.
  * push-buttons that toggle (73, found 2026-11-27, 87 by 2026-11-28 with the pressurization mode,
    ADR 1 to 3 and the radio panels' VOR, LS, ADF, BFO and NAV keys: `mode: toggle` with `press` in the map): a
    pick presses once with ONE `SetInputEvent` of the press value (1) and nothing after it, only when
    the control's read is known and differs from the pick. The model behind it, that every
    SetInputEvent to these events is a press whatever the value, fits every result: the full sweep's
    two writes of one value flipped the read and flipped it back, and the 23:05 trial's press of set
    1, a 150 ms hold and set 0 left pack 1 and the captain's flight director where they were. Which
    part was measured on which keys is in `tools/a330-gen/README.md`; the one-set press has not met
    the simulator yet. All 73 started with their input event's own value at 0, whatever the switch
    showed.
  Conventions (measured, encoded in the map's `positions`): a push-button's input 0 = ON (its
  L:var reads 1; for the push-buttons that toggle the input drives no write), a 3-position switch is
  numbered from the TOP (0 = top), a 2-position switch has 1 = top. Never assume the L:var value
  equals the input value — use `A330ControlMap.InputFor`.
* **The panel map is GENERATED** — `tools/a330-gen/generate_a330_map.py` →
  `Resources/a330_control_map.json` (281 controls), from a differential probe that fired every
  input event and diffed all 1,936 L:vars. Regenerate it; never hand-edit. A control's `read` is
  an L:var, a stock SimVar (`A:NAME, unit`), or — where no L:var moves — its own input event
  (`B:NAME`).
* **What a pick and a press on a panel control do** (plan 04, `IniA330Definition.Panels.cs`, the write
  decision in `A330Write`, the units in `A330Units`):
  * A selector pick plans from the control's cached reading (the continuous batch, refreshed about
    once a second), not a fresh read, and writes only when that reading differs. It is read back
    after 1.5 s (`ReadBackDelayMs`, a named constant until the sweep measures settle times; no
    settle in the 2026-11-27 sweep took longer than 1.5 s) and its row is resynced to what the aircraft shows.
  * While a row's pick is still being read back, the cache is not trusted: a selector or the parking
    brake writes anyway (writing a position again is harmless), and a toggle takes that pick as where it
    is, so a quick pick back is pressed too.
  * A refused write is said once and never reported as done. A display window's press of a refused
    control returns false (`PressFromWindow`). The panel still reports the pick as handled, so the app
    never falls back to writing the read L:var itself ([INI-1]).
  * A toggle whose read is unknown is refused ("unavailable: its position is not read yet"), except one
    whose calculator line carries the pick itself (the engine masters), which writes it.
  * A key (a momentary button) with a state variable reads it back once after its press and says it, in
    the A32NX's form (the bare state, such as an ECAM page's name); a key with none says "<name> pressed".
    An automated press (the First Officer's, with the announcer suppressed) reads nothing back.
  * The key state rows (ECAM page, selected radio, master warning and caution, APU START) are announced
    by the definition itself, with its own baseline and a quiet start of 5 s (`StartGraceMs`, the same
    as MainForm's, which these rows never reach). `INI_MASTER_WARNING_ACTIVE` is measured (2026-11-28:
    the engine fire test set it, a press of master warning cleared it); `INI_MASTER_CAUTION_ACTIVE` is
    its twin, unmeasured.
  * Weather radar tilt is a combo in degrees, -15 to +15, from the input's 0 to 30 (`A330Units`, the
    A32NX's and the Fenix's wording for a signed step). The temperature and landing elevation sliders
    still say 0 to 100 until their ranges are measured.
  * Lamps and status rows say On and Off; the parking brake says On and Off; the autobrake says LO, MED
    and MAX.
  * The speedbrake lever is said in the A32NX's 10 % bands, with a Ctrl+M row. It stays quiet while it
    travels to the pilot's own pick (`SpeedbrakePickQuietMs`, 3 s, unmeasured). It reads the aircraft's
    own `INI_SPOILERS_HANDLE_POSITION` (0 to 1) and the ground spoilers row `INI_SPOILERS_ARMED`: the
    stock SPOILERS HANDLE POSITION and SPOILERS ARMED stay 0 on this aircraft (measured 2026-11-28),
    while `K:SPOILERS_SET` and `K:SPOILERS_ARM_ON` / `_OFF` move the lever.
  * A control's read must be its own switch's variable, not a system state it feeds: cabin pressure
    MODE SEL reads `INI_CABIN_MAN_PRESS` (1 MANUAL) and the ADR buttons `INI_ADRn_BUTTON`, both toggles
    (measured 2026-11-28). `INI_CABIN_PRESS_MODE` never moves and `INI_ADRn_STATE` is 0 while the IRS
    are off, so with those reads the sweep called them dead and the First Officer pressed the mode
    into MANUAL.
* **Input-event READS** are a generic SimConnectManager feature (`SimVarType.InputEvent`,
  `SimConnectManager.InputEventReads.cs`): `SubscribeInputEvent` + `GetInputEvent`, request ids
  701–890 rotating. They are skipped by data-definition registration and the continuous batch
  (they cost no data-def slot) and are re-subscribed after every input-event enumeration and on an
  Aircraft-menu switch (`RefreshInputEventReads`).
* **FCU:** writing the dial L:vars directly works (`INI_HEADING_DIAL` 270 → AP heading 270).
  Pulses: `INI_FCU_SELECTED/MANAGED_SPEED/HEADING_BUTTON`,
  `INI_FCU_ALTITUDE_PULL/PUSH_COMMAND`, `INI_AP1/AP2_BUTTON`, `INI_LOCALIZER_BUTTON`,
  `INI_APPROACH_BUTTON`, `INI_FCU_HDG_VS_COMMAND` (TRK/FPA). V/S pull = SetInputEvent
  `AIRLINER_MCU_VS_PULL` 1 then 0. SPD/MACH and METRIC are input events.
* **Flight modes:** the mode numbers in the `INI_*` FMA L:vars, spoken with A330 words (`A330Fma`).
  Six numbers are measured on this aircraft (on the ground, listed in `A330Fma`); every other number
  in its tables is not yet seen on the A330 and needs a flight. An unknown number is spoken as
  "vertical mode N", never guessed; every change is logged raw to `fma.log` so the words can be
  checked after a flight.
* **FCU dialogs** (Ctrl+H/S/A/V) carry every button beside that knob on the real FCU, each showing
  its live state: heading — pull, push, LOC, HDG-V/S / TRK-FPA; speed — pull, push, SPD/MACH, A/THR;
  altitude — pull, push, ALT, knob steps (100/1000 ft), metric, AP 1, AP 2; V/S — pull, push,
  HDG-V/S / TRK-FPA, APPR. No EXPED (this aircraft has no such input event). Live-verified: all four
  open with their buttons; the knob-steps button drives the aircraft and its label follows.
* **ECAM pages** (`INI_ECAM_ACTIVE_PAGE`): ENG 1, HYD 2, EL/AC 3, EL/DC 4, BLEED 5, COND 6,
  PRESS 7, FUEL 8, APU 9, F/CTL 10, DOOR 11, WHEEL 12, STS 14.
* **MCDU — from the display reader (plan 03, 2026-11-22):** the window (Shift+M) shows the page from the
  display reader's frames (`IA330Displays`, plan 02), both MCDUs (Ctrl+Shift+L / Ctrl+Shift+R, as the Fenix
  window): no pop-out, no camera move, no focus change. A frame becomes the 14 rows of 24 cells by where each
  text's first character sits (`A330McduScreen`, `A330McduGeometry`: Left 22 + column x 16.87, Top 43 + row x
  25.85, nearest cell); a text starting off that grid refuses the page. Special codes show as one cell each
  (`A330McduCharacters`: box `-`, degree, arrows, overfly mark); a row keeps its 24 columns for braille and is
  listed as drawn: no word for greyed text, no colour, a nameless F-PLN row's name cells blank. As in the Fenix and
  FlyByWire windows the first line reads `Title: ` and the title, with a page counter drawn half a row under the
  title (P/N XLOAD's `1/7`) on it. The window says what the Fenix and FlyByWire windows say, in their words, and
  nothing more (owner, 2026-11-23): a title whose words differ from the last one said (opening the window too; the
  slew arrows and the page counter on the title line are listed but never count, as on the FlyByWire window), the
  selection then on line 1; the scratchpad line when it changes; the side; "MCDU disconnected" / "MCDU connected"
  (the reason in the "Connection status" box, which reads "MCDU: Connected" over a page). A line key, a slew,
  AIRPORT and CLR say nothing of their own; Left and Right on the screen turn the page, as on those windows. Its
  controls carry their names ("MCDU selector", "MCDU Display", "MCDU Input"). Typing waits for the MCDU's own typed
  line (600 ms a key at most, 150 ms pace) and says it once; an FMS message on the captain's scratchpad line is spoken with the window
  closed, the message alone as the A32NX speaks one (Ctrl+M row "FMS messages"). Since its build of 2026-11-22 the
  display reader gives the MCDU's colours, leaves out the list rows the MCDU hides, and says whether a list has rows
  hidden above or below (`A330Frame.List`, `ListAbove`, `ListBelow`). It sends each new frame once without them
  (moments later, with them), and now and then a frame with a text off the grid (logged once, with the text and its
  place): the window keeps the page it shows meanwhile, for up to 3 s after the last page read,
  then lists only "Reading the captain's MCDU" until a page comes, and takes no message from the scratchpad line of a
  frame without them. The slew keys are never sent past a list's top or end, silently (a press at a list's end does
  nothing, as on the other windows): the A330 counts such presses and the list then seems stuck (seen by the owner on
  ARRIVAL, 2026-11-22); a slew is judged only on a page, waiting up to 1.5 s for one. There is no AI read of the
  MCDU. The pixel reader the window used before (a forced pop-out read by a trained glyph matcher, and its training
  tool) was removed on 2026-11-23 once the owner had checked the new window; it is described in this file's history.
* **MCDU keys:** write 1 to `INI_MCDU1_<KEY>` (the first officer's: `INI_MCDU2_<KEY>`). Verified: DIR PROG PERF INIT DATA FPLAN RADNAV
  AIRPORT MENU FUEL SEC ATC PREV NEXT, letters, digits. Slew keys verified in flight 2026-10-17:
  `UARROW` moves on to later rows (down the F-PLN, a screen down a list), `DOWN` back toward the top.
  The window sends them key for key, as the FlyByWire A320 and Fenix windows do: Page Up and Alt+Up
  send UARROW, Page Down and Alt+Down send DOWN (the owner's ruling, 2026-11-20; until then this window
  had the two swapped). Measured 2026-11-20 on the ground: DECIMAL, SLASH and SPACE type their character;
  PLUS is the +/- key (first press a minus, second press turns it into a plus); CLR deletes a character,
  or a queued message first; OVERFLY marks and unmarks a waypoint. AIRPORT is not a page: it moves the
  flight plan to the destination, then the alternate, then back to the origin.
* **EFB** (plan 07): the tablet is the Coherent view "iniEfbA330", read and driven by
  `Resources/coherent-a330-efb-agent.js` through `CoherentPmdgEfbClient.ForIniA330()` and shown in the shared
  shell, `FbwEfbForm`. One inspector connection a view: hiding the window only pauses polling (`SetActive(false)`);
  the socket stays open until the window is disposed or the aircraft is switched (`CloseEfb`), so close MSFSBA
  before a capture. The agent lists what the page shows, from the page itself.
  - **Pages** (the seven side-bar buttons, the open one marked "(current page)", then the two clocks as times):
    Dashboard (SimBrief import, flight details, the departure and arrival weather updates, METAR search); OFP
    (the downloaded plan, one row a line, separator lines and the scroll buttons dropped); Ground (eleven
    doors with their state, Close all, Loading config, cabin lights, GPU, chocks, covers, jetway, catering,
    luggage, pushback); Payload (the three boxes, Apply load, the Load Sheet and Planned Weight as one row
    each, CG); Panel State (the four cards, as buttons); Take Off (conditions, config, the Performance
    read-outs as text); Options (the seven Settings choices named by their heading, the SimBrief ID, Reset Brake
    Temp). Four overlays are listed alone: the loading dialog (Preparing Aircraft), Enter a ZFW, the throttle
    settings and the runway list ("No runways listed." when the FMS has no departure). Keys stay on a control's
    identity, not its value, so a change updates a row in place. The three full-screen overlays (loading
    dialog, Enter a ZFW, throttle settings) list no side bar or header buttons, so focus starts on their first
    control; the loading dialog opens with one alert, "Preparing Aircraft. Select Loading Speed." Take Off says,
    in one row after each button, where Sync takes its values and that the MCDU must still confirm the speeds
    after Send to FMS ("CONFIRM TO DATA").
  - **How a field takes a value** (measured 2026-11-29, `docs/a330/evidence/07-efb.md`, "How each field takes a
    value"): the Payload boxes act on `keyup` (the agent's set); the METAR box and Enter a ZFW are read when
    their button is pressed; the SimBrief ID is saved on `keyup`; the cabin lights slider acts on `mousemove`.
    The Payload sliders (and the ZFW-mode slider) run their handler only after a mouse-down: nothing the agent
    sends moves them, so they are not offered; the box beside each takes the value. The Take Off boxes are not
    yet proven: Calculate read none of them with no runway, and the runway list is empty until the FMS holds a
    departure. Options choices are a click on the radio; no capture proves a changed setting.
  - **Notices** are notie toasts appended to `<body>`, outside the tablet root, on screen for about 0.5 to
    3.5 s against BA's 600 ms poll (1,500 ms idle). The agent copies each as the page adds it and lists it as
    an alert while shown and for 4 s after, once per appearance. One gone more than 9 s after it first came is
    dropped even if no scrape saw it go (the window hidden), so a reopened window does not read them all at once.
  - **Pictures:** the aircraft on the Dashboard bar, the SimBrief and update icons, the side-bar icons, the
    logo, the battery, the CG marker, the door map and the runway picture are decoration and are not
    listed; the state or figure they sit beside is a text row (each door's own button, "27% - 4.0UP"). The
    runway picture after a computation and a draining battery have not been seen.
  - **Units** are the page's own (kg or lb, m or ft, hPa or inHg, "T", read "tonnes", or "lb x1000" for the
    take-off weight), read beside each box, never converted. When planned ZFW plus fuel passes the page's Max Weight, one row says
    so in the page's unit.
  - **The SimBrief ID box** is masked like a password box ("SimBrief pilot ID, set" or "not set"; the value is
    never listed), as are the `simbrief` and `hoppie` boxes (no capture shows them); typing into it still saves. While it is empty, the Dashboard and Payload imports carry a
    line saying so (the tablet's handlers read the saved ID, so the buttons stay buttons).
  - **Wholesale presses ask first.** The tablet asks nothing: one press of a Panel State card loads the cockpit,
    and Apply Load empties the aircraft (fuel 500 kg) before the loading speed is chosen. BA's listing
    therefore answers a press of a Panel State card, Apply Load, or pushback left, right or aft with one
    alert question, then virtual No and Yes buttons (no element on the page; keys `confirm:*`). No comes first,
    as the shell's focus falls on the first button, and each says what it does ("No, keep the cockpit as it
    is" / "Yes, load Cold & Dark"; "No, do not apply the load" / "Yes, apply the load"; "No, do not push back" /
    "Yes, start the pushback to the left"). Yes presses the original control once (never a greyed-out one), No
    drops it; either way the next listing stamps that control with the answered button's idx, so the focus
    comes back to it. Not asked: pushback STOP, the three loading speeds, chocks and covers ([INI-9]). BA asks
    for the Panel State cards in every case; a tablet that then shows its own `#confirm-box` has it read and
    answered as before, so there the pilot answers twice.
  - **Harness:** `tools/a330-efb-test` (jsdom, the real agent over captured pages). `npm ci`, then `npm test`.
    Capture a fixture with MSFSBA closed (one inspector connection a view) using `tools/coherent-eval.ps1`
    with the agent and `capture.js`; the steps and the redaction rules are in the folder's README. Redaction:
    the credential fields and every typed Options field outside the throttle panel are blanked by
    `capture.js`, which also cuts a downloaded plan to its first 53 lines; the placeholders for the flight,
    airports and registration are put in by hand before committing. `secrets.test.js` fails on a credential,
    and for a plan checks only its length and that its flight line starts with the placeholder.
  - **Door and equipment state** read from the `door-open`/`door-transit` class or the tile's gradient, the
    GPU from `INI_GPU_AVAIL`. The Chocks, Engine Covers and Pitot Covers buttons read what the EFB's own code
    reads: in MSFS 2024 (`L:IS2024` = 1) the SIMULATOR's chocks and covers, `COVER ON:0`, `:1` and `:2` (see
    below); otherwise the aircraft's own `INI_CHOCKS_ENABLED` / `INI_COVERS_ENABLED`, which read 0 in 2024
    even with all three on. The two cover buttons share one element id, so the label tells them apart.
    `A.FIELDS` must have ONE key per element id: an object literal keeps the last duplicate.
* **Camera views (0-based):** ECAM 3, PFD/ND 6, EFB 4/5, captain MCDU 12, F/O MCDU 13, pedestal 22. (The MCDU's
  views were the removed pixel reader's; the MCDU window moves no camera.)
* **MSFS 2024 chocks and covers** (measured 2026-11-19, A330-200 (GE) loaded cold and dark): the
  simulator's own wheel chocks, engine covers and pitot covers (`COVER ON:0`, `:1`, `:2`) were all on
  at the start. With the engine covers on, an engine 2 start (APU bleed, IGN START, master ON) held N2
  at 0 % for 60 s with the starter engaged; with them off, the same start lit at about 12 s and reached
  `ENGINE_2_AVAIL` at N2 58.6 %. The EFB's Ground page shows these three, but its buttons do not
  remove them: in 2024 they send a one-number `K:COVER_SET:n` (recorded from the page on a real
  mouse press of Chocks: `K:COVER_SET:0` = 0), which the simulator ignores, so a sighted pilot
  cannot remove them from this tablet either. What works: writing the state itself from the EFB's
  page (`A:COVER ON:n` = 0 or 1, all three, both ways); `K:COVER_SET` with no index and the target
  state (the chocks only: MSFS 2024's own Ground Services app sends exactly this); and over the
  calculator `<state> <index> (>K:2:COVER_SET)` (`0 0` chocks off, `1 0` on, `0 1` / `1 1` the engine
  covers). `TRIGGER_KEY_EVENT` is not bound in the EFB's page.
* **BA's own chock and cover presses — TEMPORARY ([INI-9]):** while the agent's `A.COVER_REMOVAL` is
  true, pressing Chocks, Engine Covers or Pitot Covers in BA's A330 EFB window writes that cover's
  `A:COVER ON:n` itself (`A.coverPress`, ground only) instead of clicking the EFB's own dead button,
  and the row reads back its new state; the EFB's own "Chocks Removed" / "Covers Set" notices also
  show. Live-tested 2026-11-19 through the agent's press path: all three off and back on. Once BA's
  simulator tablet removes chocks and covers for every aircraft, switch it off: the three rows then
  read as status lines (`static`, not clickable), never as buttons that do nothing.
* **Altimeter STD** (measured 2026-11-19 on the ground, powered, captain's knob): the baro knob's
  input event pressed BY VALUE (`AIRLINER_CPT_BARO_SET_PULL` set 1 then 0) turns `XMLVAR_Baro1_Mode`
  0 → 3 (STD), the PUSH the same way 3 → 0 (QNH); the event's `_Push`/`_Release` action does
  nothing. The Standard button tries the value press first, then the action and the
  `INI_*_ALTIMETER_*_COMMAND` L:vars as fallbacks, and logs which one worked.
* **First Officer (Shift+C):** `FirstOfficer/IniAirbus/` (profile, flows, checklists and the key
  table `IniAirbusKeys`); it writes only through this definition's `HandleUIVariableSet`, starts and
  shuts down the engines itself (masters and mode selector, since 2026-10-28) and leaves the ADIRS,
  flaps, spoilers, parking brake and altimeter STD to the Captain. The engine masters' input event
  `AIRLINER_ENGn_CUTOFF` takes the position by value (measured 2026-11-19: Set 1 ON, Set 0 OFF on
  `INI_MIXTURE_RATIOn_HANDLE`, a repeat leaves it), and the start selector's 2 / 1 is IGN START /
  NORM; a master is still pressed only when the read differs.

## Panel layout

Where the panels come from: `tools/a330-gen/curation.json` is read by the generator
(`tools/a330-gen/generate_a330_map.py`), which writes `MSFSBlindAssist/Resources/a330_control_map.json`.
Never hand-edit the map ([INI-2]). The curation file holds every control's kind, panel, label overrides,
guard, state read and proof, the panel order, and what is left out and why. Besides it, the generator
has three data inputs, and two of them are not in the repository yet:

* `tools/a330-gen/data/input_events.tsv`: the simulator's own catalogue of the aircraft's input events
  (649, captured 2026-11-27). Present.
* `tools/a330-gen/data/control_names.json`: the aircraft's own names for its controls. Not present: it
  needs the private reference's export. Until it lands, today's labels are the generator's own, kept
  as overrides in the curation file.
* `tools/a330-gen/data/procedure_order.json`: the order source, to come with plan 04 Task 6. Not present.

**Sections and panels.** The order is the curation's `panel_order`, which follows the app's other
Airbus aircraft (the FlyByWire A32NX and the Fenix): **Overhead** (Electrical, ADIRS,
APU, Oxygen, Fire, Hydraulics, Fuel, Air Conditioning, Bleed Air, Pressurization, Ventilation,
Anti-Ice, Wipers, Signs, Interior Lights, Exterior Lights, Calls, GPWS, Flight Control Computers,
Cargo Smoke, Recorders, Engine Start), **Glareshield** (FCU, Flight Modes, Captain EFIS, First
Officer EFIS, Warnings), **Main Instrument Panel** (Landing Gear, Brakes, Standby Instrument,
Instrument Switching, Clocks, Display Brightness) and **Pedestal** (Flaps and Speedbrake, Parking
Brake, Engine Masters, ECAM, Weather Radar, Transponder and TCAS, Captain Radio Panel, Captain
Audio, First Officer Radio Panel, First Officer Audio). The definition fills five panels itself (the
curation's `own_panels`): FCU, Flight Modes, Landing Gear, Flaps and Speedbrake and Parking Brake. It also
puts typed fields first in three map panels, named as the A32NX's so MainForm's generic path sends the
stock events: "COM n Standby Frequency" and "COM n Active Frequency" in each radio panel (COM 1, COM 2;
`K:COM_STBY_RADIO_SET_HZ`, `COM2_STBY_RADIO_SET_HZ`, `COMn_RADIO_SWAP`) and "Squawk" in Transponder and
TCAS (`K:XPNDR_SET`), with the aircraft's own frequency rows and the squawk shown beside them. The aircraft
follows all of them (measured 2026-11-28; COM 3, the data radio, follows none). Everything else comes from
the map.

**What is left out, and why.** The curation's `left_out` holds 106 input events, each with its reason. By
group: the FCU window's own buttons, knobs and dials (21: it drives them through press flags, dial
variables and its own presses); the altimeter knobs of both sides (4, pressed by the definition's baro
knob); the autobrake levels (3, pressed by the definition's autobrake row); the parking brake (1, set by
the definition's own control); the flap, speedbrake and gear levers (3, driven through stock events
by the definition's panels); the COM tuning knobs of both radio panels (4, replaced by the typed fields;
their own set turns one step a write, up for a positive value, down for 0 or less); the transponder
keypad (9, which moved nothing; the squawk field replaces it); the cockpit furniture (29, by name: seats,
armrests, blinds, windows, visors, trays, footrests, foot warmers, air vents); the model parts (30, by
name: gear struts and tyres, flight surfaces, the doors, chocks and covers, never written); and the two
thrust levers (the pilot's own hardware). Apart from these, `not_yet_offered` lists 211 catalogued events
that have no row yet (plan 04 Task 5 works through them); `docs/a330/evidence/04-panels.md` lists them by
group and records what the 2026-11-28 survey measured for most of them.

**A key's press.** A push key with `press` is pressed by one input-event set (the radio and audio keys,
master warning and caution, the chronos, AM); others by `_Push` / `_Release`. A key with a `state` reads
it back once after its press: the selected radio, the transmit channel ("VHF 2", "Cabin", "None"), the
chrono ("Running", "Stopped", "Reset"), AM, the ECAM page. The first officer's master keys share the
captain's state variables, so they carry none (the sweep would take the pair for a selector family) and
say "pressed". The radio panels' VOR, LS, ADF, BFO and NAV keys are toggles instead, each with its own
state (`INI_COMM_<key>_CPT` / `_FO`, NAV `INI_CPT_` / `INI_FO_RADIO_MODE`), so they are Off / On combos;
until 2026-11-28 the captain's were push keys, which did nothing. Each audio panel has a reception key
for each of its 16 channels, set by value and read by `XMLVAR_<channel>_<side>_SWITCH_DOWN` (HF 2's is
named `HF2_2`). The volume knobs are not offered: a set stores 0 to 100, but the simulator's COM volume
did not follow.

**`keys.txt`.** `tools/a330-gen/keys.txt` is the committed list of every control's key (349). A key never
changes or disappears: Ctrl+M settings, the First Officer (`IniAirbusKeys`), the FCU plan and the display
windows hold them. A test fails when a regenerated map lacks one.

**`unproven.txt`.** `tools/a330-gen/unproven.txt` lists every position (key, value, label) not yet proven by
an indication the control does not write itself (an E/WD memo, a lower ECAM page, a lamp, or a simulator
variable the aircraft drives). A control's own read proves nothing here: it reads back what was written.
Proven so far: predictive windshear (2026-11-22, in flight, the E/WD memo), north reference (the RMI
heading true at 1, magnetic at 0), the standby baro (standard pressure at STD) and five reception keys
(the simulator's COM RECEIVE 1 to 3 follow the captain's VHF 1 to 3, MARKER SOUND the marker, COM
RECEIVE 2 the first officer's VHF 2), all 2026-11-28; every other pairing of a position's name with its
value is unproven.

**The naming rule** (until the owner rules, plan 04 Task 3): sentence case, the aircraft's abbreviations
as it writes them, a space before a digit that follows letters, and the side first where two rows of a
panel would read alike ("Captain ...", "First officer ..."), or two rows the app announces (the Ctrl+M
list refuses two of one name, and a change made outside the app is spoken by it). Today's labels are still the generator's own,
kept as overrides until the names file lands; the generator does not apply this rule yet.

**The order rule** (to come, plan 04 Task 6): what every flight uses first, in the order the simulator's
procedures first use it; then what is set once; then non-normal and maintenance controls. Today's order
is the cockpit's panels in the A32NX's order.

**The panel sweep.** `tools/a330-gen/PanelSweep` (its README) is a live console tool, not part of the
solution. It drives each planned control through the app's own write decision and routes, reads each
back until it settles, and records a verdict a row; it journals every starting value first and can put
them back (`--restore`). Its deny list keeps it off what cannot be undone or what moves the aircraft.
It ran once, on 2026-11-27 (on the ground, engines off, external power on, 151 units): 172 read-only,
73 toggle, 10 dead, 2 already there; none lagged and no SimConnect call threw. Its main finding is the
push-buttons that toggle (see Mechanisms). What it cannot prove: a position proved by a display (an
E/WD memo, an ECAM page) needs the display reader, which the tool does not use, so those stay
unproven; and a read-only verdict is not a proof. The results, the dead controls and what was not put
back are in `docs/a330/evidence/04-panels.md`.

## Displays

The cockpit displays' text comes from the display reader, a separate program (`A330DisplayReader.exe`)
placed beside the app and built from the team's private reference. Nothing in this repository reads the
displays itself; the app only receives frames (`Aircraft/A330/Display/`, measured in
`docs/a330/evidence/02-reader-client.md` while that folder exists).

* **Lifetime.** `MainForm.IniBuilds.Displays.cs` starts it with the A330 (`StartDisplays`); a switch away
  and the app's exit stop it (`StopReader`); a flight load or a dropped connection sends it `reset`
  (`ResetReader(true)`). It runs without a window in a kill-on-close job, so it ends with the app even
  on a crash, and each app instance has its own. If it exits by itself, or does not answer the app's
  `hello` within 5 s, the client starts it again after 5 s, at most three times in five minutes, then
  reports `Failed`.
* **Protocol** (`A330ReaderProtocol`, version 1): one JSON object a line on its standard input and
  output. The app sends `hello`, `want` (a display and a refresh), `release`, `reset` and `quit`; the
  reader sends its `hello` with its version (another version is `OutOfDate`), its state, frames and the
  MCDU's scratchpad. Nothing but a `hello` is taken before the reader's `hello`. A line the app cannot
  parse is dropped and the first of a run is logged by its length and first key only, never its text. The
  reader's standard error goes to `a330-displays.log`, so it must never write what a pilot typed there.
* **What consumers see** (`IniA330Definition.Displays`, an `IA330Displays`): a frame is a display's drawn
  texts with positions, fonts and, once the reader gives them, colours (spec M14), marked complete or not,
  drawn or not, and whether hidden list rows were left out (spec M15). `Latest` is the newest complete
  frame no older than three refreshes; only it is shown or spoken. `Newest` is any frame, for "reading"
  and "is off". Each owner `Want`s a display with a refresh (250 ms while a window shows it, 1000 ms in
  the background) and `Release`s it; the reader is asked for the smallest. The reader reports `Running`
  only once a display is wanted and found, so with nothing wanted the state stays `Starting`.
* **States in the pilot's words** (`A330ReaderStatus`): "A330 displays starting" and "waiting for the
  aircraft" pass and are never spoken; "unavailable: the display reader is not installed", "no access to
  the simulator", "this simulator version is not recognised yet", "the display reader is out of date" and
  "the display reader stopped" last. A lasting one is spoken once, 30 s after the aircraft became active
  at the earliest, with "The MCDU window cannot read its screen." (`A330ReaderNotice`, through the
  non-interrupting announce); "A330 displays ready" follows once if it then reads.
* **The display window** (`Forms/IniA330/A330DisplayWindow.cs`), the base of every display window: the
  list of `Rows(Latest)`, kept in place every refresh; without a complete frame one status row (the state's
  words, "<Display> is off", "Reading the <display>", and after 30 s "The display reader cannot read the
  <display>"); "Colours not read yet" and "List rows not read yet" above the rows for a window that needs
  them; the cockpit controls under the list (`A330KeyRow`: a button or a list of positions, labelled with
  the control's state, pressed through `PressFromWindow`). After a gap in frames the pilot's row is kept.
  A derived window may list rows of its own while no complete frame has come (`RowsWithoutFrame`), and its
  `Rows` leaves out anything that could be a hidden list row while `HiddenRowsLeftOut` is false. F5
  refreshes, Escape closes; the window never speaks.
* **Tests** build on captured frames (`tests/MSFSBlindAssist.Tests/A330/Fixtures/p02_*.json`, each a
  frame in the protocol's form and nothing else) through the replay source `A330ReplayDisplays`.

## Unverified (needs a flight)
* FMA words for each mode number (`fma.log` has the raw values).
* A/THR, AP1/AP2, LOC and APPR pulses do nothing on the ground — expected, but unproven in the air.
* Parking brake direction (`AIRLINER_PARKINGBRAKE` input 0 = set), landing-light position words,
  dome/wiper labels, several `B:` reads.
* Every panel position except predictive windshear is unproven (`tools/a330-gen/unproven.txt`): the
  2026-11-27 sweep proved no position by an independent indication, only that each read moves (or
  does not) when written.
* MCDU OVERFLY (needs a flight plan).
* The First Officer's engine start and shutdown flows end to end (their writes are measured on the
  ground, see First Officer above).
* Altimeter STD in a climb or descent, and the first officer's knob (measured on the captain's, on
  the ground).

## Probe side effect left in the aircraft
* Probing left RMP 1's NAV backup ON (`INI_RMP1_ILS_STATE`/`VOR_STATE` = 1) and it would not
  toggle back from outside. Press NAV on the captain's RMP to clear it.

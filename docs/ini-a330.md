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
    ADR 1 to 3 and the radio panels' VOR, LS, ADF, BFO and NAV keys, 120 by 2026-11-29: `mode: toggle` with `press` in the map): a
    pick presses once with ONE `SetInputEvent` of the press value (1) and nothing after it, only when
    the control's read is known and differs from the pick. The model behind it, that every
    SetInputEvent to these events is a press whatever the value, fits every result: the full sweep's
    two writes of one value flipped the read and flipped it back, and the 23:05 trial's press of set
    1, a 150 ms hold and set 0 left pack 1 and the captain's flight director where they were. Which
    part was measured on which keys is in `tools/a330-gen/README.md`; the one-set press met the
    simulator on 2026-11-29: the sweep flipped every push-button it reached and flipped it back.
    All 73 started with their input event's own value at 0, whatever the switch showed.
  Conventions (measured, encoded in the map's `positions`): a push-button's input 0 = ON (its
  L:var reads 1; for the push-buttons that toggle the input drives no write), a 3-position switch is
  numbered from the TOP (0 = top), a 2-position switch has 1 = top. Never assume the L:var value
  equals the input value — use `A330ControlMap.InputFor`.
* **The panel map is GENERATED** — `tools/a330-gen/generate_a330_map.py` →
  `Resources/a330_control_map.json` (548 controls), from a differential probe that fired every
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
  `INI_FCU_HDG_VS_COMMAND` (TRK/FPA). V/S pull = SetInputEvent
  `AIRLINER_MCU_VS_PULL` 1 then 0. SPD/MACH and METRIC are input events.
  APPR is the stock `K:AP_APR_HOLD` through the calculator (2026-12-04, in flight: six pulses of
  `INI_APPROACH_BUTTON` armed nothing, the pilot's stock approach key armed LOC and G/S at once; at
  the gate that night `K:AP_APR_HOLD` armed G/S and a second one disarmed it, while the pulse and the
  `AIRLINER_APPR_PUSH` input event, set 1 then 0 or by `_Push`/`_Release`, did nothing).
  `INI_APPROACH_BUTTON` is the APPR button's state (1 while armed), not a press flag. LOC's
  `INI_LOCALIZER_BUTTON` is unproven: on the ground nothing arms LOC (APPR armed G/S alone), so LOC
  waits for a flight.
  What each window shows comes from `INI_FCU_SPD/HDG/ALT_DOT` (the managed dot) and
  `INI_FCU_SPD/HDG/VS_DASHED` (dashes), read in one place (`A330FcuState`; measured at the gate on
  2026-11-20, not yet after a knob press in the air). The panel rows say it ("Speed 250 knots,
  selected", "Speed managed", "V/S dashes"), and a dot's change is called out in the Fenix's words
  ("FCU SPEED Mode: Managed"), as are the autopilots and the autothrust ("FCU AUTOPILOT 1:
  Activated", "FCU ATHR: Off"). A knob turned on hardware is called out once it stops
  (`A330FcuCallouts`, in front of the app's shared FCU value announcer: two quiet once-a-second
  samples, so two to four seconds after the last click); a value BA wrote itself is not called out.
  The Ctrl+P window shows each button's state (`A330FcuAutopilotRows`). The app's automatic autopilot
  engage presses AP 1 only when both autopilots read off (`A330FcuAutopilotEngage`); that press is
  unproven in the air.
* **Flight modes:** the mode numbers in the `INI_*` FMA L:vars, spoken with A330 words (`A330Fma`).
  Six numbers are measured on this aircraft (on the ground, listed in `A330Fma`); every other number
  in its tables is not yet seen on the A330 and needs a flight. An unknown number is spoken as
  "vertical mode N", never guessed; every change is logged raw to `fma.log` so the words can be
  checked after a flight.
* **FCU dialogs** (Ctrl+H/S/A/V) are the Fenix A320's windows (`A330FcuWindowSpec`,
  `IniA330FcuValueWindow`): a value box, the knob's push and pull, and one key more where the window
  has one (heading: HDG-V/S / TRK-FPA; speed: SPD/MACH; altitude: metric altitude). Enter sets the
  value and keeps the window open. `A330FcuEntry` plans the set: heading or track 0-360 (360 is
  written as 0), speed 100-399 knots or Mach 0.10-0.89 (a value under 1 is Mach, and the unit is
  swapped first), altitude 100-49000 to the nearest 100, V/S -6000 to 6000 to the nearest 100, or
  FPA -9.9 to 9.9. The write and its fresh read-back run on the UI thread, and the read-back is what
  is said: "Heading 270", or on a miss "Heading set to 270, not 090.". No EXPED (this aircraft has
  no such input event).
* **ECAM pages** (`INI_ECAM_ACTIVE_PAGE`): ENG 1, HYD 2, EL/AC 3, EL/DC 4, BLEED 5, COND 6,
  PRESS 7, FUEL 8, APU 9, F/CTL 10, DOOR 11, WHEEL 12, STS 14; CRUISE 13 shows by itself in the climb.
  What the windows read: "ECAM" under Displays.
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
  frame without them. Since 2026-12-01 the page also stays through a gap in the frames (as long, while the reader runs
  and the display has not gone off), and for as long as the frames without them hold the very texts of the page shown
  (that frame is the page: before, a page left alone flipped to "Reading" and back wherever the reader could not sort
  its frame again, and a screen reader said each flip); a frame with no text on it (an MCDU without power still draws,
  dark) lists "Captain's MCDU is off". The display reader of that day, 1.0.1, sorts a frame in a fraction of the time
  (older ones failed on a slower computer or a faster simulator) and no longer reports the aircraft cold and dark in a
  simulator just started as "not recognised"; 1.0.2 also reads an MCDU left on one page right after it starts (1.0.1
  could list "Reading" for it until its page changed once); 1.0.3 (2026-12-03) sorts the F-PLN at cruise near the end
  of the route, which 1.0.2 never did (a pilot's report: 118 frames in 30 s, none sorted). Its log's first line says
  its version. Since 2026-12-03 frames the reader has not sorted no longer start the window's 30 s "cannot read" count
  again (they did, and such a page listed "Reading" for good): it runs from the last page shown, a frame as read with
  the page's very texts counting as one. The slew keys are never sent past a list's top or end, silently (a press at a list's end does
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
* **Altimeter STD** (measured on the ground, powered: the captain's knob on 2026-11-19, the first
  officer's on 2026-11-20): the baro knob's input event pressed BY VALUE
  (`AIRLINER_CPT_BARO_SET_PULL` set 1 then 0) turns `XMLVAR_Baro1_Mode` 0 → 3 (STD), the PUSH the
  same way 3 → 0 (QNH); `AIRLINER_FO_BARO_SET_PULL` and `_PUSH` do the same to `XMLVAR_Baro2_Mode`;
  the event's `_Push`/`_Release` action does nothing. The Standard button presses each knob once, by
  value, towards the opposite of the captain's mode, reads both modes back and names a side that did
  not follow (`A330FcuAltimeter`); the action and the never-measured `INI_*_ALTIMETER_*_COMMAND`
  L:vars are no longer sent. A typed QNH (Ctrl+B) is written to altimeters 1, 2 and 3 and all three
  are read back; that 2 is the first officer's and 3 the standby's is not measured yet. In STD the
  aircraft holds `KOHLSMAN SETTING MB` at 1013.25 (2026-12-04, in flight), so a typed QNH made in
  STD first pushes both knobs out of it with the Standard button's presses, as the Fenix's window
  does, and the read-back says "Standard is still selected" before any value check.
* **Parking brake direction** (measured 2026-11-20, and on 2026-11-29 on the A330-300 on the ground by
  its proof): the definition's own control sets `AIRLINER_PARKINGBRAKE` by value, input 0 sets the brake
  and 1 releases it; `INI_PARKING_BRAKE_STATUS` and the E/WD's PARK BRK memo followed.
* **First Officer (Shift+C):** `FirstOfficer/IniAirbus/` (profile, flows, checklists and the key
  table `IniAirbusKeys`); it writes only through this definition's `HandleUIVariableSet`, starts and
  shuts down the engines itself (masters and mode selector, since 2026-10-28) and leaves the parking
  brake, the altimeters and the FMS to the Captain (the ADIRS, flaps and ground spoilers became its
  own once measured, `docs/a330/evidence/06-first-officer.md`). Since the owner's ruling of
  2026-12-03 it is the FlyByWire A32NX First Officer on this aircraft: the A32NX's steps, in its order
  and its words, with the panels keeping the aircraft's own labels (the engine masters aside: "The
  naming rule", below), plus the A330's own controls: the engines start 1 then 2 and After Start, not
  Engine Start, sets the selector back to NORM; external
  power B goes on after A; the dome goes dim after start; Preflight checks the setup (landing
  elevation, trim tank, anti-skid, the switching panel put right; FADEC ground power and trim tank
  feed checked only, with a Captain reminder, since they are guarded); the cockpit door is locked
  before start and unlocked at shutdown (the door's own read, `INI_COCKPIT_DOOR_OPEN`, proves it);
  the lighting scenes set the integral and flood knobs; Approach turns the runway turn-off lights on
  and wing anti-ice off, After Landing sets the selector to NORM, and Securing switches the strobe
  and nav and logo lights off. The door switch's spring-back to NORM and the transponder system
  selector are still to measure. The engine masters' input event
  `AIRLINER_ENGn_CUTOFF` takes the position by value (measured 2026-11-19: Set 1 ON, Set 0 OFF on
  `INI_MIXTURE_RATIOn_HANDLE`, a repeat leaves it), and the start selector's 2 / 1 is IGN START /
  NORM; a master is still pressed only when the read differs.

## Panel layout

Where the panels come from: `tools/a330-gen/curation.json` is read by the generator
(`tools/a330-gen/generate_a330_map.py`), which writes `MSFSBlindAssist/Resources/a330_control_map.json`
(553 controls in 50 panels). Never hand-edit the map ([INI-2]). The curation file holds every control's
kind, panel, tier, guard, state read and proof, the panel order, each panel's control order, the naming
tables and overrides, and what is left out and why. `tools/a330-gen/README.md` describes every field and
every check. The generator has three data inputs, all in the repository:

* `tools/a330-gen/data/input_events.tsv`: the simulator's own catalogue of the aircraft's input events
  (649, captured 2026-11-27). Every event in it is a control or is in `left_out`.
* `tools/a330-gen/data/control_names.json`: the aircraft's own strings for its controls (a title and the
  position strings). Every label of the map comes from it, through the naming rule below.
* `tools/a330-gen/data/procedure_order.json`: the simulator's own procedures, in the order a flight meets
  them. It places each panel's first controls (the order rule below).

**Sections and panels.** The order of sections and panels is the curation's `panel_order`. It follows the
app's other Airbus aircraft (the FlyByWire A32NX and the Fenix), with a few panels the A330 adds.

* Overhead, 25 panels: Electrical, ADIRS, APU, Oxygen, Fire, Hydraulics, Fuel, Air Conditioning, Bleed Air,
  Pressurization, Ventilation, Anti-Ice, Wipers, Signs, Interior Lights, Exterior Lights, Calls, GPWS,
  Flight Control Computers, Cockpit Door, Evacuation, Cargo Smoke, Recorders, Engine Start, Maintenance.
* Glareshield, 5 panels: FCU, Flight Modes, Captain EFIS, First Officer EFIS, Warnings.
* Main Instrument Panel, 6 panels: Landing Gear, Brakes, Standby Instrument, Instrument Switching,
  Clocks, Display Brightness.
* Pedestal, 14 panels: Flaps and Speedbrake, Parking Brake, Flight Controls, Engine Masters, ECAM,
  Weather Radar, Transponder and TCAS, Captain Radio Panel, Captain Audio, First Officer Radio Panel,
  First Officer Audio, Third Radio Panel, Third Audio, Printer.

The definition fills five panels itself (the curation's `own_panels`): FCU, Flight Modes, Landing Gear,
Flaps and Speedbrake and Parking Brake. They are listed in `panel_order` and may hold no map control;
the Landing Gear's eight map controls (the gravity gear covers and handle among them) keep the order of
`controls`. The definition also puts typed fields first in four map panels, named as the A32NX's so
MainForm's generic path sends the stock events: "COM n Standby Frequency" and "COM n Active Frequency"
in each of the captain's and first officer's radio panels (`K:COM_STBY_RADIO_SET_HZ`,
`COM2_STBY_RADIO_SET_HZ`, `COMn_RADIO_SWAP`) and "Squawk" in Transponder and TCAS (`K:XPNDR_SET`). The
aircraft follows all of them (measured 2026-11-28). COM 3, the data radio, follows none, so the Third
Radio Panel has no typed field. The fourth is "Pitch Trim" in Flight Controls, as the Fenix's (plan 13):
the cockpit's degrees as the MCDU writes the THS (down 2.0 to up 14.0), rounded to a tenth, written as one
calculator line `n (>B:AIRLINER_ELEVATORTRIM_Set)` with n the share of 16384 of 35 of those degrees (1 for
0, since exactly 0 is ignored), read back from `ELEVATOR TRIM POSITION` and said as the Fenix says it
("Pitch trim set to up 4.4"), or where the trim is when it did not get there, with "On the ground the
stabilizer needs blue or yellow hydraulic pressure." when it did not move at all. `ELEVATOR TRIM POSITION`
is 0.4 of the trim the cockpit shows (`A330PitchTrim.ToCockpit`; measured 2026-12-01 against the lower
ECAM's F/CTL page: 1.76025 at 4.4 UP, and 2060 set it), so the read-back, the "Stabilizer trim" row and the
shared trim call-out all multiply it by 2.5; the field as first landed took one for the other, and a typed
4.4 set 11.0 UP. Everything else comes from the map.

**Controls.** Of the 553 controls, 311 are selectors, 144 are buttons, 74 are continuous controls and 24
are status read-outs (the cockpit door's state among them: "Cockpit Door: Closed" or "Open", from
`INI_COCKPIT_DOOR_OPEN`, as the Fenix's Cockpit Door panel says it; plan 13). By write mode: 283 set a position by value, 139 are momentary keys, 126 are
toggles (124 of them push-buttons the aircraft toggles, pressed by one input-event set; since 2026-12-01
ISIS LS, ISIS Bugs and both PFD/ND transfer keys among them, which did nothing as push keys) and five write
their own calculator line (the APU START line; the rudder trim's two nudges, the simulator's own
`RUDDER_TRIM_LEFT` and `RUDDER_TRIM_RIGHT`; and the standby baro's two steps, below). Every control's id
is its input event, as the simulator names it. A read-out with no event, the two nudges and the two
steps use their own keys. Keys are listed in `tools/a330-gen/keys.txt` (554: every control's, and one
retired, below).

**The standby baro** (plan 13, measured 2026-12-01 in flight). Standby Instrument offers "ISIS Baro Inc"
and "ISIS Baro Dec" (`A330_ISIS_BARO_INC`, `_DEC`), as the Fenix's ISIS panel does, each one pulse of the
aircraft's own `INI_ISIS_BARO_PLUS_COMMAND` or `INI_ISIS_BARO_MINUS_COMMAND`: one step of the standby
altimeter's setting, 0.3125 hPa (about 0.01 inHg), saying "pressed". The read-out "ISIS Baro"
(`A330_ISIS_BARO`, the stock `KOHLSMAN SETTING MB:3`) shows it in both units, as the instrument draws it
("1021 hPa, 30.15 inHg"). The knob's own input event is left out: its `_Inc` and its `_Dec` both lower
the setting. The altimeter window (Ctrl+B) sets all three altimeters by value.

**What is left out, and why.** The curation's `left_out` holds 124 input events, each with its reason.
Every other event in the catalogue is a control. By group:

* The FCU window's own buttons, knobs and dials: 22. The window drives them through press flags, dial
  variables and its own presses.
* The altimeter knobs of both sides: 6. The definition's baro knob presses the pull and push events; the
  knob's turn is set by the altimeter window.
* The autobrake levels: 3. The definition's autobrake row presses them.
* The parking brake: 1. The definition's own control sets it.
* The flap, speedbrake and gear levers: 3. The definition's panels drive them through stock events.
* The COM tuning knobs: 6. The typed fields replace the captain's and first officer's four; the third
  VHF's two move nothing, because the simulator's COM 3 events do not.
* The transponder keypad: 9. It moved nothing, and the squawk field replaces it.
* Cockpit furniture: 29, by name. Seats, armrests, blinds, windows, visors, trays, footrests, foot
  warmers and air vents have no system to offer.
* Model parts: 30, by name. Gear struts and tyres, flight surfaces, the doors, chocks and covers are
  never written; the EFB and GSX handle doors, chocks and covers ([INI-9]).
* The two thrust levers: the pilot's own throttle hardware drives them.
* Ten the 2026-11-29 survey found doing nothing a pilot uses: the cockpit door's own key (its effect is
  not known), the two oxygen mask stowage doors, the maintenance computer's key and its cover (the key
  may start a maintenance test), and the five door locks (not the cockpit's controls).
* The standby baro's knob: 1. Both of its own steps lower the setting, so the panel's two steps pulse
  the aircraft's plus and minus commands instead (above).
* The pitch trim wheel: 1. The Flight Controls panel's typed Pitch Trim field sets it (above). It moved
  nothing measurable on 2026-11-28; on 2026-12-01, with both engines running, a set moved the stabiliser.
* The rudder trim knob: 1. It is spring-loaded: a set away from CENTER keeps trimming (about 2 degrees a
  second, measured 2026-11-29 with the hydraulics on, until CENTER), so a selector that stays where a pick
  puts it would keep trimming (Claude's ruling after the whole-plan review, 2026-11-29). Its key,
  `A330_RUD_TRIM`, is retired. The rudder is trimmed instead as on the A32NX and the A380: Flight Controls
  offers "Rudder Trim Left" and "Rudder Trim Right" (`A330_RUD_TRIM_LEFT`, `_RIGHT`), each one press of the
  simulator's own `RUDDER_TRIM_LEFT` or `RUDDER_TRIM_RIGHT`, which the aircraft's trim answers (about 0.55
  degrees a press), saying "pressed"; the read-out "Rudder Trim" (`A330_RUD_TRIM_POS`, the aircraft's
  `RUDDER_TRIM_ACTUAL_ANGLE`, negative nose left) in the A32NX's words ("Neutral", "Left 0.6 degrees");
  and the reset key, now pressed by one set of its input event (its `_Push` and `_Release` did nothing).
  The trim runs only with hydraulic pressure: with external power and the ADIRS alone it stayed at 0.

**Guards.** 41 controls are covers: each is named as `guard` by the switch it covers, sits just before
that switch, and carries `open`, the value of its open position. The app finds a cover by these fields,
never by its label. A cover is silent and not in the Ctrl+M list. What the measurements found:

* The aircraft itself holds three selectors behind their guards: the trim tank feed, the landing gear
  system switch and the pressurization manual valve selector. With the guard's variable at 0 the selector
  moves nothing; at 1 it moves.
* Every other cover has no interlock: its switch moved with the cover at either value. Which cover value
  is closed was never told by the aircraft, so BA refuses no write for a closed guard (Claude's ruling of
  2026-11-29, the owner's to reverse): the refusal would rest on an unproven pairing and could refuse an
  open guard.
* The left and right gravity gear extension guards sit behind the gravity gear's outer guard (Landing
  Gear). They move only while it is open, so a pilot opens the outer guard first.

**A key's press.** A push key with `press` is pressed by one input-event set (the radio and audio keys,
master warning and caution, the chronos, AM, and since 2026-12-01 the clock's Chronometer and Reset keys,
whose `_Push` and `_Release` did nothing); others by `_Push` / `_Release`. A key with a `state` reads
it back once after its press: the selected radio, the transmit channel ("VHF 2", "Cabin", "None"), the
chrono ("Running", "Stopped", "Reset"), AM, the ECAM page, and the clock's chronometer ("Running",
"Stopped", from the read-out "Chronometer State", `INI_CHRONO_RUNNING`; the aircraft publishes no clock
time, only whether its timers run). The first officer's master keys share the
captain's state variables, so they carry none and say "pressed". A key of a family (keys sharing one
state) carries `selects`, the value its press gives that state, and the app reads it instead of the
key's label. The radio panels' VOR, LS, ADF, BFO and NAV keys are toggles, each with its own state, so
they are Off / On combos. Each audio panel has a reception key for each of its 16 channels, set by value
and read by `XMLVAR_<channel>_<side>_SWITCH_DOWN` (HF 2's is named `HF2_2`). The volume knobs (16 on
each of the three audio panels) and the two loudspeakers, 50 in all, are continuous controls, 0 to 100 in
steps of 10, said in percent: a set stores 0 to 100 in the knob's own variable. What the value does in the
simulator's own audio is not known (its COM volume did not follow, 2026-11-28). Three
pairs of keys read one variable (both EFB power keys, both EFB brightness rockers, both autoland keys):
the first is the variable's row and the second a silent copy.

**`keys.txt`.** `tools/a330-gen/keys.txt` is the committed list of every key the map has ever had (554).
A key never changes or disappears: Ctrl+M settings, the First Officer (`IniAirbusKeys`), the FCU plan and
the display windows hold them. A test fails when a regenerated map lacks one. A control that must go is
listed in `retired_keys` with its commit and reason (one so far: `A330_RUD_TRIM`, the rudder trim knob,
left out above).

**Controls not every A330 has** ([INI-10], [FO-27], 2026-12-03). The map is generated from the
A330-200's catalogue (649 input events). The A330-300 (RR) lists 647 and lacks six of the map's
controls: the centre tank pumps L and R, the centre transfer, and the three cargo air temperature
controls (`AIRLINER_FUEL_CTR_L`, `_CTR_R`, `_CTR_XFR`, `CARGO_AIR_TEMP1`, `CARGO_AIR_TEMP_MODE`,
`CARGO_TEMP_PRESEL`). Its four extra events (`UNKNOWN_DOOR3L`, `3R`, `4L`, `4R`) are model parts the
map never writes. Every other control is the same on both. Once the simulator's list of input events for
the loaded aircraft is complete, a control whose event it lacks is left off the panels, and the log's
Info line ("A330") names each one left out. The First Officer leaves out only the centre tank pumps: its
centre pump steps pass without a word, and the fuel pump lines read the wing pumps alone. Until the
list is complete every control is shown, as before. The A330-300 (GE) is known only by its count (647).

**`unproven.txt`.** `tools/a330-gen/unproven.txt` lists every position (key, value, label) not yet proven
by an indication the control does not write itself (an E/WD memo, a lower ECAM page, a lamp, or a
simulator variable the aircraft drives). A control's own read proves nothing here: it reads back what was
written. The map has 778 positions; 55 are proven and 723 are listed. Proven so far, by control:

* Predictive windshear (2026-11-22, in flight: the E/WD memo PRED W/S OFF).
* 2026-11-28: north reference (the RMI heading), the standby baro (standard pressure at STD) and five
  reception keys (the simulator's COM RECEIVE 1 to 3, MARKER SOUND and the first officer's COM RECEIVE 2).
* 2026-11-29, on the ground, by the cockpit's own indications: seat belts, no smoking ON, the landing
  lights, strobe ON, nose light Off, the transponder's three positions, the TCAS selector's three, weather
  radar Off, the captain's wiper Off, crossbleed SHUT, left outer fuel pump (both positions), storm
  lights Dim, the trim tank feed and its cover, the pressurization valve selector's cover, the landing
  gear system cover and the gravity gear's outer cover.
* 2026-11-29, evening: the dome light's On and Off (the simulator's dome lights), the dome brightness
  selector's Bright, the FM selector's Norm (the E/WD memo FM SWTG shows at either end) and the cockpit
  door lock's Unlock and Lock (the door opens at 0 and closes at 2: the aircraft's strings say the
  reverse, so these two are named by the measurement). The same measurement proves the cockpit door
  read-out's Closed and Open (`INI_COCKPIT_DOOR_OPEN`, offered by plan 13).
* 2026-12-01, in flight: Clock Run's Run and Stop (the aircraft's `INI_ET_RUNNING` reads 1 at Run and 0
  at Stop). The aircraft publishes no clock time, only whether its timers run.

**The naming rule** (the owner's ruling of 2026-11-29, "same as the Fenix"): every name is the aircraft's
own text, written the way the Fenix A320's rows write theirs. A control's label is its title in
`control_names.json` and a position's label its string there, each through the rule in
`tools/a330-gen/README.md` ("Names"):

* A space goes between a letter and a digit that follows it ("ADIRS1" is "ADIRS 1").
* Each word is looked up in one of three `naming` tables: `expand` spells it out as the Fenix's own row
  names do (53 words; "F/O" is one, read as one word, as "FO": "First Officer"), `keep` keeps it as the
  aircraft writes it (97), `words` writes it in Title Case (171). Never add an expansion the Fenix does not
  write.
* Where two rows of a panel, or two rows of the Ctrl+M list, would read alike, the side comes first
  ("Captain ...", "First Officer ...").
* A string that names an action ("PRESS", "PULL", "SET ...") is never a label; today's state word stays.
* A label that differs from the aircraft's text is an override (62 label overrides, and 479 position
  overrides on 216 controls) with the aircraft's own string and a reason the generator allows. A read-out
  the aircraft has no string for keeps its label the same way, and so do the rudder trim's two nudges.
* Where the owner rules another name, the override says so with the date. The engine masters (the
  owner's ruling of 2026-12-11) are the Fenix's "Engine 1 Master" and "Engine 2 Master", not the
  aircraft's "ENG1 MASTER CUTOFF": "Master Cutoff: On" can be heard as fuel cut off, the opposite.
* Pairings the aircraft's strings put in doubt (the FM selector's two ends, the EFIS DMC selectors, the
  INT/RAD switches) keep their labels and are listed in `docs/a330/evidence/04-panels.md` for a look in
  the cockpit; those whose label the aircraft's position string does not say are also in the generated
  `tools/a330-gen/pairings.txt`, with the north reference and the cockpit door lock, whose crossed strings
  the measurement settled.

**The order rule** (the BlueBird 757's, [INI-2]): inside a panel the map lists three tiers.

* Tier 1 (140 controls), what a procedure of the simulator's own moves, in the order the procedures first
  use them. A switch's left and right (or 1 and 2) sit together.
* Tier 2 (254), what is set once or as needed: tests, display options and read-outs.
* Tier 3 (156), non-normal, emergency and maintenance controls.

A guard sits just before its switch, in its switch's tier. One exception, the ruling of 2026-11-29 (the
owner's to reverse): in Fire, the fire handles (each just after its guard) and the agents come before the
fire tests, and in Warnings the master warning and master caution keys come first, so those two panels
run tier 3, then 1, then 2. The reason is the 757's: a key pressed on a panel's first control during a
fire is then no test bell. The order of the sections and panels does not follow the procedures: it stays
the A32NX and Fenix order. A match between a procedure item and a control that rests on recall places
nothing. Each control's tier and the item that placed it are in `docs/a330/evidence/04-panels.md`
("Order").

**The panel sweep.** `tools/a330-gen/PanelSweep` (its README) is a live console tool, not part of the
solution. It drives each planned control through the app's own write decision and routes, reads each
back until it settles, and records a verdict a row; it journals every starting value first and can put
them back (`--restore`). Its deny list keeps it off what cannot be undone or what moves the aircraft.
It ran on 2026-11-27 (on the ground, engines off, external power on, 151 units): 172 read-only,
73 toggle, 10 dead, 2 already there; none lagged and no SimConnect call threw. A second full sweep on
2026-11-29 (197 controls, every one put back, no SimConnect exception) confirmed the one-set press. Its main finding is the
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
  reports `Failed`. `Failed` is not for good (since 2026-12-01): a display newly wanted (a window opened)
  or a flight reload gives the program a new run with a full restart budget, not within 5 s of its last
  end, and never from a timer (`RunAgainIfFailed`). `NotInstalled` and `OutOfDate` stay final for the run.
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
  non-interrupting announce; a stopped reader's also says "Open the MCDU window again to restart the
  reader."); "A330 displays ready" follows once if it then reads.
* **The display window** (`Forms/IniA330/A330DisplayWindow.cs`), the base of every display window: the
  list of `Rows(Latest)`, kept in place every refresh; without a complete frame one status row (the state's
  words, "<Display> is off", "Reading the <display>", and after 30 s "The display reader cannot read the
  <display>"); "Colours not read yet" and "List rows not read yet" above the rows for a window that needs
  them; the cockpit controls under the list (`A330KeyRow`: a button or a list of positions, labelled with
  the control's state, pressed through `PressFromWindow`). Through a gap in the frames the last complete
  frame's rows stay for 3 s (`HoldFrameMs`, since 2026-12-01; `Rows` is called with that frame again at each
  refresh), while the reader runs and the display has not gone off; after a longer gap the pilot's row is kept.
  A derived window may list rows of its own while no complete frame has come (`RowsWithoutFrame`), and its
  `Rows` leaves out anything that could be a hidden list row while `HiddenRowsLeftOut` is false. F5
  refreshes, Escape closes; the window never speaks.
* **Tests** build on captured frames (`tests/MSFSBlindAssist.Tests/A330/Fixtures/p02_*.json` for the displays,
  `p08_ewd_*.json` and `p08_sd_*.json` for the ECAM, each a frame in the protocol's form and nothing else)
  through the replay source `A330ReplayDisplays`.

### ECAM

The two ECAM displays (780 x 780 pixels each) are read as texts; the code is in `Aircraft/A330/Ecam/`, the
windows in `Forms/IniA330/`, the measurements in `docs/a330/evidence/08-ecam.md` while that folder exists
(2026-12-11, Rolls-Royce A330-200; the coloured captures of 2026-11-20 are the GE aircraft's). A row carries the
display's own characters: nothing formats a number, so no culture reaches a row. Rows come only from complete
frames. The reader of 2026-12-11 gives these two displays no colour (spec M14), so a frame with none says no
colour word anywhere; the windows list "Colours not read yet" above the rows meanwhile (`NeedsColours`).

* **E/WD page** (`A330EwdPage.From`, `A330EwdLayout`): a frame is the upper part (baseline under 530: the engine
  block, thrust limit, flaps, fuel on board) and the message area (baseline 530 and over; the lowest upper text
  is at 505, the first message line at 557). The message area is split at x 400: the left area's lines start at
  x 22, the right area's at x 528. A line is the texts within 12 pixels of its first text's baseline (left
  pitch 30.5, right 28), cut into one stretch per colour (the frame's colour word of each text, `A330EcamLine`);
  a blank text is no line and takes no line number. An item line (an action or checklist line: led by a space
  or a dash, or holding a run of dots) is marked `IsItem`. A title and its fault are two texts on one baseline,
  so they join into one line when their colour is the same. `SELF TEST` anywhere in the frame sets `SelfTest`.
* **E/WD values:** an upper text is read as a lower ECAM text is (`A330EcamInk`, one helper for both displays):
  trimmed of spaces at both ends, dropped when blank after trimming, and placed at its first non-space
  character, so a padded value (" 1.528") finds its label and a blank in the engine block is no value. The
  message lines are not trimmed before the item rule: a leading space marks an item line. The engine block
  draws no label as text, so a value is named only by the label table
  (`A330EwdLabels`: baseline within 8 pixels and x range): thrust limit, flex temperature, flaps, and on the
  Rolls-Royce layout EPR, EGT, FF, N3 and N1; each entry names the variable that read the same (the table
  is in the evidence file). The Rolls-Royce layout is told by the fuel flow unit `LBS/H` at baseline 262, x
  under 160 (the GE layout draws `KG/H` once, at baseline 396), so no engine entry is applied to a GE frame.
  Fuel on board is the text left of `KG` or `LBS` at baseline 493 (unit under x 300). Every other upper text
  is listed as drawn with its place (`A330EcamPlace`: the display's thirds, "Upper left" to "Lower right",
  "Centre" for the middle): the `XX` of engines that are off, the flap letters and the GE engine fields.
  The ECAM font draws the degree sign as `!` (`49!C`): `A330EcamCharacters` shows it as `°`.
* **E/WD window** (`A330EwdWindow`, `A330EwdText`): rows in order: the named engine rows (a value row reads
  "EPR: 1.052, 1.048", FF with its unit after it), "Fuel flow unit: <unit>" when the unit is drawn and no FF row
  is named (the GE layout: "Fuel flow unit: KG/H"), the unlabelled texts with their place, "FOB: 141060 LBS",
  then "Left: ..." and "Right: ..." one row to a screen line, "Left: none" when an area is empty. The colour
  rule (spec D8): a message line says its colour whenever the frame has one, green included
  ("Right: PARK BRK, green"); the upper values (engine rows, unlabelled texts, FOB) say it after a space only when it
  is not one of the normal colours, green, white or cyan ("XX amber"): one set for both displays
  (`A330EcamColours`), the lower ECAM's. The E/WD has no row for values shown as symbols: its values are drawn as
  text, its flap and slat setting too ("Flaps: 1+F"). Keys under the list: T.O CONFIG, CLR, RCL, STS, EMER CANC,
  ALL (a press is not refused for the emergency cancel guard). Output Alt+E opens it (`ReadDisplayUpperECAM`);
  when the reader cannot read (`EcamWindowOpens` is false for not installed, no access, not recognised, out of
  date) the key reads the display with the AI from camera view 3 instead, and `Failed` still opens the window (a
  newly wanted display gives the reader a new run).
* **Lower ECAM page** (`A330SdPage.From(frame, activePage)`): the page is the one `INI_ECAM_ACTIVE_PAGE`
  says shows (`A330SdPageId`, numbers above), because the variable changes before the display draws the new
  page. The title is known by its words, never by its size (size 35 titles at baseline 40-50, WHEEL's at 115;
  APU N, EGT and the CAB PRESS values are drawn at the same size); HYD and COND draw none and take their key's
  name. While the frame still draws the page before (no title, or another title), the list shows the new
  page's title alone and no lines. A frame is the lines above baseline 690 and the permanent band below. A
  line is the texts within 8 pixels of its first text's baseline; a text joins the cluster before it when the gap
  is at most 1.25 of the advance of the text before it (a value and its unit measured 0.1-1.2, a label and its
  number 0.8-1.1, the wheel and spoiler digits 1.5-1.7), so each value reads with its unit, and a unit drawn
  inside its value's x range joins that value's name (the EL/DC page's V and A). A name, when the table has one,
  is listed before the value ("N2: 94.5, 92.0"); every other text reads as "<place>: <text>". A unit
  entry ("Fuel used unit") is folded into its value's row ("Fuel used: 610, 560 LBS") and says no colour.
  Every known page but STATUS ends its lines, after its own rows and before the band, with one row, "Not read:
  values shown as symbols" (`A330SdPage.SymbolsNotRead`): which values a page draws only as needles, arcs, flow
  lines or symbols is not established and no variable is yet proven for any of them. There is no such row on
  STATUS, on a frame of the page before, on a self-test frame or while no page is known.
* **Lower ECAM self test:** a frame with a text holding `SELF TEST` is listed with no title row and every text
  above baseline 690 as an unnamed row with its place, by the same line and cluster rules but with no names,
  then the band; the page-before rule does not apply to it (constructed in a test: no capture of the system
  display's self test exists).
* **Lower ECAM labels** (`A330SdLabels`): the page, baseline (within 8 pixels) and x range of each value the
  display draws without a label, each proven on 2026-12-11 by a variable that read the same, except "Fuel used
  unit" (the unit drawn under the fuel used values) and the EL/AC page's APU generator entries (proven on the
  APU page by the same variables, the EL/AC fixture showing the same values); the proof stands in the comment of
  each entry. Named: ENG (N2, fuel used, oil quantity, oil pressure, oil temperature, N1 /
  N2 / N3 vibration), EL/AC (the APU generator's load, voltage and frequency, IDG temperature), EL/DC (the
  three batteries' voltage, TR 1 and TR 2 current), BLEED (pack temperature), PRESS (landing elevation, cabin
  altitude), FUEL (fuel on board), APU (the generator's load, voltage and frequency, bleed pressure, APU N and
  EGT), CRUISE (oil quantity, N1 and N2 vibration, landing elevation, cabin differential pressure, cabin
  vertical speed, cabin altitude). The ENG names hold on the Rolls-Royce layout only, told by a value at
  baseline 502-518 (the N3 vibration, x 150-600), which the GE layout does not draw; CRUISE names apply on both
  layouts (only the Rolls-Royce one was captured). Not named, listed with their place: the WHEEL page's brake
  temperatures and tyre pressures (no variable reads them), the digits on the WHEEL and F/CTL pages, the
  F/CTL, HYD, COND, DOOR/OXY and STATUS values, the other BLEED and EL/DC values, the PRESS page's cabin
  vertical speed and differential pressure (0 on the ground proves nothing), the CRUISE page's fuel used and
  zone temperatures, the FUEL page's tank quantities, and the ENG page on the GE layout. A value is never
  named by a guess: a new entry needs a variable that reads the same, and goes in the evidence with it.
* **Most labels and units on both displays are graphics**, not texts, and the reader gives only texts. So a
  value is named only by a label the display draws as a text or by an entry proven as above; what has no
  variable to prove it against (the brake temperatures, the tyre pressures) stays listed as drawn.
* **The permanent band** (the bottom of every page, read as the Fenix system display window reads it, with CG
  after it): "TAT °C" (baseline 700, x under 250), "SAT °C" (731, under 250), "UTC" (731; the hour at x 300-380
  and the minute at 390-460, joined as `12:51`; both are needed), "GW <unit>" (700; value at x 500-700, the unit
  `LBS` or `KG` after x 700) and "CG %" (731, from x 580). Any other band text follows with its place. The TAT is
  drawn cut to the degree, so it can differ by under 1 from the variable.
* **System display window** (`A330SdWindow`, `A330SdText`): rows are the title (none on a self test), the
  lines, then the band. The colour rule (spec D8): green, white and cyan are the normal colours (values, titles
  and labels, units; `A330EcamColours`, the set the E/WD's values share) and are not said; any other colour is
  said after the text, and a unit says none. Keys under the list: the page keys in page-number order (ENG to
  WHEEL; CRUISE has no key, it shows by itself), then STS, ALL, CLR, RCL. The C/B key is left out: measured
  2026-12-11, it left the page as it was. Output Alt+S opens it (`ReadDisplayLowerECAM`), with the same
  fallback as Alt+E. The page number is read from the map's status control `A330_ECAM_PAGE`; unread, no page
  is known and nothing is named.
* **E/WD call-outs** (`A330EcamAnnouncer`, `IniA330Definition.EcamCallouts.cs`, rows in
  `A330CalloutRows.Ecam`): three Ctrl+M rows, "E/WD warnings", "E/WD cautions" and "E/WD memos". The first update
  of the ECAM phase (`A330_ECAM_PHASE`, never spoken itself) starts the watch: a UI timer at 1000 ms
  (`McduWatchRefreshMs`) and, while a row is unmuted, the E/WD wanted from the reader at that refresh; all three
  muted lets the display go and says nothing, and unmuting wants it again with a silent first page. Each tick
  takes the newest complete frame not already taken, and its page reaches the announcer only when the page
  before it had the same lines in both areas (two agreeing readings). The window being open does not pause the
  call-outs; the window never speaks. A switch away stops the watch; a flight reload or reconnect makes the next
  page silent.
* **How a line is called out** (`A330EcamAnnouncer.Next`): a line is its area, text and colour, counted as a
  multiset and never by its line number, so a line that moves up is not new; item lines are never tracked. A
  new line is classed once. A right-area line is a memo whatever its colour (T.O INHIBIT and LDG INHIBIT are
  magenta), or with none. A left-area line goes by its colour (red a warning, amber a caution, green or white a
  memo, any other colour never said); with no colour, it is a warning with the master warning lit, a caution
  with the master caution lit, else a memo (the lamps are read from the panel's state rows
  `A330_MASTER_WARN_LT` and `A330_MASTER_CAUT_LT`, as they were at either of the two readings). The sentence
  is the Fenix's: the line's text, then ", " and the colour word when the frame has one ("ENG 1 FIRE, red"). The
  order: new warnings, new cautions, cleared lines, new memos. A warning or caution gone for 4.5 s
  (`ClearHoldMs`) says "<text> cleared"; back before then it says nothing. A memo gone for that time is
  forgotten silently. The first page, the first after a reset and the first after a `SELF TEST` page set what is
  present and say nothing. A muted row's lines are not spoken and are still tracked. The first new warning that
  is still there interrupts; nothing else does.
* **ECAM call-out key** (`ToggleECAMMonitoring`, `ToggleEcamCallouts`): mutes the three rows together when
  any is unmuted, else unmutes them, saves the settings and says "E W D monitoring disabled" or "E W D
  monitoring enabled" (the A320's and A380's words).
* **Known limits:** a master lamp lit through a flight reload or a reconnect reads unlit until it changes (the
  call-outs read the panel's last seen state; it matters only while the frames carry no colour). A flashing
  line, if the display draws one, would keep two readings from agreeing and hold the call-outs back while it
  shows (not measured). Once frames carry colour, a line whose colour changes is said as new and, 4.5 s later,
  "cleared" (its colour is part of a line's identity; an old memo line is forgotten silently). Without colour, a
  line that appears while a master lamp is already lit takes that lamp's class, so a memo appearing while a
  caution is left standing is said as a caution and later "cleared". A memo with a countdown
  ("IR IN ALIGN 6 MN") is said again each time its number changes. Without colour, a cyan action line with no
  dots and no indent ("ATC COM VOICE ONLY") is not known to be an item. For a moment after a page key, HYD and
  COND frames cannot be told apart (neither draws a title). Values the lower ECAM shows only as symbols are not
  read (the "Not read: values shown as symbols" row). Not measured with the engines running or the aircraft
  flown: the E/WD after T.O CONFIG, with the STATUS reminder, a caution on the Rolls-Royce aircraft; DOOR/OXY
  with a door open; STATUS with an inoperative system; every page on the GE aircraft.

## Unverified (needs a flight)
* FMA words for each mode number (`fma.log` has the raw values).
* A/THR, AP1/AP2, LOC and APPR pulses do nothing on the ground — expected, but unproven in the air.
* 715 of the map's 766 positions are unproven (`tools/a330-gen/unproven.txt`). The 2026-11-27 sweep proved
  none by an independent indication; the 2026-11-29 measurements and the earlier ones proved 51 (the
  list under `unproven.txt` above). Every other pairing of a position's name with its value stands on the
  aircraft's own strings and the probe, and is not seen in the cockpit.
* The pairings the aircraft's strings put in doubt: the FM selector's two ends, the EFIS DMC selectors and
  the INT/RAD switches. None shows anything on the E/WD, the SD, either ND or either MCDU menu, or in the
  simulator's intercom and radio variables (measured 2026-11-29, evening; `docs/a330/evidence/04-panels.md`).
* MCDU OVERFLY (needs a flight plan).
* The First Officer's engine start and shutdown flows end to end (their writes are measured on the
  ground, see First Officer above).
* Altimeter STD in a climb or descent (both knobs are measured on the ground, see Altimeter STD
  above).

## Probe side effect left in the aircraft
* Probing left RMP 1's NAV backup ON (`INI_RMP1_ILS_STATE`/`VOR_STATE` = 1) and it would not
  toggle back from outside. Press NAV on the captain's RMP to clear it.

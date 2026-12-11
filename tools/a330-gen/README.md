# a330-gen

Generates `MSFSBlindAssist/Resources/a330_control_map.json`, the iniBuilds A330 (MSFS 2024) panel
map, from `curation.json`. The generator holds no control data: it loads the curation file, checks
it and writes the map. Never hand-edit the JSON: change `curation.json` and rerun.

    python tools/a330-gen/generate_a330_map.py
    python -I -m unittest discover -s tools/a330-gen -p "test_*.py"

Python 3, standard library only. Every path resolves from the file's own location.

## Files

- `curation.json`: every control, the map's order, and everything the checks need.
- `keys.txt`: every key the map has ever had, one a line. A key never disappears (see below).
- `data/input_events.tsv`: the simulator's input-event catalogue (captured 2026-11-27, plan 04 Task 1
  Step 2). First line: the capture's date and the simulator's version. Then one `name<TAB>hash` line
  per event. It is committed: when it is missing the generator stops with an error before writing
  anything.
- `data/control_names.json`: the aircraft's own strings (2026-11-29): for each of its controls, by its
  key, the `title` its tooltip shows and its `positions` (position key to string). Every label of the
  map comes from here (see "Names" below); `test_data_files.py` checks its shape.
- `data/procedure_order.json` (plan 04 Task 6): the simulator's own procedures (its tablet's Checklists page, MSFS 2024,
  captured 2026-11-20), in the order a flight meets them: `{ "procedures": [ { "id", "controls" } ] }`, each with its
  id and the map's keys its items act on, in the items' order, each once a procedure. No item text: how each item was
  matched, the items with no control, the missing controls and the unsure matches are in
  `docs/a330/evidence/04-panels.md` ("Order"). `test_data_files.py` checks its shape and that every key is in
  `keys.txt`; each panel's tier 1 follows it (`control_order`, below).
- `unproven.txt`: GENERATED on every run, never hand-edited: one line per offered position whose
  `proven` is false, `key<TAB>value<TAB>label`, sorted by key then value, under a `#` header. A test
  checks that the committed file equals what the curation implies.
- `pairings.txt`: GENERATED on every run, never hand-edited: one line per offered position whose label the
  aircraft's own string for that position does not say (a position override whose reason ends "listed for the
  sweep", see "Names"), `key<TAB>value<TAB>label<TAB>proven or unproven<TAB>the aircraft's string`, sorted by key
  then value, under a `#` header. A test checks that the committed file equals what the curation implies; no test
  reads `docs/a330/`, whose evidence file keeps the same list for people.
- `generate_a330_map.py`, `test_generate_a330_map.py`.

## curation.json

- `panel_order`: section name to the list of its panels, both in the map's order (the order of the
  app's other Airbus aircraft: the overhead first in the A32NX's order, then the glareshield, the main
  instrument panel and the pedestal).
- `own_panels`: panels the definition fills itself (the FCU, the flight modes, the flap, gear and
  parking brake controls). They are listed in `panel_order` and may be empty; any other panel with no
  control is an error.
- `control_order` (plan 04 Task 6): section to panel to the keys of its controls, in the map's order
  inside that panel; every panel but an own panel has one, listing each of its controls once (an own
  panel's map controls, the Landing Gear's, keep the order of `controls`). The map holds the sections
  and panels in `panel_order`'s order, each panel's controls in this order. Inside a panel: tier 1, in
  the order the simulator's own procedures first use them (`data/procedure_order.json`), one item's left
  and right, or 1 and 2, together; then tier 2, then tier 3, each in the order of `controls` (a test
  checks); a guard just before the switch it covers, in its switch's tier. The rule is the
  BlueBird 757's, with its one exception (the generator's `TIER_THREE_FIRST`, a test pins it;
  the ruling of 2026-11-29, the owner's to reverse): the Fire panel lists its fire handles
  (each just after its guard) and agents before the fire tests, and Warnings its master warning
  and master caution keys first, so tier 3, then 1, then 2 there, "so a key pressed on the
  panel's first control during a fire is no test bell" (`docs/b757.md`). A match that rests
  on recall, never seen in the sim, places
  nothing: the item is a question for the owner. Each control's tier and the item that placed it are
  in `docs/a330/evidence/04-panels.md` ("Order"). `panel_order` does not follow the procedures (the
  A32NX/Fenix order stays, [INI-2]).
- `controls`: an object of every control; a guard's entry sits just before its switch's. Its id is the
  control's input event, as the simulator names it (`AIRLINER_...`); a control with no event (a
  read-out, or an `rpn` key that sends one of the simulator's own events: the rudder trim's nudges) uses
  its own key as the id. Fields:
  `key` (never changes), `section`, `panel`, `tier` (1, 2 or 3, never written to the map: 1, what a
  procedure moves, with the guard of a guarded one; 2, what is set once or as needed, tests, display
  options and read-outs; 3, non-normal, emergency and maintenance), `kind` (`select`, `button`, `continuous`, `status`),
  `mode` (`set`, `push`, `toggle`, `rpn`), `read`, `positions`, and any extra the map carries
  (`press`, `lamps`, `holdMs`, `rpn`, `notes`, `min`, `max`, `step`), written to the map in the
  curation's order.
  A `toggle` with `press` (and no `rpn`) is a push-button the aircraft toggles: a pick presses it
  once, with ONE set of its input event to `press`, and only when its `read` is known and differs from
  the pick. Nothing is sent after that set: every set to these events is a press, so a release would
  be a second press. A `release` field is refused. Its positions' `input` values drive no write; they
  stay for the record. A `toggle` with an `rpn` (the engine masters) writes that line with `{value}`.
  A position is `{ "value": what the read shows, "input": what to send, "name": the key of the
  aircraft's string for this position ("0", "1", "ON", "OFF"), "proven": bool }`; the generator writes
  that string as the position's label (see "Names"). Where the aircraft has no string for the position
  (a read-out), `name` is the read value as a string. `proven` is true only where an indication the
  control does not write itself followed the name (see `proof`). `proof` names that indication:
  `{ "kind": "ewd_memo" | "sd_page" | "lamp" | "simvar" | "measured", "text": ..., "when": the position
  at which it shows, "measured": date }` (`measured`: a one-off measurement its text describes, which
  the sweep does not repeat; `sd_page` names the page by its number, `page`). The map carries `proof`
  and each position's `proven`.
  Further optional fields, written to the map after all the others in this order: `guard` (the key
  of the guard control, the cover over this switch; the guard's own row stays, just before it; the app
  finds a cover by this field, never by its label), `state` (a button: the variable its press changes;
  absent when the press shows nothing readable), `selects` (a key of a family, the keys sharing one
  `state`: the value its press gives that state, one the state's read-out names; null where it gives no
  single one, ECAM ALL; every family key has it, and the app reads it instead of the key's label),
  `open` (a cover: the value of its open position; every cover has it),
  `unit` (a continuous control: `{ "name", "min", "max" }`, input `min..max` of the control maps
  linearly onto the unit's `min..max`; the aircraft's own range), `pressesToCycle` (a multi-press
  key: how many presses bring it back to where it began; the two chronos, 3), `proof`.
  `names` (optional, never written to the map): the control's key in `data/control_names.json` where
  it is not its input event without `AIRLINER_` (the 27 covers the aircraft writes under another key,
  e.g. `ELEC_IDG1_GAURD`, `CPT_NAV_GLASS`). A `names` the file lacks is refused.
  `hint` (optional, never a field of the map): a short note the generator appends to the label in
  parentheses, "Label (hint)": a continuous control's scale ("0 cold, 50 mid, 100 hot", as shipped), a note
  ("the MCDU reader needs it on", "silence"), a read-out's unit ("feet").
- `naming`: the naming rule's three tables (see "Names"): `expand` (word to `{ "word", "fenix" }`),
  `keep` and `words` (lists of words in capitals).
- `name_overrides`: key to `{ "label", "aircraft_says", "why" }`: a label that replaces the aircraft's
  title. `aircraft_says` is the aircraft's own string, exactly (null only where it has none; null
  where it has one is refused, as is an override without `why`). The `why` begins with one of the
  reasons the generator allows (`OVERRIDE_REASONS`), any other is refused:
  - "the aircraft has no string" / "the aircraft lists no string": a read-out, or a position with none;
  - "the aircraft's string names the action": PRESS, PUSH, "SET ...", OPEN/CLOSE GUARD;
  - "two rows would read alike ([VAR-1])", "the aircraft's titles do not say which compartment
    ([VAR-1])" (the forward and bulk cargo temperatures, whose titles do not tell them apart), and "the
    aircraft's titles do not say which device ([VAR-1])" (the EFB power keys, both titled POWER ON/OFF:
    "Captain EFB Power On/Off");
  - "the aircraft's key ...": the aircraft pairs a position otherwise (kept, listed for the sweep);
  - "the aircraft's title names another control or is not a cockpit word" (Claude's ruling,
    2026-11-29): allowed only with a measured basis named in the why ("...; measured <date>: ...");
  - "the owner's ruling of <yyyy-mm-dd>: ...": the owner ruled another name, dated, with what was
    ruled (the engine masters, 2026-12-11: the Fenix's "Engine 1 Master", since "Master Cutoff: On"
    can be heard as fuel cut off).
- `position_overrides`: key to position name to `{ "label", "aircraft_says", "why" }`, the same way:
  allowed where the aircraft has no string for the position, where its string names an action
  (`PRESS`), or where it pairs the position otherwise (kept and listed for the sweep, below). Two
  positions of one control never read alike.
- `left_out`: input event to the reason the map does not offer it: the events the definition's own
  code presses (the FCU window, the baro knobs, the autobrake levels, the parking brake), those a
  typed field or a lever row replaces, cockpit furniture and model parts by name, and the ones the
  2026-11-29 survey found doing nothing a pilot uses (plan 04 Task 5), and the rudder trim knob, which
  the simulator's own trim events replace (below). The MCDU keys' events are added when the catalogue
  gives their names.
- `retired_keys`: key to the commit that removed it (by its subject: a commit cannot name its own hash) and
  the reason. One so far: `A330_RUD_TRIM`, the rudder trim knob (2026-11-29, below).

Plan 04's `not_yet_offered` list (events no control or `left_out` entry accounted for yet) and its
allowance in the generator are gone: Task 5 offered or left out every one of them. A curation that holds
the list again is refused.

## Checks (a failure names the offending event or key)

- Catalogue (`data/input_events.tsv`, which must exist): every event in it is a control or in
  `left_out`; no event is both; a control or left-out event the catalogue lacks is refused; every
  `left_out` entry has a reason; a `not_yet_offered` list is refused.
- Keys: a key in `keys.txt` that no control carries must be in `retired_keys`.
- A key repeated inside one object of `curation.json` is refused when it loads (a plain JSON load
  would drop the first silently); a `name_overrides` or `position_overrides` entry for a key no
  control carries, or for a position name the control lacks, is refused.
- Duplicate keys, a control without a label, a position without a label, an empty panel that is not
  an own panel, and a control in a panel `panel_order` does not list are refused.
- Names (below): a word of a used string in no table (or in two), a position string that names an
  action without its override, an override whose `aircraft_says` is not the aircraft's string, that
  gives no `why` or a reason the rules do not allow, two positions of a control with one `name` or one
  label, a hint with parentheses, and two rows reading alike are refused.
- Fields: a family key without `selects` (or with a value its read-out does not name), a cover without
  `open`, and either field on any other control are refused.
- Order: a control without a tier (1, 2 or 3); a panel but an own panel without its `control_order`;
  one that misses, repeats or names a control not in it; a `control_order` for an own panel or for a
  panel `panel_order` does not list; a guard not just before its switch or of another tier; and a tier
  after a higher one (in the Fire and Warnings panels, out of the order 3, 1, 2) are refused. The tests also check that tier 1 is what `data/procedure_order.json`
  names (and the guards over those), in its first-use order.

## Names

The owner's ruling of 2026-11-29, "aircraft's words, Fenix style": every name is the aircraft's own
tooltip text, written the way the Fenix A320's rows write theirs. A control's label is its `title` in
`data/control_names.json`, a position's label its string there, each through the naming rule:

1. Numbers set apart: a space between a letter and a digit that follows it ("ADIRS1" -> "ADIRS 1",
   "BAT1/BAT2" -> "BAT 1/BAT 2"). Nothing else is split or joined; the aircraft's stray spaces go.
2. Each word (a run of letters) is looked up, whatever its case, in one of the `naming` tables:
   `expand` spells it out as the Fenix A320's own row names do (each entry names that row, which must
   be a `DisplayName` of `FenixA320Definition*.cs` and write the word: "BAT" -> "Battery", row
   "Battery 1 Switch"; an `expand` word may join runs of letters with a slash, "F/O", which is then
   read as one word: the aircraft's F/O is its FO, "First Officer", by Claude's ruling after the
   whole-plan review; by Claude's ruling of 2026-11-29 BRT, STP and HPA cite a Fenix position
   word instead, "Bright", "Stop", "hPa", and IN/HG, THRT, ABV, BLW and TURB stay as written, the Fenix
   writing no spelled-out word for them); `keep` keeps it as the aircraft writes it (IR, ADIRS, APU,
   ECAM, ...: those the Fenix also keeps in capitals, and those it has no row for); `words` writes it
   in Title Case
   ("MODE" -> "Mode"; NAV and ATT too, as the Fenix writes the IR mode "Off, Nav, Att"). Every word
   of every string the map uses is in exactly one table. Never add an expansion the Fenix does not
   write.
3. Side first where two rows would read alike: where two controls of one panel, or two rows of the
   A330's Ctrl+M list (its selectors and its read-outs with named positions, the covers aside), would
   get one label, the side comes first ("Captain ...", "First Officer ...", from the event's own CPT_ /
   FO_ or the panel's side), or else the event's own word that tells them apart (the isolation
   valves' FWD, AFT, BULK). It is a `name_overrides` entry with the aircraft's title and the reason
   "two rows would read alike ([VAR-1])"; what follows the side is the title by the rule.
4. A position string that names an action ("PRESS", "PUSH", "PULL", "TURN", one starting "SET ",
   "OPEN/CLOSE GUARD") is never a label: a `position_overrides` entry keeps today's state word, with
   that string and the reason "the aircraft's string names the action; today's state word kept". A
   title that is only an action (the RAT cover's "OPEN/CLOSE GUARD") keeps today's label the same way.
5. A read-out, or a position the aircraft lists no string for, keeps today's label by an override with
   `aircraft_says: null` and a reason saying the aircraft has none; a read-out's labels are written in
   Title Case too ("IRS 1 Aligned"), and the system display page's positions in the words of the ECAM
   keys that select them ("ECAM Engine" selects the page "Engine").

A position's `name` was paired by meaning with its label when the strings arrived (the aircraft's
"ATT" with "Attitude", "CLOSED" with "Closed"; a push-button whose two strings are both PRESS: On or
Auto is "ON", Closed is "ON" for a cover as the aircraft's other covers write it, else value 1 is
"ON"). Where the aircraft's string for a position says something else (its key 0 says "TRUE" where
the app's value 0 is Magnetic), or the app offers a position the aircraft does not list, the label is
kept by an override whose reason ends "listed for the sweep", and the pairing is listed in the
generated `pairings.txt`, a test checks (and, for people, in `docs/a330/evidence/04-panels.md`,
"Pairings to check in the sim"). Never move a label to another value to make it agree.

## Adding a control

Add its entry to `controls` with its panel's others (with `names` if the aircraft writes it
under another key, its `tier`, and each position's `name` its key in the aircraft's strings), add its
key to its panel's `control_order` at its place (by its tier; tier 1 where the procedures first use it,
and in `data/procedure_order.json`), add any new word
to a `naming` table, add an override only where the rules above allow one, add its key to `keys.txt`,
regenerate, and run the tests. The event must be in the catalogue. `keys.txt`'s guard, the
toggles' press and the panels' order also have C# tests (`A330ControlMapTests`), since CI runs the C#
suite and not these Python tests.

## Measurement history

The aircraft is a streamed, encrypted package, so nothing is read from its files. Every control is
one of the aircraft's own FS2024 input events (SimConnect EnumerateInputEvents, 649 of them). Reads
and positions were measured live on 2026-10-16 by a differential probe: set the input event, snapshot
all 1,936 INI_* L:vars the panel-state file names, record what moved, put it back. The raw output is
not kept.

Conventions the probe found (do not "correct" them by intuition):

- A push-button's input is the opposite of its L:var: input 0 = pushed in (on/auto, light off) and the
  L:var reads 1 (PACK 1, the batteries, generators, bleeds, hydraulic pumps, PRIMs/SECs). Superseded on
  2026-11-27 for 73 push-buttons (PACK 1, the generators, bleeds, hydraulic pumps and PRIMs/SECs among
  them): they toggle, each set of their input event is a press, and their input event's own value says
  nothing about their state (see below).
- A three-position switch numbers from the top: 0 = the top position (strobe ON, no-smoking ON, nose
  light T.O., annunciator light TEST); a two-position switch has 1 = the top (beacon ON).
- A momentary key (ECAM page keys, master warning/caution, calls, agents) ignores a raw value: it is
  pressed with the event's own `_Push` / `_Release` actions (`mode: push`).
- Where a switch moves no L:var at all (probe heat, the centre tank pumps, the wipers...), its read is
  the input event's own value (`B:EVENT`): the app subscribes to it.

Deliberately not probed (dangerous to toggle with engines running) and taken from their current
values and the HubHop preset set instead: engine masters, engine start selector, ADIRS, IR/ADR, fire
handles and agents, IDG, RAT, gear lever, parking brake. Their positions follow the conventions above.

Measured since:

- 2026-11-19, on the ground: the engine masters' Set takes the position by value (1 ON, 0 OFF, read on
  INI_MIXTURE_RATIOn_HANDLE; a repeated Set leaves it where it is) and the start selector's Set 2 / 1
  is IGN START / NORM; an engine 2 start with APU bleed reached ENGINE_2_AVAIL at N2 58.6 %. The
  masters were added 2026-10-28 for the First Officer's engine start; the write presses only when
  INI_MIXTURE_RATIOn_HANDLE differs from the pick, passing the pick as the Set's value.
- APU START is the aircraft's own start command, written directly (`mode: rpn`). Measured 2026-10-28:
  the input event's `_Push`/`_Release` reached nothing (pressed twice with the master ON and the flap
  open, the APU never started), while writing `1 (>L:INI_APU_START_BUTTON_CMD)` started it at once
  (the WASM consumes the command and latches INI_APU_START_BUTTON; again 2026-11-19: AVAIL about 63 s
  later). The START legend is that latch, never the command, which reads 0 again within a frame.
- 2026-11-22, in flight: INI_WX_PWS_SWITCH and the input event both read 1 while the E/WD showed the
  amber memo PRED W/S OFF; after writing 0 both read 0 and the memo went. So predictive windshear
  0 = Auto, 1 = Off. The control reads back what was written, so a read of its own variable never
  proves its names.
- 2026-11-27 21:29, on the ground (MSFS 2024 1.9.24.0, the A330-200 VIP (GE), external power on), by
  the panel sweep through the app's own route (SimConnect SetInputEvent by hash): 73 push-buttons
  toggle. Writing the same input value twice flipped the read back. Every one started with its input
  event's own value at 0, whatever the switch showed. Two patterns:
  - 64 of them: SetInputEvent(1) with the event at 0 flipped the read (in about 100 ms), and
    SetInputEvent(1) again, with the event at 1, flipped it back. The put-back then sent
    SetInputEvent(0) twice, and after the second the read was at its start. The put-back sends a second
    write only when the first did not leave the control at its start (its input event's own value and
    its read both back); which of the two was not back after the first is not recorded.
  - 9 of them (the six engine-feed fuel pumps, crew oxygen and both flight directors):
    SetInputEvent(0) with the event at 0 flipped the read, and again flipped it back. The put-back
    found them at their start and sent nothing. Nothing else was sent to them.
- 2026-11-27 23:05, the same flight, a trial of two of them (`--only A330_CPT_FD,A330_PACK1`): the
  press by value then built (SetInputEvent(1), a 150 ms hold, SetInputEvent(0)) left both reads
  where they were: `dead` on pack 1 (one of the 64) and on the captain's flight director (one of the
  9).

  The one model that fits every result: every SetInputEvent to these events is a press (one flip),
  whatever the value. It reads the 64's two sets of 1 and the 9's two sets of 0 as two flips, the
  64's put-back (two sets of 0) as two flips, and the 23:05 press (a set of 1, then a set of 0) as two
  flips that cancelled. It is a model: on each key only the parts above were measured. An earlier
  reading of the 64's put-back ("the first set of 0 changed nothing") overlooked the put-back's rule
  above, and the 23:05 trial rules it out. These controls are now `mode: toggle` with `press: 1` and
  no release: a press is ONE set of 1, sent only when the control's read is known and differs from
  the pick. Their `read` and their positions' value and name pairing are unchanged; their positions'
  `input` values drive no write. The one-set press met the simulator on 2026-11-29 (below): the panel
  sweep pressed each of them once and back.
- 2026-11-29 (MSFS 2024, the A330-300 (GE); the earlier measurements were on the A330-200 VIP), on the
  ground with the engines off, the batteries and external power A on, the ADIRS in NAV. The aircraft lists
  647 input events (the catalogue holds 649); 328 of the map's 332 controls were reached. The method: the
  app's own write route (the panel sweep) and calculator writes, every L:var the aircraft has diffed before
  and after each write, the display reader's E/WD, lower ECAM and ND frames (the PFD gave no frame), and
  the simulator's own variables. What it found:
  - Push-buttons the sweep never wrote, pressed by hand through the app's route: the batteries 1 and 2 and
    the APU battery (from Off, cold; the read settled in 2.1 to 2.3 s), external power A and B, the three
    IRs and the APU master (100 ms). One write flipped the read and a second identical write flipped it
    back, so they take the 73's shape (`mode: toggle`, `press: 1`; their positions' `input` kept for the
    record). They stay in the sweep's deny list. Put back by two writes each.
  - The full sweep (197 controls of 198, every one put back): the one-set press flipped and flipped back
    every push-button it reached, in about 100 ms each; three selectors the map wrote by value toggle the
    same way: `A330_NORTH_REF`, `A330_ISIS_BARO_STD` and `A330_NWS_TOWING` (`mode: toggle`, `press: 1`).
    Two controls, VHF 1's selected radio and transmit, were already where the sweep would have put them
    and were not written.
  - The chronos step 0 Reset, 1 Running, 2 Stopped and back to 0: `A330_CHRONO` and `A330_FO_CHRONO`
    carry `pressesToCycle: 3` (the sweep's put-back pressed once and left the chrono at 2).
  - The sweep stopped at master caution: it started at `INI_MASTER_CAUTION_ACTIVE` 1 (the FCMC 2 FAULT
    caution) and the press cleared the light, which cannot be put back. `A330_MASTER_WARN` and
    `A330_MASTER_CAUT` join the deny list (master warning had no warning active to press).
  - Reads that were the control's own input event and have an aircraft variable: the captain's altimeter
    unit reads `XMLVAR_BARO_SELECTOR_HPA_1` (0 at IN/HG, 1 at HPA); the first officer's
    `XMLVAR_BARO_SELECTOR_HPA_2` exists (1 at rest like the captain's; not written). The captain's wiper
    reads `CPT_WIPER_SWITCH` (it follows 0, 1 and 2); the first officer's `FO_WIPER_SWITCH` exists (0 at
    rest; not written). Values and position names are unchanged.
  - Proofs (the `measured` kind carries the by-hand ones): seat belts at 1 show the E/WD memo SEAT BELTS
    (both positions proven); no smoking at 0 shows NO SMOKING and `INI_NO_SMOKING_ON` 1, gone at 2 (position
    0 proven; 1, Auto, not tried); the landing lights read LIGHT LANDING 1 at 1 (both); the strobe reads
    LIGHT STROBE 1 at 0, and Auto on the ground and Off both read 0 (position 0 proven); the nose light reads
    LIGHT TAXI 1 at T.O. and Taxi, 0 at Off (Off proven); the transponder's TRANSPONDER STATE:1 reads 1, 5
    and 4 at 0, 1 and 2 (all three); the TCAS selector: `INI_TCAS_TA` 1 only at 1, `INI_TCAS_TARA` 1 only at
    2, both 0 at 0 (all three, by `INI_TCAS_TARA`); the weather radar system: the ND shows WX and its gain line
    at 0 and 2, not at 1 (Off proven; systems 1 and 2 not told apart); the captain's wiper:
    WIPER_ANIMATION_CPT runs at 1 and 2 and stops at 0 (Off proven); the left outer fuel pump:
    `INI_OUTER_TANK_LEFT_PUMP_ON` follows it (both); the crossbleed, with only the APU's bleed on: SHUT (0)
    raised `INI_PACK2_FAULT` and OPEN (2) cleared it (position 0 proven); the parking brake: input 1 gave
    `INI_PARKING_BRAKE_STATUS` 0 and the PARK BRK memo went, input 0 gave 1 and the memo came back (input 0
    sets it and 1 releases it; the parking brake is the definition's own control, not in the map). The storm lights switch (0 STORM,
    1 BRT, 2 DIM by the aircraft's tooltip) dims `INI_POTENTIOMETER_7` from 100 to 30 at 2 only. Not proven:
    the dome switch (`CTL_TOGGLE` moves only `INI_DOME_LIGHT_SWITCH`, 0, 1 and 2, and no light variable moved;
    the aircraft's strings name only 0 ON and 1 OFF), the captain's EFIS DMC (`INI_EFIS_DMC_NORM_STATE`
    follows 0, 1 and 2, nothing else moved), the clock's RESET (`_Push` / `_Release` moved nothing). The left
    fuel pump's SD FUEL page text and pack 1's SD BLEED text did not change.
  - A cover's input event takes 0 and 1 and moves no variable at all. AC ESS FEED, RAM AIR, FUEL TK XFR,
    INR TK L, the green electric pump and FADEC 1 each moved and came back with one press each with the
    cover at 0, and AC ESS FEED and RAM AIR also with it at 1: the aircraft has no interlock on these.
    Nothing tells which cover value is closed (its own strings say OFF = open, ON = closed; the map's
    position 0 is Closed). Ruling (Claude's, the owner's to reverse): BA does not refuse a write
    while a guard reads closed, because the refusal would rest on an unproven pairing and could refuse an
    open guard. The plan's guarded-switch refusal ("<name>: guard closed") is not built. Three guarded
    selectors do interlock: with the guard's variable at 0 the selector moved nothing, with it at 1 it moved
    (trim tank feed, the landing gear system switch, the pressurization manual valve selector; their guards
    `INI_TRIM_TANK_SELECTOR_GUARD`, `INI_LDG_SYS_SWITCH_GUARD` and `INI_CAB_PRESS_VALVE_SEL_SWITCH_GUARD`,
    0 closed, proven by the refusal).
  - Lamps: every lamp and status variable the map reads was 0 or 1 in two full dumps (one after the full
    sweep); the annunciator light test moved no lamp variable; DIM moved only `INI_GENERAL_LIGHT_MULTIPLIER`
    (to 0.3). The multi-state status rows (`INI_BRAKE_SYSTEM`, `INI_ECAM_ACTIVE_PAGE`,
    `INI_SELECTED_RADIO_FO`) have their positions. No lamp needs a value rule ("On", "Off", "Flashing"), so
    none was written.
  - A survey of 190 events the map did not offer yet moved other variables the app does not write: the DCDU
    and EFB brightness rockers jump the brightness (DIM to 0, BRT to 100), and the cockpit door lock
    switch left `INI_COCKPIT_DOOR_OPEN` at 1. Measured that evening, each from NORM: a set of 0 opens the
    door and a set of 2 closes it, so 0 is UNLOCK and 2 is LOCK, the reverse of the aircraft's strings; the
    door lock stays in the sweep's deny list (a put-back to NORM leaves the door as it is).
- Plan 04 Task 5 offered the survey's events (the list and how each reads: `docs/a330/evidence/04-panels.md`,
  "Task 5, the rest"). What a pilot should know about some of them:
  - The DCDU BRT/DIM rockers are by value (0 DIM, 1 NEUTRAL, 2 BRT), but the aircraft acts on the move: DIM
    drops the DCDU's brightness to 0 and BRT raises it to 100, and NEUTRAL leaves it where it is. So a pick is
    left on NEUTRAL by the pilot once the DCDU is as bright as wanted. The EFB brightness rockers the same (0 BRT,
    1 OFF, 2 DIM). All four are in the sweep's deny list.
  - Two selectors can read one variable. Three pairs do: both EFB power keys toggle `INI_EFB_STATE`, both EFB
    brightness rockers set `INI_EFB_BRIGHTNESS_SWITCH`, and both autoland keys toggle
    `INI_AUTOLAND_LIGHT_TEST`. The app makes the first the variable's row and the second a silent copy
    (`IniA330Definition.Panels.cs`), so a change is said once.
  - The rudder trim knob (`AIRLINER_RUDDER_TRIM`, NOSE LEFT, CENTER, NOSE RIGHT) is spring-loaded in the aircraft:
    a set away from CENTER keeps trimming the rudder (about 2 degrees a second, measured with the hydraulics on).
    Offered first as a selector (`A330_RUD_TRIM`, never written), it would have stayed where a pick put it, so
    after the whole-plan review (2026-11-29) it is in `left_out` and its key is retired. Measured that evening, with
    the hydraulics on (the trim does not run without them): the simulator's own `RUDDER_TRIM_LEFT` and
    `RUDDER_TRIM_RIGHT` step the aircraft's trim about 0.55 degrees a press, and `RUDDER_TRIM_ACTUAL_ANGLE` reads it
    (degrees, negative nose left). So Flight Controls offers the A32NX's and the A380's: two `rpn` keys with no input
    event, "Rudder Trim Left" and "Rudder Trim Right" (`A330_RUD_TRIM_LEFT`, `_RIGHT`), and a read-out, "Rudder
    Trim" (`A330_RUD_TRIM_POS`), which the definition words ("Neutral", "Left 0.6 degrees"). The reset key
    (`A330_RUD_TRIM_RESET`) ignores its `_Push` and `_Release`; any one set of its input event resets the trim, so
    it carries `press` 1.

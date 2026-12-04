# Plan 03 evidence: the MCDU on the display reader

Two sessions, both MSFS 2024 (`FlightSimulator2024.exe` 1.9.24.0) with the A330-200 (GE):

- **2026-11-20, on the ground**, cold and dark to a programmed MCDU (KATL to KMCO, typed by Claude, flight number
  MSF773): the captain's MCDU frames the plan's "Measured on 2026-11-20" section describes. The fixtures
  `p03_*.json` (eighteen) are some of them, the frame alone (drawn text, positions, fonts, colours), with
  `"hiddenRowsLeftOut": true` added because those frames held the screen's rows only. No page that holds the
  owner's own route or anything the owner typed was made a fixture (spec section 4).
- **2026-11-22, in flight**, the display reader 1.0.0 (protocol 1): reads of both MCDUs and the lamps, and on the
  first officer's MCDU only a few keys through the calculator path, put back as found (the owner had said that day:
  "The sim is also up and in flight if needed").

## Task 1: the grid

The geometry of `A330McduGeometry` (a text's first character at Left 22 + column x 16.87, its baseline at Top 43 +
row x 25.85, nearest cell, half-way to the lower one) was checked against every captured frame of the captain's MCDU
of 2026-11-20 (142 frames, the owner's pages included; checked, not committed): every text starts inside the 14 rows
and 24 columns, and no two texts claim one cell with different characters. Spaces were not counted as claiming a
cell (ruling F3: a space writes nothing).

Texts off a column or a row, as the Review Focus lists: "AVAILABLE RUNWAYS" on DEPARTURES starts at column 3.44
(it takes column 3); the "1/7" of P/N XLOAD sits at row 0.54 (it takes row 1, the nearer one, under the title).

## Task 2 Step 1: the special characters (M3)

What each code draws, where it was seen, and the source. "Frames" are the 2026-11-20 captures; "labels" are the
pixel reader's training labels (`tools/a330-cdu-ocr/data/big/truth.json`, removed in Task 7), which name the same
glyphs as the characters the window now shows for them.

| Code | Drawn | Seen on (frames) | Labels | Window shows |
| --- | --- | --- | --- | --- |
| `o` | an entry box | INIT (`oooooooooo     oooo/oooo`), PERF TAKE OFF (`ooo`), FIX INFO, NEW WAYPOINT | not labelled | `-`, the Fenix MCDU window's box stand-in |
| `d` | the degree sign | INIT (`---- /---d`), IRS INIT, RAD NAV, HOLD, PERF TAKE OFF (`[  ]d`), CLIMB WIND (`[ ]d`) | `°` (27 times) | `°` |
| `a`, `b` | left and right arrows | beside a title (`INIT        ab`), before a list row (`a08L`), after a transition | `←`, `→` | `←`, `→` |
| `c` | the overfly mark | after a waypoint, alone on the scratchpad line | not labelled | `Δ`, the Fenix MCDU window's overfly mark |
| `e`, `f` | up and down arrows | bottom right of the F-PLN (`ef`) | `↑`, `↓` | `↑`, `↓` |
| `"` | ditto: same as the row above | F-PLN speed and altitude columns (`" / 11160`) | not labelled | `"` |
| `*`, `<`, `>`, `[`, `]`, `(`, `)`, `+`, `-`, `.`, `/`, `:`, `=`, `%` | themselves | everywhere | themselves | themselves |

Each shows as one cell (the braille rule). Wording of each stand-in: the owner's (Task 2 Step 3).

## In flight, 2026-11-22

- The captain's MCDU on an ARRIVAL list page: a complete frame of 50 texts in 0.1 s, with no colour (M14) and
  without `hiddenRowsLeftOut` (M15). The rows of the list the MCDU does not show were in the frame on rows 14 to 29,
  below the screen, and one of them on the scratchpad line (row 13). So with today's reader a list page is refused
  by `A330McduScreen.From` (a text starts off the grid), and the scratchpad line cannot be trusted while
  `HiddenRowsLeftOut` is false: the Global Constraints' rule holds for both the window and the FMS message
  call-out. (The page held the owner's route: not captured as a fixture.)
- `INI_FMS1_message_light` 0 and `INI_FMS2_message_light` 0, with no FMS message on either scratchpad line.
  `INI_FMC_PAGE1` 4.

### The first officer's MCDU, typed line and a refused entry (Task 4 Step 3, Task 5 Step 2)

Keys through the simulator's calculator path (each with its own prefix), on the first officer's MCDU only, the app's
own protocol to the display reader (the typed line and the frames, as `A330ReaderClient` receives them):

| Step | Row 13 of the frame | Typed line |
| --- | --- | --- |
| On INIT (as found) | no frame in the first 6 s | `""` |
| DATA (DATA INDEX 1) | (empty); complete frames from then on | `""` |
| X | `X` | `"X"` |
| SPACE | `X` | `"X "`: a trailing space is kept, so a SPACE is confirmed like any other key |
| LSK4R (an empty line) | (empty) | `""`: the entry was dropped with no message |
| INIT, X, LSK5L (COST INDEX) | `FORMAT ERROR` | `""`: the typed line never holds a displayed message |
| Y, with FORMAT ERROR shown | `Y` | `"Y"`: typing replaces a white message |
| CLR | (empty) | `""` (the first CLR sent did not arrive; the second did) |

- `INI_FMS2_message_light` stayed 0 while FORMAT ERROR showed: a white message does not light it. An amber FMS
  message was not tried. So the lamp sentence of Task 5 Step 2 speaks at most for amber messages, not measured yet.
- Both pages the reader gave for the first officer's MCDU (DATA INDEX 1, INIT) place every text inside the grid with
  no two texts on one cell: the same geometry as the captain's.
- Put back as found: the first officer's MCDU on INIT, its cost index unchanged, the scratchpad empty. The
  frames of the INIT page hold the owner's route: none was kept as a fixture.

## Task 6 Step 1 (offline): the window against the cockpit's pages

Eighteen captured pages of 2026-11-20 (Claude's test route), each pinned with the window's whole listing in
`A330McduPagesTests`: MCDU MENU, INIT A and B, DATA INDEX 1 and 2, A/C STATUS, P/N XLOAD, four F-PLN screens (three
slews), LAT REV at a waypoint, DEPARTURES (runways and SIDs), PERF TAKE OFF, PROG, RAD NAV, FUEL PRED. The expected
listings came from a second, separate implementation of the plan's rules (the controller's, not committed); all
eighteen agreed with the window's at the first run. The owner's walk of the same pages in the window, on both sides
and with the owner's route, is Step 3.

## Task 6 Step 2: the window against the app's other Airbus MCDU windows, and braille

Compared on the eighteen pages `A330McduPagesTests` pins, against `FenixMCDUForm` and `FlyByWireMCDUForm` (their line
builders and `FenixMcduFormat` / `FbwMcduFormat`). Nothing below was changed: each is a candidate for the owner.

**The same as the other two windows:** a label row indented three cells, a data row `n: ` and its text, `n:` for a line
with nothing on it (as the FlyByWire window; the Fenix leaves an empty data row out when it has a label),
`Scratchpad: ` before the scratchpad line (new in this plan: the pixel-read window showed the line alone), every row
right-trimmed with its columns kept, Ctrl+Shift+L/R and the Left/Right selector (the Fenix's), the page keys
(Task 4b), the degree sign, the arrows and the overfly mark as the Fenix shows them.

**Braille:** a field's cell is its column plus three on both label and data rows (the label row's three-cell indent
and the data row's `n: ` are the same width), so a right-hand field is in the same cell on every row; no row passes 40
cells with its prefix (`No_row_with_its_prefix_passes_40_cells`); one screen row a list item; the status row is a
read-only box, first in the tab order; the scratchpad line is always listed.

**Candidates (different from the Fenix or the FlyByWire window, or open):**

1. **Title.** The A330 lists the title row as drawn, trimmed (`INIT        ←→`), with the page arrows where the
   cockpit draws them; the Fenix writes `Title: <title>`, the FlyByWire `Title: <title>   <page>` and its arrows as
   `▲ ▼ ◄ ►` at the end. A `Title: ` prefix would match both.
2. **Entry boxes.** The Fenix's stand-in `-` (used here, ruling C1) makes a required box row read like a dash row that
   needs nothing: INIT shows `1: ----------     ----/----` (boxes: FROM/TO required) next to
   `2: ----/----------` (dashes). Spec D4 wants an amber box row to read "as empty and required". A one-cell stand-in
   of its own (the owner's Task 2 Step 3 ruling) would tell them apart.
3. **Greyed prompts.** Only the A330 marks them: `(unavailable)` after a prompt, or `(inop)` where only the short
   form fits in the gap before the next field (`<TO DATA (inop)   PHASE>`), or `(unavailable)` without its blank at
   the end of a full row (`<FM1           NAV B/UP>(unavailable)`). The wording and the short form are Claude's.
4. **The page number of P/N XLOAD** (`1/7`, drawn half a row below the title) lands on row 1, a label row, under the
   title: `                        1/7`. Read as a label, not as the title's page number.
5. **The F-PLN slew arrows** are drawn on the scratchpad line, so the listing ends `Scratchpad: NAV ACCURACY UPGRAD
   ↑↓`; the FlyByWire window puts its arrows on the title line. The scratchpad read-back and the FMS message call-out
   leave them out (Tasks 4 and 5).
6. **Not built (no task asked for them; the plan's "Measured on 2026-11-20" describes them):** the AIRPORT key saying
   which airport it jumped to; a flight plan row with no name read as "unnamed waypoint"; never sending the slew key
   that moves to earlier rows while a list shows its first row; a whole-list or whole-flight-plan read-out.
7. **The window shows no page rows until the display reader leaves the hidden list rows out (spec M15).** Measured
   2026-11-22: today's reader sends no `hiddenRowsLeftOut`, so every page lists only "List rows not read yet" and the
   FMS message call-out says nothing; the message lamps of Task 5 Step 2 say a message is waiting (the white ones do
   not light them). The plan says the window ships once M15 is solved or the owner rules otherwise.
8. **A line key's read-back looks at the pressed line only**: a key whose effect lands on another row is said as "No
   change" (pinned on purpose). Saying "No change on line N", or comparing every row, would mislead less.
9. **A side switch** says "Left MCDU" or "Right MCDU" only; the Fenix then says the new side's title too.

## Announcements against the A32NX and the Fenix

- **An FMS message with the window closed:** the A32NX says the message alone (`FbwMcduReadBack`); the Fenix window
  says the scratchpad line alone; the A330 says the message alone (it said "MCDU message: <message>" until the
  whole-plan review; the plan's example).
- **Backspace on a message:** the A32NX and the Fenix speak the line's next state; the A330 said "Message cleared:
  <message>" (the plan's Review Focus) and then the line's next state. Ruled 2026-11-23 (owner: "The user side needs
  to be like the fenix and other mcdu readers, forms, and announcements!"): the line's next state only, as the
  others; with it went the line-key read-back (item 8), the TMPY phrase, the AIRPORT waypoint and the list-end words.
- **The lamps:** the Fenix's "MCDU FM Captain: On" / "MCDU FM FO: On".

## 2026-11-22, after landing: the window's pages with the display reader's new build

The display reader's build of that evening (its own private work) gives the MCDU's colours and leaves out the list rows
the MCDU hides, and says whether a list has rows hidden above or below. Measured through the reader's `capture` command
on the first officer's MCDU only (the owner had given free rein on that side; FROM/TO EDDF/EDDM typed there to have a
long list, which the FMS cannot blank again: the owner was told):

| Page | Frame | Kept | Left out | List flags |
| --- | --- | --- | --- | --- |
| F-PLN in flight (earlier that day) | 50 texts | everything on the screen | a leg's label above the list, the row under the destination line | (before the flags existed) |
| F-PLN after landing (PPOS, discontinuity, END OF F-PLN) | 21 texts | all 21 | none | none |
| DEPARTURES at EDDF, not slewed | 36 texts | title, header, four runways, <RETURN | the 5th runway (under <RETURN), the 6th (on the scratchpad line), the rest below the screen | list, below |
| the same after one slew (UARROW) | 36 texts | title, header, runways 5 to 8, <RETURN | runways 1 to 4 (two above the screen, two over the header lines) | list, above |
| INIT right after the FROM/TO entry | 17 texts | (not vouched for) | | none: the reader could not vouch for it, so the window would list "List rows not read yet" for that frame |

The not-slewed DEPARTURES frame through the window's rules lists exactly the cockpit's screen: the title, `RWY SID TRANS`,
the four runways each with its course and ILS, `<RETURN` and an empty scratchpad line. Colours came with most texts
(white, green, cyan, amber, magenta). Put back: the first officer's MCDU left on that DEPARTURES list, FROM/TO EDDF/EDDM in
the FMS.

## 2026-12-01, on the ground: "Reading the captain's MCDU" again and again, and the slow first page

Reports from pilots flying the branch at dc990edcb with the display reader 1.0.0: many "Reading the captain's MCDU" (or
the first officer's), worst at cruise with a page left alone ("never ending messages", a page coming back only after a
change of page), and a long wait for the first page. MSFS 2024 1.9.24.0, the A330-300 (GE) at KATL, loaded cold and dark
in a simulator just started; powered by Claude on both batteries and external power A, the ADIRS in NAV, the flight
uplinked from the INIT page's request, INIT B and PERF TAKE OFF filled. MSFSBA closed: the reader was run on its own,
every line it sent recorded with its time, and the window's rules applied to the recording. What the reader does inside
is its private reference's to say; here, what the app saw of it.

**What a frame without `hiddenRowsLeftOut` did to the window.** The window lists only frames with it, keeps the page
shown for 3 s without one, then lists "Reading the captain's MCDU"; the next frame with it brings the page back. The
list has the focus, so a screen reader says each of the two changes.

| Reader | Run | Frames in the time | With `hiddenRowsLeftOut` | The window |
| --- | --- | --- | --- | --- |
| 1.0.0 | as built, a still PERF TAKE OFF, 90 s | 376 | 374 | the page throughout |
| 1.0.0 | slowed to 1.3 and to 1.6 times its time (as a slower computer, or a faster simulator, is to it), 90 s | 357 | 0 | "Reading the captain's MCDU" for good |
| 1.0.1 | slowed to 1.6 times, 60 s | 249 | 247 | the page throughout |
| 1.0.1 | slowed to 3 times, both MCDUs wanted, 60 s | 249 each | 247 each | the page throughout |

The two frames without it in each 1.0.1 run are the first two, before the reader had sorted the page once. Between "as
built" and "slowed" lies the flipping the pilots heard: a page sorted now and then. With 1.0.1 every page stepped
through was sorted on each of three tries: MCDU MENU, INIT A and B, F-PLN and three slews, LAT REV, DEPARTURES, VERT
REV, PERF TAKE OFF, CLB, CRZ, DES, APPR and GO AROUND, PROG, RADIO NAV, DATA INDEX 1 and 2, FUEL PRED, SEC INDEX, ATSU
MENU, DIR TO.

**The first page.** Cold and dark in a simulator just started, reader 1.0.0 said "NotRecognised" 0.7 s after the hello
(the app: "A330 displays unavailable: this simulator version is not recognised yet", and "MCDU disconnected" in the
window), and looked again after 5, 10, 20 and 40 s, then every 60 s. Recorded: the aircraft powered at about 55 s, the
next look at 75.7 s, Running at 80.6 s, the first frame with `hiddenRowsLeftOut` at 81.4 s. Left dark for a few minutes
first, the wait after power is up to a minute. Reader 1.0.1 takes cold and dark for what it is; this was not measured
in a simulator just started (the aircraft had been powered by then): to check at the next cold start, where the window
should list "Captain's MCDU is off" and show the page within a few seconds of power.

**Power off and on, reader 1.0.1** (the batteries and external power A off for 50 s): the frames went on, complete and
with no text (the MCDU still draws, dark), and the window's rules listed "Reading the captain's MCDU" for as long;
the page was back 6 s after the power, with `hiddenRowsLeftOut` at once, and the FMS had kept the flight.

**What changed in the window** (`IniA330CduForm`, tests in `A330McduFormTests`): a frame without `hiddenRowsLeftOut`
that holds the very texts of the page shown is that page, for as long as it comes (so a page left alone never flips,
whatever the reader manages); the page also stays its 3 s through a gap in the frames, while the reader runs and the
display has not gone off; a complete frame with no text lists "Captain's MCDU is off".

**Other displays that day, reader 1.0.1:** both PFDs, the E/WD, the lower ECAM, the first officer's ND and the ISIS gave
complete frames; the captain's ND gave none while it stood still (as a still MCDU right after the reader has looked
for it, plan 03's record); no DCDU, as before.

**A still MCDU right after the reader had looked for the displays, later that day (reader 1.0.2).** The same aircraft,
both MCDU pages left alone, the reader started with nothing remembered from an earlier start, each reader as built:

| Reader | Captain's MCDU | First officer's MCDU |
| --- | --- | --- |
| 1.0.1 | complete in 2.8 s | no complete frame until its page changes (the window: "Reading the first officer's MCDU", and after 30 s "The display reader cannot read the first officer's MCDU") |
| 1.0.2 | complete in 2.7 s | complete in 2.7 s |

Reader 1.0.2 as the app runs it, both MCDUs wanted, 40 s: Running at 3.4 s, complete frames of both from the first,
frames with `hiddenRowsLeftOut` from 6.9 s on (139 of each MCDU's 155; the 16 without are those before), so the window
shows the page 7 s after the reader starts with nothing remembered and keeps it. A PFD or an ND that stands still right
after such a start still gives no complete frame until it changes: for plans 08 and 09, whose windows will meet it.

**The simulator paused** (reader 1.0.1, measured the same day): the displays are still drawn and read, frames with
`hiddenRowsLeftOut` as unpaused. Nothing to change.

**What changed in the app after it** (2026-12-01, later): `A330DisplayWindow`, the base of the display windows still to
come, keeps the last complete frame's rows through a gap in the frames for 3 s as the MCDU window does (`HoldFrameMs`;
it listed "Reading the <display>" at once, and a screen reader says each such change); a reader that has stopped
(`Failed`: its program ended four times in five minutes) gets a new run when a display's window is opened or the flight
is reloaded, where it stayed stopped until the aircraft was left (`A330ReaderClient.RunAgainIfFailed`), and its spoken
notice says so ("Open the MCDU window again to restart the reader.").

## 2026-12-03, from a pilot's report: the F-PLN at cruise never read

A report from another computer, with recordings of the display reader 1.0.2 serving the captain's MCDU on a flight at
cruise near the end of its route: on the F-PLN page, 118 complete frames in 30 s and 43 in 15 s, none with
`hiddenRowsLeftOut`, so the window listed "Reading the captain's MCDU" for good; PROG on the same flight read (44 of 48
frames). The simulator was not running here: the cause was found from the recorded frames, and what the reader does inside
is its private reference's to say. What the app saw: the page's first row was an en-route waypoint (on the ground at the
start of a route it is the origin), and the reader 1.0.3 sorts that page in its tests modelled on the recorded frames, with
the rows the MCDU hides above and below the list left out. NOT verified live: the reader 1.0.3 on that page in the
simulator (cruise near the end of a route, or a short route scrolled to its end with a waypoint at the list's top).

**What changed in the window** (`IniA330CduForm`, `A330McduStatus`): every frame the reader had not sorted started the
30 s "cannot read" count again, so a page the reader never sorts listed "Reading the captain's MCDU" for good. The count
now runs from the last page the window showed (a frame as read with the very texts of the page shown counts as one), so
30 s of frames none of which is a page end in "The display reader cannot read the captain's MCDU", and "MCDU
disconnected" is said once, as for the other reasons; a page sorted later brings "MCDU connected" and the page.

## 2026-12-03, in flight: both MCDUs, page by page

In the climb, on the A330-300 (RR), with the display reader 1.0.4. Each page was captured through the reader's `capture`
command and listed through the window's own code (`CduLineText.Listing`). The keys pressed were page keys, slews, and only
the prompts that open a page without changing anything: no INSERT, no ACTIVATE APPR PHASE, no selection, no HOLD.

- **The first officer's MCDU:** PERF CLB, CRZ, DES, APPR and GO AROUND through NEXT PHASE; the F-PLN from its top through
  16 slews to the end of the alternate's plan; LAT REV and its FIX INFO; VERT REV (its RTA> opens nothing in this
  aircraft); DIR TO and one slew; FUEL PRED; RADIO NAV; DATA INDEX 1 and 2; POSITION, IRS and GPS MONITOR; A/C STATUS;
  CLOSEST AIRPORTS (EQUITIME POINT opens nothing); INIT with its WIND (CLIMB WIND) and IRS INIT; SEC INDEX; ATSU MENU;
  MCDU MENU; AIRPORT; PROG; REPORT; PREDICTIVE GPS (INOP PAGE).
- **The captain's MCDU:** PERF CLB; the F-PLN slewed to its end and back; DIR TO; FUEL PRED; PROG; RADIO NAV.

Every frame was sorted, and every page listed the screen as drawn. This verifies live what the report above left open:
the F-PLN in flight, with an en-route waypoint at the list's top, slewed to its end.

**Drawn so by the aircraft, and listed as drawn:**

- DIR TO leaves its title row blank and draws "DIR TO" small on the first label line, over the entry box.
- PERF CLB and DES draw "PRED TO" small with the altitude in the very next cell (`PRED TOFL410`). There is no blank cell
  between them, so the list shows none: one character a cell, and no column moves.
- The F-PLN lists the top of descent twice: two separate (T/D) rows, each with its own time, speed, altitude and
  distance, on both MCDUs and at every slew.
- REPORT's SAT (`1°`) and the ADF2 entry field (`[  ]/[   .]`) as drawn, and IRS MONITOR's title as the aircraft spells
  it (`IRS MONTIOR`).

**What changed in the window** (`CduLineText.NameRow`, `IniA330CduForm`): DIR TO said nothing when it opened, and the
F-PLN after it said nothing either, its title still being the last one said. A page whose title row is blank is now
named by its first label line: "DIR TO" is said, the selection goes to the line after it so that the screen reader does
not say it again, and the next page's title counts as new. Every other page measured names itself on the title row.

The guide's page keys for this window were still the ones from before the keys followed the Fenix's (544f6e581); it now
lists the window's keys, and says what is heard when the page changes.

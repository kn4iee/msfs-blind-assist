# A330 Display Reader Client Implementation Plan (plan 02, early)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. Task 0, the claim, is the controller's own, done before Task 1 is dispatched.

**Goal:** The app's side of the display reader: the contract (a display's text frame), a client that starts the reader program beside the app and receives its frames, the reader's status in the pilot's words, one spoken notice when the displays cannot be read, the shared live display window, and a replay source so every later plan is built and tested on captured frames with no simulator.

**Architecture:** The reader is a separate program, `A330DisplayReader.exe`, built from the team's private reference and placed beside the app, as the layout generator is. This repository holds none of it and nothing about how it reads. The app starts it without a window, talks to it over its standard input and output in a small line protocol, and ends it when the app ends. Everything downstream sees only `IA330Displays`: frames of drawn text with positions, fonts and colours, each marked complete or not.

**Tech Stack:** C# 13 / .NET 10 Windows Forms, xUnit; `System.Diagnostics.Process`; the app's `KillOnCloseJob`.

**Spec:** `docs/a330/spec.md` sections 2.1, 3 (R4, R5), 4 ("The display reader"), 5 (D1 to D3, D14, D15), 6 (M14, M15). The reader program's own plan is in the private reference.

## Global Constraints

- Spec section 4 and the index's "Shared conventions" apply.
- Owned files: `Aircraft/A330/Display/**` (new), `Aircraft/IniA330Definition.Displays.cs` (new), `MainForm.IniBuilds.Displays.cs` (new), `Forms/IniA330/A330DisplayWindow.cs` (new), tests `tests/MSFSBlindAssist.Tests/A330/A330Reader*Tests.cs`, `A330Display*Tests.cs`, `A330ColoursTests.cs`, `A330ReplayDisplays.cs` (the test project's replay source), fixtures `tests/MSFSBlindAssist.Tests/A330/Fixtures/p02_*.json`; `docs/ini-a330.md` "Displays" (new section); `docs/a330/evidence/02-reader-client.md` (new).
- **Nothing in this repository reads the A330's displays itself, and no public text says how the reader works.** The app only receives frames from the reader program. Code, comments, tests, docs and commit messages speak only of "the display reader" and "frames".
- The protocol below is the contract with the reader program. A change to a line both sides read is agreed with the reader plan's claimant first, and `A330ReaderProtocol.Version` goes up.
- A fixture is a frame in the protocol's form: drawn text, positions, fonts, colours. Nothing else.
- **Colours and hidden list rows (spec M14, M15).** The reader does not give them yet. The 2026-11-20 captures (colours given, hidden rows left out) stand for what it will give once both are solved: plans 03, 08 and 09 build and test on those fixtures, and the current reader's captures replace them when they exist. At run time a frame with no colour gets no colour word and drives no call-out that needs a colour; a frame whose hidden rows are not left out (`HiddenRowsLeftOut` false) shows and speaks nothing that could be a hidden row. A window says what it is waiting for ("Colours not read yet", "List rows not read yet") in its status row. Shipping: plan 12 checks M14 and M15, or the owner's ruling to ship without.
- Nothing on the client's reading thread touches SimConnect, a control or the announcer (SIM-5, SIM-20, A380C-6): consumers marshal.
- The reader's own log lines (its standard error) go to a named log through `Log.Channel("a330-displays")` (CORE-14, CORE-15).

## Changed on 2026-11-21

The reader's approach changed (spec section 2.1, D14, D15). What it means for this plan:

- **Every display reads whole**, the PFD and the ND with a route included; no window needs a fallback
  for a display that cannot be read whole.
- **The first time in each simulator session the reader takes a while to start** (72 s in the proof; the
  built reader must cut it, M1). The state is `Starting` all that time: a passing state, never spoken,
  shown in the windows as "A330 displays starting". Opening BA again with the simulator still running
  does not wait again.
- **Every refresh brings a frame.** The reader sends each wanted display's frame every refresh, changed
  or not, so `Latest` stays current on a steady page and two frames in a row can agree. A wanted display
  the reader has not found yet sends no frame: its window says "Reading the <display>" in its status row,
  and after 30 s "The display reader cannot read the <display>" (Task 5 tests
  `A_display_with_no_frame_says_reading`, `After_30_seconds_with_no_frame_the_window_says_it_cannot_read_it`).
- **Refresh:** the app asks 250 ms while a window shows a display and 1000 ms in the background. R4's
  3 seconds (D15): a call-out needs two agreeing frames, so in the background a change is spoken within
  about 2 s plus the reader's own time.
- **Colour is optional** in the contract (`A330Text.Colour` null; the `colour` key left out on the wire)
  until the reader gives colours (M14). `A330Colours.Name` is never called with none; tests
  `A_text_with_no_colour_has_no_colour_word` (in `A330ColoursTests`), `A_frame_line_without_colour_parses`
  (in `A330ReaderProtocolTests`).
- **A frame says whether hidden list rows were left out:** `A330Frame.HiddenRowsLeftOut`, false unless
  the frame line carries `"hiddenRowsLeftOut":true`, which the reader sends only once M15 is solved. Test
  `A_frame_line_without_hiddenRowsLeftOut_reads_false` (in `A330ReaderProtocolTests`). The bullets of
  2026-11-20 below are the first approach's.

## Measured on 2026-11-20

One ground session, cold and dark to a programmed MCDU, with the first approach's proof (spec section 6).
What it meant for this plan, where 2026-11-21 above does not replace it:

- **A display the aircraft is not drawing gives a frame with `Drawn` false** (Task 1's record and Task 2's
  line carry it since this date). Cold and dark, no display shows anything. The window says "<display>
  is off"; the notice never calls it a
  failure.
- **(First approach.) A frame held what is on the screen.** The aircraft draws a whole list and shows a
  window of it; with the first approach the rows outside the window never reached the app. With the
  current one they can, until M15 (above).
- **Paused, and with a display dimmed to zero, frames keep coming** unchanged. Nothing in the client may
  stop asking because the simulator is paused or a brightness reads 0.
- **(First approach.) Times with the slow proof:** an MCDU page 0.5 to 3 s, the E/WD 2 to 9 s, a lower
  ECAM page 1.5 to 6 s. Not the refresh defaults any more (2026-11-21 above).

## Review Focus

- The program is not beside the app (a build without it): the state is `NotInstalled` from the start, nothing is retried, and the pilot hears one notice, not one a window (Task 3, Task 5).
- The program dies in flight: the client restarts it, a few times, and the last complete frame is never shown as current after three refreshes (Task 3 tests).
- A reader of another protocol version: refused as `OutOfDate`, never half-understood (Task 2 test).
- A line that is not valid JSON, or a frame naming an unknown gauge: dropped and logged once, never an exception on the reading thread (Task 2 tests).
- The app exits or crashes: the program ends with it (the job object), and a second app instance starts its own (Task 3 test).
- A number in a frame parsed under a comma-decimal culture (Task 2 test under de-DE and sv-SE).

---

### Task 0 [controller]: Claim this plan

As plan 01's Task 0, with this file's path and `docs(a330): claim plan 02` (`Plan: 02`). Branch from the base commit the index records for early plans.

### Task 1: The contract

**Files:** Create `Aircraft/A330/Display/A330Frame.cs`, `A330Colours.cs`, `IA330Displays.cs`, `A330ReaderState.cs`; tests `tests/MSFSBlindAssist.Tests/A330/A330ColoursTests.cs`, `A330ReaderStatusTests.cs`.

**Interfaces:**
- Produces (what plans 03, 08, 09 and 10 consume):
  ```csharp
  namespace MSFSBlindAssist.Aircraft.A330.Display;
  public enum A330Gauge { McduCaptain, McduFirstOfficer, Ewd, Sd, PfdCaptain, PfdFirstOfficer, NdCaptain, NdFirstOfficer, DcduCaptain, DcduFirstOfficer, Isis }
  public readonly record struct A330Rgb(float R, float G, float B);
  /// One text as the display drew it. X is where its first character starts, Baseline its text line, in the display's own pixels;
  /// CharX is each character's start; Order is its place in the display's drawing order.
  /// Colour is null while the reader gives none (spec M14: not found yet with its current approach); a consumer then says no colour word.
  public sealed record A330Text(int Order, float X, float Baseline, string Text, string Font, float Size, A330Rgb? Colour, IReadOnlyList<float> CharX);
  /// One frame of one display. Complete: the reader vouches that no text the display drew is missing.
  /// Missing: how many characters the frame lacks (0 when complete).
  /// Drawn is false when the display shows nothing (the cockpit unpowered). Such a frame has no texts and is not complete;
  /// it is a state, not a failure.
  /// HiddenRowsLeftOut is true only when the reader vouches that rows the display does not show (the rest of a list) are left
  /// out; false until spec M15 is solved. On the wire "hiddenRowsLeftOut":true, absent meaning false.
  public sealed record A330Frame(A330Gauge Gauge, IReadOnlyList<A330Text> Texts, bool Complete, int Missing, long ReadTicks, bool Drawn = true, bool HiddenRowsLeftOut = false);

  /// A drawn colour's word, by hue: "white", "grey", "red", "amber", "yellow", "green", "cyan", "blue" or "magenta".
  /// Seen on the aircraft: MCDU amber (0.98, 0.76, 0.29), cyan (0.31, 0.82, 1.00), greyed prompt (0.30, 0.30, 0.30); ECAM amber (1.00, 0.55, 0.00),
  /// green (0.38, 0.80, 0.39), cyan (0.40, 0.86, 1.00); ISIS green (0.46, 1.00, 0.46); ND flag red (1.00, 0.00, 0.00).
  public static class A330Colours { public static string Name(A330Rgb colour); }

  public enum A330ReaderState { NotInstalled, Starting, Running, SimulatorNotFound, NoAccess, AircraftNotFound, NotRecognised, OutOfDate, Failed, Stopped }
  public static class A330ReaderStatus
  {
      public static string Text(A330ReaderState state);     // the pilot's words; empty while Running
      public static bool IsLasting(A330ReaderState state);  // true for NotInstalled, NoAccess, NotRecognised, OutOfDate, Failed
  }

  public interface IA330Displays
  {
      A330ReaderState State { get; }
      string StatusText { get; }                                 // A330ReaderStatus.Text(State)
      void Want(A330Gauge gauge, object owner, int refreshMs);   // read this display about every refreshMs until Release
      void Release(A330Gauge gauge, object owner);
      A330Frame? Latest(A330Gauge gauge);                        // the newest COMPLETE frame no older than three refreshes; else null
      A330Frame? Newest(A330Gauge gauge);                        // the newest frame, complete or not
      string? McduScratchpad(bool firstOfficer);                 // the MCDU's scratchpad text as the reader gives it; null when it gives none
      event Action<A330Gauge>? FrameChanged;                     // on the client's thread: a complete frame differs from the last complete one
      event Action<A330ReaderState>? StateChanged;               // on the client's thread
  }
  ```
  Wording: `NotInstalled` "A330 displays unavailable: the display reader is not installed"; `Starting` "A330 displays starting"; `SimulatorNotFound` and `AircraftNotFound` "A330 displays waiting for the aircraft"; `NoAccess` "A330 displays unavailable: no access to the simulator"; `NotRecognised` "A330 displays unavailable: this simulator version is not recognised yet"; `OutOfDate` "A330 displays unavailable: the display reader is out of date"; `Failed` "A330 displays unavailable: the display reader stopped"; `Stopped` "A330 displays stopped".

- [ ] **Steps 1-5:** tests: `Each_seen_colour_has_its_word` (a theory over the colours above, plus pure white, and equal components above and below 0.5 for white and grey), `Every_state_has_words_and_Running_has_none`, `The_lasting_states_are_the_five_named`, each wording under de-DE; implement; commit `feat(a330): the display frame contract`.

### Task 2: The protocol

**Files:** Create `Aircraft/A330/Display/A330ReaderProtocol.cs`; test `tests/MSFSBlindAssist.Tests/A330/A330ReaderProtocolTests.cs`; fixtures `p02_mcdu_init.json`, `p02_ewd_ground.json`.

**Interfaces:**
- Produces:
  ```csharp
  internal static class A330ReaderProtocol
  {
      public const int Version = 1;
      public static string Hello();                                        // {"hello":1}
      public static string Want(A330Gauge gauge, int refreshMs);           // {"want":"McduCaptain","refreshMs":250}
      public static string Release(A330Gauge gauge);                       // {"release":"McduCaptain"}
      public static string Reset();                                        // {"reset":true}
      public static string Quit();                                         // {"quit":true}
      /// One line from the reader: exactly one of the four is set. Null for a line that is not one of them.
      public static A330ReaderLine? Parse(string line, long nowTicks);
      public static A330Frame? ParseFrame(string json, long nowTicks);     // a fixture file's content
  }
  internal sealed record A330ReaderLine(int? HelloVersion, string? ReaderVersion, A330ReaderState? State, A330Frame? Frame, (A330Gauge Gauge, string Text)? Scratchpad);
  ```
  The reader's lines, one JSON object a line, UTF-8: `{"hello":1,"reader":"<version>"}`; `{"state":"Running"}` (the state names of `A330ReaderState` the reader can know: Starting, Running, SimulatorNotFound, NoAccess, AircraftNotFound, NotRecognised, Stopped); `{"frame":{"gauge":"McduCaptain","drawn":false,"complete":false,"missing":0,"texts":[]}}` for a display the aircraft is not drawing (`drawn` is left out when true); `{"frame":{"gauge":"McduCaptain","complete":true,"missing":0,"texts":[{"order":6,"x":22,"baseline":43,"text":"          INIT","font":"FMGSfont_A","size":29.5,"colour":[1,1,1],"charX":[22,39]}]}}`; `{"scratchpad":{"gauge":"McduCaptain","text":"TQXZ"}}`. Numbers are invariant.

- [ ] **Steps 1-5:** tests: `Each_request_is_one_line_of_the_documented_form`, `A_frame_line_parses_into_a_frame`, `A_state_line_parses`, `A_scratchpad_line_parses`, `A_hello_with_its_version_parses`, `An_unknown_gauge_or_state_gives_null`, `A_broken_line_gives_null_and_never_throws`, `Numbers_parse_the_same_under_de_DE_and_sv_SE`, `The_two_fixtures_parse` (the captain's MCDU on INIT has 18 texts whose characters sum to 146; the E/WD on the ground has 18 texts and 64 characters); the two fixtures come from the reader program's `capture` command (its plan's claimant supplies them, or the owner runs it); implement with `System.Text.Json`; commit `feat(a330): the display reader's protocol`.

### Task 3: The client

**Files:** Create `Aircraft/A330/Display/A330ReaderClient.cs`, `A330ReaderTransport.cs`; test `tests/MSFSBlindAssist.Tests/A330/A330ReaderClientTests.cs`.

**Interfaces:**
- Produces:
  ```csharp
  internal interface IA330ReaderTransport : IDisposable
  {
      void WriteLine(string line);
      event Action<string>? LineReceived;      // one of the reader's lines
      event Action? Exited;
  }
  internal sealed class A330ReaderProcess : IA330ReaderTransport
  {
      public const string FileName = "A330DisplayReader.exe";
      /// The program beside the app's exe; null when it is not there.
      public static string? NextToApp();
      public static A330ReaderProcess? Start(string path);     // no window, redirected input, output and error, joined to a KillOnCloseJob
  }
  internal sealed class A330ReaderClient : IA330Displays, IDisposable
  {
      public A330ReaderClient(Func<IA330ReaderTransport?> start, Func<long> nowTicks);
      public void Start();          // NotInstalled when `start` gives null
      public void Reset();          // a flight reload: sends reset and forgets every frame
      public void Stop();           // sends quit; disposes the transport after one second
  }
  ```
  Behavior: `Start` sends `hello`; a `hello` back with another version sets `OutOfDate` and stops; no `hello` within 5 s sets `Failed`. `Want` keeps the owners of each gauge and sends the smallest `refreshMs` among them; `Release` of the last owner sends `release`. A frame replaces the gauge's newest; a complete one also its latest, and raises `FrameChanged` when its texts differ from the latest before it. `Latest` returns null once the latest is older than three of the gauge's refreshes. A scratchpad line sets that side's text. `Exited` while not stopping: every frame is forgotten, state `Starting`, and the program is started again after 5 s, at most three times in five minutes, then `Failed`. After a restart every wanted gauge is asked for again.

- [ ] **Steps 1-5:** tests with a fake transport and clock: `No_program_is_NotInstalled_and_nothing_is_retried`, `A_hello_of_another_version_is_OutOfDate`, `No_hello_in_five_seconds_is_Failed`, `Two_owners_of_one_gauge_send_one_want_with_the_smaller_refresh`, `The_last_release_sends_release`, `A_complete_frame_becomes_latest_and_raises_FrameChanged_once`, `The_same_frame_again_raises_nothing`, `An_incomplete_frame_is_newest_but_not_latest`, `Latest_goes_null_after_three_refreshes`, `An_exit_restarts_and_asks_for_the_wanted_gauges_again`, `A_fourth_exit_in_five_minutes_is_Failed`, `Reset_forgets_every_frame_and_sends_reset`, `Stop_sends_quit`; implement; commit `feat(a330): the display reader client`.

### Task 4: The definition's part and the notice

**Files:** Create `Aircraft/IniA330Definition.Displays.cs`, `MainForm.IniBuilds.Displays.cs`, `Aircraft/A330/Display/A330ReaderNotice.cs`; test `tests/MSFSBlindAssist.Tests/A330/A330ReaderNoticeTests.cs`, `A330DisplaysLifecycleTests.cs`.

**Interfaces:**
- Consumes: plan 01's `ResetReader`, `StopReader`, `StartIniA330Displays`.
- Produces: `internal IA330Displays Displays { get; }` on `IniA330Definition` (a client that reports `NotInstalled` or `Stopped` until `MainForm` starts it; tests set a replay source through an internal setter); `internal sealed class A330ReaderNotice { public string? Next(A330ReaderState state, long nowTicks); }` (pure).

- [ ] **Steps 1-5:** tests: `A_lasting_state_is_spoken_once_thirty_seconds_after_the_aircraft_became_active` ("A330 displays unavailable: the display reader is not installed. The MCDU window cannot read its screen."), `A_passing_state_is_never_spoken` (Starting, waiting for the aircraft), `Running_after_a_spoken_notice_says_A330_displays_ready_once`, `A_new_lasting_reason_is_spoken_once`, `Switching_away_stops_the_reader`, `A_flight_reload_resets_it`, `Starting_twice_starts_one_program`; implement: `StartIniA330Displays` starts the client when the active aircraft is the A330 and stops it otherwise; the definition speaks `A330ReaderNotice`'s lines through the non-interrupting announce from a UI timer; commit `feat(a330): start the display reader with the aircraft and say when it cannot read`.

### Task 5: The live display window and the replay source

**Files:** Create `Forms/IniA330/A330DisplayWindow.cs`; `tests/MSFSBlindAssist.Tests/A330/A330ReplayDisplays.cs`, `A330DisplayWindowTests.cs`.

**Interfaces:**
- Consumes: plan 01's `PressFromWindow`, `DescribeControl`.
- Produces:
  ```csharp
  internal sealed record A330KeyRow(string VarKey, double? PressValue = null);   // a button (PressValue) or a choice list (null: the control's positions)
  internal abstract class A330DisplayWindow : Form
  {
      protected A330DisplayWindow(string title, string listName, IniA330Definition aircraft, SimConnectManager sim, ScreenReaderAnnouncer announcer, A330Gauge gauge, int refreshMs = 250);
      protected abstract IReadOnlyList<string> Rows(A330Frame frame);        // the list's lines, top of the display first
      protected virtual IReadOnlyList<A330KeyRow> Keys => [];                // the cockpit controls under the list (spec D9)
  }
  // test project
  internal sealed class A330ReplayDisplays : IA330Displays
  {
      public static A330ReplayDisplays FromFixtures(params string[] fixtureNames);
      public void Show(A330Frame frame);  public void SetState(A330ReaderState state);  public void SetScratchpad(bool firstOfficer, string? text);
  }
  ```
  The window: a `DisplayListBox` named `listName`, filled from `Rows(Latest)` through `DisplayList.UpdateInPlace` every `refreshMs`; it wants its gauge while visible and releases it when hidden; one row with `StatusText` when there is no complete frame and the state is not `Running`, "<display> is off" when the newest frame says it is not drawn (measured 2026-11-20: cold and dark, no display draws anything), or "reading" otherwise; F5 refreshes without a word; Escape closes and returns to the window before; under the list one control a `A330KeyRow`, labelled from `DescribeControl` ("STS: on"), pressed through `PressFromWindow`; nothing is spoken on open, refresh or close.

- [ ] **Steps 1-5:** tests on `A330ReplayDisplays`: `The_window_lists_the_frames_rows_and_updates_in_place`, `It_wants_its_gauge_while_visible_and_releases_it_when_hidden`, `The_status_row_shows_while_the_reader_is_not_running`, `Reading_shows_while_running_with_no_complete_frame`, `A_key_row_press_goes_through_PressFromWindow`, `A_key_rows_label_carries_the_controls_state`, `F5_and_open_say_nothing`; implement; commit `feat(a330): the live display window`.

### Task 6 [sim]: The client against the real program

**Prerequisite:** the reader program exists (its plan in the private reference) and a build of it is beside a Debug build of the app.

- [ ] **Step 1:** With the A330 loaded: the client reaches `Running`; a throwaway test window on `McduCaptain` lists the page; close the app and check in Task Manager that the reader went with it; start the app twice and check each has its own.
- [ ] **Step 2:** Rename the program away: `NotInstalled`, the notice once after 30 s, no process started. Put an older build beside the app if one exists: `OutOfDate`.
- [ ] **Step 3:** End the reader in Task Manager while a window is open: the status row shows within three refreshes, the reader comes back by itself, and the list fills again without a word.
- [ ] **Step 4:** Record in the evidence file the refresh each display's owner should ask for (from the reader plan's measurements) and set the defaults.

## In-sim checks (owner)

1. Start BA with the A330 loaded: no notice is spoken, and the MCDU window (plan 03) reads within a second once "A330 displays starting" has gone (the first time in a simulator session the reader starts first).
2. Close BA: the simulator carries on, and no reader program is left running.

## Handoff to plan 12

- **Pilot-facing:** the notice and the status wording, for the guide's "Things to know". Nothing else by itself.
- **Pilot-facing, added 2026-12-01, for the guide's "Things to know" and the changelog:** when BA says "A330 displays unavailable: the display reader stopped. The MCDU window cannot read its screen. Open the MCDU window again to restart the reader.", opening the MCDU window again (or any display window, or reloading the flight) starts the reader again, and "A330 displays ready" follows once it reads. Before, it stayed stopped until another aircraft was chosen or BA was restarted.
- **Rule proposals:** INI-10: nothing in this repository reads the A330's displays itself; display text comes only from the reader program through `A330ReaderClient`, and public text never says how the reader works. INI-11: only a frame with `Complete` true is shown or spoken (`IA330Displays.Latest`); `Newest` is for pairing single texts and for saying "reading", never for a page. INI-12: a fixture is a frame in the protocol's form and nothing else.
- **Frozen files:** the release and preview workflows build the reader program and place it beside the app (plan 12's Task 2); `docs/updates.md` if it lists what a release carries.
- **Request for a frozen file (plan 01's `IniA330Definition.Handlers.cs`):** `PressFromWindow` writes through
  `HandleUIVariableSet` without the main panel's UI-set echo mark (CORE-8's `MarkUiSet`), so a choice made in a
  display window may be heard twice: the screen reader says the choice, then the definition's announcement of the
  change. Plan 02's windows have no key rows, so nothing hears it yet; check it with the first window that has them
  (plan 08 or 09) and, if it speaks twice, give `PressFromWindow` the panel's echo mark.
- **For the plans that derive from `A330DisplayWindow` (03, 08, 09):** `RowsWithoutFrame(statusRow)` lists a
  window's own rows while no complete frame has come (plan 09's PFD window: the variables' values and "PFD not read
  yet"). The base has no hook after each refresh: a plan that needs one hands it off here. A derived window's `Rows`
  leaves out anything that could be a hidden list row while `HiddenRowsLeftOut` is false; the base only adds "List
  rows not read yet". The key rows are `KeyRows` (not `Keys`, which would hide the key enumeration). The events of
  `IA330Displays` come on any thread, possibly out of order: marshal, and read `State` / `Latest` in the handler.
  Since 2026-12-01 the base keeps the last complete frame's rows for 3 s through a gap in the frames
  (`HoldFrameMs`), calling `Rows` with that same frame at each refresh, so a window's own values in its rows stay
  current and `RowsWithoutFrame` is asked only once the 3 s are over, the reader is not Running, or the display is
  off. A display that stands still right after the reader has looked for the displays may give no complete frame
  until it changes (a PFD or an ND; the MCDUs no longer, with reader 1.0.2): the window then lists "Reading the
  <display>" and after 30 s "The display reader cannot read the <display>", so plans 08 and 09 check their
  windows on a display left alone.
- **For the owner (the public-text rule):** `A330ReaderTransport.cs` reaches `KillOnCloseJob` through the namespace
  it lives in today (since e3fd30c11). Whether the job moves to a neutral namespace before the pull request is the
  owner's call; it touches frozen `Services/` files.
- **The reader program:** it must never write what a pilot typed to its standard error, which the app keeps in
  `a330-displays.log`.
- **Kept deferred from the reviews** (none blocks a pilot; listed so they are not lost): writes to the reader's
  standard input happen under the client's lock on the UI thread, so a reader that stopped reading its input could
  hold the app (a writer queue inside `A330ReaderProcess` would remove it); an exit raised before the client
  subscribes is lost (the hello deadline then restarts it); a present reader that fails to start reports "not
  installed"; the notice's second sentence ("The MCDU window cannot read its screen") is true only once plan 03 lands;
  a refused choice keeps showing until the control's state changes (as the main panel); a reader that leaves
  `Running` for less than a refresh does not restart the 30-second count; closing a window from code returns focus
  too (as the A330's FCU window); the colour bands are not pinned at their edges and black reads "grey"; a few test
  gaps (a window press through `PressFromWindow` against a direct write, Escape with a choice list open).
- **What the live check found** (evidence file): the reader reports `Running` only once a display is wanted and
  found, so with no window open and no call-out wanting a display the state stays `Starting` (a passing state:
  nothing is spoken).

## Execution record

Kept in this file only, so no other plan's push ever touches it.

- **Status:** landed (the two in-sim checks wait on the owner)
- **Status (2026-12-01):** two changes after the freeze, at the owner's word ("Fix all gaps that are found", after the day's measurements of pilots' reports; plan 03's evidence file, "2026-12-01, on the ground"), by kn4iee with Claude, in this plan's own files. Each reverses a ruling of this record, which stays below as it was made:
  - `A330DisplayWindow` keeps the last complete frame's rows for 3 s through a gap in the frames (`HoldFrameMs`), as the MCDU window keeps its page: it listed "Reading the <display>" at once, the reader gives no complete frame for a second or two while it looks for a display again, and a screen reader says each change of the list. The rows are composed again from that frame at each refresh; a display that goes off, a reader that is not Running and a window hidden and shown again end it at once. Three tests added to `A330DisplayWindowTests`, three brought in line (they expected "Reading" at the first refresh without a frame).
  - `Failed` is no longer final within a run ("within a run `NotInstalled`, `OutOfDate` and `Failed` are final", below): a display newly wanted (a window opened) or a flight reload gives the program a new run with a full restart budget, not within 5 s of its last end, and never from a timer, so a program that keeps ending is said once and is not started over and over in the background (`A330ReaderClient.RunAgainIfFailed`; four tests added to `A330ReaderClientTests`). `NotInstalled` and `OutOfDate` stay final. The notice for `Failed` ends "Open the MCDU window again to restart the reader." (`A330ReaderNotice.RestartHint`, one test added).
  - Not changed, and why: the 5 s allowed for the reader's `hello` (the reader answers it at once, and the count starts only after its program has been started; no report or measurement shows it missed); starting the program off the UI thread (no measurement shows the start is slow, and the reader's first log line carries its version for the next report).
  - The whole suite with no filter, on the branch as pushed (with plan 13's commits of the same day): 28,870 passed, 0 failed.
- **Claimed by:** kn4iee
- **Worked by:** kn4iee, with Claude (subagent-driven development)
- **Started:** 2026-11-22, from b9aa5d0a3 (the branch tip: e5c9d2b6a plus plan 01's two record commits)
- **Landed:** 2026-11-22; last code commit c4ff9741e (the whole-plan review's fix wave)
- **Tests at landing:** 26,056 passed, 0 failed (filter `FullyQualifiedName!~ClaudeRulesHookTests`; 25,898 at the
  start); no compiler warning from plan 02's files
- **Tasks:** 0 claim e00faa97f (pushed first). 1 the contract 497f0513d. 2 the protocol 42dc140f7. 3 the client
  d56949925, review fix e3fd30c11. 4 the definition's part and the notice 7113f8803. 5 the display window and the
  replay source 8bc3026bc, review fix a700a9c1d. 6 [sim] run by Claude with a throwaway harness, recorded in
  c7643649a (`docs/a330/evidence/02-reader-client.md`, and the new "Displays" section of `docs/ini-a330.md`). Each
  task had a review of its own (spec and quality); each push ran the private push check first. A whole-plan review
  (Opus) then found no Critical and four Important items; the fix wave c4ff9741e answers two of them and seven
  Minor ones; the other two were answered from the reader's own source (it answers `hello` at once while it
  prepares, and a `reset` keeps its wanted displays) and one is the owner's (the namespace, in the handoff).
- **Waiting on the owner:** the two in-sim checks above. Check 1's MCDU window is plan 03's; until it lands, check 1
  is "no notice is spoken with the A330 loaded" only. Both need a build with the reader program beside the app
  (plan 12 puts it in the release).
- **In-sim results:** 2026-11-22, MSFS 2024 1.9.24.0, A330-200 (GE), reader 1.0.0 (protocol 1): Steps 1 to 3 pass
  (evidence file): `Running` in 0.67 s with a complete frame, a display window listing the page at 0.54 s, the reader
  ended by hand dropped the frame in 50 ms, showed "A330 displays starting" at 0.12 s and filled the list again at
  5.8 s without a word, two clients have two readers, a reader ends with its process, none beside the app is
  `NotInstalled`. Not run: `OutOfDate` (no older reader build exists). Step 4: the defaults stand (250 ms for a
  window, 1000 ms in the background).
- **Changed from the plan:**
  - Fixtures: the 2026-11-20 captures (already the protocol's frame form; the gauge name `Ewd2` written as `Ewd`):
    `p02_mcdu_init.json` (INIT A: 18 texts, 146 characters, 127 not spaces) and `p02_ewd_ground.json` (on the
    ground: 18 texts, 71 characters, 64 not spaces). The plan's "64 characters" for the E/WD counted no spaces.
  - Added: `A330Colours.Word(A330Text)` (null without a colour); the client's `internal Tick()` and a constructor that
    runs no timer, for tests; `A330GaugeNames`; the window's `NeedsColours` / `NeedsHiddenRowsLeftOut` (the waiting
    rows of the Global Constraints), `ShowForm`, `NowMs`, `RefreshNow`, and the protected `Aircraft`, `Sim`,
    `Announcer`, `Gauge` and `RowList` for derived windows; the replay's `Forget`.
  - The window's status rows follow "Changed on 2026-11-21" ("Reading the <display>", and "The display reader
    cannot read the <display>" after 30 s) rather than Task 5's "reading".
  - `Keys` is `KeyRows`.
  - Task 3's "no `hello` within 5 s sets `Failed`": a missed hello now counts as an exit, restarted within the same
    budget (three in five minutes, then `Failed`); the test is `No_hello_in_five_seconds_restarts_the_program`.
  - Added in the whole-plan review: `RowsWithoutFrame`; the pilot's row kept across a gap in frames; nothing but a
    `hello` taken before the reader's `hello`; a not-drawn frame is never complete; a dropped line logged by its
    length and first key only.
  - Extra tests for the Review Focus lines Task 3 named none for: `A_broken_line_is_dropped_and_the_client_carries_on`,
    `Each_client_starts_its_own_program`.
- **Rulings made while working** (Claude's; the owner may reverse any):
  - Clock values are milliseconds of `Environment.TickCount64`, the app's convention for injected clocks.
  - A330 fixtures are read from the source tree, since the frozen test csproj copies only the root `Fixtures` folder.
  - Only the seven states the reader can know parse from its lines; `NotInstalled`, `OutOfDate` and `Failed` are the
    client's own.
  - The client reports `Stopped` until started; `Stop` always ends in `Stopped`; a `Start` after `Stop` begins a new
    run (a full restart budget); within a run `NotInstalled`, `OutOfDate` and `Failed` are final.
  - A dropped line: the first of a run is logged, later ones are not.
  - The notice: a lasting state's words plus ". The MCDU window cannot read its screen.", first at 30 s after the
    aircraft became active, a new reason at once, each once; "A330 displays ready" once after one; spoken with the
    non-interrupting announce. `ResetReader(false)` does nothing; `ResetReader(true)` resets.
  - Display names: captain's MCDU, first officer's MCDU, E/WD, system display, captain's PFD, first officer's PFD,
    captain's ND, first officer's ND, captain's DCDU, first officer's DCDU, ISIS.
  - A waiting row ("Colours not read yet", "List rows not read yet") comes above the rows of a complete frame.
  - A key row's label is the control's label alone when it has no state, else "Label: State".
  - "<Display> is off" only from a not-drawn frame no older than three refreshes; an older one counts as no frame.
  - A choice list presses on `SelectionChangeCommitted`, the main panel's own event (an open list presses once, on
    the pilot's commit).
  - The window polls on its own timer and subscribes to no event of the client.
  - The double speech a window press may cause is plan 01's file: a handoff above, not a change here.
  - A missed hello is retried, not final (R5: BA says it cannot read only when it cannot).
  - One hook for later windows now (`RowsWithoutFrame`, which plan 09 already needs); a post-refresh hook waits for
    a plan that needs one.

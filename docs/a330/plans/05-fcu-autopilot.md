# A330 FCU and Autopilot Implementation Plan (plan 05, early)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. Task 0, the claim, is the controller's own, done before Task 1 is dispatched.

**Goal:** The FCU value windows (Ctrl+H, S, A, V), the autopilot window (Ctrl+P) and the altimeter window (Ctrl+B) are proven and tested, say each value's managed, selected or dashed state as the FCU shows it, show every button's state, call out a knob turned on hardware, and give the app's automation the autopilot members it uses on every other Airbus.

**Architecture:** What each window computes moves out of the dialog code into pure, tested planners (`A330FcuEntry`: what to write for a typed value; `A330FcuState`: what the FCU shows for each window). Writes stay on the definition's existing paths, sent from the UI thread. The altimeter's Standard press keeps only the presses that were measured to work. Knob call-outs use the app's shared FCU value announcer.

**Tech Stack:** C# 13 / .NET 10 Windows Forms, xUnit.

**Spec:** `docs/a330/spec.md` sections 2.3, 3 (R12), 6 (M7); `docs/ini-a330.md` "FCU", "FCU dialogs", "Altimeter STD"; rules [INI-1], `.claude/rules/fcu-callouts.md`, `autopilot-engage-call-sites.md`, [CORE-17], [SIM-20].

## Global Constraints

- Spec section 4 and the index's "Shared conventions" apply.
- Owned files: `Aircraft/IniA330Definition.Fcu.cs`, `Aircraft/A330/A330Fcu*.cs` (new), `Forms/IniA330/IniA330AutopilotWindow.cs`, tests `tests/MSFSBlindAssist.Tests/A330/A330Fcu*Tests.cs`, `A330Autopilot*Tests.cs`; `docs/ini-a330.md`'s FCU, FCU dialogs and Altimeter STD bullets; `docs/a330/evidence/05-fcu-autopilot.md` (new).
- The read-out hotkeys (heading, speed, altitude, V/S spoken on a key) are plan 10's file; this plan gives them `A330FcuState` to say.
- Every write is sent from the UI thread; a delay is awaited there ([SIM-20]).
- A typed value is parsed with `NumberParsing.TryParseTyped` ([CORE-17]) and written with invariant fixed-point formatting (VAR-5).
- No EXPED: the aircraft has no such control.

## Measured on 2026-11-20

- **Task 2 has its variables.** The aircraft publishes what each FCU window shows:
  `INI_FCU_SPD_DASHED`, `INI_FCU_SPD_DOT`, `INI_FCU_HDG_DASHED`, `INI_FCU_HDG_DOT`, `INI_FCU_ALT_DOT`,
  `INI_FCU_VS_DASHED`. Measured at the gate: flight director off, all 0 (speed 100, heading as selected);
  captain's flight director on with a flight plan and V2 entered, speed dashed 1 and dot 1, heading
  dashed 1 and dot 1, altitude dot 0, V/S dashed 1. Still to measure, in the air: each one after a pull
  and a push of its knob, and the altitude dot in a managed climb.
- The FCU's own display is not read by the display reader (spec section 2.1): the windows stay on the
  variables.
- **Task 6, the first officer's knob (M7, on the ground): done.** `AIRLINER_FO_BARO_SET_PULL` set 1 then
  0 gave `XMLVAR_Baro2_Mode` 3 (Standard); `AIRLINER_FO_BARO_SET_PUSH` the same way gave 0 (QNH). The
  third altimeter has `XMLVAR_Baro3_Mode`. Standard in a climb stays with plan 11.
- With the flight director on, the PFD drew the armed modes ALT and NAV as text (plan 09).

## Review Focus

- "0,82" typed for Mach under a comma-decimal culture must set Mach 0.82, never 82 (Task 1 test under de-DE and sv-SE).
- A speed typed in knots while the FCU shows Mach (and the other way round): the unit is swapped first and the value read back in the unit typed (Task 1).
- A value window confirming what it wrote rather than what the FCU then shows: the confirmation is the fresh read-back, and a mismatch is said ("Heading set to 270, not 090") (Task 1).
- A hardware knob turned one click a second for ten seconds must not speak ten times over itself, and BA's own write must not be called out as a knob turn (Task 5).
- The automation engaging the autopilot on the ground or twice (Task 4: the same guards as the other Airbus definitions).

---

### Task 0 [controller]: Claim this plan

As plan 01's Task 0, with this file's path and `docs(a330): claim plan 05` (`Plan: 05`). Branch from the base commit the index records for early plans.

### Task 1: The value windows' entries, planned and tested

**Files:** Create `Aircraft/A330/A330FcuEntry.cs`; modify `Aircraft/IniA330Definition.Fcu.cs`; test `tests/MSFSBlindAssist.Tests/A330/A330FcuEntryTests.cs`.

**Interfaces:**
- Produces:
  ```csharp
  namespace MSFSBlindAssist.Aircraft.A330;
  internal enum A330FcuWindow { Heading, Speed, Altitude, VerticalSpeed }
  /// What one typed entry does: the presses before the write (a unit or mode swap), the variable and value written, and what to read back.
  internal sealed record A330FcuPlan(IReadOnlyList<string> PressesFirst, string WriteVariable, double WriteValue, string ReadBackKey, string Spoken);
  internal static class A330FcuEntry
  {
      /// Null with `error` set when the text is not a value this window takes.
      public static A330FcuPlan? Plan(A330FcuWindow window, string typed, bool machShown, bool trackFpaShown, out string? error);
      public static string Confirm(A330FcuWindow window, double readBack, A330FcuPlan plan);   // "Heading 270", or "Heading set to 270, not 090"
  }
  ```
  Ranges and steps as the windows enforce them today (read them from the `Show*Dialog` bodies; do not widen): heading and track 0-359 with 360 said as 000; speed 100-399 kt or Mach 0.10-0.99 (a value under 1 is Mach); altitude 100-49000 in the knob's step; V/S in hundreds, FPA in tenths of a degree.

- [ ] **Steps 1-5:** tests: `Heading_360_is_written_as_0`, `Mach_is_recognised_by_its_value_and_swaps_the_unit_first`, `A_comma_decimal_Mach_parses_under_de_DE_and_sv_SE`, `An_FPA_is_written_to_the_FPA_dial_when_TRK_FPA_is_shown`, `Out_of_range_is_refused_with_the_windows_words`, `A_read_back_that_differs_is_said`; implement; the four `Show*Dialog` bodies call `Plan` and `Confirm`, and `SetAndConfirm` sends its write and awaits its read-back on the UI thread; commit `refactor(a330): the FCU windows' entries planned and tested`.

### Task 2 [sim]: Managed, selected, dashed

**Files:** Create `Aircraft/A330/A330FcuState.cs`; modify `Aircraft/IniA330Definition.Fcu.cs`; test `A330FcuStateTests.cs`; the evidence file.

**Interfaces:**
- Produces: `internal static class A330FcuState { public static string Describe(A330FcuWindow window, Func<string, double?> read); }`: what the FCU's window shows, in the pilot's words: "Heading 270, selected", "Speed managed", "Altitude 5000, managed", "V/S dashes" (plan 10's read-out hotkeys and this plan's windows both say it).

- [ ] **Step 1:** Measure which `INI_*` L:vars say, for each FCU window: a value is shown or dashed, and the managed dot is lit. Method: with the owner's go-ahead, push and pull each knob (the definition's presses), snapshot the `INI_*` L:vars the definition already registers plus any whose name contains `FCU`, `MANAGED`, `DASH` or `DOT` before and after, and record what moved in the evidence file.
- [ ] **Step 2:** Steps 1-5: `Each_window_says_value_and_managed_or_selected`, `A_dashed_window_says_dashes_and_no_number`, `Track_and_FPA_are_named_when_shown`, `Unread_state_says_the_value_alone`, each under de-DE; register the variables through `AddFcuVariables`; the value windows' titles and the FCU panel's rows use `Describe`; commit `feat(a330): the FCU windows say managed, selected or dashed`.
- [ ] **Step 3 (review, 2026-11-22: the A330 never says managed or selected):** today `INI_SPEED_MANAGED` is a silent cache, the dot and dash variables are not registered, and a speed knob push or pull changes no flight-mode word, so nothing is heard. The variables exist by name (`INI_FCU_SPD_DOT`, `INI_FCU_HDG_DOT`, `INI_FCU_ALT_DOT`, `INI_FCU_SPD_DASHED`, `INI_FCU_HDG_DASHED`, `INI_FCU_VS_DASHED`; Step 1 measures them). Steps 1-5: each window's change between managed and selected is said in the Fenix's sentence ("FCU SPEED Mode: Managed", "FCU HEADING Mode: Selected"), as the A330's FCU follows the Fenix's (owner, 2026-11-21), with its own Ctrl+M row, the first reading silent, and a change BA's own press made said once (the press's read-back, [CORE-7]); the evidence file lists the A32NX's sentence ("Managed speed") beside it. Tests `A_speed_knob_push_says_managed`, `A_heading_knob_pull_says_selected`, `The_first_reading_is_silent`, `A_muted_row_says_nothing`, de-DE. Commit `feat(a330): managed and selected said as on the Fenix`.

### Task 3: The autopilot window shows every button's state

**Files:** `Forms/IniA330/IniA330AutopilotWindow.cs`, `Aircraft/IniA330Definition.Fcu.cs`; test `A330AutopilotWindowTests.cs`.

- [ ] **Steps 1-5:** tests on in-memory rows: `AP1_AP2_and_ATHR_say_off_armed_or_engaged`, `LOC_and_APPR_say_armed_or_active_from_the_flight_modes`, `A_row_with_no_readable_state_shows_its_label_alone`, `A_press_is_not_spoken_again` (CORE-7: the screen reader reads the button's new text); implement: each row's state from the autopilot variables and `CurrentFma()`'s armed and active words (LOC: "armed" while the armed line holds LOC, "active" while lateral starts with LOC; APPR likewise for G/S or the approach capability line); commit `feat(a330): the autopilot window shows each button's state`.

### Task 4: The autopilot members the app's automation uses

**Files:** `Aircraft/IniA330Definition.Fcu.cs`; test `tests/MSFSBlindAssist.Tests/A330/A330AutopilotEngageTests.cs`.

**Interfaces:**
- Produces the overrides the other Airbus definitions have (same signatures as `BaseAircraftDefinition` declares them): `EngageAutopilot`, `IsAutopilotEngaged`, `AutopilotEngageRetryIntervalMs`, `AutopilotEngageWaitsForState`.

- [ ] **Steps 1-5:** tests modelled on the Fenix's and the Headwind A330's autopilot-engage tests: `Engage_presses_AP1_once_when_it_is_off`, `Engage_does_nothing_when_an_autopilot_is_on`, `IsAutopilotEngaged_reads_AP1_or_AP2`, `The_retry_waits_for_the_state_to_read`; implement with `PressAutopilot("A330_AP1")` and the `A330_AP1_ON` / `A330_AP2_ON` reads; commit `feat(a330): autopilot engage for the app's automation`. The press in the air is unproven (M7): the plan lands with this marked "waiting on plan 11" in the record.
- [ ] **Step 2 (review, 2026-11-22: the words differ from the other Airbus aircraft):** the A330 says "Autopilot 1: Engaged" and "Autothrust: Engaged" (`IniA330Definition.Fcu.cs`); the Fenix says "FCU AUTOPILOT 1: Activated", the A32NX "Autopilot 1: On" and "Autothrust: Active". Steps 1-5: the autopilot and autothrust announcements take the Fenix's sentences, as the FCU follows the Fenix (owner, 2026-11-21), the A32NX's listed beside them in the evidence file for the owner; a disconnect is said as the Fenix says it. Tests `Autopilot_1_on_is_said_as_the_Fenix_says_it`, `Autothrust_off_is_said_as_the_Fenix_says_it`. Commit.
- [ ] **Step 3:** The V/S sentence builders (`IniA330Definition.Fcu.cs`, the V/S read-back and the knob call-out) format with the PC's culture (`{x:0}`): under sv-SE a negative value takes the U+2212 minus. They format with the invariant culture ([CORE-21]); test `A_negative_VS_is_said_with_a_plain_minus_under_sv_SE` ("-700"). Commit.

### Task 5: A knob turned on hardware is called out

**Files:** Create `Aircraft/A330/A330FcuCallouts.cs`; modify `Aircraft/IniA330Definition.Fcu.cs`; test `A330FcuCalloutsTests.cs`.

- [ ] **Step 1:** Read `.claude/rules/fcu-callouts.md` and the shared announcer it governs, and the FlyByWire A32NX's use of it. The A330 uses the shared class unchanged; if it needs a line in a shared file, that is a handoff to plan 12 and this task's wiring waits for it.
- [ ] **Steps 1-5:** tests: `A_dial_that_settles_is_spoken_once_with_its_unit` ("Heading 270"), `A_dial_still_turning_is_not_spoken`, `BAs_own_write_is_not_a_knob_turn` (the value windows mark their write), `Each_dial_has_its_Ctrl_M_row_and_a_muted_row_says_nothing`, `The_first_reading_after_a_flight_load_is_silent`, de-DE; implement through `ProcessFcuUpdate`; commit `feat(a330): FCU knob call-outs`.

### Task 6 [sim]: The altimeter's Standard press, measured

**Files:** `Aircraft/IniA330Definition.Fcu.cs`; test `A330FcuTests.cs` (the existing altimeter tests); the evidence file.

- [ ] **Step 1:** On the ground, both knobs: the input event pressed by value (pull to STD, push to QNH) on `AIRLINER_CPT_BARO_SET_*` and the first officer's; read `XMLVAR_Baro1_Mode` and the first officer's mode after each. Then each fallback in `BaroPresses` and `AltimeterCommandPresses` alone: does it change the mode? Record.
- [ ] **Step 2:** Keep only presses that were measured to work; delete the rest and their "not measured" comments; `ToggleStandard` says which side it could not set. Steps 1-5 with a fake press recorder: `Standard_presses_only_measured_presses`, `A_side_that_does_not_follow_is_named`.
- [ ] **Step 3:** Ctrl+B's typed QNH: all three altimeters read back (captain, first officer, standby), in hectopascals and inches, under de-DE.

## In-sim checks (owner)

1. On the ground: Ctrl+H 270, Ctrl+S 250, Ctrl+A 5000, Ctrl+V -700: each confirmed with what the FCU shows; the autopilot window's rows read their states.
2. Turn the heading knob on your hardware (or the sim's key binding): the new heading is spoken once when you stop.
3. In flight (plan 11 flies it): AP 1, A/THR, LOC and APPR from the autopilot window; Standard passing the transition altitude.

The fixes of 2026-12-04 (APPR, and a QNH typed in Standard; the record below):

4. APPR, in flight, on vectors or NAV towards an ILS with AP 1 on and the ILS received: press APPR in the Ctrl+P window. Expected: within two seconds the armed modes call out (LOC and G/S armed, as at 22:51:50 that night), and `debug.log` shows `(>K:AP_APR_HOLD)`. Press APPR again before the capture: the armed modes clear. Press it once more and fly the approach to the capture. (At the gate the same event already armed G/S and disarmed it; see the evidence file.)
5. LOC, in flight with the ILS received: press LOC in the Ctrl+P window. Expected: LOC alone arms. If nothing arms, LOC has the same fault APPR had: say so, and the next build tries `K:AP_LOC_HOLD`, then `AIRLINER_LOC_PUSH` set once (the gate could not tell: nothing arms LOC on the ground).
6. A QNH typed in Standard: in Standard (pull Standard in the Ctrl+B window on the ground, or above the transition altitude), type the local QNH in the Ctrl+B window and press Enter. Expected: both PFDs leave STD and show the QNH, and you hear "Altimeter 1018 hectopascals, 30.06 inches" with the value you typed. If the altimeter stays in STD you hear "Standard is still selected, not 1018 hectopascals" first. Then type another QNH in QNH: as before, the value read back.

## Handoff to plan 12

- **Pilot-facing** (guide: the A330's autopilot section; no key was added, so the hotkey guide is unchanged; changelog `improvement`, inside plan 12's fragment):
  - The value windows (Ctrl+H, S, A, V) say the value read back after a set ("Heading 270", "Speed 250 knots", "Mach 0.82", "Altitude 5000 feet", "Vertical speed -700 feet per minute"), and a miss as the Fenix says it ("Heading set to 270, not 090."). A speed typed in the other unit swaps the unit first.
  - The FCU panel's rows say what each window shows: "Speed 250 knots, selected", "Altitude 5000 feet, managed", "Speed managed", "V/S dashes".
  - New call-outs, each with its Ctrl+M row: "FCU SPEED Mode: Managed" (and HEADING, ALTITUDE), and a knob turned on hardware ("Heading 270", said once, two to four seconds after the knob stops; the rows are FCU speed, FCU heading, FCU altitude, FCU vertical speed).
  - Changed words: "FCU AUTOPILOT 1: Activated" and "Off" (it said "Autopilot 1: Engaged"), likewise FCU AUTOPILOT 2 and FCU ATHR.
  - The autopilot window (Ctrl+P) shows each button's state: AP 1, AP 2 and A/THR engaged or off; LOC and APPR armed or active; the knob rows managed or selected; the V/S rows dashes.
  - The app's automatic autopilot engage works on the A330: it presses AP 1 once, only when both autopilots read off.
  - Altimeter: Standard says which side did not follow; a typed QNH is read back from all three altimeters, and one that differs is named.
  - Added 2026-12-04, from the owner's flight that night (record below): the APPR button arms LOC and G/S (it armed nothing: it now sends the simulator's own approach hold); a QNH typed in the Ctrl+B window while Standard is selected leaves Standard first, as on the Fenix, and if the altimeter stays in Standard the pilot hears "Standard is still selected, not 1018 hectopascals" before anything else (it said "Altimeter shows 1013 hectopascals, not 1018").
  - The guide line for that (CORE-19), proposed for the A330's "Autopilot / FCU windows" section, in place of its last sentence: "Input Ctrl+B opens the altimeter window. Type hectopascals (900 to 1100) or inches (26.00 to 32.00) and press Enter: BA sets all three altimeters and reads the setting back. If STD is selected, BA leaves STD first, as on the Fenix; if the altimeter stays in STD, you hear *"Standard is still selected"*. The window's **Standard** button switches between STD and QNH." The note at the top of the A330 section keeps APPR and LOC "not checked in flight yet" until in-sim checks 4 and 5 pass.
  - The changelog for that: no fragment of its own. The A330 is not released yet, so a pilot has never met the old behaviour; plan 12's `aircraft` fragment covers it, and should claim APPR only once check 4 has passed.
- **Rule proposals** (one-line forms; plan 12 assigns the numbers after INI-16; the full text is this plan's record and `docs/a330/evidence/05-fcu-autopilot.md`):
  - INI-16: the A330's altimeter Standard is pressed only by the presses measured to work, per side: `AIRLINER_CPT_BARO_SET_PULL`/`_PUSH` and `AIRLINER_FO_BARO_SET_PULL`/`_PUSH` by value (`A330FcuAltimeter.StandardPresses`); never the event's `_Push`/`_Release` action (measured: nothing) or an unmeasured L:var command, and never behind the calculator-path check, which it does not use.
  - A new rule: `A330FcuState.IsManaged` and `IsDashed` are the one place the `INI_FCU_*_DOT` and `INI_FCU_*_DASHED` variables are read; a window, a row or a call-out never reads them another way.
  - A new rule: the A330's knob call-outs pass through `A330FcuCallouts` before `AnnounceFcuValue`: a window is handed over only after `QuietSamplesToSettle` quiet samples, and every FCU write of the app's own marks the windows it moves before its send (`MarkOwnFcuWrite`, `MarkOwnFcuPress`); a V/S push or pull marks none.
  - Mirrors for `IniA330Definition.Fcu.cs` and `Aircraft/A330/A330Fcu*.cs`: [FO-18] (the file overrides `IsAutopilotEngaged`), [A320-37] and [A320-38] (it calls `AnnounceFcuValue`); the globs of `.claude/rules/fcu-callouts.md` do not reach `Aircraft/A330/`.
- **Frozen files:**
  - `IniA330Definition.Handlers.cs`: `OnSimContextReset` should call base (the base starts the shared FCU announcer's settle after a flight load; today plan 05's `ResetFcuBaselines(true)` starts it in its place). `PressByValue` should return whether the press went out, so a log line and a mark of the app's own write can tell.
  - `IniA330Definition.Hooks.cs`: `OnContinuousBatchDelivered` has no hook; plan 05 overrides it in `IniA330Definition.Fcu.cs` (it calls base). A plan that needs the end of a batch too asks for a hook first.
  - The shared FCU announcer needed no change.
- **For plan 10:** `A330FcuState.Describe(window, read)` is ready for the read-out hotkeys. `SpeedManaged()` still reads `INI_SPEED_MANAGED`, while the rows and the call-out read `INI_FCU_SPD_DOT`: the measurement of Task 2 Step 1 says which is right in the air.
- **Rule proposal, added 2026-12-04:** INI-n: the A330's APPR press is the stock `K:AP_APR_HOLD` through the calculator, never a write of `INI_APPROACH_BUTTON`, which is the button's state that the aircraft writes back (2026-12-04: six pulses armed nothing in flight; at the gate `K:AP_APR_HOLD` armed and disarmed G/S while the pulse and `AIRLINER_APPR_PUSH` did nothing). Measured on the ground; confirm with in-sim check 4 before plan 12 adds it.
- **For plan 11:** M7's list: AP 1, AP 2, A/THR, LOC, APPR pressed in the air and read back; the automation's AP 1 press in the air; Standard in the climb, on both knobs; the managed dots and the dashes after each knob push and pull (Task 2 Step 1), if the owner has not measured them before.

## Execution record

Kept in this file only, so no other plan's push ever touches it.

- **Status:** waiting on owner: every task that needs no simulator is done and reviewed (Tasks 1, 3, 4 and 5, Task 2 Steps 2 and 3, Task 6 Steps 2 and 3); the measurements in the simulator and the in-sim checks wait on the owner (below). Pushed at the owner's word on 2026-12-04, with the fixes from the owner's flight of that day (APPR, and an altimeter set over Standard); the in-flight checks still wait.
- **Claimed by:** wolfman1360
- **Worked by:** wolfman1360, with Claude (subagent-driven development: an implementer and a review a task, a whole-plan review)
- **Started:** 2026-12-01, from 3bb416199 (the branch tip, plans 01 to 04 and 07 landed)
- **Landed:** not yet (waiting on owner). The claim was pushed on 2026-12-01 (37a8ff710); the work, rebased onto the branch's b8ce308fa (plan 06's push), on 2026-12-04. The four commits of the flight's fixes gained their `Plan: 05` line in that rebase.
- **Tests at landing:** not landed. On 2026-12-01 at bf20b383c: C# 28,750 of 28,750 (`--filter "FullyQualifiedName!~ClaudeRulesHookTests"`, run from PowerShell). Before the push of 2026-12-04, rebased onto b8ce308fa (the whole suite from PowerShell): 29,135 passed, 1 failed, `ClaudeRulesHookTests.Shell_guard_resolves_git_bash_paths`, which fails on this machine's checkout path (two spaces in a folder name) and touches nothing of this plan's.
- **Tasks:** Tasks 1, 3, 4 and 5 are done; Tasks 2 and 6 are done but for their measurements in the simulator. Each was reviewed; four of the six needed one fix round.
  - Task 1, `A330FcuEntry`: what a typed value writes and what is said back, behind the four window specs. The write and its read-back moved onto the UI thread (they ran on a pool thread).
  - Task 2, Steps 2 and 3, `A330FcuState` and the mode call-outs, built on the gate measurement of 2026-11-20. Step 1 waits on the owner.
  - Task 3, the autopilot window's states (`A330FcuAutopilotRows`). One fix round: the test of "a press is not spoken again" never reached a press.
  - Task 4, the engage members (`A330FcuAutopilotEngage`), the Fenix's words for the autopilots and the autothrust, and the minus-sign test. One fix round: the calculator-path check sat outside the tested decision. The press in the air is unproven (M7): waiting on plan 11.
  - Task 5, the knob call-outs (`A330FcuCallouts`). One fix round: a shell write had re-encoded two comment lines of the FCU file, restored byte for byte.
  - Task 6, Steps 2 and 3, `A330FcuAltimeter`: Standard by value on each knob with the side that did not follow named, and all three altimeters read back. One fix round: Standard was still refused when the calculator path was down, though it no longer uses it. The rest of Step 1 waits on the owner and plan 11.
- **Waiting on the owner:**
  1. Task 2 Step 1, in flight with the autopilot and the autothrust on, each press at the owner's go-ahead: push and pull each FCU knob and record `INI_FCU_*_DOT` and `INI_FCU_*_DASHED` before and after (the list is in the evidence file). It also says which of `INI_SPEED_MANAGED` and `INI_FCU_SPD_DOT` is right for managed speed.
  2. Task 6: whether altimeter 2 is the first officer's and altimeter 3 the standby's on this aircraft (set a QNH with Ctrl+B and compare). Standard in a climb is plan 11's.
  3. The in-sim checks above, 1 and 2, and with them: that the autopilot window's rows read right; what the FCU's dials do when the aircraft is powered up (a jump there would be called out as a knob turn); whether a panel row follows when only a dot or the dashes change (it repaints with the list's own refresh, as before this plan).
  4. By ear: a knob's call-out comes two to four seconds after the knob stops (the app samples once a second and waits for two quiet samples, the least that keeps a knob turned one click a second silent until it stops). Say if that is too slow. Answered by the owner's ruling of 2026-12-11 (below): as the Fenix's.
  5. The words where the Fenix and the A32NX differ (the evidence file lists them side by side): the knob call-out ("Heading 270"; the A32NX says "Heading 270 degrees"), and the Ctrl+M rows "FCU heading" and "FCU vertical speed", which also mute track and flight path angle without saying so. Answered by the owner's ruling of 2026-12-11 (below): the Fenix's.
  6. The rulings below, to keep or reverse. Answered by the owner's ruling of 2026-12-11 (below): kept.
- **The owner's ruling of 2026-12-11**, quoted: "everything should mirror the fenix as much as possible. Any rulings should be treated as superior". For this plan: where the A330's FCU call-outs and Ctrl+M rows differ from the Fenix's, they become the Fenix's (the evidence file's table gives the Fenix's form, the generic "FCU HEADING: 270", and says its Mach and decimal forms were not heard in the simulator); the rulings below stand. Not built yet: the call-out still says the A330's own words ("Heading 270"); it is this plan's to build, against the Fenix's code for the words, the timing and the Ctrl+M rows.
  7. The push of everything after the claim.
- **In-sim results:** none yet. Nothing was run in the simulator for this plan on 2026-12-01: the owner was flying. It builds on the measurements of 2026-11-19 and 2026-11-20 ("Measured on 2026-11-20", above, and `docs/ini-a330.md`); the simulator's version was not recorded with them.
- **Changed from the plan:**
  - Branched from the branch tip, not the early-plan base (the rebase before a push makes them the same).
  - Task 1: the plan's "four `Show*Dialog` bodies" had become the Fenix's windows, built from specs, so the planner sits behind the specs and their checks and words stay. Mach stays 0.10 to 0.89, as the windows enforce it (the plan wrote 0.99 and "do not widen"). `PressesFirst` is a list of input events set by value, not of strings. A unit swap the aircraft refuses stops the set.
  - Task 2: the code came before its measurement (Step 1). The value windows keep the Fenix's titles; `Describe` feeds the FCU panel's rows and waits for plan 10's read-outs.
  - Task 3: the A/THR row says engaged or off, never armed. The knob rows say managed or selected (the heading and altitude rows showed the flight modes before); the V/S rows say dashes or nothing.
  - Task 4: Step 3 needed no code, only its test: Tasks 1 and 2 had already moved every FCU sentence to the invariant culture.
  - Task 5: a settle step stands in front of the shared announcer, which alone speaks each change at the end of its batch. The app's own writes are marked by the A330 itself, not left to the shared 2.5 s echo window, which the settle can outlast. `OnContinuousBatchDelivered` is overridden in `IniA330Definition.Fcu.cs`, and the settle after a flight load is started from `ResetFcuBaselines(true)`, because the definition's `OnSimContextReset` does not call base (handoff).
  - Task 6: the code came before the rest of its measurement (Step 1), on what was already measured: the fallbacks never shown to work are deleted. Standard no longer waits on the calculator path.
  - Beyond the plan's file list: one shared test helper, `tests/MSFSBlindAssist.Tests/A330/A330FcuAnnounceSession.cs`. No file of another plan was changed.
  - The commits' co-author line changes at ad1b14615: the session's model changed on 2026-12-01.
- **Rulings made while working** (all Claude's, each the owner's to reverse):
  - The plan names four dialog bodies that no longer exist; where does the planner go? Behind the four window specs, which keep the Fenix's checks and words.
  - Mach up to 0.99 or 0.89? 0.89: the plan's own "do not widen" binds.
  - What does a set say? The value read back when it landed ("Heading 270"); the Fenix's sentence on a miss ("Heading set to 270, not 090."); "... sent, the FCU did not report back" with no read-back.
  - May Task 2's code be built before Step 1's measurement? Yes, on the gate measurement of 2026-11-20 (dot lit is managed, dashed is dashes), with the reading in one place (`A330FcuState.IsManaged`, `IsDashed`) to correct afterwards.
  - Do the value windows' titles carry the state, as the plan says? No: the titles are the Fenix's and tests pin them. The state is in the panel rows.
  - Does the A/THR row say "armed"? No: no variable or measured flight-mode word says it, and none is invented (spec section 4).
  - What do the knob rows of the autopilot window say? The window's managed or selected, from the one reading in `A330FcuState`; the V/S rows "dashes" or nothing, since nothing measured says a shown V/S value means V/S is selected.
  - May Task 6's code be built before the rest of Step 1? Yes, on the presses already measured; the two fallbacks never shown to work are deleted, as the plan says.
  - A unit swap the aircraft refuses: write the value anyway? No: the set stops (the refusal is already said).
  - What does a knob turned on hardware say? The A330's own value words, the same as its read-backs and rows ("Heading 270"): the plan's own example. They equal the A32NX's for speed, Mach, altitude and vertical speed; the A32NX's heading adds "degrees", and the Fenix says "FCU HEADING: 270".
  - How does a knob still turning stay silent? Two quiet once-a-second samples before a value is said; one would speak in the middle of a turn of one click a second.
  - Which of the app's own presses silence the knob call-out? Those something else already says: a value window's set, a speed or heading push or pull, the HDG-V/S / TRK-FPA key. A V/S push or pull and the SPD/MACH key do not: the knob call-out is their only confirmation (the A32NX's rule).
  - Which co-author line? The session model's: Opus 5.5 up to 9da6027ab, Fable 5.2 from ad1b14615 on.
  - A shared test helper outside the plan's test-file pattern (`A330FcuAnnounceSession.cs`)? Allowed: two test classes need it.
- **2026-12-04, two fixes from the owner's flight that night** (a side session, on branch `fix/a330-appr-and-std-baro-p05`, cut from this plan's tip e90a15465 because this plan had rewritten the file; not pushed; evidence: "2026-12-04, in flight" in the evidence file):
  - APPR sends `K:AP_APR_HOLD` through the calculator, not the `INI_APPROACH_BUTTON` pulse that armed nothing six times; the button table gained a fifth field, the stock key event. Measured at the gate at 23:33 that night, at the owner's go-ahead: `K:AP_APR_HOLD` armed G/S and a second one disarmed it; the pulse and `AIRLINER_APPR_PUSH` (set 1 then 0, or `_Push`/`_Release`) did nothing; `INI_APPROACH_BUTTON` is the button's state. LOC is unchanged: none of its four presses armed anything on the ground, where APPR's LOC half does not arm either (in-sim check 5).
  - A QNH typed in Standard leaves Standard first (`A330FcuAltimeter.SetLeavesStandardFirst`, the Standard button's own presses), and `QnhVerdict` says Standard before any value check; the "set behind standard" sentence and its two test lines are gone (in Standard the setting reads 1013.25, so it could never be confirmed). The first officer's mode is read back too.
  - Rulings (Claude's, the owner's to reverse): a set in Standard leaves it, as the Fenix's window does, rather than greying the value out as the A32NX's does, because the A330's windows follow the Fenix's (owner, 2026-11-21); LOC stays on its pulse until a flight shows which press works, rather than moving to `K:AP_LOC_HOLD` by analogy; no changelog fragment or guide edit on the branch (plan index: plan 12 writes them), the lines are in the handoff above.
  - Left in the parked aircraft by the gate test: `INI_AUTOPILOT_CAPABILITY` read 1 after the disarm (4 before). The aircraft computes it; nothing else differed.
  - Tests: C# 28,757 of 28,757 at 80095f5f8 (`--filter "FullyQualifiedName!~ClaudeRulesHookTests"`, run from PowerShell).

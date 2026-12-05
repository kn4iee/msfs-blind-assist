// Plan 06 owns this file: the First Officer.

using MSFSBlindAssist.SimConnect;
using MSFSBlindAssist.Aircraft.A330;

namespace MSFSBlindAssist.Aircraft;

public partial class IniA330Definition
{
    /// <summary>The First Officer's own read-only keys (FirstOfficer/IniAirbus).</summary>
    internal const string FoEng1AvailKey = "A330_FO_ENG1_AVAIL", FoEng2AvailKey = "A330_FO_ENG2_AVAIL",
        FoApuFlapKey = "A330_FO_APU_FLAP", FoGearLeftKey = "A330_FO_GEAR_LEFT", FoGearRightKey = "A330_FO_GEAR_RIGHT",
        FoEngineCoversKey = "A330_FO_ENGINE_COVERS";

    /// <summary>Recorder ground control's own state (FirstOfficer/IniAirbus: the read of A330_CVR_GND_CTL).</summary>
    internal const string FoGndCtlKey = "A330_FO_GND_CTL";

    /// <summary>The fire tests' own state, lit while the test runs (FirstOfficer/IniAirbus: the reads of A330_ENG_FIRE_TEST
    /// and A330_APU_FIRE_TEST).</summary>
    internal const string FoEngFireTestKey = "A330_FO_ENG_FIRE_TEST", FoApuFireTestKey = "A330_FO_APU_FIRE_TEST";

    /// <summary>The flap schedule's speeds (FirstOfficer/IniAirbus/IniAirbusFlapSchedule).</summary>
    internal const string FoFSpeedKey = "A330_FO_F_SPEED", FoSSpeedKey = "A330_FO_S_SPEED", FoGreenDotKey = "A330_FO_GREEN_DOT";

    internal static readonly (string key, string name, string display, string units, SimVarType type)[] FoReadVars =
    {
        (FoEng1AvailKey, "ENGINE_1_AVAIL", "Engine 1 available", "number", SimVarType.LVar),
        (FoEng2AvailKey, "ENGINE_2_AVAIL", "Engine 2 available", "number", SimVarType.LVar),
        (FoApuFlapKey, "INI_APU_FLAP_PERCENT", "APU air intake flap", "number", SimVarType.LVar),
        (FoGearLeftKey, "GEAR LEFT POSITION", "Left main gear", "percent", SimVarType.SimVar),
        (FoGearRightKey, "GEAR RIGHT POSITION", "Right main gear", "percent", SimVarType.SimVar),
        // The simulator's engine covers: A:COVER ON:1, the index the EFB agent's Engine Covers button reads and writes
        // (coherent-a330-efb-agent.js, A.EQUIP_STATE: 0 chocks, 1 engine covers, 2 pitot covers; INI-9). Stock, never an
        // L:var (VAR-2). An engine start with them on holds N2 at 0 for a minute (measured), so the start flow reads them first.
        (FoEngineCoversKey, "COVER ON:1", "Engine covers", "bool", SimVarType.SimVar),
        // Recorder ground control's own state (0 Auto, 1 On), the First Officer's read of A330_CVR_GND_CTL, whose map read
        // is only its input event, the last value written. Measured 2026-11-30 on the ground (plan 06, the owner's run): set
        // by value through AIRLINER_GND_CTL, INI_GND_CTL followed the switch both ways within 2 s with nothing else changing,
        // and went 0 to 1 when the First Officer's Preflight step sent On.
        (FoGndCtlKey, "INI_GND_CTL", "Recorder ground control", "number", SimVarType.LVar),
        // The fire tests' own state, 1 while the test runs: the First Officer's reads of A330_ENG_FIRE_TEST and
        // A330_APU_FIRE_TEST. Measured 2026-11-30 on the ground (plan 06, the owner's run): each key's _Push held set its
        // INI_*_FIRE_TEST to 1 with the master warning and its ECAM page (the APU's INI_APU_SQUIB too), and its _Release
        // cleared them. INI_ENG1_FIRE_TEST and INI_ENG2_FIRE_TEST stayed 0: one engine test key on this aircraft.
        (FoEngFireTestKey, "INI_ENG_FIRE_TEST", "Engine fire test lit", "number", SimVarType.LVar),
        (FoApuFireTestKey, "INI_APU_FIRE_TEST", "APU fire test lit", "number", SimVarType.LVar),
        // The aircraft's own F, S and green dot speeds (plan 04's evidence, 2026-11-28): INI_F_SPEED, INI_S_SPEED and
        // INI_GREENDOT_SPEED, which the read-outs use, are not in the aircraft's list at load and read 0, while these
        // read 147, 173 and 209 kt on the ground, the MCDU PERF TAKE OFF page's F, S and O. Whether they are the speed
        // tape's in flight is plan 11's to measure; until then the flap schedule that reads them stays off.
        (FoFSpeedKey, "FCPC_F_SPEED", "First Officer F speed", "number", SimVarType.LVar),
        (FoSSpeedKey, "FCPC_S_SPEED", "First Officer S speed", "number", SimVarType.LVar),
        (FoGreenDotKey, "FMGEC_GD_SPD", "First Officer green dot speed", "number", SimVarType.LVar),
    };

    /// <summary>
    /// How a First Officer write of <paramref name="key"/> reaches the aircraft through
    /// <see cref="HandleUIVariableSet"/>, so the First Officer can refuse a write that cannot land
    /// instead of reporting success (HandleUIVariableSet itself only speaks the failure, and the First
    /// Officer suppresses that). <c>Calc</c>: the calculator path (MobiFlight) — a push, rpn or toggle
    /// control. <c>InputEvent</c>: SetInputEvent / a value press on this input
    /// event. <c>Toggle</c>: the control presses only when its read differs, so an unread state must not
    /// be written. <c>HoldMs</c>: a held momentary key: the map's hold, which the panel's own press holds it for
    /// (<see cref="PushEvent"/>: the fire tests 5000 ms, T.O CONFIG 3000 ms), so the First Officer's press is the
    /// panel's and its step lasts as long (a window closed mid-hold releases it at once: <see cref="FoReleaseHeld"/>).
    /// Null: not a control the First Officer may write.
    /// </summary>
    internal (bool Calc, string? InputEvent, bool Toggle, int HoldMs)? FoWriteRoute(string key)
    {
        GetVariables();
        // a level is pressed, and a press of the level already armed turns it off (SetAutobrake): a toggle, so never
        // pressed while INI_AUTOBRAKE_LEVEL is unread
        if (key == A330SharedKeys.Autobrake)
            return (false, AutobrakeEvent(3), true, 0);
        // the ground-spoiler arm (the definition's own control, the panel's calculator write of SPOILERS_ARM_ON / _OFF): the
        // First Officer's, measured 2026-11-30 on the ground (plan 06 Task 4): each set INI_SPOILERS_ARMED within 2 s. The
        // disarm lands only with a value before it on the calculator's stack: a bare (>K:SPOILERS_ARM_OFF) did nothing there.
        // The definition's Write always puts its "n 0 *" first, which leaves that 0, so the panel's disarm works; a line
        // written by hand for this aircraft's disarm needs the 0 too
        if (key == FirstOfficer.IniAirbus.IniAirbusKeys.SpoilersArmed)
            return (true, null, false, 0);
        // the flap lever (the definition's own control, the panel's calculator write of FLAPS_SET): the First Officer's,
        // measured 2026-11-30 on the ground (plan 06 Task 4): FLAPS HANDLE INDEX read 1 at once and back to 0 within 2 s,
        // and 2, 3 and 4 within 2 s that evening. After Start writes the plan's take-off flaps, After Landing 0; the
        // automation manager's flap schedule (spec D6) waits on its gates
        if (key == A330SharedKeys.Flaps)
            return (true, null, false, 0);
        // an FCU button that pulses its press flag (plan 05's, not in the map; the First Officer presses the knob pushes
        // before start): PressAutopilot sends it through the calculator, so the calculator path must be up
        if (AutopilotButtons.Any(b => b.key == key && b.pulse != null))
            return (true, null, false, 0);
        if (!_controlsByKey.TryGetValue(key, out var c) || c.Kind == "status") return null;
        return c.Mode switch
        {
            // a key with a press value is pressed by ONE set of that value through its input event, as the panel presses
            // it (A330Write.Press: the rudder trim reset), never its _Push/_Release
            "push" when !string.IsNullOrEmpty(c.Event) && c.Press is not null => (false, c.Event, false, 0),
            "push" when !string.IsNullOrEmpty(c.Event) => (true, null, false, c.HoldMs ?? 0),
            "rpn" when !string.IsNullOrEmpty(c.Rpn) => (true, null, false, c.HoldMs ?? 0),
            // the push-buttons are pressed by value through their input event (measured by the panel sweep, 2026-11-27)
            "toggle" when A330Write.PressedByValue(c) => (false, c.Event, true, 0),
            "toggle" when !string.IsNullOrEmpty(c.Rpn) || !string.IsNullOrEmpty(c.Event) => (true, null, true, 0),
            "set" when !string.IsNullOrEmpty(c.Event) => (false, c.Event, false, 0),
            _ => null,
        };
    }

    /// <summary>
    /// The First Officer's write: the panel's own (<see cref="HandleUIVariableSet"/>), true only when a hook claimed it
    /// AND the panel did not refuse it. A refused pick is still "handled" (so MainForm never writes the read variable
    /// itself), so HandleUIVariableSet alone answers true for it; the panel marks the refusal, as a window's press reads
    /// it (<see cref="PressFromWindow"/>). Cleared first, so a hook that never touches it cannot leave an old one.
    /// </summary>
    /// <param name="markEcho">True when a line the First Officer speaks says this write (a flow step's, while "Speak flow
    /// progress" is on): the panel's announcement of it is then silenced (<see cref="MarkFoEcho"/>). False for a hand
    /// tick and the automations, whose move the panel's announcement still confirms.</param>
    internal bool FoSet(string key, double value, SimVarDefinition varDef, SimConnectManager sim,
        Accessibility.ScreenReaderAnnouncer announcer, bool markEcho)
    {
        _writeRefused = false;
        if (!HandleUIVariableSet(key, value, varDef, sim, announcer) || _writeRefused) return false;
        if (markEcho) MarkFoEcho(key, value);
        return true;
    }

    /// <summary>
    /// A flow step says its own write, in the First Officer's words ("Dome light: bright"), so the panel's announcement
    /// of the same change is that write's echo, a second voice in the panel's words ("CTL Toggle: On"; [CORE-7]; the
    /// owner's ruling of 2026-12-04, plan 06's record). Marked only once the panel took the write, so a refused write
    /// mutes nothing; one the panel found already done sends nothing, and its marks lapse unused. A row MainForm
    /// announces is marked in its echo gate (<see cref="FoEchoSink"/>): value-matched and consumed once for a row it
    /// announces itself, time-matched for one the definition says from inside ProcessSimVarUpdate (the flap lever's
    /// detents); either way the baseline moves, so a change from anywhere else after the echo still speaks. A row the
    /// definition announces itself (a key's state row; the first row of a variable two rows read, for a pick of either)
    /// takes the press-echo window a pilot's press arms (<c>SendPress</c>, <c>PickSelector</c>): time-matched, so a
    /// change of that row made elsewhere inside the window is silent too.
    /// </summary>
    private void MarkFoEcho(string key, double value)
    {
        FoEchoSink(key, value);
        long until = NowMs() + FoEchoWindowMs;
        if (_controlsByKey.TryGetValue(key, out var c) && StateRowKey(c) is { } stateKey) _pressEchoUntil[stateKey] = until;
        if (_sharedReadFirst.TryGetValue(key, out var first)) _pressEchoUntil[first] = until;
        if (_sharedReadFirsts.Contains(key)) _pressEchoUntil[key] = until;
    }

    /// <summary>
    /// A flow step's press changes a row its key names no state for (the ECAM status key: the page read shows its measured
    /// page, <see cref="IniAirbusKeys.MeasuredEcamPage"/>), so <see cref="MarkFoEcho"/> cannot find it: the First Officer
    /// marks that row's echo here, with the value the press leaves, in MainForm's gate and, for a row the definition
    /// announces itself (the page read is a state row of the other page keys), in its press-echo window. Called only
    /// for a press that went out, by a step whose line is spoken.
    /// </summary>
    internal void MarkFoReadEcho(string rowKey, double value)
    {
        FoEchoSink(rowKey, value);
        if (StateRowKeys.Contains(rowKey)) _pressEchoUntil[rowKey] = NowMs() + FoEchoWindowMs;
    }

    /// <summary>How long a First Officer write quiets a row the definition announces itself: the same window a pilot's
    /// press arms (<c>SendPress</c>, <c>PickSelector</c>), twice the panel's read-back delay.</summary>
    internal const long FoEchoWindowMs = 2L * ReadBackDelayMs;

    /// <summary>
    /// Where a First Officer write's echo is marked in MainForm's echo gate (<see cref="MainForm.SuppressUiEcho"/>,
    /// [CORE-8], [CORE-9]): the row and the value the write leaves. Tests replace it.
    /// </summary>
    internal Action<string, double> FoEchoSink { get; set; } = MarkMainFormEcho;

    /// <summary>
    /// The live sink: MainForm's own gate. MainForm and the shared First Officer window factory are not plan 06's to
    /// change (its handoff asks plan 12 to hand this gate to the profile instead), so the main window is found among the
    /// open forms, on the UI thread the First Officer writes on ([SIM-20]). With none open (a test run) the mark is dropped.
    /// </summary>
    private static void MarkMainFormEcho(string key, double value)
    {
        foreach (System.Windows.Forms.Form form in System.Windows.Forms.Application.OpenForms)
            if (form is MainForm main) { main.SuppressUiEcho(key, value); return; }
    }

    /// <summary>
    /// Releases the held momentary key <paramref name="key"/> now: its own <c>_Release</c>, the line the panel's press sends
    /// at the end of its hold (<see cref="PushEvent"/>), through the panel's calculator path. For a First Officer window that
    /// closes mid-hold (an aircraft switch, app exit): on app exit MainForm disconnects right after closing the window, and
    /// the press's own release would then go nowhere, leaving the test held (the fire bell ringing). The press's own
    /// release still follows at the hold's end, a second <c>_Release</c> (unmeasured). False when the key is no held push
    /// key or the calculator path is down.
    /// </summary>
    internal bool FoReleaseHeld(string key, SimConnectManager sim)
    {
        GetVariables();
        if (!_controlsByKey.TryGetValue(key, out var c) || c.Mode != "push" || string.IsNullOrEmpty(c.Event)
            || c.Press is not null || c.HoldMs is not > 0) return false;
        var io = IoFor(sim);
        if (!io.CanCalc()) return false;
        io.Calc($"(>B:{c.Event}_Release)");
        return true;
    }

    /// <summary>The system display page the ECAM key <paramref name="key"/> selects, as the number the variable its
    /// <c>state</c> names reads (the map's <c>selects</c>); null when the map names none (A330_ECAM_STS: plan 04 found
    /// no key that selects the Status page). The First Officer reads a page press back by it, and where it is null by the
    /// page measured for the key (STS: 14, measured 2026-11-30; IniAirbusKeys.EcamStatusPage).</summary>
    internal int? FoEcamPage(string key)
    {
        GetVariables();
        return _controlsByKey.TryGetValue(key, out var c) ? EcamPageSelectedBy(c) : null;
    }

    /// <summary>The system display page the map control <paramref name="c"/> selects (its <c>selects</c>, on the variable
    /// its <c>state</c> names), or null when it names none. One rule for <see cref="FoEcamPage"/> and the First Officer's
    /// page reads (<c>IniAirbusStateEvaluator</c>), which have no definition.</summary>
    internal static int? EcamPageSelectedBy(A330ControlMap.Control c) =>
        !string.IsNullOrWhiteSpace(c.State) && c.Selects is double page ? (int)Math.Round(page) : null;

    /// <summary>The generated map's row for <paramref name="key"/>, the very row the panel's planner plans a pick of it from
    /// (<see cref="A330Write.ToPosition"/>), or null for a key that is no map control. The First Officer reads a write back
    /// within the planner's own tolerance, taken from this row (FirstOfficer/IniAirbus, the executor's read-back).</summary>
    internal A330ControlMap.Control? FoMapControl(string key)
    {
        GetVariables();
        return _controlsByKey.TryGetValue(key, out var c) ? c : null;
    }

    /// <summary>The read-back value of the generated control <paramref name="key"/> for the position
    /// labelled <paramref name="label"/>, or null when the control or label does not exist (tests pin the
    /// First Officer's values against the measured map).</summary>
    internal double? FoPositionValue(string key, string label)
    {
        GetVariables();
        return _controlsByKey.TryGetValue(key, out var c)
            ? c.Positions?.FirstOrDefault(p => p.Label == label)?.Value : null;
    }

    partial void AddFirstOfficerVariables(Dictionary<string, SimVarDefinition> vars)
    {
        // ---------------- First Officer reads (OnRequest, silent; polled by the FO window) ----------------
        // Each name is in the aircraft's own panel-state files (data/panelstates/*.ini in the streamed
        // package) with values that follow the state they name: ENGINE_n_AVAIL 0 cold and
        // dark, 1 ready for take-off (the E/WD's green AVAIL); INI_APU_FLAP_PERCENT 0 cold and dark, 1 with
        // the APU running or still spinning down. The speeds are plan 04's evidence (above), INI_GND_CTL and the fire
        // tests' states plan 06's measurements (above). Read only — the First Officer never writes them.
        foreach (var (key, name, display, units, type) in FoReadVars)
            if (!vars.ContainsKey(key)) OnRequestVar(vars, key, name, display, units, type);
    }
}

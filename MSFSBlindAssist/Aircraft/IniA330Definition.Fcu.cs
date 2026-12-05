// Plan 05 owns this file: the FCU, the autopilot and the altimeter.

using System.Globalization;
using MSFSBlindAssist.Accessibility;
using MSFSBlindAssist.Forms;
using MSFSBlindAssist.Hotkeys;
using MSFSBlindAssist.SimConnect;
using MSFSBlindAssist.Utils;
using MSFSBlindAssist.Utils.Logging;
using MSFSBlindAssist.Aircraft.A330;

namespace MSFSBlindAssist.Aircraft;

public partial class IniA330Definition
{
    /// <summary>FCU buttons: key -> what a press does (an L:var press flag, an input event, or a stock key event sent
    /// through the calculator).</summary>
    internal static readonly (string key, string label, string? pulse, string? inputEvent, string? keyEvent)[] AutopilotButtons =
    {
        ("A330_AP1", "AP 1", "INI_AP1_BUTTON", null, null),
        ("A330_AP2", "AP 2", "INI_AP2_BUTTON", null, null),
        ("A330_ATHR", "A/THR", null, "AIRLINER_ATHR_PUSH", null),
        ("A330_SPD_PULL", "Speed knob pull (selected speed)", "INI_FCU_SELECTED_SPEED_BUTTON", null, null),
        ("A330_SPD_PUSH", "Speed knob push (managed speed)", "INI_FCU_MANAGED_SPEED_BUTTON", null, null),
        ("A330_HDG_PULL", "Heading knob pull (selected heading)", "INI_FCU_SELECTED_HEADING_BUTTON", null, null),
        ("A330_HDG_PUSH", "Heading knob push (managed, NAV)", "INI_FCU_MANAGED_HEADING_BUTTON", null, null),
        ("A330_ALT_PULL", "Altitude knob pull (open climb or descent)", "INI_FCU_ALTITUDE_PULL_COMMAND", null, null),
        ("A330_ALT_PUSH", "Altitude knob push (managed climb or descent)", "INI_FCU_ALTITUDE_PUSH_COMMAND", null, null),
        ("A330_VS_PULL", "V/S knob pull (selected vertical speed)", null, "AIRLINER_MCU_VS_PULL", null),
        ("A330_VS_PUSH", "V/S knob push (level off)", null, "AIRLINER_MCU_VS_PUSH", null),
        ("A330_LOC", "LOC", "INI_LOCALIZER_BUTTON", null, null),
        // the stock approach-hold toggle: in flight on 2026-12-04 six pulses of INI_APPROACH_BUTTON armed nothing, and the
        // pilot's own Ctrl+A, the stock approach hold, then armed LOC and G/S at once (fma.log 22:51:50). Measured that
        // night at the gate, ILS tuned: K:AP_APR_HOLD armed G/S and a second one disarmed it; the pulse, the
        // AIRLINER_APPR_PUSH input event set 1 then 0, and its _Push/_Release did nothing. INI_APPROACH_BUTTON is the
        // button's state (1 while armed), which the aircraft writes back over a pulse, not a press flag
        ("A330_APPR", "APPR", null, null, ApproachKeyEvent),
        ("A330_ALT_BTN", "ALT (hold the current altitude)", null, "AIRLINER_ALT_PUSH", null),
    };

    /// <summary>APPR's press: the stock approach-hold toggle, the event the simulator's own approach key sends.</summary>
    internal const string ApproachKeyEvent = "AP_APR_HOLD";

    internal static readonly string[] AutopilotSelectKeys = { "A330_SPD_MACH", "A330_TRK_FPA", "A330_ALT_STEP", "A330_METRIC" };

    internal static IEnumerable<string> AutopilotControlKeys =>
        AutopilotButtons.Select(b => b.key).Concat(AutopilotSelectKeys);

    internal static readonly string[] AutopilotDisplayKeys =
        { "A330_AP1_ON", "A330_AP2_ON", "A330_ATHR_ON", A330SharedKeys.FcuSpd, A330SharedKeys.FcuHdg, A330SharedKeys.FcuAlt, A330SharedKeys.FcuVs };

    /// <summary>The ALT knob step selector's input for 100-foot / 1000-foot steps: input 0 = 100 ft
    /// (measured: input 0 reads 1 and the knob steps 100 feet).</summary>
    internal static double AltStepInput(bool hundredFeet) => hundredFeet ? 0 : 1;

    /// <summary>True for an FCU event pressed with its own _Push/_Release actions rather than by value
    /// (measured: the V/S knob push).</summary>
    internal static bool PressesWithPushAction(string inputEvent) => inputEvent == "AIRLINER_MCU_VS_PUSH";

    /// <summary>The calculator line a key-event button sends (after <see cref="Write"/>'s unique prefix).</summary>
    internal static string KeyEventPress(string keyEvent) => $"(>K:{keyEvent})";

    private void PressAutopilot(SimConnectManager sim, ScreenReaderAnnouncer announcer, string key)
    {
        var b = AutopilotButtons.FirstOrDefault(x => x.key == key);
        if (b.key == null) return;
        // each press marks the dials it moves before it is sent (A330FcuCallouts.MarkedBy), so the knob call-out
        // does not say what the press's own call-out says
        if (b.pulse != null)
        {
            if (CanCalc(sim, announcer, b.label)) { MarkOwnFcuPress(key); Pulse(sim, b.pulse); }
        }
        else if (b.keyEvent != null)
        {
            // Write puts "n 0 *" first, so the event is sent with a 0 on the stack and each press is unique ([VAR-4])
            if (CanCalc(sim, announcer, b.label)) { MarkOwnFcuPress(key); Write(sim, KeyEventPress(b.keyEvent)); }
        }
        else if (b.inputEvent != null)
        {
            if (PressesWithPushAction(b.inputEvent)) { if (CanCalc(sim, announcer, b.label)) { MarkOwnFcuPress(key); PushEvent(sim, b.inputEvent); } }
            else { MarkOwnFcuPress(key); PressByValue(sim, b.inputEvent); }
        }
    }

    // =====================================================================
    // A knob turned on hardware is called out (A330FcuCallouts in front of the shared FCU announcer)
    // =====================================================================

    private readonly A330FcuCallouts _fcuCallouts = new();

    /// <summary>The announcer the last FCU dial delivery came with; the hand-over at a sample's end speaks through it.</summary>
    private ScreenReaderAnnouncer? _fcuCalloutAnnouncer;

    /// <summary>BA is about to press <paramref name="press"/>: mark the dials it moves that another call-out already
    /// confirms (<see cref="A330FcuCallouts.MarkedBy"/>). Called before the send, on the UI thread.</summary>
    internal void MarkOwnFcuPress(string press) => _fcuCallouts.Mark(A330FcuCallouts.MarkedBy(press));

    /// <summary>A value window is about to write <paramref name="window"/>'s dial: its own read-back says the result.</summary>
    internal void MarkOwnFcuWrite(A330FcuWindow window) => MarkOwnFcuPress(A330FcuCallouts.WindowSet(window));

    /// <summary>A value window's write was refused before its dial write was sent: the mark goes with it.</summary>
    internal void UnmarkOwnFcuWrite(A330FcuWindow window) => _fcuCallouts.Unmark(A330FcuCallouts.MarkedBy(A330FcuCallouts.WindowSet(window)));

    partial void ProcessFcuUpdate(string varName, double value, ScreenReaderAnnouncer announcer, ref bool handled)
    {
        if (!A330FcuCallouts.IsInput(varName)) return;
        // the dials and their dashes are consumed here: the knob call-out speaks them, at a sample's end, once settled
        _fcuCallouts.Record(varName, value);
        _fcuCalloutAnnouncer = announcer;
        handled = true;
    }

    /// <summary>
    /// A continuous batch has been delivered. Batch 1 ends a sample of the sim (it arrives once a second whether or
    /// not anything changed): the settle step hands over the windows that have stopped changing, BEFORE base releases
    /// what the shared announcer staged, so a settled change is said in this same call. A mark of BA's own write is
    /// recorded as the baseline, never said. Each window passes its own Ctrl+M row as <c>muted:</c> ([A320-37]: the
    /// release is outside MainForm's mute wrap).
    /// </summary>
    public override void OnContinuousBatchDelivered(int batchNum)
    {
        if (batchNum == 1)
        {
            // the TRK-FPA mode is the flight displays' cache (their hook consumes its delivery first)
            _fcuCallouts.Record(A330SharedKeys.MTrkfpa, Fv(A330SharedKeys.MTrkfpa));
            foreach (var h in _fcuCallouts.OnSample())
            {
                if (h.OwnWrite) RebaselineFcuValue(h.Key, h.Phrase);
                else if (_fcuCalloutAnnouncer is { } announcer) AnnounceFcuValue(h.Key, h.Phrase, announcer, muted: IsCalloutMuted(h.Key));
            }
        }
        base.OnContinuousBatchDelivered(batchNum);
    }

    /// <summary>A connect (false) or a flight load or lost connection (true): the settle step starts over, so the values
    /// it settles on next are handed over again (the shared announcer's baselines are kept); a flight load also starts
    /// the shared announcer's settle, which <c>OnSimContextReset</c> does not reach on this aircraft (it does not call
    /// base).</summary>
    partial void ResetFcuBaselines(bool contextReset)
    {
        _fcuCallouts.Reset();
        if (contextReset) BeginFcuValueSettle();
    }

    // ---- The app's automation (UniversalAutomationService): AP 1 is a toggle, pressed only on a definite OFF. ----

    /// <summary>Presses AP 1, the same press the AP 1 button sends, when both autopilots read off. No announcer: when
    /// the calculator path cannot land nothing is pressed and nothing is said (the service retries); a press is
    /// never queued for later. Called from the UI thread ([SIM-20]).</summary>
    public override void EngageAutopilot(SimConnectManager simConnect)
    {
        string? key = A330FcuAutopilotEngage.PressFor(simConnect.GetCachedVariableValue, simConnect.CalcWriteCanLand);
        if (key == null) return;
        string? pulse = AutopilotButtons.FirstOrDefault(b => b.key == key).pulse;
        if (pulse != null) Pulse(simConnect, pulse);
    }

    public override bool? IsAutopilotEngaged(SimConnectManager simConnect)
        => A330FcuAutopilotEngage.IsEngaged(simConnect.GetCachedVariableValue);

    /// <summary>The AP state reaches the cache with the 1 Hz batch: a retry sooner could land on an autopilot the
    /// previous press already engaged, and the toggle would switch it off.</summary>
    public override int AutopilotEngageRetryIntervalMs => ToggleAutopilotEngageRetryIntervalMs;

    public override bool AutopilotEngageWaitsForState => true;

    // Also used by Readouts (plan 10).
    private bool SpeedManaged() => (_sim?.GetCachedVariableValue(A330SharedKeys.MSpdManaged) ?? 0) > 0.5;

    private string ApStatus()
    {
        var sim = _sim;
        if (sim == null) return "unknown";
        bool ap1 = (sim.GetCachedVariableValue("A330_AP1_ON") ?? 0) > 0.5;
        bool ap2 = (sim.GetCachedVariableValue("A330_AP2_ON") ?? 0) > 0.5;
        bool at = (sim.GetCachedVariableValue("A330_ATHR_ON") ?? 0) > 0.5;
        return (ap1 && ap2 ? "AP 1 and 2" : ap1 ? "AP 1" : ap2 ? "AP 2" : "AP off") + (at ? ", A/THR on" : ", A/THR off");
    }

    internal IEnumerable<Forms.IniA330.IniA330AutopilotWindow.Row> AutopilotRows(SimConnectManager sim, ScreenReaderAnnouncer announcer)
    {
        // each row's state word is A330FcuAutopilotRows.State's (tested apart from the window); a press says nothing
        // itself: the window's caption changes and the screen reader reads the button
        Forms.IniA330.IniA330AutopilotWindow.Row R(string label, string key)
            => new(label, () => A330FcuAutopilotRows.State(key, sim.GetCachedVariableValue, CurrentFma()),
                () => PressAutopilot(sim, announcer, key));
        // The Fenix window's buttons first, in its order (the A330 has no EXPED or disconnect buttons),
        // then the A330's own knob keys; no Alt access keys, as on the Fenix.
        yield return R("AP1", "A330_AP1");
        yield return R("AP2", "A330_AP2");
        yield return R("ATHR", "A330_ATHR");
        yield return R("APPR", "A330_APPR");
        yield return R("LOC", "A330_LOC");
        yield return R("Speed Push", "A330_SPD_PUSH");
        yield return R("Speed Pull", "A330_SPD_PULL");
        yield return R("Heading Push", "A330_HDG_PUSH");
        yield return R("Heading Pull", "A330_HDG_PULL");
        yield return R("Altitude Push", "A330_ALT_PUSH");
        yield return R("Altitude Pull", "A330_ALT_PULL");
        yield return R("V/S Push", "A330_VS_PUSH");
        yield return R("V/S Pull", "A330_VS_PULL");
        yield return R("ALT (hold this altitude)", AltButtonKey);
        yield return new("Read flight modes", () => "", () => announcer.AnnounceImmediate(CurrentFma().Summary()));
    }

    // =====================================================================
    // Altimeter: the B key and its set dialog (captain's side; a set writes all three altimeters)
    // =====================================================================

    /// <summary>STD from the cockpit's own mode var; the stock STD flag only when that did not answer.</summary>
    private static async Task<double?> ReadBaroModeAsync(SimConnectManager sim)
    {
        double? mode = await sim.ReadFreshAsync("A330_BARO_MODE_FRESH", 1000);
        if (mode is not null) return mode;
        double? std = await sim.ReadFreshAsync("A330_BARO_STD_FRESH", 1000);
        return std is double s ? (s > 0.5 ? 3 : 0) : null;
    }

    private static void ReadAltimeter(SimConnectManager sim, ScreenReaderAnnouncer announcer)
    {
        var ui = SynchronizationContext.Current;
        _ = Task.Run(async () =>
        {
            double? mb = await sim.ReadFreshAsync("A330_BARO_FRESH", 1000);
            double? mode = await ReadBaroModeAsync(sim);
            string msg = DescribeAltimeter(mb, mode);
            if (ui != null) ui.Post(_ => announcer.AnnounceImmediate(msg), null);
        });
    }

    /// <summary>
    /// The Standard button: both knobs pressed towards one target (the captain's mode at the start: Standard now goes
    /// to QNH, anything else to Standard), each by the press measured to work (<see cref="A330FcuAltimeter.PressStandard"/>),
    /// then both sides' modes read back and the verdict said (<see cref="A330FcuAltimeter.StandardVerdict"/>). Started
    /// from the button's click on the UI thread and awaited there, never on a pool thread: the presses, the wait and the
    /// read-back requests go out from the UI thread ([SIM-20]), and the verdict is spoken from it. No calculator-path
    /// gate: the presses are input events and the reads native data definitions, so neither needs MobiFlight; a press
    /// that does not go out shows in the read-back as a side that did not change. A press while one runs does nothing.
    /// </summary>
    private async Task ToggleStandard(SimConnectManager sim, ScreenReaderAnnouncer announcer)
    {
        if (_standardRunning) return;
        _standardRunning = true;
        string log = ShortName.ToLowerInvariant();
        try
        {
            double? start = await ReadBaroModeAsync(sim);
            if (start is null)
            {
                announcer.AnnounceImmediate("Altimeter did not report back");
                return;
            }
            bool toStd = !A330FcuAltimeter.IsStd(start);
            var sent = new List<string>();
            A330FcuAltimeter.PressStandard(toStd, inputEvent => { sent.Add(inputEvent); PressByValue(sim, inputEvent); });
            await Task.Delay(A330FcuAltimeter.ReadBackDelayMs);
            double? captain = await ReadBaroModeAsync(sim);
            double? firstOfficer = await sim.ReadFreshAsync(A330FcuAltimeter.FirstOfficerModeKey, 1000);
            Log.Info(log, $"altimeter {(toStd ? "STD" : "QNH")} via {string.Join(", ", sent)} by value: captain mode "
                + $"{start.Value.ToString(CultureInfo.InvariantCulture)} -> {captain?.ToString(CultureInfo.InvariantCulture) ?? "none"}, "
                + $"first officer mode {firstOfficer?.ToString(CultureInfo.InvariantCulture) ?? "none"}");
            double? captainMb = await sim.ReadFreshAsync(A330FcuAltimeter.CaptainMbKey, 1000);
            double? firstOfficerMb = await sim.ReadFreshAsync(A330FcuAltimeter.FirstOfficerMbKey, 1000);
            announcer.AnnounceImmediate(A330FcuAltimeter.StandardVerdict(toStd, captain, firstOfficer, captainMb, firstOfficerMb));
        }
        catch (Exception ex)
        {
            Log.Error(log, $"altimeter standard failed: {ex.GetType().Name}: {ex.Message}", ex);
        }
        finally
        {
            _standardRunning = false;
        }
    }

    /// <summary>A Standard press is running (set and cleared on the UI thread): a second press waits for its verdict.</summary>
    private bool _standardRunning;

    internal List<ToggleButtonDef> BaroToggles(SimConnectManager sim, ScreenReaderAnnouncer announcer) => new()
    {
        new("Standard",() => IsStdMode(sim.GetCachedVariableValue("A330_BARO_MODE_FRESH")) ? "STD" : "QNH",
            () => { _ = ToggleStandard(sim, announcer); })
        {
            // ToggleStandard speaks its own closed-loop verdict: the dialog's 1.2 s
            // "<label> <state>" would repeat it and cut the real one off
            SuppressStateAnnounce = () => true,
        },
    };

    private void ShowBaroDialog(SimConnectManager sim, ScreenReaderAnnouncer announcer, Form parent)
    {
        _ = sim.ReadFreshAsync("A330_BARO_MODE_FRESH", 1000);   // so the Standard button opens with the live state
        string log = ShortName.ToLowerInvariant();
        var toggles = BaroToggles(sim, announcer);
        var dlg = new ValueInputForm("Altimeter Setting", "altimeter", "hPa (900-1100) or inHg (26.00-32.00)", announcer,
            input => TryParseBaro(input, out _)
                ? (true, "") : (false, "Enter hPa (900-1100) or inHg (26.00-32.00)"),
            toggles,
            input => { _ = SetBaroAndConfirm(sim, announcer, input, log); });
        dlg.ShowCancelButton = false;
        dlg.Show(parent);
    }

    /// <summary>
    /// The altimeter window's typed QNH: Standard left first when the captain's side reads it
    /// (<see cref="A330FcuAltimeter.SetLeavesStandardFirst"/>, the Standard button's own presses), then written to all
    /// three altimeters, then all three and both modes read back and said (<see cref="A330FcuAltimeter.QnhVerdict"/>).
    /// Started from the window's Enter on the UI thread and awaited there, never on a pool thread: the presses, the
    /// writes, the waits and the read-back requests go out from the UI thread ([SIM-20]).
    /// </summary>
    private async Task SetBaroAndConfirm(SimConnectManager sim, ScreenReaderAnnouncer announcer, string input, string log)
    {
        if (!TryParseBaro(input, out double hpa)) return;
        if (!CanCalc(sim, announcer, "Altimeter")) return;
        try
        {
            static string N(double? v) => v?.ToString(CultureInfo.InvariantCulture) ?? "none";
            double? before = await ReadBaroModeAsync(sim);
            if (A330FcuAltimeter.SetLeavesStandardFirst(before))
            {
                var sent = new List<string>();
                A330FcuAltimeter.PressStandard(toStd: false, inputEvent => { sent.Add(inputEvent); PressByValue(sim, inputEvent); });
                await Task.Delay(A330FcuAltimeter.ReadBackDelayMs);
                Log.Info(log, $"altimeter set {hpa.ToString("0.0", CultureInfo.InvariantCulture)} hPa: captain mode {N(before)}, "
                    + $"left standard first via {string.Join(", ", sent)} by value");
            }
            string mb16 = Num(Math.Round(hpa * 16));
            // captain, first officer and standby: index first, then millibars x 16
            for (int i = 1; i <= 3; i++) Write(sim, $"{i} {mb16} (>K:2:KOHLSMAN_SET)");
            await Task.Delay(A330FcuAltimeter.QnhReadBackDelayMs);
            double? captain = await sim.ReadFreshAsync(A330FcuAltimeter.CaptainMbKey, 1500);
            double? firstOfficer = await sim.ReadFreshAsync(A330FcuAltimeter.FirstOfficerMbKey, 1500);
            double? standby = await sim.ReadFreshAsync(A330FcuAltimeter.StandbyMbKey, 1500);
            double? mode = await ReadBaroModeAsync(sim);
            double? firstOfficerMode = await sim.ReadFreshAsync(A330FcuAltimeter.FirstOfficerModeKey, 1000);
            Log.Info(log, $"altimeter set {hpa.ToString("0.0", CultureInfo.InvariantCulture)} hPa: reads captain {N(captain)}, "
                + $"first officer {N(firstOfficer)}, standby {N(standby)}; captain mode {N(mode)}, first officer mode {N(firstOfficerMode)}");
            announcer.AnnounceImmediate(A330FcuAltimeter.QnhVerdict(hpa, captain, mode, firstOfficer, standby, firstOfficerMode));
        }
        catch (Exception ex)
        {
            Log.Error(log, $"altimeter set failed: {ex.GetType().Name}: {ex.Message}", ex);
        }
    }

    // =====================================================================
    // FCU set windows — the dials are written directly (measured: heading 270 written, the stock
    // autopilot heading followed) and confirmed by a fresh read-back. What a typed value writes and
    // what is said after the read-back are A330FcuEntry's (tested apart from the forms).
    // =====================================================================

    /// <summary>
    /// A window's typed set: the plan's presses first (the speed window's unit swap) and the wait after them,
    /// then the dial write, then a fresh read-back said through <see cref="A330FcuEntry.Confirm"/>. Started from
    /// the window's Enter handler on the UI thread and awaited there, never on a pool thread: the presses, the
    /// write and the read-back request go out from the UI thread ([SIM-20]), and the verdict is spoken from it.
    /// </summary>
    private async Task SetAndConfirm(SimConnectManager sim, ScreenReaderAnnouncer announcer, A330FcuWindow window, A330FcuPlan plan)
    {
        if (!CanCalc(sim, announcer, "FCU")) return;
        // the read-back below says the result: the dial's next settled value is this write's, not a knob turn
        MarkOwnFcuWrite(window);
        try
        {
            if (plan.PressesFirst.Count > 0)
            {
                // a refused swap says so itself; the value is not written in the other unit, and no read-back follows,
                // so the mark goes: the dial's next settled value is a knob turn again
                foreach (var press in plan.PressesFirst)
                    if (!SetInputEvent(sim, announcer, press.What, press.InputEvent, press.Value)) { UnmarkOwnFcuWrite(window); return; }
                await Task.Delay(A330FcuEntry.AfterPressesMs);
            }
            Write(sim, A330FcuEntry.Rpn(plan));
            await Task.Delay(A330FcuEntry.ReadBackDelayMs);
            double? got = await sim.ReadFreshAsync(plan.ReadBackKey, A330FcuEntry.ReadBackTimeoutMs);
            announcer.AnnounceImmediate(got is double value ? A330FcuEntry.Confirm(window, value, plan) : A330FcuEntry.NotReported(plan));
        }
        catch (Exception ex)
        {
            Log.Error(ShortName.ToLowerInvariant(), $"FCU {window} set failed: {ex.GetType().Name}: {ex.Message}", ex);
        }
    }

    /// <summary>A window's Enter: the Fenix window's check (<see cref="A330FcuWindowSpec.Check"/>: its words, in
    /// its order), the range verdict and the write from <see cref="A330FcuEntry.Plan"/>, with the FCU's modes
    /// as they are at commit time.</summary>
    private static A330FcuCommit CommitEntry(A330FcuWindow window, string typed, string article, string noun,
        bool machShown, bool trackFpaShown, Action<A330FcuPlan> set)
    {
        A330FcuPlan? plan = A330FcuEntry.Plan(window, typed, machShown, trackFpaShown, out string? error);
        return A330FcuWindowSpec.Check(typed, article, noun, _ => plan is null ? error : null, _ => () => set(plan!));
    }

    // The typed-value rule of the altimeter dialog, apart from the form so a test can reach it.

    /// <summary>Altimeter: hPa (900-1100) or inHg (26-32); hpa is always in hectopascals.</summary>
    internal static bool TryParseBaro(string? input, out double hpa)
    {
        hpa = 0;
        if (!NumberParsing.TryParseTyped(input, out double v)) return false;
        if (!((v >= 900 && v <= 1100) || (v >= 26 && v <= 32))) return false;
        hpa = v >= 900 ? v : v * 33.8639;
        return true;
    }

    internal const string AltButtonKey = "A330_ALT_BTN";

    // ---- The four FCU value windows: the Fenix A320's windows in the Fenix's words, built from a spec
    // ---- (A330FcuWindowSpec) the window class and the tests both read. Buttons carry no state text and
    // ---- say nothing after a press; the aircraft's own call-outs speak the result.

    private A330FcuButton Press(SimConnectManager sim, ScreenReaderAnnouncer announcer, string label, string description, string key)
        => new(label, description, () => PressAutopilot(sim, announcer, key));

    /// <summary>Heading or track: the label and messages follow the mode the window opened in (openedTrk);
    /// the check and the dial written follow the mode at commit time (modeNow), as the HDG-V/S / TRK-FPA
    /// key in the window changes it.</summary>
    internal A330FcuWindowSpec HeadingWindowSpec(SimConnectManager sim, ScreenReaderAnnouncer announcer, bool openedTrk, Func<bool>? modeNow = null)
    {
        Func<bool> isTrk = modeNow ?? (() => Fv(A330SharedKeys.MTrkfpa) == 1);
        string word = openedTrk ? "Track" : "Heading";
        return new(
            "Set FCU heading",
            $"{word} (0-360):",
            $"{word} Label",
            $"{word} value",
            $"Enter {word.ToLowerInvariant()} value between 0 and 360 degrees",
            new[]
            {
                Press(sim, announcer, "Heading Push", "Push FCU heading knob", "A330_HDG_PUSH"),
                Press(sim, announcer, "Heading Pull", "Pull FCU heading knob", "A330_HDG_PULL"),
                new A330FcuButton("HDG/VS TRK/FPA", "Toggle HDG/VS and TRK/FPA mode", () =>
                {
                    if (CanCalc(sim, announcer, "TRK-FPA")) { MarkOwnFcuPress(A330FcuCallouts.TrkFpaPress); Pulse(sim, "INI_FCU_HDG_VS_COMMAND"); }
                }),
            },
            typed =>
            {
                // HDG or TRK as the aircraft is NOW: the words, the check and the dial written
                bool trk = isTrk();
                return CommitEntry(A330FcuWindow.Heading, typed, "a", trk ? "track" : "heading", machShown: false, trk,
                    plan => { _ = SetAndConfirm(sim, announcer, A330FcuWindow.Heading, plan); });
            });
    }

    internal A330FcuWindowSpec SpeedWindowSpec(SimConnectManager sim, ScreenReaderAnnouncer announcer)
        => new(
            "Set FCU Speed",
            "Speed (100-399 / 0.10-0.89):",
            "Speed Label",
            "Speed value",
            "Enter speed value: 100-399 knots or 0.10-0.89 Mach",
            new[]
            {
                Press(sim, announcer, "Speed Push", "Push FCU speed knob", "A330_SPD_PUSH"),
                Press(sim, announcer, "Speed Pull", "Pull FCU speed knob", "A330_SPD_PULL"),
                new A330FcuButton("SPD/MACH", "Toggle speed and mach mode",
                    () => SetInputEvent(sim, announcer, "Speed/Mach", "AIRLINER_SPDMACH", Fv(A330SharedKeys.MMach) == 1 ? 0 : 1)),
            },
            // a value under 1 is Mach: a unit the window does not show is swapped first (the plan's presses)
            typed => CommitEntry(A330FcuWindow.Speed, typed, "a", "speed", machShown: Fv(A330SharedKeys.MMach) == 1, trackFpaShown: false,
                plan => SetSpeed(sim, announcer, plan)));

    private void SetSpeed(SimConnectManager sim, ScreenReaderAnnouncer announcer, A330FcuPlan plan)
    {
        if (SpeedManaged()) announcer.AnnounceImmediate("Speed is managed; pull the speed knob to fly this speed.");
        _ = SetAndConfirm(sim, announcer, A330FcuWindow.Speed, plan);
    }

    internal A330FcuWindowSpec AltitudeWindowSpec(SimConnectManager sim, ScreenReaderAnnouncer announcer)
        => new(
            "Set FCU altitude",
            "Altitude (100-49000):",
            "Altitude Label",
            "Altitude value",
            "Enter altitude value between 100 and 49000 feet",
            new[]
            {
                Press(sim, announcer, "Altitude Push", "Push FCU altitude knob", "A330_ALT_PUSH"),
                Press(sim, announcer, "Altitude Pull", "Pull FCU altitude knob", "A330_ALT_PULL"),
                // the A330's one extra (the A320 has no metric altitude key): no state text; the call-out says the result
                new A330FcuButton("Metric altitude", "Toggle metric altitude",
                    () => SetInputEvent(sim, announcer, "Metric altitude", "AIRLINER_METRIC", On(sim, "A330_METRIC") ? 0 : 1)),
            },
            typed => CommitEntry(A330FcuWindow.Altitude, typed, "an", "altitude", machShown: false, trackFpaShown: false,
                plan => { _ = SetAndConfirm(sim, announcer, A330FcuWindow.Altitude, plan); }));

    /// <summary>V/S or FPA: the label follows the mode the window opened in (openedFpa); the check, the
    /// messages and the dial written follow the mode at commit time (modeNow).</summary>
    internal A330FcuWindowSpec VsWindowSpec(SimConnectManager sim, ScreenReaderAnnouncer announcer, bool openedFpa, Func<bool>? modeNow = null)
    {
        Func<bool> isFpa = modeNow ?? (() => Fv(A330SharedKeys.MTrkfpa) == 1);
        return new(
            "Set FCU vertical speed",
            openedFpa ? "FPA (-9.9 to 9.9):" : "V/S (-6000 to 6000):",
            openedFpa ? "FPA Label" : "Vertical Speed Label",
            openedFpa ? "FPA value" : "Vertical speed value",
            openedFpa ? "Enter flight path angle value between -9.9 and 9.9 degrees" : "Enter vertical speed value between -6000 and 6000 feet per minute",
            new[]
            {
                Press(sim, announcer, "V/S Push", "Push FCU vertical speed knob", "A330_VS_PUSH"),
                Press(sim, announcer, "V/S Pull", "Pull FCU vertical speed knob", "A330_VS_PULL"),
            },
            typed =>
            {
                // V/S or FPA as the aircraft is NOW: the words, the check and the dial written
                bool fpa = isFpa();
                return CommitEntry(A330FcuWindow.VerticalSpeed, typed, "a", fpa ? "flight path angle" : "vertical speed", machShown: false, fpa,
                    plan => { _ = SetAndConfirm(sim, announcer, A330FcuWindow.VerticalSpeed, plan); });
            });
    }

    private void ShowFcuWindow<T>(Func<T> factory, Action? exitInput) where T : Forms.IniA330.IniA330FcuValueWindow
    {
        exitInput?.Invoke();
        ShowTrackedWindow(factory, w => w.ShowForm());
    }

    /// <summary>The cockpit's baro mode (XMLVAR_Baro1_Mode): 2 or more is STD. Measured: 3 in STD (2026-10-17
    /// at FL220, and 2026-11-19 after a knob pull on the ground), 0 in QNH.</summary>
    internal static bool IsStdMode(double? mode) => A330FcuAltimeter.IsStd(mode);

    internal static string DescribeAltimeter(double? millibars, double? mode) => A330FcuAltimeter.Describe(millibars, mode);

    partial void AddFcuVariables(Dictionary<string, SimVarDefinition> vars)
    {
        var activated = new Dictionary<double, string> { [0] = "Off", [1] = "Activated" };

        // ---------------- Autopilot (FCU) ----------------
        foreach (var (key, label, _, _, _) in AutopilotButtons) Button(vars, key, label);
        Watched(vars, "A330_SPD_MACH", "INI_AIRSPEED_IS_MACH", "Speed window units", new() { [0] = "Knots", [1] = "Mach" });
        Watched(vars, "A330_TRK_FPA", "INI_TRACK_FPA_STATE", "HDG-V/S or TRK-FPA", new() { [0] = "HDG V/S", [1] = "TRK FPA" });
        // ALT knob step (measured: input 0 reads 1 and the knob steps 100 feet)
        Watched(vars, "A330_ALT_STEP", "INI_ALTITUDE_STATE", "Altitude knob steps", new() { [1] = "100 feet", [0] = "1000 feet" });
        Watched(vars, "A330_METRIC", "INI_FCU_METRIC_STATE", "Metric altitude", new() { [0] = "Off", [1] = "On" });
        // the Fenix A320's own name and words for the same lights (I_FCU_AP1, I_FCU_AP2, I_FCU_ATHR; owner, 2026-11-21)
        Watched(vars, "A330_AP1_ON", "INI_AP1_ON", "FCU AUTOPILOT 1", activated);
        Watched(vars, "A330_AP2_ON", "INI_AP2_ON", "FCU AUTOPILOT 2", activated);
        Watched(vars, "A330_ATHR_ON", "INI_AT_ON", "FCU ATHR", activated);
        // the dials the value windows write (A330FcuEntry) and read back through these keys
        Silent(vars, A330SharedKeys.FcuSpd, A330FcuEntry.SpeedDial, "FCU speed");
        Silent(vars, A330SharedKeys.FcuHdg, A330FcuEntry.HeadingDial, "FCU heading");
        Silent(vars, A330SharedKeys.FcuTrk, A330FcuEntry.TrackDial, "FCU track");
        Silent(vars, A330SharedKeys.FcuAlt, A330FcuEntry.AltitudeDial, "FCU altitude");
        Silent(vars, A330SharedKeys.FcuVs, A330FcuEntry.VsDial, "FCU vertical speed");
        Silent(vars, A330SharedKeys.FcuFpa, A330FcuEntry.FpaDial, "FCU flight path angle");
        // a knob turned on hardware is called out (ProcessFcuUpdate consumes the dials; A330FcuCallouts settles them):
        // one Ctrl+M row per knob, the heading row covering the track and the V/S row the flight path angle
        foreach (var window in A330FcuCallouts.Windows) vars[A330FcuCallouts.RowKey(window)].ExcludeFromMonitorManager = false;
        // what each window shows: dashes, and the managed dot (A330FcuState reads them; measured 2026-11-20 at the gate)
        Silent(vars, A330FcuState.SpeedDashed, "INI_FCU_SPD_DASHED", "FCU speed dashes");
        Silent(vars, A330FcuState.HeadingDashed, "INI_FCU_HDG_DASHED", "FCU heading dashes");
        Silent(vars, A330FcuState.VerticalSpeedDashed, "INI_FCU_VS_DASHED", "FCU vertical speed dashes");
        // the dots are announced, in the Fenix A320's own sentence (I_FCU_*_MANAGED: name and words); the first reading is
        // silent and a change BA's own knob press made is the press's read-back, said once (the window buttons say nothing)
        var selectedOrManaged = new Dictionary<double, string> { [0] = "Selected", [1] = "Managed" };
        Watched(vars, A330FcuState.SpeedDot, "INI_FCU_SPD_DOT", "FCU SPEED Mode", selectedOrManaged);
        Watched(vars, A330FcuState.HeadingDot, "INI_FCU_HDG_DOT", "FCU HEADING Mode", selectedOrManaged);
        Watched(vars, A330FcuState.AltitudeDot, "INI_FCU_ALT_DOT", "FCU ALTITUDE MODE", selectedOrManaged);
        Silent(vars, A330SharedKeys.Altitude, "INDICATED ALTITUDE", "Altitude", "feet", SimVarType.SimVar);
        // The base class also reads this name; two Continuous batched keys with one Name shift every later
        // struct slot in the batch ([VAR-7]), so this silent copy takes its own once-a-second subscription
        // instead: the same sample rate, so nothing a pilot hears or sees changes.
        vars[A330SharedKeys.Altitude].ExcludeFromBatch = true;

        OnRequestVar(vars, "A330_BARO_FRESH", "KOHLSMAN SETTING MB:1", "Captain altimeter setting", "millibars", SimVarType.SimVar);
        OnRequestVar(vars, "A330_BARO_STD_FRESH", "KOHLSMAN SETTING STD:1", "Captain altimeter standard", "Bool", SimVarType.SimVar);
        // The cockpit's own baro mode (2/3 = STD). Measured live 2026-10-17 on the
        // A330 at FL220 in STD: this read 3 while KOHLSMAN SETTING STD:1 read 0, so STD comes from here.
        OnRequestVar(vars, "A330_BARO_MODE_FRESH", "XMLVAR_Baro1_Mode", "Captain altimeter mode");
        // the first officer's side, read back after the Standard press (XMLVAR_Baro2_Mode measured 3 / 0 after its
        // knob's pull / push, 2026-11-20); its setting is said when that side alone went back to QNH
        OnRequestVar(vars, A330FcuAltimeter.FirstOfficerModeKey, "XMLVAR_Baro2_Mode", "First officer altimeter mode");
        OnRequestVar(vars, A330FcuAltimeter.FirstOfficerMbKey, "KOHLSMAN SETTING MB:2", "First officer altimeter setting", "millibars", SimVarType.SimVar);
        // the altimeter window's typed QNH is read back from all three (index 2 the first officer's, 3 the standby's,
        // as the write assumes; not measured on this aircraft)
        OnRequestVar(vars, A330FcuAltimeter.StandbyMbKey, "KOHLSMAN SETTING MB:3", "Standby altimeter setting", "millibars", SimVarType.SimVar);
    }

    partial void HandleFcuSet(string varKey, double value, SimVarDefinition varDef, SimConnectManager sim, ScreenReaderAnnouncer announcer, ref bool handled)
    {
        double? cur = sim.GetCachedVariableValue(varKey);
        var button = AutopilotButtons.FirstOrDefault(b => b.key == varKey);
        if (button.key != null)
        {
            PressAutopilot(sim, announcer, varKey);
            handled = true; return;
        }
        switch (varKey)
        {
            case "A330_SPD_MACH" or "A330_METRIC" or "A330_ALT_STEP" when cur is double same && Math.Abs(same - value) < 0.5:
                handled = true; return;
            case "A330_SPD_MACH":
                SetInputEvent(sim, announcer, "Speed/Mach", "AIRLINER_SPDMACH", value > 0.5 ? 1 : 0);
                handled = true; return;
            case "A330_METRIC":
                SetInputEvent(sim, announcer, "Metric altitude", "AIRLINER_METRIC", value > 0.5 ? 1 : 0);
                handled = true; return;
            case "A330_ALT_STEP":
                SetInputEvent(sim, announcer, "Altitude knob steps", "AIRLINER_MCU_ALTSELECT", AltStepInput(value > 0.5));
                handled = true; return;
            case "A330_TRK_FPA":
                // the HDG-V/S/TRK-FPA key toggles: press only when the pick differs (unknown counts as differing)
                if ((cur is null || Math.Abs(cur.Value - value) > 0.5) && CanCalc(sim, announcer, "TRK-FPA"))
                {
                    MarkOwnFcuPress(A330FcuCallouts.TrkFpaPress);
                    Pulse(sim, "INI_FCU_HDG_VS_COMMAND");
                }
                handled = true; return;
        }
    }

    partial void FormatFcuDisplay(string varKey, double value, ref string? text)
    {
        // the four dial rows say what the window shows (A330FcuState); the value just delivered stands in for its cache
        Func<string, double?> read = key => key == varKey ? value : _sim?.GetCachedVariableValue(key);
        switch (varKey)
        {
            case A330SharedKeys.FmaAp: text = ApStatus(); return;
            case A330SharedKeys.FcuSpd: text = A330FcuState.Describe(A330FcuWindow.Speed, read); return;
            case A330SharedKeys.FcuHdg: text = A330FcuState.Describe(A330FcuWindow.Heading, read); return;
            case A330SharedKeys.FcuAlt: text = A330FcuState.Describe(A330FcuWindow.Altitude, read); return;
            case A330SharedKeys.FcuVs: text = A330FcuState.Describe(A330FcuWindow.VerticalSpeed, read); return;
        }
    }

    partial void HandleFcuHotkey(HotkeyAction action, SimConnectManager sim, ScreenReaderAnnouncer announcer, Form parentForm, HotkeyManager hotkeys, ref bool handled)
    {
        switch (action)
        {
            case HotkeyAction.ReadAltimeter: ReadAltimeter(sim, announcer); handled = true; return;
            // ---- dialogs ----
            // the four value windows are the Fenix's windows (see HeadingWindowSpec and its siblings)
            case HotkeyAction.FCUSetHeading:
                ShowFcuWindow(() => new Forms.IniA330.IniA330FcuHeadingWindow(HeadingWindowSpec(sim, announcer, Fv(A330SharedKeys.MTrkfpa) == 1), announcer), hotkeys.ExitInputHotkeyMode);
                handled = true; return;
            case HotkeyAction.FCUSetSpeed:
                ShowFcuWindow(() => new Forms.IniA330.IniA330FcuSpeedWindow(SpeedWindowSpec(sim, announcer), announcer), hotkeys.ExitInputHotkeyMode);
                handled = true; return;
            case HotkeyAction.FCUSetAltitude:
                ShowFcuWindow(() => new Forms.IniA330.IniA330FcuAltitudeWindow(AltitudeWindowSpec(sim, announcer), announcer), hotkeys.ExitInputHotkeyMode);
                handled = true; return;
            case HotkeyAction.FCUSetVS:
                ShowFcuWindow(() => new Forms.IniA330.IniA330FcuVsWindow(VsWindowSpec(sim, announcer, Fv(A330SharedKeys.MTrkfpa) == 1), announcer), hotkeys.ExitInputHotkeyMode);
                handled = true; return;
            case HotkeyAction.FCUSetBaro: ShowBaroDialog(sim, announcer, parentForm); handled = true; return;
            case HotkeyAction.FCUSetAutopilot:
                hotkeys.ExitInputHotkeyMode();
                ShowTrackedWindow(() => new Forms.IniA330.IniA330AutopilotWindow(AutopilotRows(sim, announcer), ShortName), w => w.ShowForm());
                handled = true; return;

            // ---- knob push / pull keys (the result is announced by the monitor) ----
            // The input-mode engage toggles (AP 1, AP 2, A/THR, LOC, APPR) are not handled, as on the Fenix:
            // those buttons are in the Ctrl+P window and the value windows.
            case HotkeyAction.FCUHeadingPull: PressAutopilot(sim, announcer, "A330_HDG_PULL"); handled = true; return;
            case HotkeyAction.FCUHeadingPush: PressAutopilot(sim, announcer, "A330_HDG_PUSH"); handled = true; return;
            case HotkeyAction.FCUSpeedPull: PressAutopilot(sim, announcer, "A330_SPD_PULL"); handled = true; return;
            case HotkeyAction.FCUSpeedPush: PressAutopilot(sim, announcer, "A330_SPD_PUSH"); handled = true; return;
            case HotkeyAction.FCUAltitudePull: PressAutopilot(sim, announcer, "A330_ALT_PULL"); handled = true; return;
            case HotkeyAction.FCUAltitudePush: PressAutopilot(sim, announcer, "A330_ALT_PUSH"); handled = true; return;
            case HotkeyAction.FCUVSPull: PressAutopilot(sim, announcer, "A330_VS_PULL"); handled = true; return;
            case HotkeyAction.FCUVSPush: PressAutopilot(sim, announcer, "A330_VS_PUSH"); handled = true; return;
        }
    }
}

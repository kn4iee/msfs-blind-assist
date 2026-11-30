using MSFSBlindAssist.Accessibility;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.FirstOfficer.Models;
using MSFSBlindAssist.SimConnect;
using MSFSBlindAssist.Utils.Logging;

namespace MSFSBlindAssist.FirstOfficer.IniAirbus;

/// <summary>
/// Drives the iniBuilds A330 for the First Officer through the definition's own panel write path,
/// <see cref="IniA330Definition.HandleUIVariableSet"/> — the very call a panel combo makes — so the
/// First Officer and the panels can never disagree: input-event positions go through
/// <c>A330ControlMap.InputFor</c>, momentary keys through their <c>_Push</c>/<c>_Release</c> actions,
/// and every calculator string through the definition's <c>{seq} 0 *</c> uniquifier. A suppressed announcer keeps the First Officer's own
/// step narration the single voice.
///
/// Before each write the executor asks the definition how the write travels
/// (<see cref="IniA330Definition.FoWriteRoute"/>) and REFUSES one that cannot land, so the flow says
/// the step failed instead of reporting success: a key that is not a writable control (never an L:var
/// fallback — a key the definition does not claim is a mapping bug), a calculator write while the
/// MobiFlight path is down, an input event this aircraft does not have, and a toggling key whose state
/// is unread (a press there could flip it the wrong way).
///
/// Pseudo-key: <c>ECAM_PAGE_&lt;page&gt;</c> (a system-display page; left alone when that page already
/// shows, because a second press of a selected ECP key returns the display to automatic).
/// </summary>
public sealed class IniAirbusActionExecutor : IFoActionExecutor
{
    private const int WriteSpacingMs = 200;

    public const string EcamPagePrefix = "ECAM_PAGE_";

    private readonly IniAirbusKeys _keys;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private SimConnectManager? _sc;
    private IniA330Definition? _def;
    private ScreenReaderAnnouncer? _announcer;
    private DateTime _lastWriteUtc = DateTime.MinValue;

    public IniAirbusActionExecutor(IniAirbusKeys keys) => _keys = keys;

    public IniAirbusKeys Keys => _keys;

    public void SetSimConnect(SimConnectManager? sc) => _sc = sc;
    public void SetDefinition(IniA330Definition def) => _def = def;
    public void SetAnnouncer(ScreenReaderAnnouncer a) => _announcer = a;

    public bool IsAvailable => _sc is { IsConnected: true } && _def != null && _announcer != null;

    /// <summary>Sees every write the executor is asked for, as (key, value) in the read domain, when it is asked
    /// and before anything decides whether it may be sent. Null in the app: the proof gate walks the checklist
    /// lines' actions and the phase monitor's writes through it (IniAirbusReadBackTests).</summary>
    internal Action<string, int>? WriteAsked { get; set; }

    public async Task WaitForDispatchDrainAsync()
    {
        await _gate.WaitAsync();
        _gate.Release();
    }

    public async Task<bool> ExecuteStepAsync(IFlowStepDispatch step)
    {
        switch (step.ActionType)
        {
            case FlowStepActionType.SetSwitch:
                return step.EventName != null && await DispatchAsync(step.EventName, step.TargetValue ?? 1);
            case FlowStepActionType.SetSwitchMultiple:
                return await SetGroupAsync(step.MultiActions.Select(a => (a.EventName, a.TargetValue ?? 1)).ToList());
            default:
                return false;
        }
    }

    /// <summary>One write by key (the checklist CheckAction path).</summary>
    public Task<bool> Set(string key, int value) => DispatchAsync(key, value);

    /// <summary>
    /// A group of switches: a flow's multi-switch step, a checklist line's SetAll / SetPumps / dome BRIGHT. Each is
    /// written in turn under one hold of the write gate. A switch that could not be pressed (refused, or refused by the
    /// panel) is named once, after the group (<see cref="NotPressedSentence"/>), so a partial press is never silent and
    /// a flow's "Skipping" is never heard alone over switches that moved. Said whatever "Speak flow progress" is: a write
    /// that did not take always speaks (FO-26). True only when every switch was written or already where it is wanted,
    /// so a group that is short of one still fails and its lines stay out of the latch (FO-6, FO-7).
    /// </summary>
    public async Task<bool> SetGroupAsync(IReadOnlyList<(string Key, int Value)> writes)
    {
        foreach (var (key, value) in writes) WriteAsked?.Invoke(key, value);
        var notPressed = new List<string>();
        await _gate.WaitAsync();
        try
        {
            foreach (var (key, value) in writes)
                if (!await DispatchCoreAsync(key, value)) notPressed.Add(RowName(key));
        }
        finally { _gate.Release(); }
        if (notPressed.Count > 0) _announcer?.Announce(NotPressedSentence(notPressed, writes.Count));
        return notPressed.Count == 0;
    }

    /// <summary>The control's row name, as its panel says it; the key itself when the definition has no such row.</summary>
    private string RowName(string key) =>
        _def?.GetVariables().TryGetValue(key, out var v) == true && !string.IsNullOrWhiteSpace(v.DisplayName) ? v.DisplayName : key;

    public Task<bool> SetSeatbeltSign(bool on) => DispatchAsync(_keys.SeatBelts, on ? 1 : 0);
    public Task<bool> SetLandingLights(bool on) => DispatchAsync(_keys.LandingLight, on ? 1 : 0);
    public Task<bool> SetNoseLight(int position) => DispatchAsync(_keys.NoseLight, position);

    private async Task<bool> DispatchAsync(string key, int value)
    {
        WriteAsked?.Invoke(key, value);
        await _gate.WaitAsync();
        try { return await DispatchCoreAsync(key, value); }
        finally { _gate.Release(); }
    }

    // Must be called inside _gate.
    private async Task<bool> DispatchCoreAsync(string key, int value)
    {
        if (key.StartsWith(EcamPagePrefix, StringComparison.Ordinal))
        {
            string page = key[EcamPagePrefix.Length..];
            if (!IniAirbusKeys.EcamPageNumber.TryGetValue(page, out int number)) return false;
            // already showing: a second ECP press would return the display to automatic
            if (_sc?.GetCachedVariableValue(_keys.EcamPageRead) is double shown && Math.Abs(shown - number) < 0.5) return true;
            return await WriteCoreAsync(_keys.EcamKey(page), 1);
        }
        return await WriteCoreAsync(key, value);
    }

    private async Task<bool> WriteCoreAsync(string key, int value)
    {
        var sc = _sc;
        if (sc is not { IsConnected: true } || _def == null || _announcer == null) return false;
        await PaceAsync();
        // again after the pacing wait: a closed window (an aircraft switch) detaches the executor meanwhile
        sc = _sc;
        if (sc is not { IsConnected: true } || _def == null || _announcer == null) return false;

        var vars = _def.GetVariables();
        var route = _def.FoWriteRoute(key);
        string? refusal = Refusal(key, vars.ContainsKey(key), route, sc.CalcWriteCanLand,
            ev => sc.HasInputEvent(ev), sc.GetCachedVariableValue(key));
        if (refusal != null)
        {
            Log.Warn("fo_ini_airbus", $"A330: refused write {key}={value}: {refusal}");
            _lastWriteUtc = DateTime.UtcNow;
            return false;
        }

        bool prior = _announcer.Suppressed;
        _announcer.Suppressed = true;
        bool ok;
        // FoSet: a pick the panel refused (its send failed, or its planner found the control unread) is false, never sent
        try { ok = _def.FoSet(key, value, vars[key], sc, _announcer); }
        finally { _announcer.Suppressed = prior; }
        _lastWriteUtc = DateTime.UtcNow;
        Log.Debug("fo_ini_airbus", $"A330: {key}={value} -> {(ok ? "sent" : "not claimed, or refused by the panel")}");
        // A held momentary key (the fire and T.O CONFIG tests): the definition releases it itself after
        // its hold; the step lasts as long, so the pilot hears the test while the step is on.
        if (ok && route!.Value.HoldMs > 0) await Task.Delay(route.Value.HoldMs);
        return ok;
    }

    /// <summary>
    /// Why a write must not be sent, or null when it may. Pure: the definition's route, whether the
    /// key is registered, the calculator path, the input events this aircraft has and the key's cached
    /// state are passed in (IniAirbusFoEvaluatorTests.A_write_that_cannot_land_is_refused). A cached
    /// state that is not a finite number is unread, as the panel's planner reads it (A330Write.Known).
    /// </summary>
    internal static string? Refusal(string key, bool registered,
        (bool Calc, string? InputEvent, bool Toggle, int HoldMs)? route,
        bool calcCanLand, Func<string, bool> hasInputEvent, double? cached)
    {
        if (!registered) return "not a registered control";
        if (route is not { } r) return "not a control the First Officer may write";
        if (r.Calc && !calcCanLand) return "the MobiFlight calculator path is not available";
        if (r.InputEvent != null && !hasInputEvent(r.InputEvent)) return $"this aircraft has no input event {r.InputEvent}";
        if (r.Toggle && (cached is not double read || !double.IsFinite(read))) return "a toggling key whose state is not read yet";
        return null;
    }

    /// <summary>What a group says of the switches it could not press, by their row names: "APU Battery not pressed; the
    /// others went through." when some of the group's <paramref name="groupSize"/> did, "... not pressed." when none
    /// did. Words only, so no PC culture changes it.</summary>
    internal static string NotPressedSentence(IReadOnlyList<string> names, int groupSize)
    {
        string list = names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
        return names.Count < groupSize ? $"{list} not pressed; the others went through." : $"{list} not pressed.";
    }

    private async Task PaceAsync()
    {
        var since = DateTime.UtcNow - _lastWriteUtc;
        var gap = TimeSpan.FromMilliseconds(WriteSpacingMs);
        if (since < gap) await Task.Delay(gap - since);
    }

    // ---- APU start (BS_APU / AL_APU checklist lines, FO-11) ----

    public const int ApuAvailTimeoutMs = 180_000;
    private const int ApuPollMs = 1000;
    private const int ApuMasterToStartMs = 3000;

    public static bool IsApuAvailable(double lamp) => lamp > 0.5;

    /// <summary>Master ON, dwell, START, then hold the tick open until AVAIL lights (FO-11), as the flow does.</summary>
    public async Task<bool> StartApuAsync(IniAirbusStateEvaluator s)
    {
        bool ok = true;
        if (!s.IsOn(_keys.ApuMaster)) ok &= await Set(_keys.ApuMaster, 1);
        if (!IsApuAvailable(s.GetValue(_keys.ApuAvailLamp)))
        {
            await Task.Delay(ApuMasterToStartMs);
            ok &= await Set(_keys.ApuStart, 1);
        }
        if (!ok) return false;
        for (int waited = 0; waited < ApuAvailTimeoutMs; waited += ApuPollMs)
        {
            if (IsApuAvailable(s.GetValue(_keys.ApuAvailLamp))) return true;
            await Task.Delay(ApuPollMs);
        }
        return IsApuAvailable(s.GetValue(_keys.ApuAvailLamp));
    }
}

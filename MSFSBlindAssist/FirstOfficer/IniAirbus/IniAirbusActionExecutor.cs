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
/// One exception to the refusal for a missing input event, and only for the controls declared as ones not every
/// aircraft has (<see cref="IniAirbusKeys.VariantControls"/>: the two centre tank pumps, which the A330-300 (RR) did
/// not list on 2026-12-03): where the aircraft's COMPLETE list of input events has no such control
/// (<see cref="IniA330Definition.IsFitted"/>), the write sends nothing, says nothing and counts as done, logged once.
/// While the list is not known, and for every other control, a missing input event is refused as above.
///
/// After each write the executor reads the control back itself, in its own window (<see cref="ReadBackWindowMs"/>),
/// never the shared flow's 2.6 s verify: a step is done only once the control's read shows the position written, and
/// fails otherwise, so the flow says "Skipping" and keeps its lines out of the latch (FO-6, FO-7). A control whose state
/// the aircraft keeps elsewhere is read back there (<see cref="IniAirbusKeys.StateReads"/>: recorder ground control on
/// INI_GND_CTL). A momentary key (APU START, T.O CONFIG, CALL ALL) has no position: its press is the step. A held key (the
/// fire tests, T.O CONFIG) is held for the map's hold, as the panel's own press holds it, and the step lasts it; a fire test
/// is done only once its test reads lit during the hold (<see cref="NotLitSentence"/> otherwise), and a window that closes
/// mid-hold releases the key at once (<see cref="ReleaseHeldPresses"/>). A control whose
/// read cannot show the write (<see cref="IniAirbusKeys.EchoReads"/>: the centre tank pumps) is never
/// read back: its write is said "sent, not confirmed" (<see cref="SentSentence"/>), never "set"; so is a press whose result
/// nothing reads yet (<see cref="IniAirbusKeys.PressesNotReadBack"/>: the FCU knob pushes). Every sentence names a control
/// in the First Officer's own words, the A32NX's (<see cref="OwnNames"/>), never by its panel row.
///
/// Pseudo-key: <c>ECAM_PAGE_&lt;page&gt;</c> (a system-display page; left alone when that page already
/// shows, because a second press of a selected ECP key returns the display to automatic). A page press is read back by
/// INI_ECAM_ACTIVE_PAGE showing the number the map's key selects (<see cref="EcamPageFor"/>), or, for STS, whose key the
/// map names no page for, its measured page 14 (2026-11-30).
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

    // ---- the read-back after a write ----
    // Every write is read back here, in the executor's own window, as the MD-11's executor does: the shared flow's
    // verify gives up 2.6 s after a write, and a step that was done once sent latched switches that never moved.

    /// <summary>How long a switch has to read the position written before its step fails. The slowest switch the
    /// First Officer writes that plan 04's sweep measured is the batteries from cold: 2.1 to 2.3 s; every other swept
    /// push-button settled in about 100 ms.</summary>
    internal const int SwitchReadBackMs = 4000;

    /// <summary>How often a read-back looks at the control's read. The control's row is on the panel's continuous
    /// batch, refreshed about once a second.</summary>
    internal const int ReadBackPollMs = 250;

    /// <summary>The read-back's wait between two looks at a control's read, and a held key's hold; tests replace it, so a
    /// window passes without a clock.</summary>
    internal Func<int, Task> Wait { get; set; } = Task.Delay;

    /// <summary>How long the autobrake's fresh read before a press may take: the continuous batch it is on refreshes about
    /// once a second.</summary>
    internal const int AutobrakeFreshReadMs = 1500;

    /// <summary>A fresh read of a key (<see cref="SimConnectManager.ReadFreshAsync"/>): the autobrake's, just before its
    /// press (<see cref="AutobrakeLeftAsIs"/>). Null when nothing answered. Tests replace it.</summary>
    internal Func<SimConnectManager, string, Task<double?>> FreshRead { get; set; } =
        (sc, key) => sc.ReadFreshAsync(key, AutobrakeFreshReadMs);

    public async Task WaitForDispatchDrainAsync()
    {
        await _gate.WaitAsync();
        _gate.Release();
    }

    public async Task<bool> ExecuteStepAsync(IFlowStepDispatch step)
    {
        // a flow step's own line says its write, so the panel's echo of it is silenced, but only while that line is
        // spoken ("Speak flow progress", FO-26): with it off the panel's announcement is the move's only word
        bool lineSaysIt = _speaksFlowProgress();
        switch (step.ActionType)
        {
            case FlowStepActionType.SetSwitch:
                return step.EventName != null && await DispatchAsync(step.EventName, step.TargetValue ?? 1, lineSaysIt);
            case FlowStepActionType.SetSwitchMultiple:
                return await SetGroupCoreAsync(step.MultiActions.Select(a => (a.EventName, a.TargetValue ?? 1)).ToList(), lineSaysIt);
            default:
                return false;
        }
    }

    /// <summary>One write by key (the checklist CheckAction path). A hand tick says nothing of a write that landed, so the
    /// panel's announcement of the switch moving is its confirmation ([CORE-7]): no echo is marked.</summary>
    public Task<bool> Set(string key, int value) => DispatchAsync(key, value, markEcho: false);

    /// <summary>
    /// A group of switches: a flow's multi-switch step, a checklist line's SetAll / SetPumps / dome BRIGHT. Each is
    /// written in turn under one hold of the write gate, then all are read back together, in one window. A switch that
    /// could not be pressed (refused, or refused by the panel) or that never read the position written is named once,
    /// after the group (<see cref="GroupSentence"/>), so a partial press is never silent and a flow's "Skipping" is
    /// never heard alone over switches that moved. Said whatever "Speak flow progress" is: a write that did not take
    /// always speaks (FO-26). True only when every switch reads where it is wanted, so a group that is short of one
    /// still fails and its lines stay out of the latch (FO-6, FO-7). A switch the loaded aircraft is not fitted with
    /// (<see cref="Written.NotFitted"/>) is no part of the group there: it is in none of the spoken lists, is not one of
    /// "the others" that went through, and does not fail the group.
    /// </summary>
    public Task<bool> SetGroupAsync(IReadOnlyList<(string Key, int Value)> writes) => SetGroupCoreAsync(writes, markEcho: false);

    /// <summary><see cref="SetGroupAsync"/>, with each write's echo marked when <paramref name="markEcho"/> (a flow step
    /// whose line is spoken: <see cref="ExecuteStepAsync"/>).</summary>
    private async Task<bool> SetGroupCoreAsync(IReadOnlyList<(string Key, int Value)> writes, bool markEcho)
    {
        foreach (var (key, value) in writes) WriteAsked?.Invoke(key, value);
        var notPressed = new List<string>();
        var toRead = new List<(string Key, double Wanted)>();
        // each read waited for, and the control written that it reads: a switch is named for its own key, never for the
        // key its state is read on (recorder ground control's INI_GND_CTL, an ECAM page's page read)
        var readFor = new Dictionary<string, string>(StringComparer.Ordinal);
        var unconfirmed = new List<string>();
        var left = new List<(string Key, int Value)>();
        var notLit = new List<string>();
        int notFitted = 0;
        bool detached = false;
        List<string> notSet;
        await _gate.WaitAsync();
        try
        {
            foreach (var (key, value) in writes)
            {
                var sent = await SendCoreAsync(key, value, markEcho);
                switch (sent.Outcome)
                {
                    case Written.NotPressed: notPressed.Add(NameOf(key)); break;
                    case Written.ToRead: toRead.Add((sent.ReadKey!, sent.Wanted)); readFor[sent.ReadKey!] = key; break;
                    case Written.Unconfirmed: unconfirmed.Add(NameOf(key)); break;
                    case Written.LeftUnconfirmed: left.Add((key, value)); break;
                    case Written.NotLit: notLit.Add(NameOf(key)); break;
                    case Written.NotFitted: notFitted++; break;
                    case Written.Detached: detached = true; break;
                }
            }
            notSet = (await ReadBackAsync(toRead)).Select(r => NameOf(readFor[r.Key])).ToList();
        }
        finally { _gate.Release(); }
        // a write's result, whatever "Speak flow progress" is (FO-26): a flow step's or a hand tick's, whose only confirmation it is
        if (unconfirmed.Count > 0) _announcer?.Announce(SentSentence(unconfirmed));
        if (left.Count > 0) _announcer?.Announce(CaptainCheckSentence(CheckedWhat(left)));
        if (notLit.Count > 0) _announcer?.Announce(NotLitSentence(notLit));
        // the group's size is the switches the aircraft has: one it is not fitted with is not an "other" that went through
        if (notPressed.Count + notSet.Count > 0) _announcer?.Announce(GroupSentence(notPressed, notSet, writes.Count - notFitted));
        // a switch left as its echo shows was never sent, so the group is not done: a flow's step would fail and keep its
        // lines out of the latch, but a flow step never gets here with one (its leave-alone, EchoShows, hands the step to the
        // Captain first). A hand tick's tick is judged by its line's own state, where the echo reads unread, so the Captain
        // check above is what the pilot hears of that switch
        return notPressed.Count + notSet.Count + left.Count + notLit.Count == 0 && !detached;
    }

    /// <summary>The Captain check's words for switches left as their echo shows: each by its own name (<see cref="NameOf"/>)
    /// and the position wanted, by the row's own name for it, worded by the static CheckedWhat.</summary>
    private string CheckedWhat(IReadOnlyList<(string Key, int Value)> left) =>
        CheckedWhat(left.Select(l => (NameOf(l.Key), PositionName(l.Key, l.Value))).ToList());

    /// <summary>The row's own name for position <paramref name="value"/> of <paramref name="key"/>; null when it has none.</summary>
    private string? PositionName(string key, int value) =>
        _def?.GetVariables().TryGetValue(key, out var v) == true && v.ValueDescriptions is { } names
        && names.TryGetValue(value, out var name) && !string.IsNullOrWhiteSpace(name) ? name : null;

    /// <summary>
    /// The First Officer's own name for each control it writes, the one its result sentences say: in the FlyByWire A32NX
    /// First Officer's words (the owner, 2026-12-03: what the First Officer says is in its own words, and the panels keep
    /// theirs), never the panel row's ("Center L", "Engine Fire Test", "ADIRS 2 IR Mode"). A control the A32NX's steps name
    /// takes their word for it ("Engine 1 master", "IRS 2", "Crossbleed"); an A330 control the A32NX has none of is named
    /// the same way ("APU battery", "External power B", "Center tank pump L"). Keyed by the control's map key, an ECAM page
    /// by its page key; every control a flow, a checklist, the phase monitor or the flap schedule writes has its name
    /// (IniAirbusA320ParityTests), so <see cref="NameOf"/> falls back to the panel row's name for none of them.
    /// </summary>
    internal static readonly IReadOnlyDictionary<string, string> OwnNames = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // engines
        ["A330_ENG1_MASTER"] = "Engine 1 master", ["A330_ENG2_MASTER"] = "Engine 2 master",
        ["A330_ENG_MODE"] = "Engine mode selector",
        // the IRS
        ["A330_IRS1_MODE"] = "IRS 1", ["A330_IRS2_MODE"] = "IRS 2", ["A330_IRS3_MODE"] = "IRS 3",
        // electrical
        ["A330_BAT1"] = "Battery 1", ["A330_BAT2"] = "Battery 2", ["A330_APU_BAT"] = "APU battery",
        ["A330_EXT_A"] = "External power A", ["A330_EXT_B"] = "External power B",
        // APU
        ["A330_APU_MASTER"] = "APU master", ["A330_APU_START"] = "APU start", ["A330_APU_BLEED"] = "APU bleed",
        // fuel: the wing pumps ("Fuel pumps"), then the centre tank pumps ("Center tank pumps")
        ["A330_FUEL1L1"] = "Fuel pump L1", ["A330_FUEL1L2"] = "Fuel pump L2", ["A330_FUEL1LSTBY"] = "Fuel pump L standby",
        ["A330_FUEL2R1"] = "Fuel pump R1", ["A330_FUEL2R2"] = "Fuel pump R2", ["A330_FUEL2RSTBY"] = "Fuel pump R standby",
        ["A330_FUEL_CTR_L"] = "Center tank pump L", ["A330_FUEL_CTR_R"] = "Center tank pump R",
        // air and oxygen
        ["A330_PACK1"] = "Pack 1", ["A330_PACK2"] = "Pack 2", ["A330_XBLEED"] = "Crossbleed", ["A330_PACK_FLOW"] = "Pack flow",
        ["A330_HOT_AIR1"] = "Hot air 1", ["A330_HOT_AIR2"] = "Hot air 2", ["A330_PRESS_MODE"] = "Cabin pressure mode",
        ["A330_CREW_OXY"] = "Crew oxygen supply",
        // lights and signs; the dome's switch and DOME LTS, its brightness
        ["A330_STROBE"] = "Strobes", ["A330_BEACON"] = "Beacon", ["A330_WING_LT"] = "Wing lights",
        ["A330_NAV_LOGO"] = "Nav and logo lights", ["A330_RWY_TURNOFF"] = "Runway turn-off lights", ["A330_NOSE_LT"] = "Nose light",
        ["A330_LANDING_LT"] = "Landing lights", ["A330_SEAT_BELTS"] = "Seatbelt signs", ["A330_NO_SMOKING"] = "No smoking",
        ["A330_EMER_EXIT_LT"] = "Emergency exit lights", ["A330_DOME"] = "Dome light", ["A330_STORM_LT"] = "Dome light brightness",
        ["A330_ANN_LT"] = "Annunciator lights", ["A330_STBY_COMPASS_LT"] = "Standby compass light",
        // the cockpit door lock (the A32NX's "Cockpit door") and the lighting scene's four knobs
        ["A330_CKPT_DOOR_LOCK"] = "Cockpit door",
        ["A330_INTEG_LT"] = "Integral light", ["A330_FCU_INTEG_LT"] = "FCU integral light",
        ["A330_MAIN_PNL_FLOOD_LT"] = "Main panel flood light", ["A330_PED_FLOOD_LT"] = "Pedestal flood light",
        ["A330_CPT_WIPER"] = "Captain wiper", ["A330_FO_WIPER"] = "First officer wiper",
        // the Preflight setup checks the First Officer writes: the A32NX has none, so each is named by the aircraft's own text
        ["A330_LDG_ELEV"] = "Landing elevation", ["A330_FUEL_TRIM_MODE"] = "Trim tank mode",
        ["A330_ANTISKID"] = "Anti-skid and nose wheel steering",
        ["A330_ATT_HDG"] = "Attitude and heading switch", ["A330_AIR_DATA"] = "Air data switch", ["A330_AUDIO_SW"] = "Audio switch",
        ["A330_FM_SW"] = "FM switch", ["A330_ECAM_ND_XFR"] = "ECAM and ND transfer",
        ["A330_EFIS_DMC"] = "Captain EFIS DMC selector", ["A330_FO_EFIS_DMC"] = "First officer EFIS DMC selector",
        ["A330_ECAM_DMC"] = "ECAM DMC selector",
        // recorder, anti-ice, EFIS
        ["A330_CVR_GND_CTL"] = "Recorder ground control",
        ["A330_ENG1_ANTI_ICE"] = "Engine 1 anti-ice", ["A330_ENG2_ANTI_ICE"] = "Engine 2 anti-ice", ["A330_WING_ANTI_ICE"] = "Wing anti-ice",
        ["A330_CPT_FD"] = "Flight director 1", ["A330_FO_FD"] = "Flight director 2",
        ["A330_CPT_LS"] = "LS captain", ["A330_FO_LS"] = "LS first officer",
        // the FCU knob pushes
        ["A330_SPD_PUSH"] = "FCU speed push", ["A330_HDG_PUSH"] = "FCU heading push", ["A330_ALT_PUSH"] = "FCU altitude push",
        // transponder and weather
        ["A330_XPDR_MODE"] = "Transponder", ["A330_TCAS_MODE"] = "TCAS", ["A330_TCAS_TRAFFIC"] = "TCAS traffic",
        ["A330_XPDR_ALT_RPTG"] = "Altitude reporting", ["A330_WX_SYS"] = "Weather radar", ["A330_WX_PWS"] = "Predictive windshear",
        // the ECAM pages, the tests and the calls
        ["A330_ECAM_ENG"] = "ECAM engine page", ["A330_ECAM_APU"] = "ECAM APU page", ["A330_ECAM_DOOR"] = "ECAM door page",
        ["A330_ECAM_STS"] = "ECAM status page",
        ["A330_TO_CONFIG"] = "Takeoff config test", ["A330_ENG_FIRE_TEST"] = "Engine fire test", ["A330_APU_FIRE_TEST"] = "APU fire test",
        ["A330_CALL_ALL"] = "Cabin call", ["A330_RUD_TRIM_RESET"] = "Rudder trim reset",
        // the definition's own controls
        [IniAirbusKeys.Autobrake] = "Autobrake", [IniAirbusKeys.SpoilersArmed] = "Ground spoilers", [IniAirbusKeys.Flaps] = "Flaps",
    };

    /// <summary>The First Officer's own name for <paramref name="key"/> (an ECAM page pseudo-key: its page key's), from
    /// <see cref="OwnNames"/>; the panel row's name only for a control with none, then the key itself.</summary>
    private string NameOf(string key)
    {
        if (key.StartsWith(EcamPagePrefix, StringComparison.Ordinal)) key = _keys.EcamKey(key[EcamPagePrefix.Length..]);
        if (OwnNames.TryGetValue(key, out var name)) return name;
        return _def?.GetVariables().TryGetValue(key, out var v) == true && !string.IsNullOrWhiteSpace(v.DisplayName) ? v.DisplayName : key;
    }

    // The flow's "Speak flow progress" setting (AttachFlowProgressSpeech). The executor speaks no wait line of its own, and
    // every line it says is a write's result, "sent, not confirmed" included, which speaks whatever the setting is (FO-26).
    // It decides only whether a flow step's write silences the panel's echo: a step says its own write only while
    // progress is spoken (ExecuteStepAsync).
    private Func<bool> _speaksFlowProgress = () => true;

    public void AttachFlowProgressSpeech(Func<bool> speaksProgress) => _speaksFlowProgress = speaksProgress;

    // the automation's own writes: no echo marked, so the panel's announcement still says the switch moved
    public Task<bool> SetSeatbeltSign(bool on) => DispatchAsync(_keys.SeatBelts, on ? 1 : 0, markEcho: false);
    public Task<bool> SetLandingLights(bool on) => DispatchAsync(_keys.LandingLight, on ? 1 : 0, markEcho: false);
    public Task<bool> SetNoseLight(int position) => DispatchAsync(_keys.NoseLight, position, markEcho: false);

    private async Task<bool> DispatchAsync(string key, int value, bool markEcho)
    {
        WriteAsked?.Invoke(key, value);
        await _gate.WaitAsync();
        try { return await DispatchCoreAsync(key, value, markEcho); }
        finally { _gate.Release(); }
    }

    /// <summary>What one write came to before any read-back: not pressed (refused, by the executor or the panel),
    /// pressed (a momentary key, which has no position to read), sent with a read to wait for, sent with nothing that
    /// can read it (<see cref="IniAirbusKeys.EchoReads"/>), not sent because that read already showed the position
    /// (the panel plans from it), so the switch is left as it is with nothing to say where it is, a held test that
    /// never read lit during its hold (the fire tests), or not sent because the loaded aircraft is not fitted with the
    /// control (<see cref="IniAirbusKeys.VariantControls"/> only): done, with nothing sent and nothing to say.</summary>
    private enum Written { NotPressed, Pressed, ToRead, Unconfirmed, LeftUnconfirmed, NotLit, Detached, NotFitted }

    // Must be called inside _gate. One write, then its read-back.
    private async Task<bool> DispatchCoreAsync(string key, int value, bool markEcho)
    {
        var sent = await SendCoreAsync(key, value, markEcho);
        switch (sent.Outcome)
        {
            case Written.Pressed:
                return true;
            case Written.NotFitted:
                return true;   // the aircraft has no such control: nothing to send, nothing to say, nothing left to do
            case Written.ToRead:
                return (await ReadBackAsync(new[] { (sent.ReadKey!, sent.Wanted) })).Count == 0;
            case Written.Unconfirmed:
                // a write's result, whatever "Speak flow progress" is (FO-26): a hand tick's only confirmation
                _announcer?.Announce(SentSentence(new[] { NameOf(key) }));
                return true;
            case Written.LeftUnconfirmed:
                // nothing was sent, so the write is not done, and the Captain is asked to check it. A flow step never gets
                // here (its leave-alone rule, EchoShows, hands it to the Captain first); a hand tick does, and its tick is
                // judged by its line's own state, where the echo reads unread, so the Captain check is what it hears of it
                _announcer?.Announce(CaptainCheckSentence(CheckedWhat(new[] { (key, value) })));
                return false;
            case Written.NotLit:
                // a write's result, whatever "Speak flow progress" is (FO-26): a flow says "Skipping" after it, and a hand
                // tick hears nothing else (an action line has no state to revert)
                _announcer?.Announce(NotLitSentence(new[] { NameOf(key) }));
                return false;
            case Written.Detached:
                return false;   // the window closed mid-hold: nothing false is said
            default:
                return false;
        }
    }

    // Must be called inside _gate. The write, and what then reads it back.
    private async Task<(Written Outcome, string? ReadKey, double Wanted)> SendCoreAsync(string key, int value, bool markEcho)
    {
        if (key.StartsWith(EcamPagePrefix, StringComparison.Ordinal))
        {
            string page = key[EcamPagePrefix.Length..];
            if (EcamPageFor(page) is int number)
            {
                // already showing: a second ECP press would return the display to automatic; the read already shows it
                if (ReadsAt(_keys.EcamPageRead, number)) return (Written.ToRead, _keys.EcamPageRead, number);
                if (await WriteCoreAsync(_keys.EcamKey(page), 1, markEcho) == Written.NotPressed) return (Written.NotPressed, null, 0);
                // the page read is the row this press changes: a key the map names no state for (STS) marks no echo of it
                // through its own key, so a spoken step marks it here, with the page it shows
                if (markEcho) _def?.MarkFoReadEcho(_keys.EcamPageRead, number);
                return (Written.ToRead, _keys.EcamPageRead, number);
            }
            // a page key with no page, from the map or measured: pressed, and nothing reads which page that shows (none
            // today: every page the First Officer presses has one)
            return (await WriteCoreAsync(_keys.EcamKey(page), 1, markEcho) == Written.NotPressed ? Written.NotPressed : Written.Unconfirmed, null, 0);
        }
        var written = await WriteCoreAsync(key, value, markEcho);
        // a switch is read back through its own row, in the read domain the First Officer writes it in, or where the
        // aircraft keeps its state (IniAirbusKeys.StateReads: recorder ground control on INI_GND_CTL)
        var back = _keys.ReadBackOf(key, value);
        return (written, written == Written.ToRead ? back.Read : null, back.Wanted);
    }

    /// <summary>The number INI_ECAM_ACTIVE_PAGE reads when <paramref name="page"/> (ENG, APU, DOOR, STS) shows: the map's,
    /// as its key selects it (<see cref="IniA330Definition.FoEcamPage"/>), never a table of the executor's own; where the
    /// map names none, the page measured for the key (<see cref="IniAirbusKeys.MeasuredEcamPage"/>: STS, 14, measured
    /// 2026-11-30). Null with no definition.</summary>
    internal int? EcamPageFor(string page) =>
        _def == null ? null : _def.FoEcamPage(_keys.EcamKey(page)) ?? IniAirbusKeys.MeasuredEcamPage(page);

    /// <summary>Whether a calculator write can land now (the manager's CalcWriteCanLand); tests replace it, as no test
    /// manager has the MobiFlight module.</summary>
    internal Func<SimConnectManager, bool> CalcCanLand { get; set; } = sc => sc.CalcWriteCanLand;

    /// <summary>The controls already logged as left out over the list of input events now held, and the count of completed
    /// enumerations that list is (<see cref="SimConnectManager.InputEventEnumerationsCompleted"/>): each is logged once
    /// for each list. Touched inside _gate only.</summary>
    private readonly HashSet<string> _leftOutLogged = new(StringComparer.Ordinal);
    private int _leftOutLoggedFor = -1;

    private void LogLeftOut(string key, SimConnectManager sc)
    {
        int list = sc.InputEventEnumerationsCompleted;
        if (list != _leftOutLoggedFor)
        {
            _leftOutLogged.Clear();
            _leftOutLoggedFor = list;
        }
        if (_leftOutLogged.Add(key))
            Log.Info("fo_ini_airbus", $"A330: {key} left out: this aircraft's list of input events has no such control, so nothing is sent for it");
    }

    /// <param name="markEcho">Passed to FoSet: true only for a flow step whose line is spoken, so the panel's echo of a
    /// write that went out is silenced (<see cref="ExecuteStepAsync"/>).</param>
    private async Task<Written> WriteCoreAsync(string key, int value, bool markEcho)
    {
        var sc = _sc;
        if (sc is not { IsConnected: true } || _def == null || _announcer == null) return Written.NotPressed;
        // A control not every aircraft has (IniAirbusKeys.VariantControls) on an aircraft whose complete list of input
        // events has no such control: nothing to send and nothing to say, and the write is done. Before the pacing wait,
        // which spaces sends. Only a declared control: any other missing input event is refused below, as it always was.
        var fittedBy = _def;
        if (_keys.LeftOut(key, k => fittedBy.IsFitted(k, sc)))
        {
            LogLeftOut(key, sc);
            return Written.NotFitted;
        }
        await PaceAsync();
        // again after the pacing wait: a closed window (an aircraft switch) detaches the executor meanwhile
        sc = _sc;
        if (sc is not { IsConnected: true } || _def == null || _announcer == null) return Written.NotPressed;

        var def = _def;
        var vars = def.GetVariables();
        var route = def.FoWriteRoute(key);
        string? refusal = Refusal(key, vars.ContainsKey(key), route, CalcCanLand(sc),
            ev => sc.HasInputEvent(ev), sc.GetCachedVariableValue(key));
        if (refusal != null)
        {
            Log.Warn("fo_ini_airbus", $"A330: refused write {key}={value}: {refusal}");
            _lastWriteUtc = DateTime.UtcNow;
            return Written.NotPressed;
        }

        // the autobrake's level is a press, and a press of the level already armed turns it off: with its level read (the
        // refusal above), read it fresh before the press
        if (key == IniAirbusKeys.Autobrake)
        {
            var leftAsIs = await AutobrakeLeftAsIs(sc, value);
            // again after the read, as after the pacing wait
            if (_sc is not { IsConnected: true } || _def == null || _announcer == null) return Written.NotPressed;
            if (leftAsIs is Written outcome) return outcome;
        }

        // A read that cannot show the switch (EchoReads) is never read back. Where it already shows the position the
        // panel plans from it and sends nothing (a freshly loaded aircraft's centre pumps read On whatever they show),
        // so nothing is sent, the Captain is asked to check it, and it is never a success read from the echo. Never a
        // forced send: if these controls toggle, a send would flip one that is right.
        bool echo = _keys.EchoReads.Contains(key);
        if (echo && sc.GetCachedVariableValue(key) is double read && double.IsFinite(read) && Math.Abs(read - value) < 0.01)
        {
            Log.Info("fo_ini_airbus", $"A330: {key}={value} not sent: its own read already shows it, which says nothing of the switch");
            return Written.LeftUnconfirmed;
        }

        bool prior = _announcer.Suppressed;
        _announcer.Suppressed = true;
        bool ok;
        // FoSet: a pick the panel refused (its send failed, or its planner found the control unread) is false, never sent
        try { ok = def.FoSet(key, value, vars[key], sc, _announcer, markEcho); }
        finally { _announcer.Suppressed = prior; }
        _lastWriteUtc = DateTime.UtcNow;
        Log.Debug("fo_ini_airbus", $"A330: {key}={value} -> {(ok ? "sent" : "not claimed, or refused by the panel")}");
        if (!ok) return Written.NotPressed;
        // A held momentary key (the fire and T.O CONFIG tests): the panel's press releases it after the map's hold; the step
        // lasts as long, so the pilot hears the test while the step is on and the key is released before the flow goes on.
        // A fire test is done only once its test reads lit during the hold
        // a window closed mid-hold (an aircraft switch) detaches the executor: the test was cut short, not failed, so nothing
        // is said ("did not light" would be false); still not done
        if (route!.Value.HoldMs > 0 && !await HoldAsync(key, route.Value.HoldMs, sc, def))
            return _sc is { IsConnected: true } ? Written.NotLit : Written.Detached;
        // a momentary key (a button row: APU START, T.O CONFIG, CALL ALL) has no position to read: its press is the step;
        // one whose result the app reads nothing of yet (the FCU knob pushes) is said sent, never set
        if (vars[key].RenderAsButton) return _keys.PressesNotReadBack.Contains(key) ? Written.Unconfirmed : Written.Pressed;
        return echo ? Written.Unconfirmed : Written.ToRead;
    }

    /// <summary>
    /// The autobrake, just before its press: MAX is the HI key's press, and a press of the level already armed turns it
    /// off, so it is read fresh rather than from the cache, which can still show a level the aircraft has left (the
    /// flight of 2026-12-04: a second MAX press, five seconds after the Brakes panel pressed LO, MED and MAX, never read
    /// MAX again). Null: press. <see cref="Written.ToRead"/>: the fresh read already shows the level wanted, so nothing
    /// is pressed and the read-back passes on it. <see cref="Written.NotPressed"/>: the read did not answer, so nothing
    /// is pressed over a level nobody knows. Only the autobrake: the map's toggles are planned from the cache as before.
    /// </summary>
    private async Task<Written?> AutobrakeLeftAsIs(SimConnectManager sc, int wanted)
    {
        double? fresh = await FreshRead(sc, IniAirbusKeys.Autobrake);
        if (fresh is not double read || !double.IsFinite(read))
        {
            Log.Warn("fo_ini_airbus", $"A330: {IniAirbusKeys.Autobrake}={wanted} not pressed: its fresh read did not answer, "
                + "and a press of the level it is already at would turn it off");
            _lastWriteUtc = DateTime.UtcNow;
            return Written.NotPressed;
        }
        if (Math.Abs(read - wanted) < 0.5)
        {
            Log.Info("fo_ini_airbus", $"A330: {IniAirbusKeys.Autobrake}={wanted} not pressed: its fresh read already shows it");
            return Written.ToRead;
        }
        return null;
    }

    /// <summary>How long an engine master or the start selector has to read the position written before its step fails
    /// (a failed ES_MODE or ES_ENGn stops the start). PROVISIONAL until plan 04's Task 4 measures their settle time in
    /// the sim: plan 04's sweep never reached them, and the shared flow's 2.6 s verify stopped starts that may only have
    /// settled late. Longer than a switch's window, which the slowest measured switch (2.1 to 2.3 s) fits.</summary>
    internal const int StartReadBackMs = 5000;

    /// <summary>How long the cockpit door has to read the state a door switch write wants before its step fails: Closed after
    /// Lock, Open after Unlock (<see cref="IniAirbusKeys.ReadBackOf"/>). The door moves after its switch, and how long it
    /// takes is the owner's sim check still to come (plan 06's record), so 10 s, provisional: a door slower than a switch's
    /// window was a failed step over a door still moving. Before Start's lock step is the door's one confirmation, as the
    /// A32NX's step is: nothing waits on the door after it.</summary>
    internal const int DoorReadBackMs = 10_000;

    /// <summary>The window a read of <paramref name="key"/> is waited for after a write: the start window for the engine
    /// masters and the start selector (wherever the First Officer writes them), the door window for the cockpit door's own
    /// read, where a door switch write is read back, the switch window for everything else.</summary>
    internal int ReadBackWindowMs(string key) =>
        key == _keys.EngineModeSelector || _keys.EngineMasters.Contains(key) ? StartReadBackMs
        : key == IniAirbusKeys.CockpitDoorOpen ? DoorReadBackMs
        : SwitchReadBackMs;

    /// <summary>
    /// Looks at each read until it reads its wanted position, or its window has passed since the writes: the ones
    /// that never did. A read that is already there passes at once (a switch already right was not written). The
    /// row's cached reading is the continuous batch's, so a read is never taken from before the write as a pass
    /// unless the control already read the position, in which case the panel sent nothing.
    /// </summary>
    private async Task<List<(string Key, double Wanted)>> ReadBackAsync(IReadOnlyList<(string Key, double Wanted)> reads)
    {
        var left = reads.ToList();
        if (left.Count == 0) return left;
        int window = left.Max(r => ReadBackWindowMs(r.Key));
        for (int waited = 0; ; waited += ReadBackPollMs)
        {
            left.RemoveAll(r => ReadsAt(r.Key, r.Wanted));
            // a closed window (an aircraft switch) detaches the executor: nothing more can be read
            if (left.Count == 0 || waited >= window || _sc is not { IsConnected: true }) break;
            await Wait(ReadBackPollMs);
        }
        foreach (var (key, wanted) in left)
            Log.Warn("fo_ini_airbus", FormattableString.Invariant($"A330: {key} did not read {wanted} within {window} ms of its write"));
        return left;
    }

    private bool ReadsAt(string key, double wanted) =>
        _sc?.GetCachedVariableValue(key) is double v && double.IsFinite(v) && Math.Abs(v - wanted) < ReadBackTolerance(key);

    /// <summary>
    /// How near a read of <paramref name="key"/> must be to the value wanted to show it. A continuous row with a unit (the
    /// lighting scenes' four knobs, whose map step is 10) within half its map step: the panel's planner sends nothing to such
    /// a knob within half a step of the level picked (<c>A330Write.ToPosition</c>), so the tolerance is the planner's own,
    /// from the same map row (<see cref="IniA330Definition.FoMapControl"/>), and a knob the planner left as it was reads
    /// done instead of failing its step on every run. Every other read within 0.5: its positions are whole numbers, and
    /// landing elevation, a continuous row with no unit, is sent as it is with no planning.
    /// </summary>
    internal double ReadBackTolerance(string key) =>
        _def?.FoMapControl(key) is { Kind: "continuous", Unit: not null } c ? (c.Step is > 0 ? c.Step.Value : 1) / 2 : 0.5;

    // ---- held keys (the fire tests, T.O CONFIG) ----

    /// <summary>The held presses still owed a release: one while a held key's hold runs. The panel's press releases the key
    /// at the hold's end itself; a window that closes first sends the release at once (<see cref="ReleaseHeldPresses"/>).</summary>
    private readonly HeldPresses _held = new();

    /// <summary>The window is closing (an aircraft switch, app exit): a key still held is released now, while the sim still
    /// listens (on app exit MainForm disconnects right after), never left to the hold's own timer, so a fire test never stays
    /// held with its bell ringing. Called on the UI thread before the executor is detached.</summary>
    public void ReleaseHeldPresses() => _held.ReleaseAll();

    /// <summary>
    /// The hold of a held momentary key, <paramref name="holdMs"/> from its press: the map's hold, for which the panel's own
    /// press holds the key before it sends its release (the fire tests 5 s, T.O CONFIG 3 s). The step lasts it, looking
    /// every <see cref="ReadBackPollMs"/>, so the key is released before the flow goes on, and until it ends the hold is owed
    /// a release (<see cref="ReleaseHeldPresses"/>). True when the key has no test read, or its test read lit (1) during the
    /// hold (<see cref="IniAirbusKeys.StateReads"/>: the fire tests, whose state the window polls once a second); false when
    /// it never did. Lit or not, the whole hold is waited out.
    /// </summary>
    private async Task<bool> HoldAsync(string key, int holdMs, SimConnectManager sc, IniA330Definition def)
    {
        string read = _keys.ReadKeyOf(key);
        bool lit = read == key;   // no test read: the press is the step
        long hold = _held.Begin(() => { if (sc.IsConnected) def.FoReleaseHeld(key, sc); });
        try
        {
            for (int waited = 0; waited < holdMs;)
            {
                lit |= ReadsAt(read, 1);
                // a closed window (an aircraft switch) detaches the executor; its close released the key
                if (_sc is not { IsConnected: true }) break;
                int look = Math.Min(ReadBackPollMs, holdMs - waited);
                await Wait(look);
                waited += look;
            }
            lit |= ReadsAt(read, 1);
        }
        // the panel's press sends the release at the hold's end: nothing is owed once the hold has run
        finally { _held.TakeOver(hold); }
        if (!lit) Log.Warn("fo_ini_airbus", FormattableString.Invariant($"A330: {key}'s test ({read}) did not read lit within its {holdMs} ms hold"));
        return lit;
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

    /// <summary>What a group says of the switches it could not press, by their own names (<see cref="OwnNames"/>): "APU
    /// battery not pressed; the others went through." when some of the group's <paramref name="groupSize"/> did, "... not
    /// pressed." when none did. Words only, so no PC culture changes it.</summary>
    internal static string NotPressedSentence(IReadOnlyList<string> names, int groupSize) =>
        GroupSentence(names, Array.Empty<string>(), groupSize);

    /// <summary>What a group says of the switches that did not take, by their own names: those it could not press
    /// ("APU battery not pressed"), then those pressed that never read the position wanted within their window
    /// ("Battery 2 not set"), then "; the others went through." when some of the group's <paramref name="groupSize"/>
    /// did, "." when none did. Words only, so no PC culture changes it.</summary>
    internal static string GroupSentence(IReadOnlyList<string> notPressed, IReadOnlyList<string> notSet, int groupSize)
    {
        var parts = new List<string>();
        if (notPressed.Count > 0) parts.Add($"{ListOf(notPressed)} not pressed");
        if (notSet.Count > 0) parts.Add($"{ListOf(notSet)} not set");
        string said = string.Join("; ", parts);
        return notPressed.Count + notSet.Count < groupSize ? $"{said}; the others went through." : $"{said}.";
    }

    /// <summary>What is said of switches written whose read cannot show the write (<see cref="IniAirbusKeys.EchoReads"/>):
    /// "Center tank pump L and Center tank pump R sent, not confirmed." Never "set": nothing has read them. A write's result,
    /// never a step-by-step line: said whatever "Speak flow progress" is (FO-26), as a hand tick's only confirmation. Words
    /// only.</summary>
    internal static string SentSentence(IReadOnlyList<string> names) => $"{ListOf(names)} sent, not confirmed.";

    /// <summary>What is said when such a switch's read already shows the position wanted, so the panel would send nothing
    /// and nothing shows where the switch is: the Captain checks it, in the words FlowManager says a Captain reminder in
    /// ("Captain action required: Check Center tank pumps ON"). A flow step says it as its leave-alone text, in its own
    /// words; a hand tick names the controls and the position wanted (CheckedWhat: "Captain action required: Check Center
    /// tank pump L and Center tank pump R ON"). Always said. Words only.</summary>
    internal static string CaptainCheckSentence(string what) => $"Captain action required: Check {what}";

    /// <summary>What is said of a held test that never read lit during its hold, by its own name: "Engine fire test did not
    /// light." A write's result: said whatever "Speak flow progress" is (FO-26). Words only.</summary>
    internal static string NotLitSentence(IReadOnlyList<string> names) => $"{ListOf(names)} did not light.";

    /// <summary>What a hand tick's Captain check names: each control by its own name with the position wanted, in checklist
    /// capitals, as a flow step's check says it. Several at one position say it once, after them ("Center tank pump L and
    /// Center tank pump R ON"); at different positions each its own ("Center tank pump L ON and Center tank pump R OFF"); a
    /// control with no position name, its name alone. Words only (invariant capitals), so no PC culture changes it.</summary>
    internal static string CheckedWhat(IReadOnlyList<(string Name, string? Position)> left)
    {
        var positions = left.Select(l => l.Position?.ToUpperInvariant()).Distinct().ToList();
        if (positions.Count == 1 && positions[0] is { } one) return $"{ListOf(left.Select(l => l.Name).ToList())} {one}";
        return ListOf(left.Select(l => l.Position is { } p ? $"{l.Name} {p.ToUpperInvariant()}" : l.Name).ToList());
    }

    /// <summary>"A", "A and B", "A, B and C".</summary>
    private static string ListOf(IReadOnlyList<string> names) =>
        names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];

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

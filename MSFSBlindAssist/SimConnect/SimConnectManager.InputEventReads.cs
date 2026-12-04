using Microsoft.FlightSimulator.SimConnect;
using MSFSBlindAssist.Utils.Logging;

namespace MSFSBlindAssist.SimConnect;

/// <summary>
/// READS of MSFS 2024 input events (<c>B:</c> events). A variable whose <see cref="SimVarDefinition.Type"/>
/// is <see cref="SimVarType.InputEvent"/> names an input event of the loaded aircraft; it gets no data
/// definition and no batch slot — instead, once the aircraft's input events are enumerated (their hashes
/// are only known then), each is SUBSCRIBED (SubscribeInputEvent, pushes every change) and read once
/// (GetInputEvent) for its current value. Values land in the same cache and raise the same
/// <see cref="SimVarUpdated"/> as any other variable, so panels, read-outs and announcements treat them
/// alike. Built for the iniBuilds A330, whose cockpit switches ARE input events and whose
/// position lives in the event's own value (many switches move no L:var at all).
///
/// Opt-in by type: no aircraft that registers no InputEvent variable sends a single request here.
/// GetInputEvent answers carry only their request id, so each read takes the next id from a rotating
/// range (REQUEST_INPUT_EVENT_READ, 701-890) mapped back to the variable keys it serves.
/// </summary>
public partial class SimConnectManager
{
    public const uint InputEventReadIdCount = 190;

    private readonly object _inputEventReadLock = new();
    /// <summary>Subscribed input event hash -> the variable keys that read it.</summary>
    private readonly Dictionary<ulong, List<string>> _inputEventReadKeys = new();
    /// <summary>Outstanding GetInputEvent request id -> hash.</summary>
    private readonly Dictionary<uint, ulong> _inputEventReadRequests = new();
    private uint _inputEventReadSeq;

    /// <summary>Subscribes every InputEvent variable of the current aircraft whose event exists and
    /// reads its value once. Called when the input-event enumeration completes.</summary>
    private void SubscribeInputEventReads()
    {
        if (!IsConnected || simConnect == null) return;
        var variables = CurrentAircraft?.GetVariables();
        if (variables == null) return;
        int subscribed = 0, missing = 0;
        lock (_inputEventReadLock)
        {
            foreach (var kv in variables)
            {
                if (kv.Value.Type != SimVarType.InputEvent || kv.Value.UpdateFrequency == UpdateFrequency.Never) continue;
                if (!inputEventHashes.TryGetValue(kv.Value.Name, out ulong hash)) { missing++; continue; }
                if (!_inputEventReadKeys.TryGetValue(hash, out var keys))
                {
                    _inputEventReadKeys[hash] = keys = new List<string>();
                    try { simConnect.SubscribeInputEvent(hash); subscribed++; }
                    catch (Exception ex) { Log.Debug("SimConnect", $"SubscribeInputEvent {kv.Value.Name} failed: {ex.Message}"); }
                }
                if (!keys.Contains(kv.Key)) keys.Add(kv.Key);
            }
        }
        List<ulong> hashes;
        lock (_inputEventReadLock) hashes = _inputEventReadKeys.Keys.ToList();
        foreach (var hash in hashes) RequestInputEventRead(hash);
        if (subscribed + missing > 0)
            Log.Info("SimConnect", $"InputEvent reads: {subscribed} subscribed, {missing} not present in this aircraft");
    }

    /// <summary>
    /// Re-subscribes the input-event reads for the aircraft now selected. Called on an Aircraft-menu
    /// switch (no reconnect, so no enumeration ever runs) and on an in-sim aircraft load (the hashes
    /// can change with the model). Without it the reads were subscribed only at the first full connect,
    /// so a pilot who picked the A330 from the menu while connected got no state for any control read
    /// back from its input event. Re-enumerates only when the hashes are not known yet or the aircraft
    /// model changed; otherwise re-subscribes from the known hashes. Safe from any thread.
    /// </summary>
    public void RefreshInputEventReads(bool reenumerate)
    {
        if (_uiGate.PostIfOffThread(() => RefreshInputEventReads(reenumerate))) return;
        if (!IsConnected || simConnect == null) return;
        bool wantsReads = CurrentAircraft?.GetVariables().Values.Any(d => d.Type == SimVarType.InputEvent) == true;
        switch (DecideInputEventRefresh(inputEventHashes.Count == 0, _inputEventCatalogueStale, wantsReads, reenumerate))
        {
            case InputEventRefreshAction.Enumerate:
                RequestEnumerateInputEvents();
                break;
            case InputEventRefreshAction.ResubscribeFromCache:
                UnsubscribeInputEventReads();
                SubscribeInputEventReads();
                break;
            case InputEventRefreshAction.DropSubscriptions:
                UnsubscribeInputEventReads();
                break;
        }
    }

    /// <summary>True when the held input-event catalogue was taken before the latest aircraft load
    /// (an AircraftLoaded came and no enumeration followed). Cleared by every enumeration request.</summary>
    private bool _inputEventCatalogueStale;

    /// <summary>Enumeration requests of this connection whose last page has not arrived yet. Two can be in flight (an
    /// aircraft load enumerates, and an Aircraft-menu switch that finds the list still empty enumerates again).</summary>
    private int _inputEventEnumerationsPending;

    /// <summary>True from the last page of the newest enumeration until the list is cleared for the next one or the
    /// connection ends.</summary>
    private bool _inputEventListHeld;

    /// <summary>
    /// True only while the list <see cref="HasInputEvent"/> answers from is the loaded aircraft's WHOLE list: an
    /// enumeration of this connection has delivered its last page, no later enumeration has cleared the list since, and no
    /// aircraft load has come after it. False while not connected, before the first enumeration, while one is in progress
    /// (the list is cleared when it is requested and fills page by page) and for a list held from before the latest
    /// aircraft load. Only while this is true does a name <see cref="HasInputEvent"/> does not know mean that the aircraft
    /// has no such input event; at any other time it means nothing (the iniBuilds A330 leaves a control out of its
    /// panels by it: <c>IniA330Definition.IsFitted</c>).
    /// </summary>
    public bool InputEventListComplete => IsConnected && _inputEventListHeld && !_inputEventCatalogueStale;

    /// <summary>How many enumerations have completed (their last page arrived with no later request still waiting),
    /// over the manager's life. A reader that reports on a complete list once per list compares it with the count it
    /// last reported for.</summary>
    public int InputEventEnumerationsCompleted { get; private set; }

    /// <summary>An enumeration was requested and the list cleared for it: unknown until its own last page.</summary>
    private void InputEventListRequested()
    {
        _inputEventListHeld = false;
        _inputEventEnumerationsPending++;
    }

    /// <summary>The request just counted could not be sent: no answer will come for it. The list stays unknown (it was
    /// cleared), and a later request is not held up by this one.</summary>
    private void InputEventListRequestNotSent()
    {
        if (_inputEventEnumerationsPending > 0) _inputEventEnumerationsPending--;
    }

    /// <summary>The last page of an enumeration arrived. The list is complete only when no later request is still
    /// waiting for its pages: an earlier answer's last page must not pass for the later answer's.</summary>
    private void InputEventListLastPageArrived()
    {
        if (_inputEventEnumerationsPending == 0) return;      // no request of this connection is waiting
        if (--_inputEventEnumerationsPending > 0) return;     // a later request's pages are still to come
        _inputEventListHeld = true;
        InputEventEnumerationsCompleted++;
    }

    /// <summary>The connection ended. The list itself is kept (nothing clears it but the next enumeration request), so
    /// it is marked unknown here, and a request the dead connection never answered is no longer waited for.</summary>
    private void ForgetInputEventList()
    {
        _inputEventListHeld = false;
        _inputEventEnumerationsPending = 0;
    }

    public enum InputEventRefreshAction { Nothing, Enumerate, ResubscribeFromCache, DropSubscriptions }

    /// <summary>
    /// What <see cref="RefreshInputEventReads"/> does: enumerate again, re-subscribe from the held
    /// catalogue, only drop the subscriptions (an aircraft with no input-event reads), or nothing.
    /// A catalogue older than the latest aircraft load is never subscribed from when the aircraft
    /// wants reads (an Aircraft-menu switch after an in-sim load under a profile with no reads).
    /// </summary>
    internal static InputEventRefreshAction DecideInputEventRefresh(
        bool catalogueEmpty, bool catalogueStale, bool wantsReads, bool reenumerate)
    {
        if (reenumerate || catalogueEmpty)
            return wantsReads || catalogueEmpty ? InputEventRefreshAction.Enumerate : InputEventRefreshAction.Nothing;
        if (!wantsReads) return InputEventRefreshAction.DropSubscriptions;
        return catalogueStale ? InputEventRefreshAction.Enumerate : InputEventRefreshAction.ResubscribeFromCache;
    }

    /// <summary>Forgets every subscription without talking to SimConnect (the connection is gone).</summary>
    private void ForgetInputEventReads()
    {
        lock (_inputEventReadLock)
        {
            _inputEventReadKeys.Clear();
            _inputEventReadRequests.Clear();
        }
    }

    /// <summary>Drops every input-event subscription (the next aircraft has other events and hashes).</summary>
    private void UnsubscribeInputEventReads()
    {
        lock (_inputEventReadLock)
        {
            if (simConnect != null)
                foreach (var hash in _inputEventReadKeys.Keys)
                    try { simConnect.UnsubscribeInputEvent(hash); } catch { }
            _inputEventReadKeys.Clear();
            _inputEventReadRequests.Clear();
        }
    }

    private void RequestInputEventRead(ulong hash)
    {
        if (!IsConnected || simConnect == null) return;
        uint id;
        lock (_inputEventReadLock)
        {
            id = (uint)DATA_REQUESTS.REQUEST_INPUT_EVENT_READ + (_inputEventReadSeq++ % InputEventReadIdCount);
            _inputEventReadRequests[id] = hash;
        }
        try { simConnect.GetInputEvent((DATA_REQUESTS)id, hash); }
        catch (Exception ex) { Log.Debug("SimConnect", $"GetInputEvent failed: {ex.Message}"); }
    }

    /// <summary>A forced read of an InputEvent variable (RequestVariable with this type lands here).</summary>
    internal bool TryRequestInputEventVariable(SimVarDefinition def)
    {
        if (def.Type != SimVarType.InputEvent) return false;
        // inputEventHashes and the SimConnect handle belong to the UI thread (the RequestVariable rule).
        if (_uiGate.PostIfOffThread(() => TryRequestInputEventVariable(def))) return true;
        if (inputEventHashes.TryGetValue(def.Name, out ulong hash)) RequestInputEventRead(hash);
        return true;
    }

    private void SimConnect_OnRecvGetInputEvent(Microsoft.FlightSimulator.SimConnect.SimConnect sender, SIMCONNECT_RECV_GET_INPUT_EVENT data)
    {
        ulong hash;
        lock (_inputEventReadLock)
        {
            if (!_inputEventReadRequests.Remove(data.dwRequestID, out hash)) return;
        }
        if (TryDouble(data.Value, out double v)) DeliverInputEventValue(hash, v, forced: true);
    }

    private void SimConnect_OnRecvSubscribeInputEvent(Microsoft.FlightSimulator.SimConnect.SimConnect sender, SIMCONNECT_RECV_SUBSCRIBE_INPUT_EVENT data)
    {
        if (TryDouble(data.Value, out double v)) DeliverInputEventValue(data.Hash, v, forced: false);
    }

    private static bool TryDouble(object[]? value, out double v)
    {
        v = 0;
        if (value == null || value.Length == 0 || value[0] == null) return false;
        try { v = Convert.ToDouble(value[0], System.Globalization.CultureInfo.InvariantCulture); return !double.IsNaN(v); }
        catch { return false; }
    }

    private void DeliverInputEventValue(ulong hash, double value, bool forced)
    {
        List<string>? keys;
        lock (_inputEventReadLock)
        {
            if (!_inputEventReadKeys.TryGetValue(hash, out keys)) return;
            keys = keys.ToList();
        }
        var variables = CurrentAircraft?.GetVariables();
        if (variables == null) return;
        foreach (var key in keys)
        {
            // A stale subscription must never write into another aircraft's same-named L:var key.
            if (!variables.TryGetValue(key, out var def) || def.Type != SimVarType.InputEvent) continue;
            double? last = lastVariableValues.TryGetValue(key, out double cached) ? cached : null;
            bool changed = IsValueChange(last, value, def);
            lastVariableValues[key] = value;
            _freshReads.Complete(key, value);
            if (!changed && !forced) continue;
            if (!changed && last.HasValue) continue;   // a read-back of an unchanged value says nothing
            SimVarUpdated?.Invoke(this, new SimVarUpdateEventArgs
            {
                VarName = key,
                Value = value,
                Description = FormatVariableValue(key, def, value),
            });
        }
    }
}

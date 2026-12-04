using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests.FirstOfficer;

/// <summary>
/// A never-connected <see cref="SimConnectManager"/> whose variable cache holds the given values,
/// so an L:var First Officer evaluator (<c>LVarStateEvaluator.GetValue</c> reads
/// <c>GetCachedVariableValue</c>) can be driven through a flow step's real SkipCondition. The
/// cache (<c>lastVariableValues</c>) is private with no seeding seam (see FbwA320VfeNextTests), and
/// none is added to production for tests. It is reached through an <see cref="UnsafeAccessorAttribute"/>,
/// a direct field access: reflection (<c>FieldInfo.GetValue</c>) would run SimConnectManager's
/// static initializer, which loads the SimConnect SDK assembly and fails where its native DLL is
/// absent (the test output, CI). A renamed field throws MissingFieldException here, loudly. A key
/// not given reads as unread (NaN), as in the sim. <see cref="ConnectedWith"/> is the one exception
/// to "never connected": it reads as connected, and still holds no SimConnect handle.
/// </summary>
internal static class SeededSimConnectCache
{
    // Internal, not private: RecordingSimConnectCache swaps the dictionary through this same accessor.
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "lastVariableValues")]
    internal static extern ref ConcurrentDictionary<string, double> Cache(SimConnectManager manager);

    // IsConnected is an auto-property with a private setter; its compiler-generated setter is reached
    // the same way as the cache, never through reflection.
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_IsConnected")]
    private static extern void SetIsConnected(SimConnectManager manager, bool value);

    public static SimConnectManager With(params (string Key, double Value)[] values)
    {
        var mgr = new SimConnectManager(IntPtr.Zero);
        var cache = Cache(mgr);
        foreach (var (key, value) in values)
            cache[key] = value;
        return mgr;
    }

    /// <summary>As <see cref="With"/>, but reading as connected (<c>IsConnected</c> true), so an
    /// evaluator given it is <c>IsAvailable</c> and FlowManager consults a step's SkipCondition (its
    /// "Already set" path). Nothing can be sent through it: it never opened a SimConnect handle. Give
    /// it to the evaluator only; an executor left without it stays unavailable, so every write fails.</summary>
    public static SimConnectManager ConnectedWith(params (string Key, double Value)[] values)
    {
        var mgr = With(values);
        SetIsConnected(mgr, true);
        return mgr;
    }

    /// <summary>Drops or restores the manager's reading as connected, as a lost connection does.</summary>
    public static void SetConnected(SimConnectManager manager, bool connected) => SetIsConnected(manager, connected);

    // The input events the loaded aircraft lists (SimConnect's enumeration), and the manager's own record of whether that
    // list has fully arrived (its private steps: asked for, the request not sent, last page arrived, forgotten; and the
    // mark an aircraft load leaves on the list held), reached the same way.
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "inputEventHashes")]
    internal static extern ref Dictionary<string, ulong> InputEvents(SimConnectManager manager);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "InputEventListRequested")]
    internal static extern void InputEventListRequested(SimConnectManager manager);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "InputEventListRequestNotSent")]
    internal static extern void InputEventListRequestNotSent(SimConnectManager manager);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "InputEventListLastPageArrived")]
    internal static extern void InputEventListLastPageArrived(SimConnectManager manager);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "ForgetInputEventList")]
    internal static extern void ForgetInputEventList(SimConnectManager manager);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_inputEventCatalogueStale")]
    internal static extern ref bool InputEventListPredatesAircraftLoad(SimConnectManager manager);

    /// <summary>Leaves <paramref name="manager"/> as an enumeration that has delivered its last page leaves it: holding
    /// exactly <paramref name="events"/>, the list complete. Returns the manager.</summary>
    public static SimConnectManager ListInputEvents(SimConnectManager manager, IEnumerable<string> events)
    {
        InputEventListRequested(manager);
        var list = InputEvents(manager);
        list.Clear();
        ulong hash = 0;
        foreach (var e in events) list[e] = ++hash;
        InputEventListLastPageArrived(manager);
        return manager;
    }
}

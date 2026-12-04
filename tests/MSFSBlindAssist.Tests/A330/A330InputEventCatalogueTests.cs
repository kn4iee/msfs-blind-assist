using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.SimConnect;
using MSFSBlindAssist.Tests.FirstOfficer;
using static MSFSBlindAssist.SimConnect.SimConnectManager;

namespace MSFSBlindAssist.Tests;

/// <summary>
/// The decision behind SimConnectManager.RefreshInputEventReads: when to enumerate the aircraft's
/// input events again and when to subscribe from the catalogue already held. Then whether the list held has fully
/// arrived (SimConnectManager.InputEventListComplete), and which of the generated map's controls the iniBuilds A330
/// definition leaves out of its panels because the loaded aircraft's complete list has no such input event.
/// </summary>
public class A330InputEventCatalogueTests
{
    // ---------------------------------------------------------------- whether the list has fully arrived

    private static SimConnectManager Connected() => SeededSimConnectCache.ConnectedWith();

    [Fact]
    public void The_list_is_complete_only_once_its_last_page_has_arrived()
    {
        var sim = Connected();
        Assert.False(sim.InputEventListComplete);   // never asked for
        SeededSimConnectCache.InputEventListRequested(sim);
        Assert.False(sim.InputEventListComplete);   // asked for: its pages are still arriving
        Assert.Equal(0, sim.InputEventEnumerationsCompleted);
        SeededSimConnectCache.InputEventListLastPageArrived(sim);
        Assert.True(sim.InputEventListComplete);
        Assert.Equal(1, sim.InputEventEnumerationsCompleted);
    }

    [Fact]
    public void A_new_enumeration_makes_the_list_unknown_until_its_own_last_page()
    {
        var sim = SeededSimConnectCache.ListInputEvents(Connected(), new[] { "AIRLINER_PACK1" });
        Assert.True(sim.InputEventListComplete);
        SeededSimConnectCache.InputEventListRequested(sim);   // the list is cleared for it
        Assert.False(sim.InputEventListComplete);
        SeededSimConnectCache.InputEventListLastPageArrived(sim);
        Assert.True(sim.InputEventListComplete);
        Assert.Equal(2, sim.InputEventEnumerationsCompleted);
    }

    [Fact]
    public void An_earlier_enumerations_last_page_does_not_complete_a_later_one()
    {
        // two requests in flight (an aircraft load, then an Aircraft-menu switch while the list is still empty, which
        // enumerates again): the first answer's last page arrives while the second's pages are still to come
        var sim = Connected();
        SeededSimConnectCache.InputEventListRequested(sim);
        SeededSimConnectCache.InputEventListRequested(sim);
        SeededSimConnectCache.InputEventListLastPageArrived(sim);
        Assert.False(sim.InputEventListComplete);
        Assert.Equal(0, sim.InputEventEnumerationsCompleted);
        SeededSimConnectCache.InputEventListLastPageArrived(sim);
        Assert.True(sim.InputEventListComplete);
        Assert.Equal(1, sim.InputEventEnumerationsCompleted);
    }

    [Fact]
    public void A_request_that_could_not_be_sent_leaves_the_list_unknown_and_the_next_one_completes()
    {
        var sim = SeededSimConnectCache.ListInputEvents(Connected(), new[] { "AIRLINER_PACK1" });
        SeededSimConnectCache.InputEventListRequested(sim);
        SeededSimConnectCache.InputEventListRequestNotSent(sim);   // SimConnect refused the call: no answer will come
        Assert.False(sim.InputEventListComplete);                  // the list was cleared for it all the same
        SeededSimConnectCache.InputEventListRequested(sim);
        SeededSimConnectCache.InputEventListLastPageArrived(sim);
        Assert.True(sim.InputEventListComplete);                   // the failed request is not still waited for
    }

    [Fact]
    public void A_last_page_no_request_is_waiting_for_completes_nothing()
    {
        var sim = Connected();
        SeededSimConnectCache.InputEventListLastPageArrived(sim);
        Assert.False(sim.InputEventListComplete);
        Assert.Equal(0, sim.InputEventEnumerationsCompleted);
    }

    [Fact]
    public void An_aircraft_load_makes_the_list_held_unknown_until_it_is_enumerated_again()
    {
        var sim = SeededSimConnectCache.ListInputEvents(Connected(), new[] { "AIRLINER_PACK1" });
        // what AircraftLoaded does: the list held now predates the load (under a profile with no input-event reads no
        // enumeration follows)
        SeededSimConnectCache.InputEventListPredatesAircraftLoad(sim) = true;
        Assert.False(sim.InputEventListComplete);
        // what every enumeration request does
        SeededSimConnectCache.InputEventListPredatesAircraftLoad(sim) = false;
        SeededSimConnectCache.ListInputEvents(sim, new[] { "AIRLINER_PACK2" });
        Assert.True(sim.InputEventListComplete);
    }

    [Fact]
    public void A_lost_connection_makes_the_list_unknown_until_the_next_enumeration()
    {
        var sim = SeededSimConnectCache.ListInputEvents(Connected(), new[] { "AIRLINER_PACK1" });
        SeededSimConnectCache.SetConnected(sim, false);
        Assert.False(sim.InputEventListComplete);   // not connected: nothing is known of the aircraft
        // what Disconnect and a failed Connect do; neither clears the list itself
        SeededSimConnectCache.ForgetInputEventList(sim);
        SeededSimConnectCache.SetConnected(sim, true);
        Assert.True(sim.HasInputEvent("AIRLINER_PACK1"));   // the earlier connection's list is still held
        Assert.False(sim.InputEventListComplete);           // and is not the new connection's
        SeededSimConnectCache.ListInputEvents(sim, new[] { "AIRLINER_PACK2" });
        Assert.True(sim.InputEventListComplete);
    }

    [Fact]
    public void A_lost_connection_forgets_a_request_still_waited_for()
    {
        var sim = Connected();
        SeededSimConnectCache.InputEventListRequested(sim);   // its answer never comes: the connection drops
        SeededSimConnectCache.ForgetInputEventList(sim);
        SeededSimConnectCache.ListInputEvents(sim, new[] { "AIRLINER_PACK1" });
        Assert.True(sim.InputEventListComplete);   // the next connection's enumeration completes on its own last page
    }

    // ---------------------------------------------------------------- the map controls an aircraft's list lacks

    /// <summary>The six input events the generated map uses that the A330-300 (RR) did not list on 2026-12-03 (it listed
    /// 647 input events, the A330-200 649), each with the map control written through it.</summary>
    private static readonly (string Key, string Event)[] NotListedOnThe300 =
    {
        ("A330_FUEL_CTR_L", "AIRLINER_FUEL_CTR_L"), ("A330_FUEL_CTR_R", "AIRLINER_FUEL_CTR_R"),
        ("A330_FUEL_CTR_XFR", "AIRLINER_FUEL_CTR_XFR"), ("A330_FWD_CARGO_TEMP", "AIRLINER_CARGO_AIR_TEMP1"),
        ("A330_CARGO_AIR_MODE", "AIRLINER_CARGO_AIR_TEMP_MODE"), ("A330_CARGO_TEMP_PRESEL", "AIRLINER_CARGO_TEMP_PRESEL"),
    };

    private static string[] EveryMapEvent() => A330ControlMap.Embedded.Controls
        .Where(c => !string.IsNullOrEmpty(c.Event)).Select(c => c.Event!).Distinct().ToArray();

    /// <summary>A connected manager whose complete list is <paramref name="events"/>.</summary>
    private static SimConnectManager Listing(IEnumerable<string> events) =>
        SeededSimConnectCache.ListInputEvents(SeededSimConnectCache.ConnectedWith(), events);

    /// <summary>A complete list with every event the map uses but the six.</summary>
    private static SimConnectManager WithoutTheSix() => Listing(EveryMapEvent().Except(NotListedOnThe300.Select(x => x.Event)));

    /// <summary>Every control key a panel of the definition offers.</summary>
    private static string[] Offered(IniA330Definition def) => def.GetPanelControls().Values.SelectMany(keys => keys).Distinct().ToArray();

    private static string[] Sorted(IEnumerable<string> keys) => keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();

    [Theory]
    [InlineData("AIRLINER_X", true, false, true)]     // the list has fully arrived and has no such event
    [InlineData("AIRLINER_X", true, true, false)]     // listed
    [InlineData("AIRLINER_X", false, false, false)]   // the list is not known: nothing is decided from it
    [InlineData(null, true, false, false)]            // a control with no input event
    [InlineData("", true, false, false)]
    public void A_control_is_not_fitted_only_when_the_complete_list_lacks_its_event(string? inputEvent, bool complete, bool listed, bool expected)
        => Assert.Equal(expected, IniA330Definition.NotFitted(inputEvent, complete, _ => listed));

    [Fact]
    public void The_six_controls_are_map_controls_written_through_the_events_measured()
    {
        var def = new IniA330Definition();
        var offered = Offered(def);
        foreach (var (key, inputEvent) in NotListedOnThe300)
        {
            var control = A330ControlMap.Embedded.Controls.Single(c => c.Key == key);
            Assert.Equal(inputEvent, control.Event);
            Assert.Equal(inputEvent, IniA330Definition.WrittenEvent(control));
            Assert.Contains(key, offered);
        }
    }

    [Fact]
    public void A_complete_list_without_six_map_events_leaves_exactly_those_six_controls_out()
    {
        var def = new IniA330Definition();
        var sim = WithoutTheSix();
        var hidden = Offered(def).Where(k => !def.IsPanelControlVisible(k, sim));
        Assert.Equal(Sorted(NotListedOnThe300.Select(x => x.Key)), Sorted(hidden));
    }

    [Fact]
    public void A_complete_list_with_every_map_event_leaves_no_control_out()
    {
        var def = new IniA330Definition();
        var sim = Listing(EveryMapEvent());
        Assert.All(Offered(def), k => Assert.True(def.IsPanelControlVisible(k, sim), k));
    }

    [Fact]
    public void Every_control_is_offered_while_the_list_is_unknown()
    {
        var def = new IniA330Definition();
        var offered = Offered(def);
        void AllOffered(SimConnectManager? sim, string when) =>
            Assert.All(offered, k => Assert.True(def.IsPanelControlVisible(k, sim), $"{k} was left out {when}"));

        AllOffered(null, "with no manager");
        AllOffered(Connected(), "before any enumeration");

        var sim = WithoutTheSix();
        SeededSimConnectCache.SetConnected(sim, false);
        AllOffered(sim, "while not connected");

        sim = WithoutTheSix();
        SeededSimConnectCache.InputEventListRequested(sim);
        SeededSimConnectCache.InputEvents(sim).Clear();   // an enumeration in progress: no page has arrived yet
        AllOffered(sim, "while an enumeration is in progress");

        sim = WithoutTheSix();
        SeededSimConnectCache.InputEventListPredatesAircraftLoad(sim) = true;
        AllOffered(sim, "over a list from before the latest aircraft load");
    }

    [Fact]
    public void A_control_written_by_a_calculator_line_that_does_not_name_its_event_is_always_offered()
    {
        // APU START: the map gives it an input event and a calculator line of its own that writes an L:var; its press
        // goes by that line, so a list without the event says nothing of the control
        var apuStart = A330ControlMap.Embedded.Controls.Single(c => c.Key == "A330_APU_START");
        Assert.False(string.IsNullOrEmpty(apuStart.Event));
        Assert.False(string.IsNullOrEmpty(apuStart.Rpn));
        Assert.DoesNotContain(apuStart.Event!, apuStart.Rpn!);
        Assert.Null(IniA330Definition.WrittenEvent(apuStart));

        var nothingListed = Listing(Array.Empty<string>());
        var def = new IniA330Definition();
        Assert.True(def.IsPanelControlVisible("A330_APU_START", nothingListed));
        Assert.False(def.IsPanelControlVisible("A330_PACK1", nothingListed));   // a control written through its event

        // a control of the definition's own (no map control behind the key) is never left out
        Assert.True(def.IsPanelControlVisible(A330SharedKeys.Flaps, nothingListed));
    }

    [Fact]
    public void The_controls_left_out_are_reported_once_for_each_completed_enumeration()
    {
        var def = new IniA330Definition();
        var sim = SeededSimConnectCache.ConnectedWith();
        Assert.Null(def.NotFittedReport(sim));   // no complete list: nothing to report

        SeededSimConnectCache.ListInputEvents(sim, EveryMapEvent().Except(NotListedOnThe300.Select(x => x.Event)));
        string? line = def.NotFittedReport(sim);
        Assert.NotNull(line);
        Assert.All(NotListedOnThe300, x => Assert.Contains($"{x.Key} ({x.Event})", line));
        Assert.Equal(IniA330Definition.NotFittedLine(Sorted(NotListedOnThe300.Select(x => x.Key))
            .Select(k => (k, NotListedOnThe300.Single(x => x.Key == k).Event)).ToArray()), line);
        Assert.Null(def.NotFittedReport(sim));   // said once for this list

        SeededSimConnectCache.ListInputEvents(sim, EveryMapEvent());   // the next enumeration: every event listed
        Assert.Equal(IniA330Definition.NotFittedLine(Array.Empty<(string, string)>()), def.NotFittedReport(sim));
        Assert.Null(def.NotFittedReport(sim));
    }

    [Fact]
    public void The_report_names_each_control_with_its_event_and_says_so_when_none_is_left_out()
    {
        Assert.Equal("2 map controls left out of the panels, this aircraft lists no such input event: A (AIRLINER_A), B (AIRLINER_B)",
            TestCulture.Run("de-DE", () => IniA330Definition.NotFittedLine(new[] { ("A", "AIRLINER_A"), ("B", "AIRLINER_B") })));
        Assert.Equal("1 map control left out of the panels, this aircraft lists no such input event: A (AIRLINER_A)",
            IniA330Definition.NotFittedLine(new[] { ("A", "AIRLINER_A") }));
        Assert.Equal("no map control left out of the panels: this aircraft lists every input event the map uses",
            IniA330Definition.NotFittedLine(Array.Empty<(string, string)>()));
    }

    // ---------------------------------------------------------------- when to enumerate again

    [Fact]
    public void A_menu_switch_to_reads_after_a_load_under_a_profile_without_reads_enumerates()
    {
        // 1. A load under the PMDG 737 profile (no reads): a catalogue is held, nothing enumerates.
        Assert.Equal(InputEventRefreshAction.Nothing,
            DecideInputEventRefresh(catalogueEmpty: false, catalogueStale: false, wantsReads: false, reenumerate: true));
        // 2. The catalogue is now older than the load. The menu switch to the A330 must enumerate.
        Assert.Equal(InputEventRefreshAction.Enumerate,
            DecideInputEventRefresh(catalogueEmpty: false, catalogueStale: true, wantsReads: true, reenumerate: false));
    }

    [Fact]
    public void A_menu_switch_with_a_fresh_catalogue_subscribes_from_the_cache()
        => Assert.Equal(InputEventRefreshAction.ResubscribeFromCache,
            DecideInputEventRefresh(catalogueEmpty: false, catalogueStale: false, wantsReads: true, reenumerate: false));

    [Fact]
    public void A_menu_switch_to_an_aircraft_without_reads_only_drops_the_subscriptions()
    {
        Assert.Equal(InputEventRefreshAction.DropSubscriptions,
            DecideInputEventRefresh(false, false, wantsReads: false, reenumerate: false));
        Assert.Equal(InputEventRefreshAction.DropSubscriptions,
            DecideInputEventRefresh(false, true, wantsReads: false, reenumerate: false));
    }

    [Theory]
    [InlineData(false, true, InputEventRefreshAction.Enumerate)]
    [InlineData(false, false, InputEventRefreshAction.Nothing)]
    [InlineData(true, true, InputEventRefreshAction.Enumerate)]
    [InlineData(true, false, InputEventRefreshAction.Enumerate)]
    public void A_load_enumerates_for_reads_or_an_empty_catalogue_only(bool empty, bool wants, InputEventRefreshAction expected)
        => Assert.Equal(expected, DecideInputEventRefresh(empty, catalogueStale: false, wants, reenumerate: true));

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void An_empty_catalogue_always_enumerates(bool stale, bool wants)
        => Assert.Equal(InputEventRefreshAction.Enumerate, DecideInputEventRefresh(true, stale, wants, reenumerate: false));
}

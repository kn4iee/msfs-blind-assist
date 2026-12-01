using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MSFSBlindAssist.Accessibility;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.Settings;
using MSFSBlindAssist.SimConnect;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// The iniBuilds A330's automation manager (plan 06, Task 3; spec D6): the FlyByWire managers' flap schedule
/// (<see cref="IniAirbusFlapSchedule"/> for each transition; arming, go-around detection, dwell and "never re-fight
/// the pilot" as theirs), behind two gates, spec D6's two conditions: the flap lever's write and read through the First
/// Officer's route (<see cref="IniAirbusKeys.FlapWriteMeasured"/>, Task 4) and the F, S and green dot speeds live in
/// flight (<see cref="IniAirbusKeys.FlapSpeedsMeasured"/>, false today: plan 11's flight). While either is false nothing
/// reaches the lever, whatever the setting and the inputs. The flights with both on are the FlyByWire family's
/// second-review flights (FbwFamilyAutoManagerSecondReviewTests), flown on this aircraft's keys.
///
/// The rig: the manager's evaluator reads a seeded cache that reads as connected; its executor has the real
/// definition, and every write it is asked for is seen (<c>WriteAsked</c>) and then refused (no MobiFlight in a test),
/// so nothing is sent; its announcer records how each call was spoken; its clock is the test's. The lever does not
/// follow a write by itself: the test moves it in the cache, as the aircraft would.
/// </summary>
public class IniAirbusAutoManagerTests
{
    private const string Lever = IniAirbusKeys.Flaps;

    /// <summary>A stand-in VFE next read: this aircraft has none yet (plan 10 finds it), so the flights that extend
    /// give the keys one, as the flag's own copy does.</summary>
    internal const string TestVfeNextKey = "A330_TEST_VFE_NEXT";

    private static readonly IniAirbusKeys Off = IniAirbusKeys.A330;
    /// <summary>The schedule switched on: both its gates true, the lever's write and the in-flight speeds.</summary>
    private static readonly IniAirbusKeys On = IniAirbusKeys.A330.WithFlapWriteMeasured(true).WithFlapSpeedsMeasured(true);
    /// <summary>The lever's write measured, the speeds not: the schedule must still be off.</summary>
    private static readonly IniAirbusKeys WriteOnly = IniAirbusKeys.A330.WithFlapWriteMeasured(true).WithFlapSpeedsMeasured(false);
    /// <summary>The speeds measured, the lever's write not: the schedule must still be off.</summary>
    private static readonly IniAirbusKeys SpeedsOnly = IniAirbusKeys.A330.WithFlapWriteMeasured(false).WithFlapSpeedsMeasured(true);

    // ------------------------------------------------------------ switched off until both gates are measured

    /// <summary>The lever's write is measured (2026-11-30, plan 06 Task 4: the definition's FLAPS_SET moved FLAPS HANDLE
    /// INDEX to 1 and back to 0 within 2 s), so the lever is a First Officer write key (After Landing's flaps up); the
    /// schedule still waits on its second gate.</summary>
    [Fact]
    public void The_flap_lever_is_measured_and_a_first_officer_write_key()
    {
        Assert.True(IniAirbusKeys.A330.FlapWriteMeasured);
        Assert.Contains(Lever, Off.WriteKeys());
        // this aircraft has no VFE next read yet, so even switched on the approach extends nothing (below)
        Assert.Null(IniAirbusKeys.A330.VfeNextRead);
    }

    /// <summary>Spec D6's other condition: the F, S and green dot speeds (FCPC_F_SPEED, FCPC_S_SPEED, FMGEC_GD_SPD) live in
    /// flight, which plan 11's flight measures. Until then the schedule's second gate is false.</summary>
    [Fact]
    public void The_schedule_waits_on_the_in_flight_speeds_too()
    {
        Assert.False(IniAirbusKeys.A330.FlapSpeedsMeasured);
    }

    [Theory]
    [InlineData("today")]
    [InlineData("write only")]
    [InlineData("speeds only")]
    public async Task Unless_both_gates_are_measured_nothing_reaches_the_lever_whatever_the_inputs(string gates)
    {
        var keys = gates switch { "today" => Off, "write only" => WriteOnly, _ => SpeedsOnly };
        var rig = FlapRig.For(keys.WithVfeNextRead(TestVfeNextKey));
        Assert.True(rig.Manager.AutoFlapsEnabled);
        FlyAFlight(rig);
        Sweep(rig);

        Assert.Empty(await rig.AllWrites());
        Assert.Empty(rig.Speech.All);

        // the same flight with both gates true moves the lever, so the silence above is the gates'
        var on = FlapRig.For(On.WithVfeNextRead(TestVfeNextKey));
        FlyAFlight(on);
        Assert.NotEmpty(await on.LeverWrites());
    }

    [Fact]
    public async Task The_proof_gate_walk_sees_no_lever_write_while_a_gate_is_off()
    {
        Assert.Empty(await FlightWrites(Off));
        Assert.Empty(await FlightWrites(Off.WithVfeNextRead(TestVfeNextKey)));
        Assert.Empty(await FlightWrites(WriteOnly));
        Assert.Empty(await FlightWrites(SpeedsOnly));
        // switched on with no VFE next, as this aircraft is: the climb-out and the go-around still move it
        Assert.Equal(new[] { 0, 3, 1, 0 }, (await FlightWrites(On)).Select(w => w.Value).ToArray());
        Assert.All(await FlightWrites(On), w => Assert.Equal(Lever, w.Key));
    }

    // ------------------------------------------------------------ the reads and the write route

    [Fact]
    public void The_speeds_are_the_aircrafts_own_read_on_request_and_never_written()
    {
        var def = new IniA330Definition();
        var vars = def.GetVariables();
        foreach (var (key, name) in new[]
                 {
                     (IniAirbusKeys.FSpeed, "FCPC_F_SPEED"), (IniAirbusKeys.SSpeed, "FCPC_S_SPEED"),
                     (IniAirbusKeys.GreenDot, "FMGEC_GD_SPD"),
                 })
        {
            Assert.True(vars.TryGetValue(key, out var v), $"{key} is not registered");
            Assert.Equal(name, v!.Name);
            Assert.Equal(SimVarType.LVar, v.Type);
            Assert.Equal(UpdateFrequency.OnRequest, v.UpdateFrequency);
            Assert.False(v.IsAnnounced);
            Assert.Null(def.FoWriteRoute(key));
        }
    }

    [Fact]
    public void The_speeds_are_polled_only_once_both_gates_are_measured()
    {
        var speeds = new[] { IniAirbusKeys.FSpeed, IniAirbusKeys.SSpeed, IniAirbusKeys.GreenDot };
        Assert.Empty(new S(Off).OnRequestPollFields.Intersect(speeds));
        Assert.Empty(new S(WriteOnly).OnRequestPollFields.Intersect(speeds));
        Assert.Empty(new S(SpeedsOnly).OnRequestPollFields.Intersect(speeds));
        Assert.Equal(speeds.Order(), new S(On).OnRequestPollFields.Intersect(speeds).Order());
        Assert.Contains(TestVfeNextKey, new S(On.WithVfeNextRead(TestVfeNextKey)).OnRequestPollFields);
        Assert.DoesNotContain(TestVfeNextKey, new S(Off.WithVfeNextRead(TestVfeNextKey)).OnRequestPollFields);
        Assert.DoesNotContain(TestVfeNextKey, new S(WriteOnly.WithVfeNextRead(TestVfeNextKey)).OnRequestPollFields);
    }

    /// <summary>The lever's write is the panel's own (HandleUIVariableSet's calculator FLAPS_SET), never one of the
    /// First Officer's: the route Task 4 measured, which the manager uses only once both its gates are true.</summary>
    [Fact]
    public void The_lever_is_written_through_the_panels_calculator_route()
    {
        Assert.True(new IniA330Definition().FoWriteRoute(Lever) is { Calc: true, InputEvent: null, Toggle: false, HoldMs: 0 });
    }

    [Fact]
    public void The_profile_builds_the_working_manager_with_the_setting()
    {
        var profile = new IniAirbusFoProfile(new IniA330Definition(), new GatedSpeechCapture());
        var manager = profile.CreateAutoManager(profile.CreateExecutor(), profile.CreateEvaluator(), new GatedSpeechCapture(),
            new UserSettings { FOAutoFlapsEnabled = true });
        Assert.IsType<IniAirbusFOAutoManager>(manager);
        Assert.True(manager.AutoFlapsEnabled);
    }

    // ------------------------------------------------------------ switched on: what this aircraft lacks

    [Fact]
    public async Task With_no_VFE_next_the_approach_extends_nothing_and_the_climb_out_still_retracts()
    {
        var rig = FlapRig.For(On);   // VfeNextRead null, as on this aircraft today
        rig.Lever(1);
        rig.OnGround();
        rig.Fly(agl: 1_000, vs: 2_000, ias: 200);   // past S: "Flaps up."
        rig.Lever(0);
        rig.Fly(agl: 10_000, vs: 1_500, ias: 250);
        rig.Fly(agl: 4_000, vs: -1_000, ias: 230);  // the approach context arms
        rig.Fly(agl: 4_000, vs: -500, ias: 200);    // below green dot: held, VFE next unread
        rig.Fly(agl: 3_000, vs: -500, ias: 140);

        Assert.Equal(new[] { 0 }, await rig.LeverWrites());
        Assert.Equal(new[] { Queued("Flaps up.") }, rig.Speech.All);
    }

    [Fact]
    public async Task A_speed_that_reads_0_in_flight_moves_nothing()
    {
        var rig = FlapRig.For(On.WithVfeNextRead(TestVfeNextKey), f: 0, s: 0, greenDot: 0);
        FlyAFlight(rig, goAround: false);

        Assert.Empty(await rig.LeverWrites());
        Assert.Empty(rig.Speech.All);
    }

    [Fact]
    public async Task Switched_on_in_flight_the_retraction_waits_for_the_next_takeoff()
    {
        var rig = FlapRig.For(On.WithVfeNextRead(TestVfeNextKey));
        rig.Manager.AutoFlapsEnabled = false;
        rig.Lever(1);
        rig.OnGround();
        rig.Fly(agl: 1_000, vs: 2_000, ias: 170);
        rig.Manager.AutoFlapsEnabled = true;        // in the air
        rig.Fly(agl: 2_000, vs: 2_000, ias: 200);   // past S: left to the pilot

        Assert.Empty(await rig.LeverWrites());
        Assert.Empty(rig.Speech.All);
    }

    // ------------------------------------------------------------ switched on: the FlyByWire family's flights

    [Fact]
    public async Task An_approach_extends_step_by_step_and_full_only_with_the_gear_down()
    {
        var rig = FlapRig.For(On.WithVfeNextRead(TestVfeNextKey));
        rig.Lever(0);
        rig.OnGround();
        rig.Fly(agl: 10_000, vs: 1_500, ias: 250);
        rig.Fly(agl: 4_000, vs: -1_000, ias: 230);  // the approach context arms
        rig.Fly(agl: 4_000, vs: -500, ias: 205);    // below green dot: "Flaps 1."
        rig.Lever(1);
        rig.Wait(5);
        rig.Fly(agl: 3_500, vs: -500, ias: 185);    // below S: "Flaps 2."
        rig.Lever(2);
        rig.Wait(5);
        rig.Fly(agl: 3_000, vs: -500, ias: 145);    // below F: "Flaps 3."
        rig.Lever(3);
        rig.Wait(5);
        rig.Fly(agl: 2_500, vs: -500, ias: 140);    // gear up: full is held
        rig.GearDown();
        rig.Fly(agl: 2_400, vs: -500, ias: 140);    // "Flaps full."

        Assert.Equal(new[] { 1, 2, 3, 4 }, await rig.LeverWrites());
        Assert.Equal(new[]
        {
            Queued("Speed checked. Flaps 1."), Queued("Speed checked. Flaps 2."),
            Queued("Speed checked. Flaps 3."), Queued("Speed checked. Flaps full."),
        }, rig.Speech.All);
    }

    [Fact]
    public async Task The_climb_out_retraction_is_queued_and_ends_once_the_flaps_read_up()
    {
        var rig = FlapRig.For(On.WithVfeNextRead(TestVfeNextKey));
        rig.Lever(2);
        rig.OnGround();
        rig.Fly(agl: 1_000, vs: 2_000, ias: 160);   // past F: "Flaps 1."
        rig.Lever(1);
        rig.Fly(agl: 2_000, vs: 2_000, ias: 175);   // between F and S
        rig.Wait(5);                                // the 4 s dwell
        rig.Fly(agl: 3_000, vs: 2_000, ias: 200);   // past S: "Flaps up."
        rig.Lever(0);
        rig.Fly(agl: 5_000, vs: 2_000, ias: 250);
        // Level on the arrival the pilot selects flaps 1 above S: left out.
        rig.Fly(agl: 7_000, vs: 0, ias: 210);
        rig.Lever(1);
        rig.Fly(agl: 7_000, vs: 0, ias: 210);

        Assert.Equal(new[] { 1, 0 }, await rig.LeverWrites());
        Assert.Equal(new[] { Queued("Flaps 1."), Queued("Flaps up.") }, rig.Speech.All);
    }

    [Fact]
    public async Task The_dwell_holds_a_second_movement_for_4_seconds()
    {
        var rig = FlapRig.For(On.WithVfeNextRead(TestVfeNextKey));
        rig.Lever(2);
        rig.OnGround();
        rig.Fly(agl: 1_000, vs: 2_000, ias: 200);   // past F: "Flaps 1."
        rig.Lever(1);
        rig.Fly(agl: 1_200, vs: 2_000, ias: 200);   // past S, 1 s later: held
        rig.Fly(agl: 1_400, vs: 2_000, ias: 200);
        rig.Fly(agl: 1_600, vs: 2_000, ias: 200);
        Assert.Equal(new[] { 1 }, await rig.LeverWrites());
        rig.Fly(agl: 1_800, vs: 2_000, ias: 200);   // 4 s after: "Flaps up."
        Assert.Equal(new[] { 1, 0 }, await rig.LeverWrites());
    }

    [Fact]
    public async Task One_climbing_sample_on_a_high_final_keeps_the_approach_context_and_moves_nothing()
    {
        var rig = FlapRig.For(On.WithVfeNextRead(TestVfeNextKey));
        ArriveLevelOnAHighFinalWithFlaps1(rig);

        rig.Fly(agl: 4_005, vs: 250, ias: 195);   // one turbulence or ALT-capture sample

        Assert.Empty(await rig.LeverWrites());
        Assert.Empty(rig.Speech.All);

        // The context still stands: slowing below S extends the next step.
        rig.Fly(agl: 4_005, vs: 0, ias: 180);
        Assert.Equal(new[] { 2 }, await rig.LeverWrites());
        Assert.Equal(new[] { Queued("Speed checked. Flaps 2.") }, rig.Speech.All);
    }

    [Fact]
    public async Task An_established_climb_above_3000_ft_only_clears_the_approach_latch()
    {
        var rig = FlapRig.For(On.WithVfeNextRead(TestVfeNextKey));
        ArriveLevelOnAHighFinalWithFlaps1(rig);

        // ATC climbs the aircraft: 12 s above +200 fpm (400 fpm, under the go-around signature's 500).
        for (int s = 1; s <= 12; s++)
            rig.Fly(agl: 4_000 + 7 * s, vs: 400, ias: 195);
        // Level and slow below S: the latch is cleared, so nothing extends.
        rig.Fly(agl: 4_100, vs: 0, ias: 180);

        Assert.Empty(await rig.LeverWrites());
        Assert.Empty(rig.Speech.All);

        // The next real descent arms it again once 300 ft below the new top (4,600 ft MSL).
        rig.Fly(agl: 3_900, vs: -800, ias: 180);
        Assert.Empty(await rig.LeverWrites());
        rig.Fly(agl: 3_780, vs: -800, ias: 180);
        Assert.Equal(new[] { 2 }, await rig.LeverWrites());
        Assert.Equal(new[] { Queued("Speed checked. Flaps 2.") }, rig.Speech.All);
    }

    [Fact]
    public async Task A_flaps_1_the_pilot_selects_on_the_arrival_stays_out_after_he_cleaned_up_the_climb_out()
    {
        var rig = FlapRig.For(On.WithVfeNextRead(TestVfeNextKey));
        rig.Lever(2);
        rig.OnGround();
        rig.Fly(agl: 1_000, vs: 2_000, ias: 145);   // below F: the FO holds
        rig.Lever(0);                               // the pilot cleans up himself
        rig.Fly(agl: 5_000, vs: 2_000, ias: 250);
        rig.Fly(agl: 29_500, vs: 0, ias: 280);
        rig.Fly(agl: 7_000, vs: 0, ias: 210);       // level on the arrival, above the approach context
        rig.Lever(1);                               // the pilot's flaps 1, above S
        rig.Fly(agl: 7_000, vs: 0, ias: 210);
        rig.Fly(agl: 7_000, vs: 0, ias: 210);

        Assert.Empty(await rig.LeverWrites());
        Assert.Empty(rig.Speech.All);
    }

    [Fact]
    public async Task A_level_departure_over_rising_ground_never_arms_the_approach_context()
    {
        var rig = FlapRig.For(On.WithVfeNextRead(TestVfeNextKey));
        rig.Lever(1);
        rig.OnGround();
        rig.Fly(agl: 2_000, vs: 2_000, ias: 180);   // CONF 1+F, below S: the FO holds
        rig.Fly(agl: 3_500, vs: 1_000, ias: 180);   // level-off at 4,000 ft MSL
        // Level at 4,000 ft MSL while the ground under the departure rises 400 ft...
        rig.Fly(agl: 3_300, vs: 0, ias: 180, ground: 700);
        rig.Fly(agl: 3_100, vs: 0, ias: 180, ground: 900);
        // ...and one sample under the descending threshold (an altitude-hold correction).
        rig.Fly(agl: 3_090, vs: -150, ias: 180, ground: 900);
        rig.Fly(agl: 3_100, vs: 0, ias: 180, ground: 900);

        Assert.Empty(await rig.LeverWrites());
        Assert.Empty(rig.Speech.All);
    }

    [Fact]
    public async Task A_real_go_around_steps_the_flaps_and_arms_the_climb_out_retraction()
    {
        var rig = FlapRig.For(On.WithVfeNextRead(TestVfeNextKey));
        rig.Lever(0);
        rig.OnGround();
        rig.Fly(agl: 10_000, vs: 1_500, ias: 250);  // flaps up in the air: no climb-out retraction pending
        rig.Fly(agl: 4_000, vs: -1_000, ias: 230);  // the approach context arms
        rig.Lever(4);                               // the pilot's landing configuration
        rig.GearDown();
        rig.Fly(agl: 500, vs: -700, ias: 140);
        rig.Fly(agl: 300, vs: -700, ias: 140);      // the approach's lowest point
        rig.Fly(agl: 400, vs: 1_500, ias: 145);     // TOGA: climbing, not yet 200 ft above it
        rig.Fly(agl: 550, vs: 1_800, ias: 150);     // "Go-around. Flaps 3."
        rig.Lever(3);
        rig.Wait(5);
        rig.Fly(agl: 1_500, vs: 1_500, ias: 160);   // past F: "Flaps 1."
        rig.Lever(1);
        rig.Wait(5);
        rig.Fly(agl: 2_500, vs: 1_500, ias: 200);   // past S: "Flaps up."
        rig.Lever(0);
        rig.Fly(agl: 3_000, vs: 0, ias: 210);

        Assert.Equal(new[] { 3, 1, 0 }, await rig.LeverWrites());
        Assert.Equal(new[] { Queued("Go-around. Flaps 3."), Queued("Flaps 1."), Queued("Flaps up.") },
            rig.Speech.All);
    }

    [Fact]
    public async Task On_the_ground_the_manager_moves_nothing()
    {
        var rig = FlapRig.For(On.WithVfeNextRead(TestVfeNextKey));
        rig.Lever(2);
        for (int i = 0; i < 10; i++) rig.OnGround(ias: 200);   // the takeoff roll past F: the lever is the Captain's
        Assert.Empty(await rig.LeverWrites());
    }

    // ------------------------------------------------------------ flights and the rig

    // Takeoff with CONF 1+F and a climb-out the pilot cleans up himself, then an arrival: a real descent to a level
    // high final at 4,000 ft AGL (the approach context arms on the way down), where the pilot selects flaps 1 and
    // flies above S.
    private static void ArriveLevelOnAHighFinalWithFlaps1(FlapRig rig)
    {
        rig.Lever(1);
        rig.OnGround();
        rig.Fly(agl: 1_000, vs: 2_000, ias: 170);   // below S: the FO holds
        rig.Lever(0);
        rig.Fly(agl: 10_000, vs: 1_500, ias: 250);
        rig.Fly(agl: 5_500, vs: -1_500, ias: 240);
        rig.Fly(agl: 4_000, vs: -1_000, ias: 230);  // below 5,000 ft AGL, far below the top: armed
        rig.Lever(1);
        rig.Fly(agl: 4_000, vs: 0, ias: 195);
    }

    /// <summary>A whole flight with every part of the schedule in it: a CONF 1+F takeoff cleaned up at S, the approach
    /// flown slat by slat to full with the gear down, and a go-around cleaned up again. The lever follows each write,
    /// as the aircraft's would.</summary>
    private static void FlyAFlight(FlapRig rig, bool goAround = true)
    {
        rig.Lever(1);
        rig.OnGround();
        rig.Fly(agl: 1_000, vs: 2_000, ias: 200);   // "Flaps up."
        rig.Lever(0);
        rig.Fly(agl: 10_000, vs: 1_500, ias: 250);
        rig.Fly(agl: 4_000, vs: -1_000, ias: 230);
        rig.Fly(agl: 4_000, vs: -500, ias: 205);    // "Flaps 1." (with a VFE next)
        rig.Lever(1);
        rig.Wait(5);
        rig.Fly(agl: 3_500, vs: -500, ias: 185);    // "Flaps 2."
        rig.Lever(2);
        rig.GearDown();
        rig.Wait(5);
        rig.Fly(agl: 3_000, vs: -500, ias: 145);    // "Flaps 3."
        rig.Lever(3);
        rig.Wait(5);
        rig.Fly(agl: 2_500, vs: -500, ias: 140);    // "Flaps full."
        rig.Lever(4);
        rig.Wait(5);
        rig.Fly(agl: 500, vs: -700, ias: 140);
        rig.Fly(agl: 300, vs: -700, ias: 140);
        if (!goAround) return;
        rig.Fly(agl: 550, vs: 1_800, ias: 150);     // "Go-around. Flaps 3."
        rig.Lever(3);
        rig.Wait(5);
        rig.Fly(agl: 1_500, vs: 1_500, ias: 160);   // "Flaps 1."
        rig.Lever(1);
        rig.Wait(5);
        rig.Fly(agl: 2_500, vs: 1_500, ias: 200);   // "Flaps up."
        rig.Lever(0);
        rig.Fly(agl: 3_000, vs: 0, ias: 210);
    }

    /// <summary>Every lever position, a spread of speeds, climbs, descents and heights, on the ground and off.</summary>
    private static void Sweep(FlapRig rig)
    {
        foreach (bool gear in new[] { false, true })
        {
            if (gear) rig.GearDown();
            for (int lever = 0; lever <= 4; lever++)
            {
                rig.Lever(lever);
                rig.OnGround(ias: 160);
                foreach (double agl in new[] { 300.0, 600, 2_000, 4_000, 12_000 })
                    foreach (double vs in new[] { -1_500.0, -150, 0, 400, 1_800 })
                        foreach (double ias in new[] { 0.0, 29, 100, 145, 160, 185, 200, 230, 300, double.NaN })
                        {
                            rig.Fly(agl, vs, ias);
                            rig.Wait(5);
                        }
            }
        }
    }

    /// <summary>The flap writes the manager asks for over <see cref="FlyAFlight"/> with <paramref name="keys"/> (the
    /// proof gate's walk: IniAirbusReadBackTests).</summary>
    internal static async Task<List<(string Key, int Value)>> FlightWrites(IniAirbusKeys keys)
    {
        var rig = FlapRig.For(keys);
        FlyAFlight(rig);
        return await rig.AllWrites();
    }

    private static (string Kind, string Text) Queued(string text) => (nameof(ScreenReaderAnnouncer.Announce), text);

    /// <summary>An announcer that records every call with how it was spoken, so a test tells a queued call
    /// (<c>Announce</c>) from one that cancels NVDA's queue (<c>AnnounceImmediate</c>).</summary>
    private sealed class SpeechLog : ScreenReaderAnnouncer
    {
        public SpeechLog() : base(IntPtr.Zero) { }

        public List<(string Kind, string Text)> All { get; } = new();

        public override void Announce(string message) { if (!Suppressed) All.Add((nameof(Announce), message)); }
        public override void AnnounceQueued(string message) { if (!Suppressed) All.Add((nameof(AnnounceQueued), message)); }
        public override void AnnounceWithQueue(string message) { if (!Suppressed) All.Add((nameof(AnnounceWithQueue), message)); }
        public override void AnnounceImmediate(string message) => All.Add((nameof(AnnounceImmediate), message));
    }

    private sealed class TestClock
    {
        public DateTime Now { get; private set; } = new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
        public void Advance(double seconds) => Now = Now.AddSeconds(seconds);
    }

    /// <summary>The manager on a seeded cache: green dot 210, S 190, F 150 and (when the keys name a read) VFE next
    /// 215 kt, the field at 500 ft MSL. Each <see cref="Fly"/> sample is one second of the test's clock.</summary>
    private sealed class FlapRig
    {
        private const double FieldElevation = 500;
        private const double VfeNextKts = 215;

        private readonly SimConnectManager _sim;
        private readonly TestClock _clock;
        private readonly IniAirbusActionExecutor _executor;
        private readonly List<(string Key, int Value)> _asked = new();

        public IniAirbusFOAutoManager Manager { get; }
        public SpeechLog Speech { get; } = new();

        private FlapRig(IniAirbusKeys keys, double f, double s, double greenDot)
        {
            _clock = new TestClock();
            _sim = SeededSimConnectCache.ConnectedWith(
                (IniAirbusKeys.GreenDot, greenDot), (IniAirbusKeys.SSpeed, s), (IniAirbusKeys.FSpeed, f),
                (IniAirbusKeys.GearLever, 0));
            if (keys.VfeNextRead is { } vfe) Seed(vfe, VfeNextKts);
            var state = new S(keys);
            state.SetSimConnect(_sim);
            _executor = new IniAirbusActionExecutor(keys)
            {
                // seen, then refused: no test has the MobiFlight module, so nothing is sent
                CalcCanLand = _ => false,
                WriteAsked = (k, v) => { lock (_asked) _asked.Add((k, v)); },
            };
            _executor.SetSimConnect(_sim);
            _executor.SetDefinition(new IniA330Definition());
            _executor.SetAnnouncer(new GatedSpeechCapture());
            Manager = new IniAirbusFOAutoManager(_executor, state, Speech, () => _clock.Now) { AutoFlapsEnabled = true };
        }

        public static FlapRig For(IniAirbusKeys keys, double f = 150, double s = 190, double greenDot = 210) =>
            new(keys, f, s, greenDot);

        public void Lever(int position) => Seed(IniAirbusKeys.Flaps, position);
        public void GearDown() => Seed(IniAirbusKeys.GearLever, 1);
        public void OnGround(double ias = 0) => Manager.Update(FieldElevation, 0, 0, ias, onGround: true);

        public void Fly(double agl, double vs, double ias, double ground = FieldElevation)
        {
            Manager.Update(ground + agl, vs, agl, ias, onGround: false);
            _clock.Advance(1);
        }

        public void Wait(double seconds) => _clock.Advance(seconds);

        /// <summary>Every write the manager asked the executor for, once its paced writes have all gone.</summary>
        public async Task<List<(string Key, int Value)>> AllWrites()
        {
            await _executor.WaitForDispatchDrainAsync();
            lock (_asked) return _asked.ToList();
        }

        /// <summary>The flap lever positions the First Officer asked for.</summary>
        public async Task<int[]> LeverWrites() =>
            (await AllWrites()).Where(w => w.Key == IniAirbusKeys.Flaps).Select(w => w.Value).ToArray();

        private void Seed(string key, double value) => SeededSimConnectCache.Cache(_sim)[key] = value;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.FirstOfficer;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.FirstOfficer.Models;
using MSFSBlindAssist.SimConnect;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// The iniBuilds A330-200 First Officer (FirstOfficer/IniAirbus): every key it reads or writes is one
/// its definition registers (a key nobody registers reads NaN forever, and a write to it is a silent
/// dead write); every write is a control the definition's panel path can actually send; every value in
/// the key table is the generated map's MEASURED position for that label; the read-backs are
/// action-free; flows and checklists link up; and every engine, fuel and battery cut sits behind its
/// guard.
/// </summary>
public class IniAirbusFoTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    private static readonly HashSet<string> Synthetic = typeof(S)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.IsLiteral && f.FieldType == typeof(string))
        .Select(f => (string)f.GetRawConstantValue()!)
        .Where(v => v.StartsWith("FO_", StringComparison.Ordinal))
        .ToHashSet();

    private static bool IsPseudoKey(string key) => key.StartsWith(IniAirbusActionExecutor.EcamPagePrefix, StringComparison.Ordinal);

    // ---------------------------------------------------------------- registration

    [Fact]
    public void Every_key_the_first_officer_reads_is_registered_or_one_of_its_own_synthetic_fields()
    {
        var vars = new IniA330Definition().GetVariables();
        var reads = new List<string>();
        reads.AddRange(new S(Keys).OnRequestPollFields);
        foreach (var g in IniAirbusChecklistDefinitions.Build(Keys))
            foreach (var i in g.Items)
            {
                if (i.StateFieldName != null) reads.Add(i.StateFieldName);
                reads.AddRange(i.AdditionalStateFields);
            }
        foreach (var f in IniAirbusFlowDefinitions.Build(Keys))
            foreach (var s in f.Steps)
                if (s.ConditionFieldName != null) reads.Add(s.ConditionFieldName);
        // the keys the synthetic fields and live values are built from
        reads.AddRange(Keys.WriteKeys().Where(k => !IsPseudoKey(k)));
        reads.AddRange(Keys.IrsModeReads);
        // a written control's state read elsewhere (recorder ground control's INI_GND_CTL)
        reads.AddRange(Keys.StateReads.Values);
        reads.Add(Keys.ApuAvailLamp);
        reads.Add(Keys.EcamPageRead);
        reads.Add(Keys.ExtPowerAvailLamp);
        reads.Add(Keys.CaptBaroUnit);
        reads.AddRange(new[]
        {
            IniAirbusKeys.Flaps, IniAirbusKeys.SpoilersArmed, IniAirbusKeys.GearLever, IniAirbusKeys.GearNose,
            IniAirbusKeys.GearLeft, IniAirbusKeys.GearRight, IniAirbusKeys.ParkingBrake, IniAirbusKeys.Autobrake,
            IniAirbusKeys.V1, IniAirbusKeys.VR, IniAirbusKeys.V2, IniAirbusKeys.FuelTotalLb, IniAirbusKeys.WeightMetric,
            IniAirbusKeys.BaroMb, IniAirbusKeys.BaroMode, IniAirbusKeys.Eng1Avail, IniAirbusKeys.Eng2Avail, IniAirbusKeys.ApuFlap,
        });

        var missing = reads.Distinct().Where(k => !Synthetic.Contains(k) && !vars.ContainsKey(k)).OrderBy(k => k).ToList();
        Assert.True(missing.Count == 0, $"unregistered First Officer read(s): {string.Join(", ", missing)}");
        var unknownSynthetic = reads.Distinct().Where(k => k.StartsWith("FO_") && !Synthetic.Contains(k)).ToList();
        Assert.True(unknownSynthetic.Count == 0, $"FO_ field(s) the evaluator does not compose: {string.Join(", ", unknownSynthetic)}");
    }

    [Fact]
    public void Every_write_is_a_registered_control_the_definition_can_send()
    {
        var def = new IniA330Definition();
        var vars = def.GetVariables();
        foreach (var key in Keys.WriteKeys())
        {
            Assert.True(vars.ContainsKey(key), $"write key {key} is not registered");
            Assert.True(def.FoWriteRoute(key) != null, $"{key} has no write route (not a writable control)");
        }
    }

    [Fact]
    public void Every_flow_and_checklist_write_is_a_first_officer_write_key()
    {
        var allowed = Keys.WriteKeys().ToHashSet();
        foreach (var f in IniAirbusFlowDefinitions.Build(Keys))
            foreach (var s in f.Steps)
            {
                var writes = s.ActionType == FlowStepActionType.SetSwitchMultiple ? s.MultiActions.Select(a => a.EventName)
                    : s.ActionType == FlowStepActionType.SetSwitch ? new[] { s.EventName! } : Array.Empty<string>();
                foreach (var w in writes)
                    Assert.True(allowed.Contains(w) || IsPseudoKey(w), $"{f.Id}.{s.Id} writes {w}");
            }
    }

    [Fact]
    public void The_ECAM_page_pseudo_keys_resolve_to_registered_controls()
    {
        var def = new IniA330Definition();
        foreach (var page in IniAirbusKeys.EcamPages)
            Assert.NotNull(def.FoWriteRoute(Keys.EcamKey(page)));
    }

    // ---------------------------------------------------------------- the never-written controls

    [Fact]
    public void The_first_officer_never_writes_an_unprobed_or_stock_event_control()
    {
        // ADIRS, fire handles and agents, IDG, RAT (never probed, generate_a330_map.py), the gear, parking
        // brake and speed brake (stock events / unverified). The engine masters and mode selector are
        // the First Officer's since 2026-10-28 (the engine start), and covered by the engine-start tests. The
        // ground-spoiler arm (A330_SPLR_ARM) and the flap lever (A330_FLAPS) are the First Officer's since plan 06's
        // Task 4 measured them, 2026-11-30. The fire TESTS (never the handles or agents) are the First Officer's since plan
        // 06 measured them, 2026-11-30 (IniAirbusReadBackTests.MeasuredMapWrites): only a measured key leaves the family.
        var forbidden = new[] { "_IR1", "_IR2", "_IR3", "_ADR", "_FIRE", "_AGENT", "_IDG", "_RAT", "_GEAR", "_PARKBRK",
            "_SPDBRK", "_MAN_START", "_FADEC" };   // (the IRS mode selectors left the family: the First Officer's since plan 06, AwaitingProof)
        var measured = IniAirbusReadBackTests.MeasuredMapWrites.Select(m => m.Key).ToHashSet();
        foreach (var key in Keys.WriteKeys().Where(k => !measured.Contains(k)))
            Assert.False(forbidden.Any(f => key.Contains(f, StringComparison.Ordinal)), $"writes {key}");
        foreach (var key in new[] { Keys.EngFireTest, Keys.ApuFireTest })
        {
            Assert.Contains(key, measured);
            Assert.Contains(key, Keys.WriteKeys());
        }
        Assert.Contains(IniAirbusKeys.Flaps, Keys.WriteKeys());
        Assert.Contains(IniAirbusKeys.SpoilersArmed, Keys.WriteKeys());
        Assert.DoesNotContain(IniAirbusKeys.SpeedBrake, Keys.WriteKeys());
        Assert.DoesNotContain(IniAirbusKeys.ParkingBrake, Keys.WriteKeys());
        Assert.DoesNotContain(IniAirbusKeys.GearLever, Keys.WriteKeys());
    }

    /// <summary>The engine and APU fire tests are held 3 s, as the Fenix's (its fire tests are held 1 → 3 s → 0) and the
    /// T.O CONFIG key: the owner found the map's 5 s too long against the A320s (2026-12-01). The hold is the map's own
    /// (tools/a330-gen curation `holdMs`), so the Captain's panel press and the First Officer's step hold the same.</summary>
    [Fact]
    public void The_fire_tests_are_held_three_seconds_as_the_fenixs()
    {
        var def = new IniA330Definition();
        foreach (var key in new[] { Keys.EngFireTest, Keys.ApuFireTest })
            Assert.Equal(3000, def.FoWriteRoute(key)!.Value.HoldMs);
    }

    /// <summary>The fire tests are the First Officer's, as the Fenix's are (measured 2026-11-30): each a switch step that
    /// presses its key and completes its own line, an action line, where the Fenix's are, with the Fenix's APU step's ids
    /// and words. The A330 has ONE engine fire test key, so one engine step (PF_FIRE_ENG), never one per engine.</summary>
    [Fact]
    public void The_fire_tests_and_the_config_test_are_the_first_officers()
    {
        Assert.Equal(("A330_ENG_FIRE_TEST", "A330_APU_FIRE_TEST"), (Keys.EngFireTest, Keys.ApuFireTest));
        var steps = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "PREFLIGHT").Steps;
        var lines = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "PREFLIGHT").Items;
        foreach (var (id, key) in new[] { ("PF_FIRE_APU", Keys.ApuFireTest), ("PF_FIRE_ENG", Keys.EngFireTest) })
        {
            var step = steps.Single(s => s.Id == id);
            Assert.Equal((FlowStepActionType.SetSwitch, key, 1), (step.ActionType, step.EventName, step.TargetValue));
            Assert.Equal(new[] { id }, step.LinkedChecklistItemIds);
            Assert.Equal(ChecklistItemType.Actionable, lines.Single(i => i.Id == id).Type);
        }
        Assert.DoesNotContain(steps, s => s.Id is "PF_FIRE_ENG1" or "PF_FIRE_ENG2");

        var fenix = MSFSBlindAssist.FirstOfficer.Fenix.FenixFlowDefinitions.Build().Single(f => f.Id == "PREFLIGHT").Steps
            .Single(s => s.Id == "PF_FIRE_APU");
        var apu = steps.Single(s => s.Id == "PF_FIRE_APU");
        Assert.Equal(fenix.ActionType, apu.ActionType);
        Assert.Equal(fenix.LinkedChecklistItemIds, apu.LinkedChecklistItemIds);
        Assert.Equal(fenix.Label, apu.Label, ignoreCase: true);
        Assert.Equal(ChecklistItemType.Actionable, MSFSBlindAssist.FirstOfficer.Fenix.FenixChecklistDefinitions.Build()
            .Single(g => g.Id == "PREFLIGHT").Items.Single(i => i.Id == "PF_FIRE_APU").Type);
        // the T.O CONFIG key is a probed ECAM key
        Assert.Equal("A330_TO_CONFIG", Keys.TakeoffConfigTest);
    }

    [Fact]
    public void The_first_officer_presses_APU_START_unless_the_APU_is_available()
    {
        foreach (var flowId in new[] { "BEFORE_START", "AFTER_LANDING" })
        {
            var steps = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == flowId).Steps;
            var start = steps.Single(x => x.Id.EndsWith("_APU_START"));
            Assert.Equal((FlowStepActionType.SetSwitch, Keys.ApuStart), (start.ActionType, start.EventName));
            Assert.Null(start.LeaveAloneWhen);
            Assert.DoesNotContain(steps, x => x.Id.EndsWith("_APU_START_CAPT"));
            var available = new S(Keys);
            available.SetSimConnect(SeededSimConnectCache.With((Keys.ApuAvailLamp, 1.0)));
            Assert.True(start.SkipCondition!(available));
            var dark = new S(Keys);
            dark.SetSimConnect(SeededSimConnectCache.With((Keys.ApuAvailLamp, 0.0)));
            Assert.False(start.SkipCondition!(dark));
        }
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(2.0)]
    public void Autobrake_max_is_pressed_from_any_level_read(double level)
    {
        // the HI press arms MAX from any level; only an unread level is left alone
        var s = new S(Keys);
        s.SetSimConnect(SeededSimConnectCache.With((IniAirbusKeys.Autobrake, level)));
        var step = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "TAXI").Steps.Single(x => x.Id == "TX_AUTOBRAKE");
        Assert.False(step.LeaveAloneWhen!(s));
        Assert.False(step.SkipCondition!(s));
        Assert.DoesNotContain(IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "TAXI").Steps, x => x.Id == "TX_AUTOBRAKE_CAPT");
    }

    [Fact]
    public void Securing_ticks_carry_the_on_ground_guard()
    {
        var items = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "SECURE").Items;
        var unread = new S(Keys);
        foreach (var id in new[] { "SC_OXY", "SC_APUMASTER", "SC_EMEREXIT", "SC_BATS" })
            Assert.True(items.Single(i => i.Id == id).LeaveAloneWhen!(unread), id);
        var epu = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "ELEC_POWER_UP")
            .Items.Single(i => i.Id == "EPU_EXTPWR");
        var dark = new S(Keys);
        dark.SetSimConnect(SeededSimConnectCache.With((Keys.ExtPowerAvailLamp, 0)));
        Assert.True(epu.LeaveAloneWhen!(dark));
    }

    // ---------------------------------------------------------------- polarity vs the measured map

    public static IEnumerable<object[]> Positions()
    {
        var k = Keys;
        foreach (var b in k.Batteries) { yield return R(b, "Auto", 1); yield return R(b, "Off", 0); }
        foreach (var e in k.ExtPower) { yield return R(e, "On", 1); yield return R(e, "Off", 0); }
        yield return R(k.ApuMaster, "On", 1); yield return R(k.ApuMaster, "Off", 0);
        yield return R(k.ApuBleed, "On", 1); yield return R(k.ApuBleed, "Off", 0);
        foreach (var (p, on, off) in k.FuelPumps) { yield return R(p, "On", on); yield return R(p, "Off", off); }
        foreach (var p in k.Packs) yield return R(p, "On", 1);
        yield return R(k.CrossBleed, "Auto", 1);
        yield return R(k.PackFlow, "Norm", 1);
        foreach (var h in k.HotAir) yield return R(h, "On", 1);
        // measured 2026-11-28: the MODE SEL button's own INI_CABIN_MAN_PRESS, 1 in MANUAL
        yield return R(k.PressMode, "Auto", IniAirbusKeys.PressAuto); yield return R(k.PressMode, "Manual", IniAirbusKeys.PressManual);
        foreach (var i in k.IrsModeReads) { yield return R(i, "Nav", 1); yield return R(i, "Off", 0); }
        yield return R(k.CrewOxygen, "On", 1); yield return R(k.CrewOxygen, "Off", 0);
        yield return R(k.Strobe, "On", 0); yield return R(k.Strobe, "Auto", 1); yield return R(k.Strobe, "Off", 2);
        yield return R(k.Beacon, "On", 1); yield return R(k.Beacon, "Off", 0);
        yield return R(k.WingLights, "On", 1); yield return R(k.WingLights, "Off", 0);
        yield return R(k.NavLogo, "1", 1); yield return R(k.NavLogo, "Off", 2);
        yield return R(k.RunwayTurnoff, "On", 1); yield return R(k.RunwayTurnoff, "Off", 0);
        yield return R(k.NoseLight, "T.O.", 0); yield return R(k.NoseLight, "Taxi", 1); yield return R(k.NoseLight, "Off", 2);
        yield return R(k.LandingLight, "On", 1); yield return R(k.LandingLight, "Off", 0);
        yield return R(k.SeatBelts, "On", 1); yield return R(k.SeatBelts, "Off", 0);
        yield return R(k.NoSmoking, "On", 0); yield return R(k.NoSmoking, "Auto", 1); yield return R(k.NoSmoking, "Off", 2);
        yield return R(k.EmerExit, "Arm", 1); yield return R(k.EmerExit, "Off", 2);
        // the dome's CTL TOGGLE (OFF is the aircraft's own Off) and DOME LTS, its brightness (BRIGHT and After Start's DIM set both)
        yield return R(k.Dome, "On", IniAirbusKeys.DomeOn); yield return R(k.Dome, "Off", IniAirbusKeys.DomeOff);
        yield return R(k.DomeLts, "Bright", IniAirbusKeys.DomeLtsBright); yield return R(k.DomeLts, "Dim", IniAirbusKeys.DomeLtsDim);
        yield return R(k.AnnLights, "Bright", 1); yield return R(k.AnnLights, "Dim", 2);
        yield return R(k.StbyCompassLight, "On", 1); yield return R(k.StbyCompassLight, "Off", 0);
        foreach (var w in k.Wipers) yield return R(w, "Off", 0);
        foreach (var a in k.EngAntiIce.Append(k.WingAntiIce)) { yield return R(a, "On", 1); yield return R(a, "Off", 0); }
        // the engine masters and mode selector (2026-10-28, NOT verified in the sim)
        foreach (var m in k.EngineMasters) { yield return R(m, "On", 1); yield return R(m, "Off", 0); }
        yield return R(k.EngineModeSelector, "Norm", IniAirbusKeys.ModeNorm);
        yield return R(k.EngineModeSelector, "Ign Start", IniAirbusKeys.ModeIgnStart);
        foreach (var x in new[] { k.CaptFd, k.FoFd, k.CaptLs, k.FoLs }) { yield return R(x, "On", 1); yield return R(x, "Off", 0); }
        yield return R(k.XpdrMode, "Standby", 0); yield return R(k.XpdrMode, "Auto", 1);
        yield return R(k.TcasMode, "Standby", 0); yield return R(k.TcasMode, "TA/RA", 2);
        yield return R(k.TcasTraffic, "All", 1);
        yield return R(k.AltReporting, "On", 1);
        yield return R(k.CvrGndCtl, "On", 1);
        yield return R(k.WxSystem, "1", 0); yield return R(k.WxSystem, "Off", 1);
        yield return R(k.Pws, "Auto", IniAirbusKeys.PwsAuto); yield return R(k.Pws, "Off", IniAirbusKeys.PwsOff);   // measured 2026-11-22: 1 shows PRED W/S OFF

        static object[] R(string key, string label, int value) => new object[] { key, label, value };
    }

    [Theory]
    [MemberData(nameof(Positions))]
    public void Every_value_the_first_officer_uses_is_the_maps_measured_position(string key, string label, int value)
        => Assert.Equal((double)value, new IniA330Definition().FoPositionValue(key, label));

    [Fact]
    public void Taxi_sets_predictive_windshear_to_auto_0()
    {
        var step = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "TAXI").Steps.Single(x => x.Id == "TX_PWS");
        Assert.Equal(Keys.Pws, step.EventName);
        Assert.Equal(0, step.TargetValue);
        var s = new S(Keys);
        s.SetSimConnect(SeededSimConnectCache.With((Keys.WxSystem, 0), (Keys.Pws, 0)));
        Assert.True(step.SkipCondition!(s));
        Assert.True(s.GetValue(S.WxrOnAuto) > 0.5);
        var off = new S(Keys);
        off.SetSimConnect(SeededSimConnectCache.With((Keys.WxSystem, 0), (Keys.Pws, 1)));
        Assert.False(step.SkipCondition!(off));
        Assert.False(off.GetValue(S.WxrOnAuto) > 0.5);
    }

    [Fact]
    public void After_landing_sets_predictive_windshear_off_1()
    {
        var step = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "AFTER_LANDING").Steps.Single(x => x.Id == "AL_PWS_OFF");
        Assert.Equal(Keys.Pws, step.EventName);
        Assert.Equal(1, step.TargetValue);
        var s = new S(Keys);
        s.SetSimConnect(SeededSimConnectCache.With((Keys.WxSystem, 1), (Keys.Pws, 1)));
        Assert.True(step.SkipCondition!(s));
        Assert.True(s.GetValue(S.WxrPwsOff) > 0.5);
        var auto = new S(Keys);
        auto.SetSimConnect(SeededSimConnectCache.With((Keys.WxSystem, 1), (Keys.Pws, 0)));
        Assert.False(step.SkipCondition!(auto));
        Assert.False(auto.GetValue(S.WxrPwsOff) > 0.5);
    }

    [Fact]
    public void The_apu_and_external_power_lamps_are_the_available_lights()
    {
        var vars = new IniA330Definition().GetVariables();
        Assert.Equal("INI_APU_AVAILABLE", vars[Keys.ApuAvailLamp].Name);
        Assert.Equal("INI_GPU_AVAIL", vars[Keys.ExtPowerAvailLamp].Name);
        Assert.Equal("INI_ECAM_ACTIVE_PAGE", vars[Keys.EcamPageRead].Name);
        Assert.Equal("ENGINE_1_AVAIL", vars[IniAirbusKeys.Eng1Avail].Name);
        Assert.Equal("ENGINE_2_AVAIL", vars[IniAirbusKeys.Eng2Avail].Name);
        Assert.Equal("INI_APU_FLAP_PERCENT", vars[IniAirbusKeys.ApuFlap].Name);
        // the FO's own reads are OnRequest (polled by the window), never on the continuous batch
        foreach (var k in new[] { IniAirbusKeys.Eng1Avail, IniAirbusKeys.Eng2Avail, IniAirbusKeys.ApuFlap, IniAirbusKeys.GearLeft, IniAirbusKeys.GearRight })
        {
            Assert.Equal(UpdateFrequency.OnRequest, vars[k].UpdateFrequency);
            Assert.False(vars[k].IsAnnounced);
        }
    }

    // ---------------------------------------------------------------- structure and links

    [Fact]
    public void Read_back_groups_are_action_free()
    {
        foreach (var g in IniAirbusChecklistDefinitions.Build(Keys).Where(g => g.Id.EndsWith("_CL")))
            foreach (var i in g.Items)
                Assert.True(i.CheckAction == null, $"{g.Id}.{i.Id} has an action (FO-3)");
    }

    [Fact]
    public void Item_and_step_ids_are_unique_and_every_link_resolves_inside_the_flows_completion_groups()
    {
        var groups = IniAirbusChecklistDefinitions.Build(Keys);
        var itemIds = groups.SelectMany(g => g.Items).Select(i => i.Id).ToList();
        Assert.Equal(itemIds.Count, itemIds.Distinct().Count());
        foreach (var g in groups) Assert.All(g.Items, i => Assert.Equal(g.Id, i.GroupId));

        bool Exists(string id) => groups.Any(g => g.Id == id);
        foreach (var f in IniAirbusFlowDefinitions.Build(Keys))
        {
            Assert.Equal(f.Steps.Count, f.Steps.Select(s => s.Id).Distinct().Count());
            var completion = f.CompletionGroupIds(Exists).ToHashSet();
            var linkable = groups.Where(g => completion.Contains(g.Id)).SelectMany(g => g.Items).Select(i => i.Id).ToHashSet();
            foreach (var s in f.Steps)
                foreach (var link in s.LinkedChecklistItemIds)
                    Assert.True(linkable.Contains(link), $"{f.Id}.{s.Id} links {link}, outside its completion groups");
        }
    }

    [Fact]
    public void Every_auto_detected_action_line_in_a_flow_latched_group_has_a_delivering_step()
    {
        // FO-7: a finished flow latches its group, so a readable line nothing delivers would be ticked over a
        // switch that never moved. Read-back (*_CL) lines that a later state confirms are excluded.
        var groups = IniAirbusChecklistDefinitions.Build(Keys);
        var flows = IniAirbusFlowDefinitions.Build(Keys);
        var linked = flows.SelectMany(f => f.Steps).SelectMany(s => s.LinkedChecklistItemIds).ToHashSet();
        foreach (var f in flows)
            foreach (var gid in f.CompletionGroupIds(id => groups.Any(g => g.Id == id)).Where(id => !id.EndsWith("_CL")))
                foreach (var i in groups.Single(g => g.Id == gid).Items.Where(i => i.IsAutoDetectable || i.CheckAction != null))
                    Assert.True(linked.Contains(i.Id), $"{gid}.{i.Id} has no flow step behind it");
    }

    [Fact]
    public void Every_group_is_departure_or_arrival_and_related_flows_resolve()
    {
        var flows = IniAirbusFlowDefinitions.Build(Keys);
        foreach (var g in IniAirbusChecklistDefinitions.Build(Keys))
        {
            Assert.True(FoDepartureGroups.Departure.Contains(g.Id) ^ FoDepartureGroups.Arrival.Contains(g.Id), g.Id);
            if (!g.Id.EndsWith("_CL")) Assert.NotNull(RelatedFlow.For(flows, g.Id));
        }
    }

    [Fact]
    public void Gear_checks_are_read_only_and_last()
    {
        var flows = IniAirbusFlowDefinitions.Build(Keys);
        var up = flows.Single(f => f.Id == "AFTER_TAKEOFF").Steps;
        Assert.Equal("AT_GEAR_UP_CHECK", up[^1].Id);
        Assert.Equal(FlowStepActionType.WaitForCondition, up[^1].ActionType);
        var down = flows.Single(f => f.Id == "LANDING").Steps;
        Assert.Equal("LD_GEAR_DOWN_CHECK", down[^1].Id);
        Assert.Equal(FlowStepActionType.WaitForCondition, down[^1].ActionType);
    }

    [Fact]
    public void The_landing_autobrake_is_never_automated()
    {
        // FO-14: only the Taxi flow's MAX (RTO) writes the autobrake
        foreach (var f in IniAirbusFlowDefinitions.Build(Keys))
            foreach (var s in f.Steps.Where(s => s.EventName == IniAirbusKeys.Autobrake))
                Assert.Equal(("TAXI", IniAirbusKeys.AutobrakeMax), (f.Id, s.TargetValue ?? -1));
    }

    // ---------------------------------------------------------------- safety guards (FO-25)

    private static void AssertGuard(FlowStep<S> g, string field)
    {
        Assert.Equal(FlowStepActionType.WaitForCondition, g.ActionType);
        Assert.Equal(field, g.ConditionFieldName);
        Assert.Equal(FlowStepFailurePolicy.Stop, g.FailurePolicy);
        Assert.False(g.Condition!(double.NaN));
        Assert.False(g.Condition!(0));
        Assert.Null(g.SkipCondition);
    }

    [Fact]
    public void Cold_and_dark_power_up_stops_unless_the_engines_read_stopped()
    {
        var steps = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "ELECTRICAL_POWER_UP").Steps;
        AssertGuard(steps[0], S.EnginesOff);
    }

    [Fact]
    public void Shutdown_cuts_fuel_only_on_the_ground_and_after_both_engines_read_stopped()
    {
        var steps = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "SHUTDOWN").Steps;
        AssertGuard(steps[0], "SIM_ON_GROUND");
        int stopped = steps.FindIndex(s => s.Id == "SD_ENGINES_OFF");
        int power = steps.FindIndex(s => s.Id == "SD_POWER_SOURCE");
        int park = steps.FindIndex(s => s.Id == "SD_PARKBRAKE");
        int wingPumps = steps.FindIndex(s => s.Id == "SD_FUELPUMPS_OFF_WING");
        int pumps = steps.FindIndex(s => s.Id == "SD_FUELPUMPS_OFF");
        int beacon = steps.FindIndex(s => s.Id == "SD_BEACON_OFF");
        for (int n = 1; n <= 2; n++)
        {
            // the First Officer cuts each master: after the brake check and the power source, before the
            // stopped wait, and only when the parking brake check completed
            int master = steps.FindIndex(s => s.Id == $"SD_ENG{n}_OFF");
            Assert.True(park < master && power < master && master < stopped, $"engine {n}");
            Assert.Equal(FlowStepActionType.SetSwitch, steps[master].ActionType);
            Assert.Equal((Keys.Master(n), 0), (steps[master].EventName, steps[master].TargetValue ?? -1));
            Assert.Equal("SD_PARKBRAKE", steps[master].RequiresStepId);
        }
        Assert.DoesNotContain(steps, s => s.Id == "SD_ENGINES_CAPT");
        // the wait just before the beacon, which stays on until the engines read stopped (the one place the A330 keeps
        // against the A32NX's order, IniAirbusA320ParityTests), and before both fuel pump steps (FO-25)
        Assert.Equal(stopped + 1, beacon);
        Assert.True(stopped < wingPumps && stopped < pumps);
        Assert.Equal(FlowStepFailurePolicy.Stop, steps[stopped].FailurePolicy);
        Assert.Equal(FlowStepFailurePolicy.Stop, steps[power].FailurePolicy);
        Assert.False(steps[stopped].Condition!(double.NaN));
    }

    [Fact]
    public void Securing_cuts_the_batteries_only_on_the_ground_with_the_engines_stopped()
    {
        var steps = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "SECURE").Steps;
        AssertGuard(steps[0], "SIM_ON_GROUND");
        AssertGuard(steps[1], S.EnginesOff);
        int flap = steps.FindIndex(s => s.Id == "SC_APU_WAIT");
        int ext = steps.FindIndex(s => s.Id == "SC_EXTPWR_OFF");
        int bats = steps.FindIndex(s => s.Id == "SC_BATS");
        Assert.True(flap < ext && ext < bats);   // FOA-10 order
    }

    [Fact]
    public void External_power_goes_off_before_start_only_after_the_APU_is_confirmed()
    {
        var steps = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "BEFORE_START").Steps;
        int avail = steps.FindIndex(s => s.Id == "BS_APU_AVAIL"), ext = steps.FindIndex(s => s.Id == "BS_EXTPWR_OFF");
        Assert.True(avail < ext);
        Assert.Equal(FlowStepFailurePolicy.Stop, steps[avail].FailurePolicy);
    }

    [Fact]
    public void Engine_start_is_the_first_officers_one_engine_at_a_time_and_stops_on_a_failure()
    {
        var steps = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "ENGINE_START").Steps;
        Assert.Equal(new[] { 1, 2 }, Keys.StartOrder);
        var expected = new List<string> { "ES_ON_GROUND", "ES_COVERS", "ES_ECAMENG", "ES_MODE" };
        foreach (int n in Keys.StartOrder) { expected.Add($"ES_ENG{n}"); expected.Add($"ES_ENG{n}_WAIT"); }
        // it ends with the engines running, as the A32NX's: After Start sets the selector back to NORM (below)
        Assert.Equal(expected, steps.Select(s => s.Id));
        AssertGuard(steps[0], "SIM_ON_GROUND");

        // the selector: IGN START, read back (by the executor, in the start window: IniAirbusReadBackTests'
        // The_start_flow_waits_the_measured_settle_time), a failure STOPS the flow
        var exec = new IniAirbusActionExecutor(Keys);
        var mode = steps.Single(s => s.Id == "ES_MODE");
        Assert.Equal((Keys.EngineModeSelector, IniAirbusKeys.ModeIgnStart), (mode.EventName, mode.TargetValue ?? -1));
        Assert.Equal(FlowStepFailurePolicy.Stop, mode.FailurePolicy);
        Assert.Null(mode.VerifyFieldName);
        Assert.Equal(IniAirbusActionExecutor.StartReadBackMs, exec.ReadBackWindowMs(mode.EventName!));

        foreach (int n in Keys.StartOrder)
        {
            // each master ON: read back, Stop, only after the selector, never pressed over a running engine
            var master = steps.Single(s => s.Id == $"ES_ENG{n}");
            Assert.Equal((Keys.Master(n), 1), (master.EventName, master.TargetValue ?? -1));
            Assert.Equal(FlowStepFailurePolicy.Stop, master.FailurePolicy);
            Assert.Equal("ES_MODE", master.RequiresStepId);
            Assert.Null(master.VerifyFieldName);
            Assert.Equal(IniAirbusActionExecutor.StartReadBackMs, exec.ReadBackWindowMs(master.EventName!));
            var running = new S(Keys);
            running.SetSimConnect(SeededSimConnectCache.With((Keys.EngineAvail[n - 1], 1.0), (Keys.Master(n), 0.0)));
            Assert.True(master.SkipCondition!(running), $"engine {n} running: never pressed");
            var stopped = new S(Keys);
            stopped.SetSimConnect(SeededSimConnectCache.With((Keys.EngineAvail[n - 1], 0.0), (Keys.Master(n), 0.0)));
            Assert.False(master.SkipCondition!(stopped), $"engine {n} stopped: pressed");

            // ...then that engine waited until it reads STARTED, Stop on a timeout
            var wait = steps.Single(s => s.Id == $"ES_ENG{n}_WAIT");
            Assert.Equal(S.StartedField(n), wait.ConditionFieldName);
            Assert.Equal(FlowStepFailurePolicy.Stop, wait.FailurePolicy);
            Assert.Equal(180, wait.TimeoutSeconds);
            Assert.False(wait.Condition!(double.NaN));
            // its words are the A32NX's, with the A330's warning (IniAirbusA320ParityTests)
        }

        // the selector back to NORM is After Start's first write, as the A32NX's AS_MODE_NORM (the owner's ruling of
        // 2026-12-03), behind that flow's ground guard; read back in the start window (IniAirbusReadBackTests)
        var afterStart = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "AFTER_START").Steps;
        Assert.Equal(new[] { "AS_ON_GROUND", "AS_MODE_NORM" }, afterStart.Take(2).Select(s => s.Id));
        var norm = afterStart[1];
        Assert.Equal((Keys.EngineModeSelector, IniAirbusKeys.ModeNorm), (norm.EventName, norm.TargetValue ?? -1));
        Assert.Equal(new[] { "AS_MODE_NORM" }, norm.LinkedChecklistItemIds);
    }

    [Fact]
    public void Checklist_ticks_never_cut_fuel_or_batteries_unguarded()
    {
        var groups = IniAirbusChecklistDefinitions.Build(Keys);
        var pumps = groups.Single(g => g.Id == "SHUTDOWN").Items.Single(i => i.Id == "SD_FUELPUMPS_OFF");
        var bats = groups.Single(g => g.Id == "SECURE").Items.Single(i => i.Id == "SC_BATS");
        var ext = groups.Single(g => g.Id == "BEFORE_START").Items.Single(i => i.Id == "BS_EXTPWR_OFF");
        var unread = new S(Keys);   // nothing read: every guard must hold
        Assert.True(pumps.LeaveAloneWhen!(unread));
        Assert.True(bats.LeaveAloneWhen!(unread));
        Assert.True(ext.LeaveAloneWhen!(unread));
    }

    [Theory]
    [InlineData(1, false, 0.0, 0.0, true)]               // brake set, on the ground, no APU or external power: holds
    [InlineData(2, false, 0.0, 0.0, true)]
    [InlineData(1, true, double.NaN, double.NaN, true)]   // the power state unread: holds
    [InlineData(2, true, double.NaN, double.NaN, true)]
    [InlineData(1, true, 1.0, 0.0, false)]                // APU available: cuts the master
    [InlineData(2, true, 0.0, 1.0, false)]                // external power on: cuts the master
    public void The_engine_master_tick_holds_unless_the_APU_or_external_power_is_on_the_buses(
        int engine, bool powerRead, double apuAvail, double extPowerOn, bool expectedHeld)
    {
        var item = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "SHUTDOWN")
            .Items.Single(i => i.Id == $"SD_ENG{engine}_OFF");
        var readings = new List<(string, double)> { ("SIM_ON_GROUND", 1.0), (IniAirbusKeys.ParkingBrake, 1.0) };
        if (powerRead)
        {
            readings.Add((Keys.ApuAvailLamp, apuAvail));
            foreach (var e in Keys.ExtPower) readings.Add((e, extPowerOn));
        }
        var s = new S(Keys);
        s.SetSimConnect(SeededSimConnectCache.With(readings.ToArray()));
        Assert.Equal(expectedHeld, item.LeaveAloneWhen!(s));
        if (expectedHeld) Assert.Contains("power", item.LeaveAloneText!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Toggling_autobrake_max_is_never_pressed_over_an_unread_level()
    {
        var step = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "TAXI").Steps.Single(s => s.Id == "TX_AUTOBRAKE");
        Assert.True(step.LeaveAloneWhen!(new S(Keys)));
        Assert.True(IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "TAXI")
            .Items.Single(i => i.Id == "TX_AUTOBRAKE").LeaveAloneWhen!(new S(Keys)));
    }
}

/// <summary>The evaluator's pure readings and the executor's refusal rule.</summary>
public class IniAirbusFoEvaluatorTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    [Theory]
    [InlineData(1.0, double.NaN, 1.0)]        // the aircraft's own AVAIL wins
    [InlineData(1.0, 20.0, 1.0)]
    [InlineData(0.0, 70.0, 0.0)]               // AVAIL read 0: not available, whatever N2 says
    [InlineData(double.NaN, 48.5, 1.0)]        // AVAIL unread: N2 at the panel state's idle
    [InlineData(double.NaN, 40.0, 0.0)]
    [InlineData(double.NaN, double.NaN, double.NaN)]
    public void Running_reads_the_engine_avail_then_n2(double avail, double n2, double expected)
        => Assert.Equal(expected, S.RunningFrom(avail, n2));

    [Theory]
    [InlineData(0.0, 0.0, 0.0, 0.0, 1.0)]
    [InlineData(0.0, 0.0, double.NaN, double.NaN, 1.0)]
    [InlineData(0.0, 30.0, 0.0, 0.0, 0.0)]
    [InlineData(0.0, 0.0, 0.0, 1.0, 0.0)]      // an AVAIL lit is never "stopped"
    [InlineData(0.0, double.NaN, 0.0, 0.0, double.NaN)]
    public void Engines_off_needs_both_n2_read_low(double n2a, double n2b, double av1, double av2, double expected)
        => Assert.Equal(expected, S.EnginesOffFrom(n2a, n2b, av1, av2));

    [Theory]
    [InlineData(0.0, 0.0, 0.0, 0.0, true, 1.0)]
    [InlineData(0.0, 0.0, 50.0, 0.0, true, 0.0)]
    [InlineData(1.0, 100.0, 100.0, 100.0, false, 1.0)]
    [InlineData(1.0, 100.0, 90.0, 100.0, false, 0.0)]
    [InlineData(0.0, 100.0, 100.0, 100.0, false, 0.0)]  // lever up: never "down"
    [InlineData(1.0, double.NaN, 100.0, 100.0, false, double.NaN)]
    public void Gear_needs_the_lever_and_every_leg(double lever, double nose, double left, double right, bool up, double expected)
    {
        Func<string, double> read = f => f == IniAirbusKeys.GearLever ? lever : f == IniAirbusKeys.GearNose ? nose
            : f == IniAirbusKeys.GearLeft ? left : f == IniAirbusKeys.GearRight ? right : double.NaN;
        Assert.Equal(expected, up ? IniAirbusGearConfirmation.UpValue(read) : IniAirbusGearConfirmation.DownValue(read));
    }

    [Fact]
    public void Unread_state_never_reads_true()
    {
        var s = new S(IniAirbusKeys.A330);
        foreach (var f in new[] { S.EnginesOff, S.Eng1Running, S.FuelPumpsOn, S.FuelPumpsOff, S.BatteriesOff, S.ApuOrExtPower,
                     S.GearUp, S.GearDown, S.TaxiMemoOk, S.LdgMemoOk, S.IrsNav, S.IrsOff, S.ExtPowerOff })
            Assert.True(double.IsNaN(s.GetValue(f)), f);
    }

    [Fact]
    public void Fuel_pumps_read_on_only_with_every_pump_on()
    {
        // the centre pumps read their own input event, which cannot show the pumps (EchoReads): unread whatever it holds,
        // so ALL ON and ALL OFF are never 1, and 0 as soon as a wing pump reads the other way
        var k = IniAirbusKeys.A330;
        var s = new S(k);
        s.SetSimConnect(SeededSimConnectCache.With(k.FuelPumps.Select(p => (p.Key, (double)p.On)).ToArray()));
        Assert.True(double.IsNaN(s.GetValue(S.FuelPumpsOn)));
        s.SetSimConnect(SeededSimConnectCache.With(k.FuelPumps.Select((p, i) => (p.Key, (double)(i == 3 ? p.Off : p.On))).ToArray()));
        Assert.Equal(0, s.GetValue(S.FuelPumpsOn));
        Assert.Equal(0, s.GetValue(S.FuelPumpsOff));
        s.SetSimConnect(SeededSimConnectCache.With(k.FuelPumps.Select(p => (p.Key, (double)p.Off)).ToArray()));
        Assert.True(double.IsNaN(s.GetValue(S.FuelPumpsOff)));
    }

    // ---------------------------------------------------------------- controls not every aircraft has

    [Fact]
    public void The_controls_not_every_aircraft_has_are_the_two_centre_pumps()
    {
        // measured 2026-12-03: the A330-300 (RR) listed no input event for either centre tank pump; the A330-200 lists both
        Assert.Equal(new[] { "A330_FUEL_CTR_L", "A330_FUEL_CTR_R" }, Keys.VariantControls);
        Assert.All(Keys.VariantControls, k => Assert.Contains(k, Keys.FuelPumps.Select(p => p.Key)));
        // each is written through an input event of its own, which is what the aircraft's list is asked for
        var def = new IniA330Definition();
        Assert.All(Keys.VariantControls, k => Assert.False(string.IsNullOrEmpty(def.FoWriteRoute(k)!.Value.InputEvent), k));
    }

    [Fact]
    public void Only_a_declared_control_the_aircraft_lacks_is_left_out()
    {
        Assert.True(Keys.LeftOut("A330_FUEL_CTR_L", _ => false));
        Assert.True(Keys.LeftOut("A330_FUEL_CTR_R", _ => false));
        Assert.False(Keys.LeftOut("A330_FUEL_CTR_L", _ => true));   // the aircraft has it
        // no other control the First Officer writes is ever left out, whatever the aircraft lists
        Assert.All(Keys.WriteKeys().Except(Keys.VariantControls), k => Assert.False(Keys.LeftOut(k, _ => false), k));
    }

    [Fact]
    public void Fuel_pumps_read_from_the_wing_pumps_alone_where_the_centre_pumps_are_not_fitted()
    {
        var k = Keys;
        var wing = k.FuelPumps.Where(p => !k.VariantControls.Contains(p.Key)).ToArray();
        Assert.Equal(6, wing.Length);
        S Without(params (string Key, double Value)[] values)
        {
            var s = new S(k) { Fitted = key => !k.VariantControls.Contains(key) };
            s.SetSimConnect(SeededSimConnectCache.With(values));
            return s;
        }

        var on = Without(wing.Select(p => (p.Key, (double)p.On)).ToArray());
        Assert.Equal(1, on.GetValue(S.FuelPumpsOn));
        Assert.Equal(0, on.GetValue(S.FuelPumpsOff));

        var off = Without(wing.Select(p => (p.Key, (double)p.Off)).ToArray());
        Assert.Equal(1, off.GetValue(S.FuelPumpsOff));
        Assert.Equal(0, off.GetValue(S.FuelPumpsOn));

        // one wing pump the other way: not done
        var oneOff = Without(wing.Select((p, i) => (p.Key, (double)(i == 3 ? p.Off : p.On))).ToArray());
        Assert.Equal(0, oneOff.GetValue(S.FuelPumpsOn));
        // one wing pump unread: unread
        var oneUnread = Without(wing.Skip(1).Select(p => (p.Key, (double)p.On)).ToArray());
        Assert.True(double.IsNaN(oneUnread.GetValue(S.FuelPumpsOn)));
        // whatever the centre pumps' own keys hold, they are not read
        var echo = Without(wing.Select(p => (p.Key, (double)p.On)).Append(("A330_FUEL_CTR_L", 1.0)).Append(("A330_FUEL_CTR_R", 1.0)).ToArray());
        Assert.Equal(1, echo.GetValue(S.FuelPumpsOn));
    }

    [Fact]
    public void The_profile_tells_the_evaluator_which_controls_the_loaded_aircraft_has()
    {
        var k = Keys;
        var def = new IniA330Definition();
        var profile = new IniAirbusFoProfile(def, new GatedSpeechCapture());
        var wingOn = k.FuelPumps.Where(p => !k.VariantControls.Contains(p.Key)).Select(p => (p.Key, (double)p.On)).ToArray();
        string[] everyPump = k.FuelPumps.Select(p => def.FoWriteRoute(p.Key)!.Value.InputEvent!).ToArray();
        string[] centre = k.VariantControls.Select(key => def.FoWriteRoute(key)!.Value.InputEvent!).ToArray();
        S Bound(SimConnectManager sim)
        {
            var s = profile.CreateEvaluator();
            profile.BindDataManager(s, sim);
            return s;
        }

        // a complete list with no centre pump event: the pumps are not fitted, and the wing pumps decide the state
        var without = Bound(SeededSimConnectCache.ListInputEvents(SeededSimConnectCache.ConnectedWith(wingOn), everyPump.Except(centre)));
        Assert.All(k.VariantControls, key => Assert.True(without.NotFitted(key), key));
        Assert.False(without.NotFitted(k.FuelPumps[0].Key));   // a wing pump is never left out
        Assert.Equal(1, without.GetValue(S.FuelPumpsOn));

        // a complete list with both: as before, never 1 (the centre pumps' read cannot show them)
        var with = Bound(SeededSimConnectCache.ListInputEvents(SeededSimConnectCache.ConnectedWith(wingOn), everyPump));
        Assert.All(k.VariantControls, key => Assert.False(with.NotFitted(key), key));
        Assert.True(double.IsNaN(with.GetValue(S.FuelPumpsOn)));

        // the list not known (never enumerated; an enumeration in progress; not connected): as before
        var never = Bound(SeededSimConnectCache.ConnectedWith(wingOn));
        Assert.True(double.IsNaN(never.GetValue(S.FuelPumpsOn)));
        var arriving = SeededSimConnectCache.ListInputEvents(SeededSimConnectCache.ConnectedWith(wingOn), everyPump.Except(centre));
        SeededSimConnectCache.InputEventListRequested(arriving);
        Assert.True(double.IsNaN(Bound(arriving).GetValue(S.FuelPumpsOn)));
        var dropped = SeededSimConnectCache.ListInputEvents(SeededSimConnectCache.ConnectedWith(wingOn), everyPump.Except(centre));
        SeededSimConnectCache.SetConnected(dropped, false);
        Assert.True(double.IsNaN(Bound(dropped).GetValue(S.FuelPumpsOn)));

        // an evaluator nothing was bound to reads every control as fitted
        Assert.All(k.VariantControls, key => Assert.False(new S(k).NotFitted(key)));
    }

    [Fact]
    public void Baro_reads_standard_from_the_cockpit_mode()
    {
        var s = new S(IniAirbusKeys.A330);
        s.SetSimConnect(SeededSimConnectCache.With((IniAirbusKeys.BaroMode, 3), (IniAirbusKeys.BaroMb, 1013)));
        Assert.Equal("standard", s.BaroText());
        s.SetSimConnect(SeededSimConnectCache.With((IniAirbusKeys.BaroMode, 0), (IniAirbusKeys.BaroMb, 1009), ("A330_CPT_BARO_UNIT", 1)));
        Assert.Equal("QNH 1009", s.BaroText());
        s.SetSimConnect(SeededSimConnectCache.With((IniAirbusKeys.BaroMode, 0), (IniAirbusKeys.BaroMb, 1013.2), ("A330_CPT_BARO_UNIT", 0)));
        Assert.Equal("QNH 29.92", s.BaroText());
    }

    [Theory]
    [InlineData(false, true, false, true, false, "not a registered control")]
    [InlineData(true, false, false, true, false, "not a control the First Officer may write")]
    [InlineData(true, true, true, false, false, "the MobiFlight calculator path is not available")]
    [InlineData(true, true, false, true, false, null)]
    [InlineData(true, true, false, true, true, "a toggling key whose state is not read yet")]
    public void A_write_that_cannot_land_is_refused(bool registered, bool routed, bool calc, bool calcCanLand, bool toggle,
        string? expected)
    {
        (bool, string?, bool, int)? route = routed ? (calc || toggle, null, toggle, 0) : null;
        Assert.Equal(expected, IniAirbusActionExecutor.Refusal("K", registered, route, calcCanLand, _ => true, null));
    }

    [Fact]
    public void An_input_event_this_aircraft_lacks_is_refused()
    {
        Assert.NotNull(IniAirbusActionExecutor.Refusal("K", true, (false, "AIRLINER_PACK1", false, 0), true, _ => false, 1));
        Assert.Null(IniAirbusActionExecutor.Refusal("K", true, (false, "AIRLINER_PACK1", false, 0), false, _ => true, 1));
    }

    [Fact]
    public void The_config_test_is_a_held_momentary_key()
    {
        var def = new IniA330Definition();
        Assert.Equal(3000, def.FoWriteRoute("A330_TO_CONFIG")!.Value.HoldMs);
        Assert.True(def.FoWriteRoute("A330_PACK1")!.Value is { Calc: false, InputEvent: "AIRLINER_PACK1" });
        Assert.True(def.FoWriteRoute("A330_AUTOBRAKE")!.Value is { Calc: false, InputEvent: "AIRLINER_AUTOBRK_HI" });
        Assert.Null(def.FoWriteRoute("A330_ECAM_PAGE"));   // a status row
        // the definition's own stock-event control: the panel's calculator FLAPS_SET, measured 2026-11-30 (plan 06 Task 4),
        // which After Landing writes and the flap schedule would once both its gates are true (IniAirbusAutoManagerTests)
        Assert.True(def.FoWriteRoute("A330_FLAPS") is { Calc: true, Toggle: false, HoldMs: 0 });
    }
}

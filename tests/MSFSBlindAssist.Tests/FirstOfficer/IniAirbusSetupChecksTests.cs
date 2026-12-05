using System;
using System.Collections.Generic;
using System.Linq;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.FirstOfficer.Models;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// The cockpit setup checks Preflight gained (the owner's ruling of 2026-12-03, plan 06's record): FADEC ground power,
/// landing elevation, trim tank mode and feed, anti-skid and the switching panel. Each says nothing beyond "Already set"
/// when the switch is right; the two guarded switches (FADEC ground power, trim tank feed) are never written, a Captain
/// reminder when they are wrong. Pure logic: the steps are read as written.
/// </summary>
public class IniAirbusSetupChecksTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    private static List<FlowStep<S>> Preflight() =>
        IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "PREFLIGHT").Steps;

    private static FlowStep<S> Step(string id) => Preflight().Single(s => s.Id == id);

    private static S Reading(params (string Key, double Value)[] values)
    {
        var s = new S(Keys);
        s.SetSimConnect(SeededSimConnectCache.With(values));
        return s;
    }

    private static (string Key, int Value)[] Writes(FlowStep<S> step) =>
        step.ActionType == FlowStepActionType.SetSwitchMultiple
            ? step.MultiActions.Select(a => (a.EventName, a.TargetValue ?? 1)).ToArray()
            : new[] { (step.EventName!, step.TargetValue ?? 1) };

    // ---------------------------------------------------------------- the written checks

    /// <summary>Each written check: its id, the step it follows, its words, its writes (read domain), and the readings at
    /// which it is already set.</summary>
    public static TheoryData<string, string, string> WrittenSteps => new()
    {
        { "PF_LDG_ELEV", "PF_PRESSMODE", "Landing elevation: AUTO" },
        { "PF_TRIM_TANK_MODE", "PF_FADEC_GND_PWR", "Trim tank mode: AUTO" },
        { "PF_ANTISKID", "PF_TRIM_TANK_FEED", "Anti-skid and nose wheel steering: ON" },
        { "PF_SWITCHING_PANEL", "PF_ANTISKID", "Switching panel: NORM" },
    };

    [Theory]
    [MemberData(nameof(WrittenSteps))]
    public void A_written_check_sits_after_its_anchor_says_its_words_and_has_no_checklist_line(string id, string after, string words)
    {
        var ids = Preflight().Select(s => s.Id).ToList();
        Assert.Equal(ids.IndexOf(after) + 1, ids.IndexOf(id));
        var step = Step(id);
        Assert.Equal(words, step.Label);
        Assert.Empty(step.LinkedChecklistItemIds);
        Assert.Null(step.LeaveAloneWhen);
        Assert.Null(step.NotFittedWhen);   // none of these controls is a variant control: a missing one is refused aloud
        foreach (var (key, _) in Writes(step))
        {
            Assert.Contains(key, Keys.WriteKeys());
            Assert.DoesNotContain(key, Keys.VariantControls);
        }
        Assert.False(step.SkipCondition!(new S(Keys)), "an unread control is not already set");
    }

    [Fact]
    public void Landing_elevation_is_set_to_auto_by_a_continuous_write_when_it_reads_anything_else()
    {
        var step = Step("PF_LDG_ELEV");
        Assert.Equal(FlowStepActionType.SetSwitch, step.ActionType);
        Assert.Equal(new[] { ("A330_LDG_ELEV", 0) }, Writes(step));
        Assert.True(step.SkipCondition!(Reading(("A330_LDG_ELEV", 0))));
        Assert.False(step.SkipCondition!(Reading(("A330_LDG_ELEV", 35))));
        Assert.False(step.SkipCondition!(Reading(("A330_LDG_ELEV", 100))));
        // the First Officer's write path takes a continuous row: the definition routes it by its input event, and the
        // map's row is a continuous set
        var route = new IniA330Definition().FoWriteRoute("A330_LDG_ELEV");
        Assert.NotNull(route);
        Assert.Equal("AIRLINER_LDG_ELEV", route!.Value.InputEvent);
        Assert.False(route.Value.Toggle);
    }

    [Fact]
    public void Trim_tank_mode_is_pressed_once_when_it_reads_forward()
    {
        var step = Step("PF_TRIM_TANK_MODE");
        Assert.Equal(new[] { ("A330_FUEL_TRIM_MODE", 0) }, Writes(step));
        Assert.True(step.SkipCondition!(Reading(("A330_FUEL_TRIM_MODE", 0))));
        Assert.False(step.SkipCondition!(Reading(("A330_FUEL_TRIM_MODE", 1))));
        Assert.True(new IniA330Definition().FoWriteRoute("A330_FUEL_TRIM_MODE")!.Value.Toggle);
    }

    [Fact]
    public void Anti_skid_is_switched_on_when_it_reads_off()
    {
        var step = Step("PF_ANTISKID");
        Assert.Equal(new[] { ("A330_ANTISKID", 1) }, Writes(step));
        Assert.True(step.SkipCondition!(Reading(("A330_ANTISKID", 1))));
        Assert.False(step.SkipCondition!(Reading(("A330_ANTISKID", 0))));
    }

    /// <summary>The switching panel's eight selectors and the position that is Norm on each (the map's own labels: the two
    /// EFIS DMC selectors really do put Norm at different values).</summary>
    private static readonly (string Key, int Value, string Label)[] SwitchingPanel =
    {
        ("A330_ATT_HDG", 1, "Norm"), ("A330_AIR_DATA", 1, "Norm"), ("A330_AUDIO_SW", 1, "Norm"), ("A330_FM_SW", 1, "Norm"),
        ("A330_ECAM_ND_XFR", 1, "Norm"), ("A330_EFIS_DMC", 0, "Norm"), ("A330_FO_EFIS_DMC", 2, "Norm"), ("A330_ECAM_DMC", 1, "Auto"),
    };

    [Fact]
    public void The_switching_panel_is_one_group_step_writing_each_selector_to_its_own_norm()
    {
        var step = Step("PF_SWITCHING_PANEL");
        Assert.Equal(FlowStepActionType.SetSwitchMultiple, step.ActionType);
        Assert.Equal(SwitchingPanel.Select(p => (p.Key, p.Value)).ToArray(), Writes(step));
        foreach (var (key, value, label) in SwitchingPanel)
            Assert.Equal(value, new IniA330Definition().FoPositionValue(key, label));
    }

    [Fact]
    public void The_switching_panel_is_already_set_only_when_every_selector_reads_norm()
    {
        var step = Step("PF_SWITCHING_PANEL");
        var allNorm = SwitchingPanel.Select(p => (p.Key, (double)p.Value)).ToArray();
        Assert.True(step.SkipCondition!(Reading(allNorm)));
        for (int i = 0; i < allNorm.Length; i++)
        {
            var one = allNorm.ToArray();
            one[i] = (one[i].Key, one[i].Item2 == 0 ? 1 : 0);
            Assert.False(step.SkipCondition!(Reading(one)), $"{one[i].Key} off Norm");
            var unread = allNorm.Where((_, j) => j != i).ToArray();
            Assert.False(step.SkipCondition!(Reading(unread)), $"{allNorm[i].Key} unread");
        }
    }

    // ---------------------------------------------------------------- the guarded checks

    /// <summary>A map control's row, as BA's panels show it.</summary>
    private static A330ControlMap.Control Row(string key) => A330ControlMap.Embedded.Controls.Single(c => c.Key == key);

    /// <summary>Where BA's panels put a control, as a Captain reminder names it, section then panel, as the landing autobrake's
    /// reminder does ("Main Instrument Panel section, Brakes panel"): "Overhead section, Engine Start panel".</summary>
    private static string PlaceOf(string key) => $"{Row(key).Section} section, {Row(key).Panel} panel";

    /// <summary>The reminder names the place as BA's panels have it, section then panel, and the two switches by their own
    /// rows ("FADEC Engine 1" and "FADEC Engine 2"), never "GND PWR", which a screen reader spells out.</summary>
    [Fact]
    public void FADEC_ground_power_is_a_captain_reminder_naming_the_panel_and_the_guard_and_is_never_written()
    {
        var step = Step("PF_FADEC_GND_PWR");
        Assert.Equal(FlowStepActionType.CaptainReminder, step.ActionType);
        Assert.Equal("FADEC ground power: OFF", step.Label);
        Assert.Equal("FADEC ground power: OFF. Overhead section, Engine Start panel, FADEC Engine 1 and 2, under their guards",
            step.ReminderText);
        Assert.All(Keys.FadecGroundPower, f => Assert.Contains(PlaceOf(f), step.ReminderText));
        Assert.Equal(new[] { "FADEC Engine 1", "FADEC Engine 2" }, Keys.FadecGroundPower.Select(f => Row(f).Label));
        Assert.DoesNotContain("GND PWR", step.ReminderText);
        Assert.Contains("guard", step.ReminderText, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(step.LinkedChecklistItemIds);
        Assert.DoesNotContain("A330_FADEC1", Keys.WriteKeys());
        Assert.DoesNotContain("A330_FADEC2", Keys.WriteKeys());
        Assert.Equal(new[] { "A330_FADEC1", "A330_FADEC2" }, Keys.FadecGroundPower);
    }

    [Fact]
    public void FADEC_ground_power_is_silent_when_both_read_off_and_a_reminder_otherwise()
    {
        var step = Step("PF_FADEC_GND_PWR");
        Assert.True(step.SkipCondition!(Reading(("A330_FADEC1", 0), ("A330_FADEC2", 0))));
        Assert.False(step.SkipCondition!(Reading(("A330_FADEC1", 1), ("A330_FADEC2", 0))));
        Assert.False(step.SkipCondition!(Reading(("A330_FADEC1", 0), ("A330_FADEC2", 1))));
        Assert.False(step.SkipCondition!(Reading(("A330_FADEC1", 0))), "engine 2 unread");
        Assert.False(step.SkipCondition!(new S(Keys)), "unread is never right");
    }

    /// <summary>The reminder names the place as BA's panels have it, section then panel, then the selector by its own row.</summary>
    [Fact]
    public void Trim_tank_feed_is_a_captain_reminder_naming_the_panel_and_the_guard_and_is_never_written()
    {
        var step = Step("PF_TRIM_TANK_FEED");
        Assert.Equal(FlowStepActionType.CaptainReminder, step.ActionType);
        Assert.Equal("Trim tank feed: AUTO", step.Label);
        Assert.Equal("Trim tank feed: AUTO. Overhead section, Fuel panel, Trim Tank Feed Selector: open its guard first",
            step.ReminderText);
        Assert.Contains($"{PlaceOf(Keys.TrimTankFeed)}, {Row(Keys.TrimTankFeed).Label}:", step.ReminderText);
        Assert.Contains("guard", step.ReminderText, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(step.LinkedChecklistItemIds);
        Assert.DoesNotContain("A330_TRIM_TANK_FEED", Keys.WriteKeys());
        Assert.Equal("A330_TRIM_TANK_FEED", Keys.TrimTankFeed);
    }

    [Fact]
    public void Trim_tank_feed_is_silent_at_auto_and_a_reminder_at_isolation_open_or_unread()
    {
        var step = Step("PF_TRIM_TANK_FEED");
        Assert.True(step.SkipCondition!(Reading(("A330_TRIM_TANK_FEED", 1))));
        Assert.False(step.SkipCondition!(Reading(("A330_TRIM_TANK_FEED", 0))));
        Assert.False(step.SkipCondition!(Reading(("A330_TRIM_TANK_FEED", 2))));
        Assert.False(step.SkipCondition!(new S(Keys)));
    }

    // ---------------------------------------------------------------- the rest

    [Fact]
    public void The_steps_stay_where_the_transponder_system_step_will_follow_and_it_is_not_added_yet()
    {
        Assert.DoesNotContain(Preflight(), s => s.Id == "PF_XPDR_SYS");
        Assert.DoesNotContain("A330_XPDR_SYSTEM", Keys.WriteKeys());
        var ids = Preflight().Select(s => s.Id).ToList();
        Assert.Equal(ids.IndexOf("PF_SWITCHING_PANEL") + 1, ids.IndexOf("PF_ALTRPTG"));
    }

    /// <summary>The description names each new check, in the order the steps run (the trim tank mode before its feed).</summary>
    [Fact]
    public void The_preflight_description_names_the_new_checks_in_the_steps_order()
    {
        var words = new Dictionary<string, string>
        {
            ["PF_LDG_ELEV"] = "landing elevation", ["PF_FADEC_GND_PWR"] = "FADEC ground power",
            ["PF_TRIM_TANK_MODE"] = "trim tank mode", ["PF_TRIM_TANK_FEED"] = "trim tank feed",
            ["PF_ANTISKID"] = "anti-skid", ["PF_SWITCHING_PANEL"] = "switching panel",
        };
        var ids = Preflight().Select(s => s.Id).ToList();
        var description = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "PREFLIGHT").Description;
        var named = words.OrderBy(w => ids.IndexOf(w.Key))
            .Select(w => (Words: w.Value, At: description.IndexOf(w.Value, StringComparison.OrdinalIgnoreCase))).ToList();
        Assert.All(named, n => Assert.True(n.At >= 0, $"the description does not name {n.Words}"));
        // expected: the steps' order; actual: the description's
        Assert.Equal(named.Select(n => n.Words), named.OrderBy(n => n.At).Select(n => n.Words));
    }

    [Fact]
    public void No_checklist_line_names_a_new_check()
    {
        var ids = new[] { "PF_LDG_ELEV", "PF_FADEC_GND_PWR", "PF_TRIM_TANK_MODE", "PF_TRIM_TANK_FEED", "PF_ANTISKID", "PF_SWITCHING_PANEL" };
        var lines = IniAirbusChecklistDefinitions.Build(Keys).SelectMany(g => g.Items).Select(i => i.Id).ToHashSet();
        Assert.All(ids, id => Assert.DoesNotContain(id, lines));
    }
}

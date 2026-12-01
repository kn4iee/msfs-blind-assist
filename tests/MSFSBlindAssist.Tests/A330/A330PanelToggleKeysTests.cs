using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>Plan 13 Task 7b: four keys that did nothing from the panel. Measured 2026-12-01 in flight: ISIS LS, ISIS Bugs
/// and both PFD/ND transfer keys ignored their _Push and _Release (held for seconds, and quick); one set of 1 to the
/// key's event switched each on (<c>INI_ISIS_LS_ACTIVE</c>, <c>INI_ISIS_PAGE</c>, <c>INI_CPT_PFD_ND_TFR</c>,
/// <c>INI_FO_PFD_ND_TFR</c> 0 to 1) and a second set switched it off. They are toggles with their own state, as the
/// radio panels' VOR, LS, ADF and BFO keys are.</summary>
public class A330PanelToggleKeysTests
{
    public static TheoryData<string, string, string> Keys => new()
    {
        { "A330_ISIS_LS", "AIRLINER_ISIS_LS", "INI_ISIS_LS_ACTIVE" },
        { "A330_ISIS_BUGS", "AIRLINER_ISIS_BUGS", "INI_ISIS_PAGE" },
        { "A330_CPT_PFD_ND_XFR", "AIRLINER_CPT_PFD_ND", "INI_CPT_PFD_ND_TFR" },
        { "A330_FO_PFD_ND_XFR", "AIRLINER_FO_PFD_ND", "INI_FO_PFD_ND_TFR" },
    };

    [Theory]
    [MemberData(nameof(Keys))]
    public void The_key_is_an_off_on_row_that_reads_its_own_state(string key, string inputEvent, string read)
    {
        var v = new IniA330Definition().GetVariables()[key];
        Assert.Equal((read, SimVarType.LVar, UpdateFrequency.Continuous), (v.Name, v.Type, v.UpdateFrequency));
        Assert.False(v.RenderAsButton);
        Assert.Equal(new[] { 0.0, 1.0 }, v.ValueDescriptions.Keys.OrderBy(k => k));
        Assert.Equal(inputEvent, A330ControlMap.Embedded.Controls.Single(c => c.Key == key).Event);
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void A_pick_presses_the_key_once_by_one_set_only_when_it_differs(string key, string inputEvent, string read)
    {
        _ = read;
        var c = A330ControlMap.Embedded.Controls.Single(x => x.Key == key);
        // off, picked on: one set of the press value, nothing after it
        var on = A330Write.ToPosition(c, 0, 1);
        Assert.Equal(new A330InputEventPressCall(inputEvent, 1), Assert.Single(on.Calls));
        // on, picked off: the same one set (every set is a press)
        Assert.Equal(new A330InputEventPressCall(inputEvent, 1), Assert.Single(A330Write.ToPosition(c, 1, 0).Calls));
        // already there: nothing is sent
        Assert.Equal(A330WriteOutcome.AtPosition, A330Write.ToPosition(c, 1, 1).Outcome);
        // unread: a toggle is never pressed blind
        Assert.Equal(A330WriteOutcome.Refused, A330Write.ToPosition(c, null, 1).Outcome);
    }
}

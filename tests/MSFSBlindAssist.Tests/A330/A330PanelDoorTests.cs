using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>Plan 13 Task 3: the cockpit door's state in its panel, as the Fenix's Cockpit Door panel says it. The A330's
/// lock switch opens and closes the door, and <c>INI_COCKPIT_DOOR_OPEN</c> follows it (plan 04, measured 2026-11-29:
/// 0 to 1 when the lock's Unlock opened the door, 1 to 0 when its Lock closed it).</summary>
public class A330PanelDoorTests
{
    private const string Key = "A330_CKPT_DOOR_OPEN";
    private static readonly IniA330Definition Def = new();

    [Fact]
    public void The_door_read_out_shows_in_the_cockpit_door_panel()
    {
        Assert.Contains(Key, Def.GetPanelDisplayVariables()["Cockpit Door"]);
        Assert.DoesNotContain(Key, Def.GetPanelControls()["Cockpit Door"]);   // a read-out, not a control
        var v = Def.GetVariables()[Key];
        Assert.Equal(("INI_COCKPIT_DOOR_OPEN", SimVarType.LVar, UpdateFrequency.Continuous), (v.Name, v.Type, v.UpdateFrequency));
    }

    [Fact]
    public void The_door_read_out_says_closed_and_open()
    {
        var v = Def.GetVariables()[Key];
        Assert.Equal("Cockpit Door", v.DisplayName);   // the Fenix's words: "Cockpit Door: Open"
        Assert.Equal("Closed", v.ValueDescriptions[0]);
        Assert.Equal("Open", v.ValueDescriptions[1]);
    }

    [Fact]
    public void The_door_read_out_has_a_ctrl_m_row()
    {
        // said when the door moves (MainForm's generic announce, the first reading silent), so it can be muted
        var v = Def.GetVariables()[Key];
        Assert.True(v.IsAnnounced);
        Assert.False(v.ExcludeFromMonitorManager);
    }
}

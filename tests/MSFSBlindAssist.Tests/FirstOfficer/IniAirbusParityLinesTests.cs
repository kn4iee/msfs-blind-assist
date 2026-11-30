using System;
using System.Linq;
using MSFSBlindAssist.FirstOfficer.Airbus;
using MSFSBlindAssist.FirstOfficer.FBWA320;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// The lines the other Airbus profiles have and the iniBuilds A330 lacked (plan 06, Task 3 Step 7; the sweep's defect 14).
/// Pure logic on in-memory state.
/// </summary>
public class IniAirbusParityLinesTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    private static string? LiveOf(string groupId, string itemId, params (string Key, double Value)[] seeds)
    {
        var s = new S(Keys);
        s.SetSimConnect(SeededSimConnectCache.With(seeds));
        return IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == groupId).Items.Single(i => i.Id == itemId)
            .ReadLiveValue(s);
    }

    private static string? A32nxLiveOf(string groupId, string itemId, double selector)
    {
        var s = new FbwA320StateEvaluator();
        s.SetSimConnect(SeededSimConnectCache.With(("ENGINE_MODE_SELECTOR", selector)));
        return FbwA320ChecklistDefinitions.Build().Single(g => g.Id == groupId).Items.Single(i => i.Id == itemId).ReadLiveValue(s);
    }

    /// <summary>
    /// Taxi's and Approach's "Engine mode selector: SET" say where the selector is, as the Fenix's, the FlyByWire A32NX's
    /// and the Headwind A330's lines do, in their words (the shared <see cref="AirbusReadbackFormat.EngineMode"/>, pinned
    /// here against the A32NX's own line). The A330's selector reads 0 Crank, 1 Norm, 2 IGN START, the shared encoding.
    /// An unread selector gives no value, so the line speaks as before.
    /// </summary>
    [Theory]
    [InlineData("TAXI_CL", "TXC_ENGMODE")]
    [InlineData("APPROACH_CL", "APC_ENGMODE")]
    public void Engine_mode_lines_say_the_selector(string groupId, string itemId)
    {
        Assert.Equal("crank", LiveOf(groupId, itemId, (Keys.EngineModeSelector, IniAirbusKeys.ModeCrank)));
        Assert.Equal("normal", LiveOf(groupId, itemId, (Keys.EngineModeSelector, IniAirbusKeys.ModeNorm)));
        Assert.Equal("ignition start", LiveOf(groupId, itemId, (Keys.EngineModeSelector, IniAirbusKeys.ModeIgnStart)));
        foreach (double position in new double[] { 0, 1, 2 })
            Assert.Equal(A32nxLiveOf(groupId, itemId, position), LiveOf(groupId, itemId, (Keys.EngineModeSelector, position)));
        Assert.Null(LiveOf(groupId, itemId));
        Assert.Null(LiveOf(groupId, itemId, (Keys.EngineModeSelector, double.NaN)));
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    public void Engine_mode_lines_say_the_same_words_in_any_culture(string culture)
    {
        Assert.Equal("ignition start", TestCulture.Run(culture,
            () => LiveOf("TAXI_CL", "TXC_ENGMODE", (Keys.EngineModeSelector, IniAirbusKeys.ModeIgnStart))));
        Assert.Equal("normal", TestCulture.Run(culture,
            () => LiveOf("APPROACH_CL", "APC_ENGMODE", (Keys.EngineModeSelector, 1.0))));
    }
}

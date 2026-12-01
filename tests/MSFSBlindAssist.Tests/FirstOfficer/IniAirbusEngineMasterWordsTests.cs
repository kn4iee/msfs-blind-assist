using System;
using System.Collections.Generic;
using System.Linq;
using MSFSBlindAssist.FirstOfficer.Fenix;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

/// <summary>
/// The iniBuilds A330 First Officer says the engine masters in the Fenix's words, "Engine n master", never the panel's
/// "Engine n Master Cutoff" (the owner, 2026-12-01, after a flight: the engine start's words were confusing; "Master
/// Cutoff: ON" can be heard as fuel cut off, the opposite of a master opened). The engine start's lines are the Fenix's
/// own, pinned against its builders so the two cannot drift apart.
/// </summary>
public class IniAirbusEngineMasterWordsTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void The_engine_start_says_each_master_and_its_wait_in_the_fenixs_words(int n)
    {
        var a330 = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "ENGINE_START").Steps;
        var fenix = FenixFlowDefinitions.Build().Single(f => f.Id == "ENGINE_START").Steps;

        Assert.Equal(fenix.Single(s => s.Id == $"ES_ENG{n}").Label, a330.Single(s => s.Id == $"ES_ENG{n}").Label);
        // the Fenix's wait is ES_ENGn_N2; the A330's ES_ENGn_WAIT, the same wait on its own started read
        Assert.Equal(fenix.Single(s => s.Id == $"ES_ENG{n}_N2").Label, a330.Single(s => s.Id == $"ES_ENG{n}_WAIT").Label);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void The_engine_start_checklist_says_each_master_in_the_fenixs_words(int n)
    {
        var a330 = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "ENGINE_START").Items;
        var fenix = FenixChecklistDefinitions.Build().Single(g => g.Id == "ENGINE_START").Items;

        Assert.Equal(fenix.Single(i => i.Id == $"ES_ENG{n}").Label, a330.Single(i => i.Id == $"ES_ENG{n}").Label);
    }

    /// <summary>Nothing the First Officer says, in a flow or a checklist, says "Master Cutoff": not a label, a leave-alone
    /// text or a skip text.</summary>
    [Fact]
    public void No_First_Officer_line_says_master_cutoff()
    {
        var texts = new List<(string Where, string? Text)>();
        foreach (var f in IniAirbusFlowDefinitions.Build(Keys))
            foreach (var s in f.Steps)
            {
                texts.Add(($"flow {f.Id}.{s.Id} label", s.Label));
                texts.Add(($"flow {f.Id}.{s.Id} leave-alone", s.LeaveAloneText));
                texts.Add(($"flow {f.Id}.{s.Id} skip", s.RequiresStepSkipText));
            }
        foreach (var g in IniAirbusChecklistDefinitions.Build(Keys))
            foreach (var i in g.Items)
            {
                texts.Add(($"checklist {g.Id}.{i.Id} label", i.Label));
                texts.Add(($"checklist {g.Id}.{i.Id} leave-alone", i.LeaveAloneText));
            }

        var said = texts.Where(t => t.Text?.Contains("Master Cutoff", StringComparison.OrdinalIgnoreCase) == true)
            .Select(t => $"{t.Where}: \"{t.Text}\"").ToList();
        Assert.True(said.Count == 0, string.Join("\n", said));
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.FirstOfficer;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.FirstOfficer.Models;
using MSFSBlindAssist.SimConnect;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

using S = IniAirbusStateEvaluator;

/// <summary>
/// The iniBuilds A330 engine start (plan 06, Task 6 Step 1): the start flow reads the simulator's engine covers first
/// (a start with them on holds N2 at 0 for a minute, measured, so never a silent wait), and the checklist's lines
/// open one master at a time (defect 13).
/// </summary>
public class IniAirbusEngineStartTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;

    /// <summary>The simulator's engine covers, A:COVER ON:1 (the EFB agent's own index for them).</summary>
    private const string Covers = "A330_FO_ENGINE_COVERS";

    // ---------------------------------------------------------------- the engine covers

    /// <summary>The Engine Start flow run on the ground with the covers read as given (null: unread), over an executor
    /// with no sim: every step that would write is recorded as started, and a write it was asked for is seen.</summary>
    private static async Task<(List<string> Started, List<string> Writes, List<string> Speech)> RunStart(double? covers)
    {
        var cached = new List<(string, double)> { ("SIM_ON_GROUND", 1.0) };
        if (covers is { } c) cached.Add((Covers, c));
        var sc = SeededSimConnectCache.ConnectedWith(cached.ToArray());
        var state = new S(Keys);
        state.SetSimConnect(sc);
        var speech = new GatedSpeechCapture();
        var writes = new List<string>();
        var exec = new IniAirbusActionExecutor(Keys) { WriteAsked = (k, v) => { lock (writes) writes.Add($"{k}={v}"); } };
        var flow = IniAirbusFlowDefinitions.Build(Keys).Single(f => f.Id == "ENGINE_START");
        var manager = new FlowManager<IniAirbusActionExecutor, S>(state, exec,
            new ChecklistManager<IniAirbusActionExecutor, S>(state, exec, IniAirbusChecklistDefinitions.Build(Keys)), speech);
        var started = new List<string>();
        manager.StepStarted += (_, step, _) => started.Add(step.Id);
        manager.StartFlow(flow);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (manager.IsRunning)
        {
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(30), "flow did not finish");
            await Task.Delay(20);
        }
        return (started, writes, speech.All);
    }

    [Fact]
    public async Task Engine_covers_on_stop_the_start_before_any_write()
    {
        var (started, writes, speech) = await RunStart(covers: 1);
        // the guard is the second step, after the ground check; nothing after it ran
        Assert.Equal(new[] { "ES_ON_GROUND", "ES_COVERS" }, started);
        Assert.Empty(writes);
        Assert.Contains(speech, l => l.StartsWith("Engine Start flow stopped. Unable to complete:", StringComparison.Ordinal));
        Assert.DoesNotContain("Engine Start flow complete", speech);
    }

    [Fact]
    public async Task An_unread_cover_does_not_stop_the_start()
    {
        var (started, _, speech) = await RunStart(covers: null);
        Assert.Contains("ES_MODE", started);   // went past the guard
        Assert.DoesNotContain(speech, l => l.Contains("Engine covers", StringComparison.Ordinal) && l.Contains("stopped", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Engine_covers_off_let_the_start_go_on()
    {
        var (started, _, _) = await RunStart(covers: 0);
        Assert.Contains("ES_MODE", started);
    }

    [Fact]
    public async Task The_covers_stop_is_said_once()
    {
        var (_, _, speech) = await RunStart(covers: 1);
        Assert.Single(speech, l => l.StartsWith("Engine Start flow stopped.", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(1.0, 0.0)]
    [InlineData(0.0, 1.0)]
    [InlineData(double.NaN, 1.0)]
    public void The_covers_field_reads_off_unless_a_cover_definitely_reads_on(double read, double expected)
    {
        var state = new S(Keys);
        state.SetSimConnect(SeededSimConnectCache.With((Covers, read)));
        Assert.Equal(expected, state.GetValue("FO_ENGINE_COVERS_OFF"));
    }

    // ---------------------------------------------------------------- the checklist's lines (defect 13)

    [Fact]
    public void The_engine_start_lines_interleave_master_then_running_one_engine_at_a_time()
    {
        var ids = IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "ENGINE_START").Items.Select(i => i.Id).ToList();
        // the A330 starts engine 1 first, as every Airbus First Officer (IniAirbusKeys.StartOrder)
        Assert.Equal(new[] { "ES_ECAMENG", "ES_MODE", "ES_ENG1", "ES_ENG1_RUN", "ES_ENG2", "ES_ENG2_RUN" }, ids);
    }

    private static S Reading(params (string Key, double Value)[] values)
    {
        var state = new S(Keys);
        state.SetSimConnect(SeededSimConnectCache.With(values));
        return state;
    }

    private static ChecklistItem<IniAirbusActionExecutor, S> Line(string id) =>
        IniAirbusChecklistDefinitions.Build(Keys).Single(g => g.Id == "ENGINE_START").Items.Single(i => i.Id == id);

    [Fact]
    public void The_second_master_waits_for_the_first_engine()
    {
        // the first engine (engine 1) read stopped, unread, or still starting: the second master's tick is left alone
        var held = Line("ES_ENG2");
        foreach (double first in new[] { 0.0, double.NaN })
        {
            var s = Reading(("SIM_ON_GROUND", 1), (Keys.EngineModeSelector, IniAirbusKeys.ModeIgnStart),
                (Keys.EngineAvail[1], 0.0), (Keys.EngineAvail[0], first));
            Assert.True(held.LeaveAloneWhen!(s), $"engine 1 reads {first}");
        }
        Assert.Contains("engine 1", held.LeaveAloneText!, StringComparison.OrdinalIgnoreCase);

        // the first engine read running: the second master's tick goes ahead
        var running = Reading(("SIM_ON_GROUND", 1), (Keys.EngineModeSelector, IniAirbusKeys.ModeIgnStart),
            (Keys.EngineAvail[1], 0.0), (Keys.EngineAvail[0], 1.0));
        Assert.False(held.LeaveAloneWhen!(running));
    }

    [Fact]
    public void The_first_master_is_not_held_by_the_second_engine()
    {
        var first = Line("ES_ENG1");
        // nothing reads for engine 2: the first master still goes ahead on the ground at IGN START with its engine stopped
        var s = Reading(("SIM_ON_GROUND", 1), (Keys.EngineModeSelector, IniAirbusKeys.ModeIgnStart),
            (Keys.EngineAvail[0], 0.0));
        Assert.False(first.LeaveAloneWhen!(s));
        // and its old guards still hold: airborne, or the selector not at IGN START
        Assert.True(first.LeaveAloneWhen!(Reading(("SIM_ON_GROUND", 0), (Keys.EngineModeSelector, IniAirbusKeys.ModeIgnStart),
            (Keys.EngineAvail[0], 0.0))));
        Assert.True(first.LeaveAloneWhen!(Reading(("SIM_ON_GROUND", 1), (Keys.EngineModeSelector, IniAirbusKeys.ModeNorm),
            (Keys.EngineAvail[0], 0.0))));
    }

    [Fact]
    public void The_second_master_keeps_its_old_guards_too()
    {
        var held = Line("ES_ENG2");
        // the first engine running, but the aircraft is airborne, the selector is at NORM, or engine 2 itself is running
        Assert.True(held.LeaveAloneWhen!(Reading(("SIM_ON_GROUND", 0), (Keys.EngineModeSelector, IniAirbusKeys.ModeIgnStart),
            (Keys.EngineAvail[1], 0.0), (Keys.EngineAvail[0], 1.0))));
        Assert.True(held.LeaveAloneWhen!(Reading(("SIM_ON_GROUND", 1), (Keys.EngineModeSelector, IniAirbusKeys.ModeNorm),
            (Keys.EngineAvail[1], 0.0), (Keys.EngineAvail[0], 1.0))));
        Assert.True(held.LeaveAloneWhen!(Reading(("SIM_ON_GROUND", 1), (Keys.EngineModeSelector, IniAirbusKeys.ModeIgnStart),
            (Keys.EngineAvail[1], 1.0), (Keys.EngineAvail[0], 1.0))));
    }

    [Fact]
    public void The_covers_are_a_registered_read_only_simulator_variable()
    {
        var def = new IniA330Definition();
        var v = def.GetVariables()[Covers];
        Assert.Equal("COVER ON:1", v.Name);
        Assert.Equal(SimVarType.SimVar, v.Type);   // never an L:var (VAR-2)
        Assert.Equal(UpdateFrequency.OnRequest, v.UpdateFrequency);
        Assert.False(v.IsAnnounced);
        Assert.Contains(Covers, new S(Keys).OnRequestPollFields);
        Assert.DoesNotContain(Covers, Keys.WriteKeys());
    }
}

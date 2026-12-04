using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using MSFSBlindAssist.FirstOfficer;
using MSFSBlindAssist.FirstOfficer.Models;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

/// <summary>
/// BEHAVIOUR tests of FlowManager's handling of <see cref="FlowStep{TState}.NotFittedWhen"/>, on a real FlowManager and
/// a real ChecklistManager: a step for a control the loaded aircraft does not have passes without a word. Nothing is
/// sent and nothing is spoken (not its label, not "Already set", not a leave-alone or dependency text), it takes no
/// inter-step pause, its linked lines are not marked and stay out of the end-of-flow latch, and its id counts as
/// skipped. A step that does not set the rule runs as before. Harness as FlowManagerTargetProviderTests.
/// </summary>
public class FlowManagerNotFittedTests
{
    private const string Reason = "Left as it is.";
    private const string CheckText = "Captain action required: Check A";

    private sealed class FakeState : IFoStateEvaluator
    {
        public volatile bool Fitted;
        public volatile bool Available = true;
        public bool IsAvailable => Available;
        public double GetValue(string field) => double.NaN;
        public bool IsOn(string field) => false;
        public bool IsPosition(string field, int position) => false;
        public void SetTakeoffFlaps(int flaps) { }
        public void SetEngineN2(double eng1N2, double eng2N2) { }
        public void SetPlannedPressurizationAltitudes(int? cruiseAltFt, int? destElevFt) { }
    }

    private sealed class FakeExecutor : IFoActionExecutor
    {
        public ConcurrentQueue<string> Sent { get; } = new();
        public bool IsAvailable => true;
        public Task<bool> ExecuteStepAsync(IFlowStepDispatch step)
        {
            Sent.Enqueue(step.EventName ?? "");
            return Task.FromResult(step.EventName != "FAIL");
        }
        public Task WaitForDispatchDrainAsync() => Task.CompletedTask;
    }

    private sealed class Harness
    {
        public FakeState State { get; } = new();
        public FakeExecutor Executor { get; } = new();
        public GatedSpeechCapture Speech { get; } = new();
        public ChecklistGroup<FakeExecutor, FakeState> Group { get; }
        public ChecklistManager<FakeExecutor, FakeState> Checklist { get; }
        public FlowManager<FakeExecutor, FakeState> Flows { get; }
        public List<string> SkippedEvents { get; } = new();
        public List<string> CompletedEvents { get; } = new();
        public TimeSpan Took { get; private set; }

        public Harness()
        {
            Group = new ChecklistGroup<FakeExecutor, FakeState>
            {
                Id = "G", Name = "G",
                Items = new() { Item("ITEM_A"), Item("ITEM_A_CL"), Item("ITEM_B"), Item("ITEM_B_CL") },
            };
            Checklist = new ChecklistManager<FakeExecutor, FakeState>(State, Executor, new() { Group });
            Flows = new FlowManager<FakeExecutor, FakeState>(State, Executor, Checklist, Speech);
            Flows.StepSkipped += (_, step, _) => { lock (SkippedEvents) SkippedEvents.Add(step.Id); };
            Flows.StepCompleted += (_, step, _) => { lock (CompletedEvents) CompletedEvents.Add(step.Id); };
        }

        public ChecklistItem<FakeExecutor, FakeState> Line(string id) => Group.Items.Single(i => i.Id == id);

        public async Task RunAsync(FlowDefinition<FakeState> flow)
        {
            var sw = Stopwatch.StartNew();
            Flows.StartFlow(flow);
            while (Flows.IsRunning)
            {
                Assert.True(sw.Elapsed < TimeSpan.FromSeconds(20), "flow did not finish");
                await Task.Delay(20);
            }
            Took = sw.Elapsed;
        }

        /// <summary>What FirstOfficerForm.OnFlowCompleted does with a finished run.</summary>
        public void LatchLikeTheForm() => Checklist.MarkGroupComplete("G", Flows.UnfinishedChecklistItemIds);
    }

    // An auto-detectable line whose state is never read (NaN), so only a flow can tick it.
    private static ChecklistItem<FakeExecutor, FakeState> Item(string id) => new()
    {
        Id = id, GroupId = "G", Label = id,
        Type = ChecklistItemType.AutoDetectable,
        AutoCompleteAllowed = true,
        ManualCompletionAllowed = true,
        StateFieldName = id,
        StateCondition = v => v > 0.5,
        RevertBehavior = RevertBehavior.RevertToState,
    };

    // A SetSwitch step whose event is its id; it completes "ITEM_<id>" and "ITEM_<id>_CL".
    private static FlowStep<FakeState> Step(string id, Func<FakeState, bool>? notFittedWhen = null) => new()
    {
        Id = id,
        Label = $"{id}: ON",
        ActionType = FlowStepActionType.SetSwitch,
        EventName = id,
        TargetValue = 1,
        FailurePolicy = FlowStepFailurePolicy.Skip,
        CompletesChecklistItemId = "ITEM_" + id,
        AlsoCompletesChecklistItemIds = new[] { "ITEM_" + id + "_CL" },
        NotFittedWhen = notFittedWhen,
    };

    private static FlowDefinition<FakeState> Flow(params FlowStep<FakeState>[] steps) => new()
    {
        Id = "TEST",
        Name = "Test",
        Steps = steps.ToList(),
    };

    [Fact]
    public async Task A_step_for_a_control_the_aircraft_lacks_sends_nothing_and_says_nothing()
    {
        var h = new Harness();

        await h.RunAsync(Flow(Step("A", s => !s.Fitted), Step("B")));

        Assert.Equal(new[] { "B" }, h.Executor.Sent.ToArray());
        // not the step's label, not "Skipping", not "Already set": only the step after it is heard
        Assert.Equal(new[] { "Test flow started", "B: ON", "Test flow complete" }, h.Speech.All.ToArray());
        // never a success: no line marked, every linked line kept out of the latch, the id among the skipped
        Assert.Equal(new[] { "B" }, h.CompletedEvents);
        Assert.Equal(new[] { "A" }, h.SkippedEvents);
        Assert.False(h.Line("ITEM_A").IsChecked);
        Assert.False(h.Line("ITEM_A_CL").IsChecked);
        Assert.Equal(new[] { "ITEM_A", "ITEM_A_CL" }, h.Flows.UnfinishedChecklistItemIds.OrderBy(x => x).ToArray());
    }

    [Fact]
    public async Task Its_lines_stay_out_of_the_end_of_flow_latch_and_keep_reading_the_aircraft()
    {
        var h = new Harness();

        await h.RunAsync(Flow(Step("A", s => !s.Fitted), Step("B")));
        h.LatchLikeTheForm();

        Assert.True(h.Group.CompletionLatched);
        Assert.True(h.Line("ITEM_B").IsChecked);
        Assert.False(h.Line("ITEM_A").IsChecked);
        Assert.True(h.Line("ITEM_A").ExemptFromCompletionLatch);
        Assert.False(h.Line("ITEM_A_CL").IsChecked);
        Assert.True(h.Line("ITEM_A_CL").ExemptFromCompletionLatch);
    }

    [Fact]
    public async Task It_is_asked_before_already_set_leave_alone_and_a_failed_dependency()
    {
        // each of the three would speak: "Already set: A: ON", the leave-alone text, the dependency's skip text
        var h = new Harness();
        var a = Step("A", s => !s.Fitted);
        a.SkipCondition = _ => true;
        a.LeaveAloneWhen = _ => true;
        a.LeaveAloneText = Reason;
        a.RequiresStepId = "FAIL";
        a.RequiresStepSkipText = CheckText;

        await h.RunAsync(Flow(Step("FAIL"), a));

        Assert.Equal(new[] { "FAIL" }, h.Executor.Sent.ToArray());
        Assert.Equal(new[] { "Test flow started", "FAIL: ON", "Skipping: FAIL: ON", "Test flow complete" }, h.Speech.All.ToArray());
        Assert.Equal(new[] { "FAIL", "A" }, h.SkippedEvents);
        Assert.Empty(h.CompletedEvents);
        Assert.Contains("ITEM_A", h.Flows.UnfinishedChecklistItemIds);
    }

    [Fact]
    public async Task It_takes_no_pause_between_steps()
    {
        // three silent steps in a row: with the pause that paces spoken steps (2 s after each but the last) the run would
        // take 4 s
        var h = new Harness();

        await h.RunAsync(Flow(Step("A", s => !s.Fitted), Step("B", s => !s.Fitted), Step("C", s => !s.Fitted)));

        Assert.Empty(h.Executor.Sent);
        Assert.Equal(new[] { "A", "B", "C" }, h.SkippedEvents);
        Assert.True(h.Took < TimeSpan.FromSeconds(1.5), $"the run took {h.Took.TotalSeconds:0.0} s");
    }

    [Fact]
    public async Task A_step_that_requires_it_is_skipped_as_after_any_skipped_step()
    {
        var h = new Harness();
        var b = Step("B");
        b.RequiresStepId = "A";

        await h.RunAsync(Flow(Step("A", s => !s.Fitted), b));

        Assert.Empty(h.Executor.Sent);
        Assert.Contains("Skipping: B: ON", h.Speech.All);
        Assert.Equal(new[] { "A", "B" }, h.SkippedEvents);
    }

    [Fact]
    public async Task A_fitted_control_and_a_step_without_the_rule_run_as_before()
    {
        var h = new Harness();
        h.State.Fitted = true;

        await h.RunAsync(Flow(Step("A", s => !s.Fitted), Step("B")));

        Assert.Equal(new[] { "A", "B" }, h.Executor.Sent.ToArray());
        Assert.Equal(new[] { "Test flow started", "A: ON", "B: ON", "Test flow complete" }, h.Speech.All.ToArray());
        Assert.Equal(new[] { "A", "B" }, h.CompletedEvents);
        Assert.Empty(h.SkippedEvents);
        Assert.Empty(h.Flows.UnfinishedChecklistItemIds);
        Assert.True(h.Line("ITEM_A").IsChecked);
        Assert.True(h.Line("ITEM_A_CL").IsChecked);
    }

    [Fact]
    public async Task While_the_state_cannot_be_read_the_rule_is_not_asked()
    {
        // as "Already set" and the leave-alone rule: with no state there is nothing to decide by, so the step runs
        var h = new Harness();
        h.State.Available = false;

        await h.RunAsync(Flow(Step("A", s => !s.Fitted)));

        Assert.Equal(new[] { "A" }, h.Executor.Sent.ToArray());
        Assert.Empty(h.SkippedEvents);
    }
}

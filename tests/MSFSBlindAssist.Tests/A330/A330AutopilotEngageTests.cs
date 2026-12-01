using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.Tests.FirstOfficer;

namespace MSFSBlindAssist.Tests;

/// <summary>The A330's engage for the app's automation: AP 1 is a toggle, pressed only on a definite off. A send cannot
/// run here, so the press decision is the pure A330FcuAutopilotEngage and these tests pin it and the definition's
/// readings and spacing.</summary>
public class A330AutopilotEngageTests
{
    private static Func<string, double?> Read(double? ap1, double? ap2) => key => key switch
    {
        "A330_AP1_ON" => ap1,
        "A330_AP2_ON" => ap2,
        _ => null,
    };

    [Fact]
    public void Engage_presses_AP1_once_when_it_is_off()
    {
        // the one state that presses, and what it presses is the AP 1 button's own press flag
        string? key = A330FcuAutopilotEngage.PressFor(Read(0, 0), canLand: true);
        Assert.Equal("A330_AP1", key);
        Assert.Equal("INI_AP1_BUTTON", IniA330Definition.AutopilotButtons.Single(b => b.key == key).pulse);
    }

    [Fact]
    public void Engage_does_not_press_when_the_calculator_path_cannot_land()
    {
        // both lights off, so the press is otherwise due: with no path to land it, nothing is pressed (and never queued)
        Assert.Null(A330FcuAutopilotEngage.PressFor(Read(0, 0), canLand: false));
        Assert.Equal("A330_AP1", A330FcuAutopilotEngage.PressFor(Read(0, 0), canLand: true));
    }

    [Theory]
    [InlineData(1.0, 0.0)]
    [InlineData(0.0, 1.0)]
    [InlineData(1.0, null)]
    [InlineData(null, 1.0)]
    [InlineData(1.0, 1.0)]
    public void Engage_does_nothing_when_an_autopilot_is_on(double? ap1, double? ap2)
    {
        Assert.Null(A330FcuAutopilotEngage.PressFor(Read(ap1, ap2), canLand: true));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(0.0, null)]
    [InlineData(null, 0.0)]
    [InlineData(double.NaN, 0.0)]
    [InlineData(0.0, double.NaN)]
    public void Engage_never_presses_on_an_unread_state(double? ap1, double? ap2)
        => Assert.Null(A330FcuAutopilotEngage.PressFor(Read(ap1, ap2), canLand: true));

    [Fact]
    public void IsAutopilotEngaged_reads_AP1_or_AP2()
    {
        var def = new IniA330Definition();
        Assert.True(def.IsAutopilotEngaged(SeededSimConnectCache.With(("A330_AP1_ON", 1))));
        Assert.True(def.IsAutopilotEngaged(SeededSimConnectCache.With(("A330_AP1_ON", 0), ("A330_AP2_ON", 1))));
        Assert.False(def.IsAutopilotEngaged(SeededSimConnectCache.With(("A330_AP1_ON", 0), ("A330_AP2_ON", 0))));
    }

    [Fact]
    public void IsAutopilotEngaged_is_null_until_both_are_read()
    {
        var def = new IniA330Definition();
        Assert.Null(def.IsAutopilotEngaged(SeededSimConnectCache.With()));
        Assert.Null(def.IsAutopilotEngaged(SeededSimConnectCache.With(("A330_AP1_ON", 0))));
        Assert.Null(def.IsAutopilotEngaged(SeededSimConnectCache.With(("A330_AP1_ON", 0), ("A330_AP2_ON", double.NaN))));
    }

    [Fact]
    public void The_retry_waits_for_the_state_to_read()
    {
        IAircraftDefinition def = new IniA330Definition();
        Assert.Equal(3000, def.AutopilotEngageRetryIntervalMs);
        Assert.True(def.AutopilotEngageWaitsForState);
        Assert.NotEqual(typeof(BaseAircraftDefinition),
            typeof(IniA330Definition).GetMethod(nameof(IAircraftDefinition.EngageAutopilot))!.DeclaringType);
    }
}

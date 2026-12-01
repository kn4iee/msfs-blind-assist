using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.Tests.FirstOfficer;

namespace MSFSBlindAssist.Tests;

/// <summary>A negative V/S or FPA is said with the plain hyphen-minus on every culture, never U+2212 (sv-SE's own
/// minus), in each sentence the FCU code builds from it ([CORE-21]).</summary>
public class A330FcuMinusSignTests
{
    private static A330FcuPlan Plan(string typed, bool fpa)
    {
        var plan = A330FcuEntry.Plan(A330FcuWindow.VerticalSpeed, typed, false, fpa, out string? error);
        Assert.NotNull(plan);
        Assert.Null(error);
        return plan!;
    }

    private static void Plain(string said, string expectedPart)
    {
        Assert.Contains(expectedPart, said);
        Assert.DoesNotContain('−', said);
    }

    [Fact]
    public void A_negative_VS_is_said_with_a_plain_minus_under_sv_SE() =>
        _ = TestCulture.Run("sv-SE", () =>
        {
            // the culture really does use the other minus, so the test can fail
            Assert.Equal("−", (-1).ToString().Substring(0, 1));

            var vs = Plan("-700", fpa: false);
            Plain(A330FcuEntry.Confirm(A330FcuWindow.VerticalSpeed, -700, vs), "-700");    // the read-back
            Plain(A330FcuEntry.Confirm(A330FcuWindow.VerticalSpeed, -1200, vs), "-700");   // the miss: what was written
            Plain(A330FcuEntry.Confirm(A330FcuWindow.VerticalSpeed, -1200, vs), "-1200");  // and what the dial shows
            Plain(A330FcuEntry.Say(A330FcuWindow.VerticalSpeed, -700, false, false), "-700");

            // the state words
            string state = A330FcuState.Describe(A330FcuWindow.VerticalSpeed,
                key => key == A330SharedKeys.FcuVs ? -700 : null);
            Assert.Equal("Vertical speed -700 feet per minute", state);
            Assert.DoesNotContain('−', state);

            // the FCU panel row
            var def = new IniA330Definition();
            def.GetVariables();
            def.OnDisplayPanelShown("test", SeededSimConnectCache.With((A330FcuState.VerticalSpeedDashed, 0)));
            Assert.True(def.TryGetDisplayOverride(A330SharedKeys.FcuVs, -700, out var row));
            Assert.Equal("Vertical speed -700 feet per minute", row);
            Assert.DoesNotContain('−', row);
            return 0;
        });

    [Fact]
    public void A_negative_FPA_is_said_with_a_plain_minus_under_sv_SE() =>
        _ = TestCulture.Run("sv-SE", () =>
        {
            var fpa = Plan("-2.5", fpa: true);
            Plain(A330FcuEntry.Confirm(A330FcuWindow.VerticalSpeed, -2.5, fpa), "-2.5");
            Plain(A330FcuEntry.Confirm(A330FcuWindow.VerticalSpeed, -4.0, fpa), "-2.5");
            Plain(A330FcuEntry.Say(A330FcuWindow.VerticalSpeed, -2.5, false, true), "-2.5");

            string state = A330FcuState.Describe(A330FcuWindow.VerticalSpeed, key => key switch
            {
                A330SharedKeys.MTrkfpa => 1,
                A330SharedKeys.FcuFpa => -2.5,
                _ => null,
            });
            Assert.Equal("Flight path angle -2.5 degrees", state);
            Assert.DoesNotContain('−', state);

            var def = new IniA330Definition();
            def.GetVariables();
            def.OnDisplayPanelShown("test", SeededSimConnectCache.With((A330SharedKeys.MTrkfpa, 1), (A330SharedKeys.FcuFpa, -2.5)));
            Assert.True(def.TryGetDisplayOverride(A330SharedKeys.FcuVs, 0, out var row));
            Assert.Equal("Flight path angle -2.5 degrees", row);
            Assert.DoesNotContain('−', row);
            return 0;
        });
}

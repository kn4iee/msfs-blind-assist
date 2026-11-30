using System;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using Xunit;
using S = MSFSBlindAssist.FirstOfficer.IniAirbus.IniAirbusStateEvaluator;

namespace MSFSBlindAssist.Tests.FirstOfficer;

public class IniAirbusGearConfirmationTests
{
    private static Func<string, double> Reader(double lever, double nose, double left, double right) => f =>
        f == IniAirbusKeys.GearLever ? lever
        : f == IniAirbusKeys.GearNose ? nose
        : f == IniAirbusKeys.GearLeft ? left
        : f == IniAirbusKeys.GearRight ? right
        : double.NaN;

    private static readonly double N = double.NaN;

    [Fact]
    public void Three_green_is_confirmed()
    {
        var r = Reader(1, 100, 96, 99);
        Assert.Equal(1.0, IniAirbusGearConfirmation.DownValue(r));
        Assert.Null(IniAirbusGearConfirmation.NotDownText(r));
        Assert.Equal(1.0, IniAirbusGearConfirmation.UpValue(Reader(0, 0, 2, 4.9)));
        Assert.Null(IniAirbusGearConfirmation.NotUpText(Reader(0, 0, 2, 4.9)));
    }

    [Fact]
    public void A_gear_in_transit_is_named()
    {
        var r = Reader(1, 100, 80, 100);
        Assert.Equal(0.0, IniAirbusGearConfirmation.DownValue(r));
        Assert.Equal("Left main gear not down", IniAirbusGearConfirmation.NotDownText(r));
        Assert.Equal("Nose gear not down, right main gear not down",
            IniAirbusGearConfirmation.NotDownText(Reader(1, 10, 100, 50)));
        Assert.Equal("Gear lever is up, nose gear not down, left main gear not down, right main gear not down",
            IniAirbusGearConfirmation.NotDownText(Reader(0, 0, 0, 0)));
        Assert.Equal(0.0, IniAirbusGearConfirmation.UpValue(Reader(0, 0, 50, 0)));
        Assert.Equal("Left main gear not up", IniAirbusGearConfirmation.NotUpText(Reader(0, 0, 50, 0)));
        Assert.Equal("Gear lever is down", IniAirbusGearConfirmation.NotUpText(Reader(1, 0, 0, 0)));
    }

    [Fact]
    public void An_unread_gear_is_not_confirmed()
    {
        foreach (var r in new[] { Reader(N, 100, 100, 100), Reader(1, N, 100, 100), Reader(1, 100, N, 100), Reader(1, 100, 100, N) })
        {
            Assert.True(double.IsNaN(IniAirbusGearConfirmation.DownValue(r)));
            Assert.True(double.IsNaN(IniAirbusGearConfirmation.UpValue(r)));
            Assert.Null(IniAirbusGearConfirmation.NotDownText(r));
            Assert.Null(IniAirbusGearConfirmation.NotUpText(r));
        }
    }

    [Fact]
    public void The_evaluator_publishes_the_class_fields_and_reads_unknown_with_no_data()
    {
        Assert.Equal(IniAirbusGearConfirmation.UpField, S.GearUp);
        Assert.Equal(IniAirbusGearConfirmation.DownField, S.GearDown);
        var s = new S(IniAirbusKeys.A330);
        Assert.True(double.IsNaN(s.GetValue(S.GearUp)));
        Assert.True(double.IsNaN(s.GetValue(S.GearDown)));
    }

    private static string? LiveOf(params (string Key, double V)[] seeds)
    {
        var s = new S(IniAirbusKeys.A330);
        s.SetSimConnect(SeededSimConnectCache.With(seeds));
        var item = IniAirbusChecklistDefinitions.Build(IniAirbusKeys.A330).Single(g => g.Id == "LANDING_CL")
            .Items.Single(i => i.Id == "LDC_MEMO_GEAR");
        return item.ReadLiveValue(s);
    }

    [Fact]
    public void The_gear_down_line_names_a_gear_not_down()
    {
        Assert.Equal("Left main gear not down", LiveOf(
            (IniAirbusKeys.GearLever, 1), (IniAirbusKeys.GearNose, 100), (IniAirbusKeys.GearLeft, 40), (IniAirbusKeys.GearRight, 100)));
        Assert.Equal("Three green", LiveOf(
            (IniAirbusKeys.GearLever, 1), (IniAirbusKeys.GearNose, 100), (IniAirbusKeys.GearLeft, 100), (IniAirbusKeys.GearRight, 100)));
    }

    [Fact]
    public void An_unread_gear_gives_no_live_value()
    {
        Assert.Null(LiveOf());
        Assert.Null(LiveOf((IniAirbusKeys.GearLever, 1), (IniAirbusKeys.GearNose, 100), (IniAirbusKeys.GearLeft, 100)));
    }

    [Fact]
    public void The_sentence_does_not_depend_on_the_culture()
    {
        // no percentage is spoken: the same words under a comma-decimal culture
        string? said = TestCulture.Run("de-DE", () => IniAirbusGearConfirmation.NotDownText(Reader(1, 100, 80.5, 100)));
        Assert.Equal("Left main gear not down", said);
    }
}

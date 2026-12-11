using MSFSBlindAssist.Aircraft.A330.Display;
using MSFSBlindAssist.Aircraft.A330.Ecam;
using Xunit;

namespace MSFSBlindAssist.Tests;

public class A330EwdTextTests
{
    private static A330Frame Fixture(string name)
    {
        string json = File.ReadAllText(Path.Combine(
            ClaudeContextBudgetTests.RepoRoot(), "tests", "MSFSBlindAssist.Tests", "A330", "Fixtures", name + ".json"));
        return A330ReaderProtocol.ParseFrame(json, 0) ?? throw new InvalidOperationException(name);
    }

    private static IReadOnlyList<string> Rows(string name) => A330EwdText.Rows(A330EwdPage.From(Fixture(name))!);

    private static A330Text Text(int order, float x, float baseline, string text, A330Rgb? colour = null) =>
        new(order, x, baseline, text, "A330_ecam_font", 26.4f, colour, new[] { x });

    private static IReadOnlyList<string> Rows(params A330Text[] texts) =>
        A330EwdText.Rows(A330EwdPage.From(new A330Frame(A330Gauge.Ewd, texts, true, 0, 0))!);

    private static readonly A330Rgb Amber = new(1f, 0.55f, 0f);
    private static readonly A330Rgb Cyan = new(0.4f, 0.859f, 1f);
    private static readonly A330Rgb White = new(1f, 1f, 1f);
    private static readonly A330Rgb Green = new(0.376f, 0.804f, 0.388f);

    [Fact]
    public void The_ground_fixtures_rows_read_as_the_display()
    {
        Assert.Equal(new[]
        {
            "Thrust limit: XX, XX", "EPR: XX, XX", "EGT: XX, XX", "FF: XX, XX LBS/H", "N3: XX, XX", "N1: XX, XX",
            "Upper left: XX", "Upper centre: XX",
            "FOB: 141260 LBS",
            "Left: SEAT BELTS", "Left: NO SMOKING",
            "Right: PARK BRK", "Right: N/WS DISC", "Right: APU BLEED",
        }, Rows("p08_ewd_ground_rr"));

        Assert.Equal(new[]
        {
            "Thrust limit: XX amber, XX amber", "Fuel flow unit: KG/H",
            "Upper left: XX amber", "Upper centre: XX amber", "Upper left: XX amber", "Upper right: XX amber",
            "Middle left: XX amber", "Centre: XX amber", "Middle left: XX amber", "Centre: XX amber",
            "Middle left: XX amber", "Centre: XX amber",
            "FOB: 48440 KG",
            "Left: FUEL ZFW ZFCG DISAGREE, amber", "Left: FMGC VALUES.........CONFIRM, cyan",
            "Right: PARK BRK, green", "Right: ELEC EXT PWR, green",
        }, Rows("p08_ewd_caution_ge"));
    }

    [Fact]
    public void The_running_engines_rows_read_as_the_display()
    {
        Assert.Equal(new[]
        {
            "Thrust limit: FLX, 1.528", "Flex temperature: 49°C", "EPR: 1.015, 1.015", "EGT: 396, 401",
            "FF: 1500, 1500 LBS/H", "N3: 57.6, 57.6", "N1: 22.7, 22.7", "Flaps: 1+F",
            "Centre: S", "Middle right: F",
            "FOB: 141140 LBS",
            "Left: SEAT BELTS", "Left: NO SMOKING", "Left: GND SPLRS ARMED",
            "Right: PARK BRK",
        }, Rows("p08_ewd_idle_rr"));
    }

    [Fact]
    public void A_normal_coloured_value_says_no_colour_and_another_does()
    {
        var rows = Rows("p08_ewd_caution_ge");
        Assert.Contains("FOB: 48440 KG", rows);          // green: the normal colour of a value
        Assert.Contains("Thrust limit: XX amber, XX amber", rows);
        Assert.DoesNotContain(rows, r => r.Contains("green") && !r.StartsWith("Right:"));
    }

    [Fact]
    public void White_and_cyan_are_normal_as_on_the_lower_ECAM_and_amber_is_not()
    {
        // one normal set for both displays (spec D8): green values, white labels, cyan units
        Assert.Equal(new[] { "Upper left: XX", "Left: none", "Right: none" }, Rows(Text(0, 10, 20, "XX", White)));
        Assert.Equal(new[] { "Upper left: XX", "Left: none", "Right: none" }, Rows(Text(0, 10, 20, "XX", Cyan)));
        Assert.Equal(new[] { "Upper left: XX amber", "Left: none", "Right: none" }, Rows(Text(0, 10, 20, "XX", Amber)));

        // an engine row and the fuel on board alike
        Assert.Equal(new[] { "Thrust limit: FLX", "FOB: 48440 KG", "Left: none", "Right: none" },
            Rows(Text(0, 687, 30, "FLX", Cyan), Text(1, 150, 493, "48440", White), Text(2, 246, 493, "KG", Cyan)));
        Assert.Equal(new[] { "Thrust limit: FLX amber", "FOB: 48440 amber KG", "Left: none", "Right: none" },
            Rows(Text(0, 687, 30, "FLX", Amber), Text(1, 150, 493, "48440", Amber), Text(2, 246, 493, "KG", Cyan)));

        // a message line says its colour whatever it is, green included
        Assert.Equal(new[] { "Left: SEAT BELTS, white", "Right: PARK BRK, green" },
            Rows(Text(0, 22, 557, "SEAT BELTS", White), Text(1, 528, 557, "PARK BRK", Green)));
    }

    [Fact]
    public void A_line_of_two_colours_says_each_colour()
    {
        Assert.Equal(new[] { "Left: T.O, white, AUTO BRK..........MAX, cyan", "Right: none" },
            Rows(Text(0, 22, 557, "T.O", White), Text(1, 120, 557, "AUTO BRK..........MAX", Cyan)));
    }

    [Fact]
    public void With_no_colour_no_colour_word_is_said()
    {
        Assert.Equal(new[] { "Left: T.O AUTO BRK..........MAX", "Right: none" },
            Rows(Text(0, 22, 557, "T.O"), Text(1, 120, 557, "AUTO BRK..........MAX")));
        Assert.Equal(new[] { "Upper left: XX", "Left: none", "Right: none" }, Rows(Text(0, 10, 20, "XX")));
        Assert.Equal(new[] { "Left: FUEL, amber", "Right: none" }, Rows(Text(0, 22, 557, "FUEL", Amber)));
    }

    [Fact]
    public void An_empty_area_says_none()
    {
        Assert.Equal(new[] { "Left: none", "Right: none" }, Rows());
        Assert.Equal("Right: none", Rows("p08_ewd_takeoff_memo_rr")[^1]);
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    public void Rows_are_the_same_under_de_DE(string culture)
    {
        foreach (string name in new[] { "p08_ewd_ground_rr", "p08_ewd_caution_ge", "p08_ewd_idle_rr", "p08_ewd_takeoff_memo_rr" })
        {
            var invariant = Rows(name);
            Assert.Equal(invariant, TestCulture.Run(culture, () => Rows(name)));
        }
        Assert.Contains("EPR: 1.015, 1.015", TestCulture.Run(culture, () => Rows("p08_ewd_idle_rr")));
    }
}

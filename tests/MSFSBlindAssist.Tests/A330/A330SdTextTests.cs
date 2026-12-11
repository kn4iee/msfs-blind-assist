using MSFSBlindAssist.Aircraft.A330.Display;
using MSFSBlindAssist.Aircraft.A330.Ecam;
using Xunit;

namespace MSFSBlindAssist.Tests;

/// <summary>Every lower ECAM fixture's whole listing, as the window shows it: the title, the page's lines top to bottom,
/// then the band every page shares. Each listing was read against its fixture's texts, row by row. The active page is
/// the number INI_ECAM_ACTIVE_PAGE read with the page showing.</summary>
public class A330SdTextTests
{
    private static A330Frame Fixture(string name)
    {
        string json = File.ReadAllText(Path.Combine(
            ClaudeContextBudgetTests.RepoRoot(), "tests", "MSFSBlindAssist.Tests", "A330", "Fixtures", name + ".json"));
        return A330ReaderProtocol.ParseFrame(json, 0) ?? throw new InvalidOperationException(name);
    }

    private static IReadOnlyList<string> Rows(string name, int activePage) =>
        A330SdText.Rows(A330SdPage.From(Fixture(name), activePage) ?? throw new InvalidOperationException(name + " gave no page"));

    public static TheoryData<string, int, string[]> Listings => new()
    {
        {
            "p08_sd_apu", 9, new[]
            {
                "APU",
                "APU generator load: 34",
                "APU generator voltage: 116",
                "APU generator frequency: 400",
                "APU bleed pressure: 35",
                "APU N: 100",
                "Centre: FLAP OPEN",
                "APU EGT: 450",
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7",
            }
        },
        {
            "p08_sd_apu_ge", 9, new[]
            {
                "APU",
                "APU bleed pressure: XX amber",
                "APU N: XX amber",
                "APU EGT: XX amber",
                "TAT °C: +18", "SAT °C: +18", "UTC: 17:07", "GW KG: 170580", "CG %: 27.0",
            }
        },
    };

    [Theory]
    [MemberData(nameof(Listings))]
    public void Each_page_lists_as_the_display_draws_it(string fixture, int activePage, string[] expected)
    {
        Assert.Equal(expected, Rows(fixture, activePage));
        // the display's own characters: no culture reaches a row
        Assert.Equal(expected, TestCulture.Run("de-DE", () => Rows(fixture, activePage)));
        Assert.Equal(expected, TestCulture.Run("sv-SE", () => Rows(fixture, activePage)));
    }

    [Fact]
    public void A_page_with_no_title_text_lists_no_title_row()
    {
        var page = new A330SdPage(null, "", new[] { "Upper left: 23" }, new[] { "TAT °C: +6" });
        Assert.Equal(new[] { "Upper left: 23", "TAT °C: +6" }, A330SdText.Rows(page));
    }
}

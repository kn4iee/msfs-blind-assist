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

    // Every page but STATUS ends its lines with this row: the values it draws only as symbols are not read.
    private const string Symbols = "Not read: values shown as symbols";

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
                Symbols,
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
                Symbols,
                "TAT °C: +18", "SAT °C: +18", "UTC: 17:07", "GW KG: 170580", "CG %: 27.0",
            }
        },
        {
            "p08_sd_eng", 1, new[]
            {
                "ENGINE",
                "N2: XX, XX",
                "Fuel used: 0, 0 LBS",
                "Oil quantity: XX, XX",
                "Oil pressure: XX, XX",
                "Oil temperature: XX, XX",
                "N1 vibration: XX, XX",
                "N2 vibration: XX, XX",
                "N3 vibration: XX, XX",
                "Lower left: XX", "Lower centre: XX",
                "Lower left: 0", "Lower right: 350",
                Symbols,
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7",
            }
        },
        {
            "p08_sd_eng_running", 1, new[]
            {
                "ENGINE",
                "N2: 94.5, 94.5",
                "Fuel used: 610, 560 LBS",
                "Oil quantity: 17.6, 18.9",
                "Oil pressure: 99, 99",
                "Oil temperature: 48, 45",
                "N1 vibration: 1.3, 1.3",
                "N2 vibration: 0.9, 0.9",
                "N3 vibration: 0.8, 0.8",
                "Lower left: 0", "Lower right: 350",
                Symbols,
                "TAT °C: +10", "SAT °C: +6", "UTC: 13:04", "GW LBS: 453980", "CG %: 24.7",
            }
        },
        {
            // the GE layout: no value is named (the names were measured on the Rolls-Royce layout only)
            "p08_sd_eng_ge", 1, new[]
            {
                "ENGINE",
                "Upper centre: 0", "Upper centre: 0",
                "Upper centre: KG",
                "Upper left: XX amber", "Upper right: XX amber",
                "Middle left: XX amber", "Middle right: XX amber",
                "Middle left: XX amber", "Middle right: XX amber",
                "Middle left: XX amber", "Middle right: XX amber",
                "Middle left: XX amber", "Middle right: XX amber",
                "Lower left: XX amber", "Lower centre: XX amber",
                "Lower left: 0", "Lower right: 350",
                Symbols,
                "TAT °C: +18", "SAT °C: +18", "UTC: 17:06", "GW KG: 170580", "CG %: 27.0",
            }
        },
        {
            // HYD draws no title: the key's name
            "p08_sd_hyd", 2, new[]
            {
                "HYD",
                "Upper centre: BLUE", "Upper centre: YELLOW",
                "Upper left: GREEN", "Upper right: GREEN",
                "Upper centre: 0", "Upper centre: 0",
                "Upper left: 0",
                "Middle right: RAT",
                "Middle left: LO", "Centre: LO", "Centre: LO", "Middle right: LO",
                Symbols,
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7",
            }
        },
        {
            "p08_sd_elac", 3, new[]
            {
                "ELEC AC",
                "Middle left: 0%", "APU generator load: 32", "Middle right: 0%",
                "Middle left: 0 V", "APU generator voltage: 116", "Middle right: 0 V",
                "Middle left: 0 HZ", "APU generator frequency: 400", "Middle right: 0 HZ",
                "Lower left: EXT B", "Lower centre: EXT A",
                "IDG temperature: 12, 12",
                Symbols,
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7",
            }
        },
        {
            // The batteries' V and the TRs' A are drawn inside their values' x ranges: a named text joins the cluster of
            // its own name just before it (its unit).
            "p08_sd_eldc", 4, new[]
            {
                "ELEC DC",
                "Battery 1 voltage: 28 V", "Battery 2 voltage: 28 V", "APU battery voltage: 27 V",
                "Middle left: 0 A", "Centre: 0 A", "Middle right: 0 A",
                "Lower left: 28 V", "Lower left: 28 V", "Lower centre: 28 V", "Lower right: 28 V",
                "TR 1 current: 63 A", "Lower left: 23 A", "TR 2 current: 75 A", "Lower right: 0 A",
                Symbols,
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7",
            }
        },
        {
            "p08_sd_bleed", 5, new[]
            {
                "BLEED",
                "Upper left: 17", "Upper right: 17",
                "Pack temperature: 179, 181",
                "Centre: GND",
                "Middle left: 16", "Middle right: 14",
                "Middle left: 155", "Middle right: 160",
                "Centre: APU",
                Symbols,
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7",
            }
        },
        {
            // COND draws no title: the key's name
            "p08_sd_cond", 6, new[]
            {
                "COND",
                "Upper left: 23", "Upper left: 23", "Upper centre: 23", "Upper centre: 23", "Upper centre: 23",
                "Upper right: 23", "Upper right: 23",
                "Upper left: 20", "Upper left: 21", "Upper centre: 21", "Upper centre: 20", "Upper centre: 22",
                "Upper right: 19", "Upper right: 19",
                "Centre: 23", "Middle right: 23",
                "Lower left: 16", "Lower right: 18",
                Symbols,
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7",
            }
        },
        {
            // the landing elevation is drawn just after AUTO: a named text starts its own cluster
            "p08_sd_press", 7, new[]
            {
                "CAB PRESS",
                "Upper centre: AUTO", "Landing elevation: 1000",
                "Upper centre: 0",
                "Upper left: 0.0", "Cabin altitude: 360",
                "Middle left: SYS 1",
                "Centre: FWD", "Middle right: AFT",
                "Lower left: PACK 1", "Lower right: PACK 2",
                Symbols,
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7",
            }
        },
        {
            "p08_sd_fuel", 8, new[]
            {
                "FUEL",
                "Upper left: 1", "Upper right: 2",
                "Upper left: 0", "Upper right: 0",
                "Upper centre: 0",
                "Upper centre: LBS",
                "Middle left: 1200", "Centre: 1200",
                "Middle left: 6320", "Middle right: 6320",
                "Middle left: 61640", "Centre: 0", "Middle right: 61700",
                "Middle left: 6", "Middle left: 6", "Middle right: 6",
                "Lower left: 0 LBS/MIN",
                "Lower centre: 5290", "Lower centre: 6",
                "FOB: 141240 LBS",
                Symbols,
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:52", "GW LBS: 455220", "CG %: 24.7",
            }
        },
        {
            // the spoiler digits 1 to 6 stand apart (their gaps 1.5-1.6 of a character); 4.0 and UP too (1.7)
            "p08_sd_fctl", 10, new[]
            {
                "F/CTL",
                "Upper centre: GBY",
                "Upper centre: 2", "Upper centre: 1", "Upper centre: 1", "Upper centre: 2",
                "Upper left: 4", "Upper left: 3", "Upper centre: 3", "Upper right: 4",
                "Upper left: 6", "Upper left: 5", "Upper right: 5", "Upper right: 6",
                "Upper centre: 1", "Upper centre: 1",
                "Upper centre: 2", "Upper centre: 2",
                "Centre: 3",
                "Middle left: YG", "Middle left: GB", "Middle right: GB", "Middle right: YG",
                "Centre: B Y",
                "Centre: 4.0", "Centre: UP",
                "Centre: GBY",
                "Lower left: BG", "Lower right: GY",
                Symbols,
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:52", "GW LBS: 455220", "CG %: 24.7",
            }
        },
        {
            // with the doors closed the page draws one value and its unit, and no other text
            "p08_sd_door", 11, new[]
            {
                "DOOR/OXY",
                "Upper right: 1500 PSI",
                Symbols,
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7",
            }
        },
        {
            // the title is drawn below the spoiler digits
            "p08_sd_wheel", 12, new[]
            {
                "WHEEL",
                "Upper centre: 2", "Upper centre: 1", "Upper centre: 1", "Upper centre: 2",
                "Upper left: 4", "Upper left: 3", "Upper centre: 3", "Upper right: 4",
                "Upper left: 6", "Upper left: 5", "Upper right: 5", "Upper right: 6",
                "Upper centre: 180", "Upper centre: 180",
                "Middle left: 15", "Middle left: 15", "Middle right: 15", "Middle right: 15",
                "Middle left: 210", "Middle left: 210", "Middle right: 210", "Middle right: 210",
                "Lower left: 15", "Lower left: 15", "Lower right: 15", "Lower right: 15",
                "Lower left: 210", "Lower left: 210", "Lower right: 210", "Lower right: 210",
                Symbols,
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:52", "GW LBS: 455220", "CG %: 24.7",
            }
        },
        {
            "p08_sd_wheel_running", 12, new[]
            {
                "WHEEL",
                "Upper centre: 180", "Upper centre: 180",
                "Middle left: 20", "Middle left: 20", "Middle right: 20", "Middle right: 20",
                "Middle left: 210", "Middle left: 210", "Middle right: 210", "Middle right: 210",
                "Lower left: 20", "Lower left: 20", "Lower right: 20", "Lower right: 20",
                "Lower left: 210", "Lower left: 210", "Lower right: 210", "Lower right: 210",
                Symbols,
                "TAT °C: +7", "SAT °C: +7", "UTC: 13:03", "GW LBS: 454400", "CG %: 24.7",
            }
        },
        {
            // shown by itself in the climb
            "p08_sd_cruise", 13, new[]
            {
                "CRUISE",
                "Upper left: 1280", "Upper centre: 1280",
                "Upper centre: 2500",
                "Upper centre: LBS",
                "Oil quantity: 17, 18",
                "N1 vibration: 1.3, 1.3",
                "N2 vibration: 0.9, 0.9",
                "Centre: AUTO", "Landing elevation: 1000",
                "Cabin differential pressure: 2.4",
                "Cabin vertical speed: 240",
                "Lower left: 23", "Lower left: 23", "Lower left: 23", "Lower centre: 23",
                "Lower centre: 23", "Cabin altitude: 1180",
                Symbols,
                "TAT °C: +2", "SAT °C: -5", "UTC: 13:07", "GW LBS: 452640", "CG %: 24.8",
            }
        },
        {
            // nothing to report; STATUS has no symbols row
            "p08_sd_sts", 14, new[]
            {
                "STATUS",
                "Centre: NORMAL",
                "TAT °C: +6", "SAT °C: +6", "UTC: 12:52", "GW LBS: 455220", "CG %: 24.7",
            }
        },
    };

    [Fact]
    public void Every_fixture_has_its_listing()
    {
        var listed = Listings.Select(row => (string)row[0]).ToHashSet();
        var fixtures = Directory.GetFiles(Path.Combine(ClaudeContextBudgetTests.RepoRoot(), "tests", "MSFSBlindAssist.Tests", "A330", "Fixtures"), "p08_sd_*.json")
            .Select(Path.GetFileNameWithoutExtension).ToHashSet();
        Assert.Equal(18, listed.Count);
        Assert.Equal(fixtures.Order(), listed.Order());
    }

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

using MSFSBlindAssist.Aircraft.A330.Display;
using MSFSBlindAssist.Aircraft.A330.Ecam;
using Xunit;

namespace MSFSBlindAssist.Tests;

/// <summary>The lower ECAM's page model: its title, a frame of the page before, its lines, colours and band. The page
/// numbers are those INI_ECAM_ACTIVE_PAGE read with each page showing (ENG 1 ... APU 9 ... STATUS 14).</summary>
public class A330SdPageTests
{
    private static A330Frame Fixture(string name)
    {
        string json = File.ReadAllText(Path.Combine(
            ClaudeContextBudgetTests.RepoRoot(), "tests", "MSFSBlindAssist.Tests", "A330", "Fixtures", name + ".json"));
        return A330ReaderProtocol.ParseFrame(json, 0) ?? throw new InvalidOperationException(name);
    }

    private static A330SdPage Page(string name, int activePage) =>
        A330SdPage.From(Fixture(name), activePage) ?? throw new InvalidOperationException(name + " gave no page");

    /// <summary>A constructed text: the ECAM font's characters step 17 at size 26.4 (as the band's are drawn).</summary>
    private static A330Text Text(int order, float x, float baseline, string text, float size = 26.4f, A330Rgb? colour = null) =>
        new(order, x, baseline, text, "A330_ecam_font", size, colour,
            Enumerable.Range(0, text.Length).Select(i => x + 17f * i).ToArray());

    private static A330SdPage Sd(int activePage, params A330Text[] texts) =>
        A330SdPage.From(new A330Frame(A330Gauge.Sd, texts, true, 0, 0), activePage)!;

    private static readonly A330Rgb Amber = new(1f, 0.55f, 0f);
    private static readonly A330Rgb Green = new(0.376f, 0.804f, 0.388f);
    private static readonly A330Rgb Red = new(1f, 0f, 0f);

    // The row that ends every page's lines but STATUS's: the values it draws only as symbols are not read.
    private const string Symbols = "Not read: values shown as symbols";

    /// <summary>Each page's title as the display draws it, null for HYD and COND (they draw none).</summary>
    private static string? DrawnTitle(A330SdPageId id) => id switch
    {
        A330SdPageId.Eng => "ENGINE", A330SdPageId.Hyd => null, A330SdPageId.ElecAc => "ELEC AC", A330SdPageId.ElecDc => "ELEC DC",
        A330SdPageId.Bleed => "BLEED", A330SdPageId.Cond => null, A330SdPageId.Press => "CAB PRESS", A330SdPageId.Fuel => "FUEL",
        A330SdPageId.Apu => "APU", A330SdPageId.Fctl => "F/CTL", A330SdPageId.Door => "DOOR/OXY", A330SdPageId.Wheel => "WHEEL",
        A330SdPageId.Cruise => "CRUISE", A330SdPageId.Status => "STATUS",
        _ => throw new ArgumentOutOfRangeException(nameof(id)),
    };

    [Fact]
    public void Every_page_but_STATUS_says_once_that_its_symbols_are_not_read()
    {
        // after the page's own rows, before the band
        var apu = Page("p08_sd_apu", 9);
        Assert.Equal(Symbols, apu.Lines[^1]);
        Assert.Single(apu.Lines, l => l == Symbols);
        var rows = A330SdText.Rows(apu);
        Assert.Equal("TAT °C: +6", rows[rows.ToList().IndexOf(Symbols) + 1]);

        // every page but STATUS, a page with no text of its own too
        foreach (var id in Enum.GetValues<A330SdPageId>())
        {
            var texts = DrawnTitle(id) is { } title ? new[] { Text(0, 351, 45, title, 35f) } : Array.Empty<A330Text>();
            var lines = Sd((int)id, texts).Lines;
            if (id == A330SdPageId.Status) Assert.Empty(lines);
            else Assert.Equal(new[] { Symbols }, lines);
        }
        Assert.DoesNotContain(Symbols, Page("p08_sd_sts", 14).Lines);

        // not on a frame of the page before (the title alone), nor while no page is known
        Assert.Empty(Page("p08_sd_apu", 5).Lines);
        Assert.DoesNotContain(Symbols, Page("p08_sd_apu", 0).Lines);
        Assert.DoesNotContain(Symbols, Sd(0, Text(0, 121, 182, "23")).Lines);
    }

    [Fact]
    public void The_title_is_known_by_its_words_not_its_size()
    {
        // APU N and APU EGT are drawn at size 34.5, as big as a title: they are values
        var apu = Page("p08_sd_apu", 9);
        Assert.Equal(A330SdPageId.Apu, apu.Page);
        Assert.Equal("APU", apu.Title);
        Assert.Contains("APU N: 100", apu.Lines);
        Assert.Contains("APU EGT: 450", apu.Lines);
        Assert.DoesNotContain(apu.Lines, l => l.EndsWith(": APU", StringComparison.Ordinal));

        // a big number is no title, even where titles are drawn
        var big = Sd(0, Text(0, 351, 45, "100", 35f));
        Assert.Equal("", big.Title);
        Assert.Equal(new[] { "Upper centre: 100" }, big.Lines);

        // a title word drawn small (the BLEED page's APU) or low is no title
        var small = Sd(0, Text(0, 368, 489, "APU", 20f), Text(1, 22, 200, "ENGINE", 35f));
        Assert.Equal("", small.Title);
        Assert.Equal(new[] { "Upper left: ENGINE", "Centre: APU" }, small.Lines);
    }

    [Fact]
    public void HYD_and_COND_take_their_key_names()
    {
        var hyd = Page("p08_sd_hyd", 2);
        Assert.Equal(A330SdPageId.Hyd, hyd.Page);
        Assert.Equal("HYD", hyd.Title);
        Assert.Equal("Upper centre: BLUE", hyd.Lines[0]);

        var cond = Page("p08_sd_cond", 6);
        Assert.Equal(A330SdPageId.Cond, cond.Page);
        Assert.Equal("COND", cond.Title);
        Assert.Equal("Upper left: 23", cond.Lines[0]);

        // they draw no title, so a frame with a title is the page before's
        Assert.Equal(new[] { "HYD" }, A330SdText.Rows(Page("p08_sd_apu", 2)));
        Assert.Equal(new[] { "COND" }, A330SdText.Rows(Page("p08_sd_apu", 6)));
        // and the HYD page, untitled, is the page before while a titled page is wanted
        Assert.Equal(new[] { "APU" }, A330SdText.Rows(Page("p08_sd_hyd", 9)));
        // while the untitled HYD frame stays up after the COND key, its texts are listed under COND: nothing tells
        // the two untitled pages apart
        Assert.Equal("COND", Page("p08_sd_hyd", 6).Title);
    }

    [Fact]
    public void A_frame_of_the_page_before_lists_the_new_title_alone()
    {
        // the BLEED key pressed: the page variable reads 5 while the display still draws the APU page
        var before = Page("p08_sd_apu", 5);
        Assert.Equal(A330SdPageId.Bleed, before.Page);
        Assert.Equal("BLEED", before.Title);
        Assert.Empty(before.Lines);
        Assert.Empty(before.Permanent);
        Assert.Equal(new[] { "BLEED" }, A330SdText.Rows(before));

        // a frame with no title text while a titled page is wanted is a frame of the page before too
        var untitled = Sd(9, Text(0, 121, 182, "23"), Text(1, 136, 700, "+6"));
        Assert.Equal(new[] { "APU" }, A330SdText.Rows(untitled));
    }

    [Fact]
    public void An_unknown_page_reads_without_names()
    {
        foreach (int unknown in new[] { 0, 15, -1 })
        {
            var page = Page("p08_sd_apu", unknown);
            Assert.Null(page.Page);
            Assert.Equal("APU", page.Title);   // the frame's own title text
            Assert.Equal(new[]
            {
                "Upper left: 34", "Upper left: 116", "Upper left: 400", "Upper right: 35",
                "Middle left: 100", "Centre: FLAP OPEN", "Lower left: 450",
            }, page.Lines);
            Assert.Equal(new[] { "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7" }, page.Permanent);
        }

        // no title text: no title row
        var untitled = Sd(0, Text(0, 121, 182, "23"));
        Assert.Equal(new[] { "Upper left: 23" }, A330SdText.Rows(untitled));
    }

    [Fact]
    public void A_value_and_its_unit_are_one_cluster_and_wheel_digits_are_not()
    {
        // a value and its unit (gaps 0.1-1.2 of a character), a label and its number (0.8-1.1)
        Assert.Contains("Upper right: 1500 PSI", Page("p08_sd_door", 11).Lines);
        var fuel = Page("p08_sd_fuel", 8);
        Assert.Contains("FOB: 141240 LBS", fuel.Lines);
        Assert.Contains("Lower left: 0 LBS/MIN", fuel.Lines);
        var press = Page("p08_sd_press", 7);
        Assert.Contains("Middle left: SYS 1", press.Lines);
        Assert.Contains("Lower left: PACK 1", press.Lines);
        Assert.Contains("Lower left: EXT B", Page("p08_sd_elac", 3).Lines);

        // the spoiler digits (1.5-1.6) stand apart
        Assert.Equal(new[] { "Upper centre: 2", "Upper centre: 1", "Upper centre: 1", "Upper centre: 2" },
            Page("p08_sd_wheel", 12).Lines.Take(4));

        // a named value starts its own cluster after a text of another name or of none: the landing elevation is drawn
        // just after AUTO
        Assert.Equal(new[] { "Upper centre: AUTO", "Landing elevation: 1000" }, press.Lines.Take(2));

        // the boundary: "28" ends at 134 with an advance of 17, so a gap of 21.25 (1.25 of it) joins and more does not
        Assert.Equal(new[] { "Upper left: 28 V" }, Sd(0, Text(0, 100, 200, "28"), Text(1, 155.25f, 200, "V")).Lines);
        Assert.Equal(new[] { "Upper left: 28", "Upper left: V" }, Sd(0, Text(0, 100, 200, "28"), Text(1, 155.5f, 200, "V")).Lines);
    }

    [Fact]
    public void A_unit_drawn_inside_its_values_range_joins_it()
    {
        // the batteries' V and the TRs' A are drawn inside their values' x ranges: a named text joins the cluster
        // before it when that cluster has the same name and the gap is small (it is that value's unit)
        var eldc = Page("p08_sd_eldc", 4);
        Assert.Equal(new[] { "Battery 1 voltage: 28 V", "Battery 2 voltage: 28 V", "APU battery voltage: 27 V" }, eldc.Lines.Take(3));
        Assert.Contains("TR 1 current: 63 A", eldc.Lines);
        Assert.Contains("TR 2 current: 75 A", eldc.Lines);
        Assert.DoesNotContain(eldc.Lines, l => l.EndsWith(", V", StringComparison.Ordinal) || l.EndsWith(", A", StringComparison.Ordinal));

        // two values of one name far apart stay two values
        Assert.Contains("IDG temperature: 12, 12", Page("p08_sd_elac", 3).Lines);

        // constructed on the APU page (APU N: baseline 450, x 150-300): "100" ends at 211, so "%" at 215 joins it and
        // "%" at 240 (gap 29, over 1.25 of 17) is a second value
        Assert.Equal(new[] { "APU N: 100 %", Symbols }, Sd(9, Text(0, 351, 45, "APU", 35f), Text(1, 160, 450, "100"), Text(2, 215, 450, "%")).Lines);
        Assert.Equal(new[] { "APU N: 100, %", Symbols }, Sd(9, Text(0, 351, 45, "APU", 35f), Text(1, 160, 450, "100"), Text(2, 240, 450, "%")).Lines);
    }

    [Fact]
    public void An_amber_value_says_its_colour_and_a_green_one_does_not()
    {
        var ge = Page("p08_sd_apu_ge", 9);
        Assert.Equal(new[] { "APU bleed pressure: XX amber", "APU N: XX amber", "APU EGT: XX amber", Symbols }, ge.Lines);
        // the band's values green and the unit cyan: their normal colours, no word
        Assert.Equal(new[] { "TAT °C: +18", "SAT °C: +18", "UTC: 17:07", "GW KG: 170580", "CG %: 27.0" }, ge.Permanent);
        Assert.DoesNotContain(A330SdText.Rows(ge), r => r.Contains("green") || r.Contains("white") || r.Contains("cyan"));

        // an unnamed text not in a normal colour says its colour; one in white does not
        var coloured = Sd(0, Text(0, 436, 487, "FLAP OPEN", colour: Amber), Text(1, 22, 600, "LO", colour: new A330Rgb(1f, 1f, 1f)),
            Text(2, 136, 700, "+6", colour: Red), Text(3, 583, 700, "455220", colour: Green));
        Assert.Equal(new[] { "Centre: FLAP OPEN amber", "Lower left: LO" }, coloured.Lines);
        Assert.Equal(new[] { "TAT °C: +6 red", "GW: 455220" }, coloured.Permanent);

        // a frame with no colour says no colour word anywhere
        Assert.DoesNotContain(A330SdText.Rows(Page("p08_sd_apu", 9)), r => r.Contains("amber") || r.Contains("green"));
    }

    [Fact]
    public void The_permanent_band_reads_as_the_Fenix_window_does()
    {
        // the Fenix SD window's rows ("TAT °C", "SAT °C", "UTC", "GW <unit>"), with the A330's centre of gravity added
        Assert.Equal(new[] { "TAT °C: +6", "SAT °C: +6", "UTC: 12:51", "GW LBS: 455220", "CG %: 24.7" },
            Page("p08_sd_apu", 9).Permanent);

        // each row only when its text is there; the gross weight with no unit drawn; the hour without its minute is no
        // time and reads with its place; another band text reads with its place, after the band's rows
        var band = Sd(0, Text(0, 136, 700, "+6"), Text(1, 583, 700, "455220"), Text(2, 331, 731, "12"),
            Text(3, 617, 731, "24.7"), Text(4, 400, 760, "X"));
        Assert.Equal("", band.Title);
        Assert.Empty(band.Lines);
        Assert.Equal(new[] { "TAT °C: +6", "GW: 455220", "CG %: 24.7", "Lower centre: 12", "Lower centre: X" }, band.Permanent);
    }

    [Fact]
    public void The_ENG_names_apply_only_on_the_RR_layout()
    {
        string[] engNames = { "N2", "Fuel used", "Oil quantity", "Oil pressure", "Oil temperature", "N1 vibration", "N2 vibration", "N3 vibration" };

        var rr = Page("p08_sd_eng_running", 1);
        Assert.Contains("N2: 94.5, 94.5", rr.Lines);
        Assert.Contains("N3 vibration: 0.8, 0.8", rr.Lines);

        // the GE layout draws no N3 vibration: its values read with their places
        var ge = Page("p08_sd_eng_ge", 1);
        Assert.DoesNotContain(ge.Lines, l => engNames.Any(n => l.StartsWith(n + ":", StringComparison.Ordinal)));
        Assert.Contains("Upper centre: KG", ge.Lines);
        Assert.Contains("Upper left: XX amber", ge.Lines);

        // the Rolls-Royce frame without its N3 vibration values reads as the GE one does
        var fixture = Fixture("p08_sd_eng");
        var noN3 = A330SdPage.From(fixture with { Texts = fixture.Texts.Where(t => t.Baseline != 510).ToList() }, 1)!;
        Assert.DoesNotContain(noN3.Lines, l => engNames.Any(n => l.StartsWith(n + ":", StringComparison.Ordinal)));
        Assert.Equal(new[] { "Upper left: XX", "Upper centre: XX" }, noN3.Lines.Take(2));
        Assert.Contains("Upper centre: LBS", noN3.Lines);
    }

    [Fact]
    public void A_self_test_frame_is_listed_whole_with_no_title_and_no_names()
    {
        // Constructed: no capture of the system display's self test exists. A title word drawn as a title, a value where
        // the APU page names APU N, and the band.
        var texts = new[]
        {
            Text(0, 200, 380, "SELF TEST IN PROGRESS"), Text(1, 260, 420, "MAX 40 SECONDS"),
            Text(2, 351, 45, "APU", 35f), Text(3, 160, 450, "100"), Text(4, 136, 700, "+6"),
        };
        string[] lines = { "Upper centre: APU", "Middle left: SELF TEST IN PROGRESS", "Centre: MAX 40 SECONDS", "Middle left: 100" };

        // whatever page the variable says: no title row, no names, no symbols row, and never the page before's title
        // alone (the BLEED page wanted while APU is drawn)
        foreach (int page in new[] { 9, 5, 2, 14, 0 })
        {
            var sd = Sd(page, texts);
            Assert.Equal("", sd.Title);
            Assert.Equal(lines, sd.Lines);
            Assert.Equal(new[] { "TAT °C: +6" }, sd.Permanent);
            Assert.Equal(lines.Append("TAT °C: +6"), A330SdText.Rows(sd));
        }
    }

    [Fact]
    public void Every_page_number_gives_a_page_with_a_title()
    {
        // every page the variable can name has a title (drawn, or its key's name), on a frame of any page or of none
        var frames = new[] { Fixture("p08_sd_apu"), Fixture("p08_sd_hyd"), new A330Frame(A330Gauge.Sd, Array.Empty<A330Text>(), true, 0, 0) };
        foreach (var id in Enum.GetValues<A330SdPageId>())
        {
            foreach (var frame in frames)
            {
                var page = A330SdPage.From(frame, (int)id);
                Assert.NotNull(page);
                Assert.Equal(id, page.Page);
                Assert.NotEqual("", page.Title);
            }
        }
    }

    [Fact]
    public void An_incomplete_frame_gives_no_page()
    {
        Assert.Null(A330SdPage.From(Fixture("p08_sd_apu") with { Complete = false, Missing = 3 }, 9));
    }

    [Fact]
    public void A_frame_of_another_display_gives_no_page()
    {
        Assert.Null(A330SdPage.From(Fixture("p08_sd_apu") with { Gauge = A330Gauge.Ewd }, 9));
    }

    [Fact]
    public void The_label_table_names_only_where_it_was_measured()
    {
        Assert.Equal("APU N", A330SdLabels.NameAt(A330SdPageId.Apu, 228, 450));
        Assert.Equal("APU N", A330SdLabels.NameAt(A330SdPageId.Apu, 150, 458));   // lower bound and 8 px kept
        Assert.Null(A330SdLabels.NameAt(A330SdPageId.Apu, 300, 450));              // upper bound left out
        Assert.Null(A330SdLabels.NameAt(A330SdPageId.Apu, 228, 459));              // 9 px off
        Assert.Null(A330SdLabels.NameAt(A330SdPageId.Bleed, 228, 450));            // another page
        Assert.Equal("APU generator frequency", A330SdLabels.NameAt(A330SdPageId.Apu, 153, 234));
        Assert.Equal("APU bleed pressure", A330SdLabels.NameAt(A330SdPageId.Apu, 540, 237));
    }
}

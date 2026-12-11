using MSFSBlindAssist.Aircraft.A330.Display;
using MSFSBlindAssist.Aircraft.A330.Ecam;
using Xunit;

namespace MSFSBlindAssist.Tests;

public class A330EwdPageTests
{
    private static A330Frame Fixture(string name)
    {
        string json = File.ReadAllText(Path.Combine(
            ClaudeContextBudgetTests.RepoRoot(), "tests", "MSFSBlindAssist.Tests", "A330", "Fixtures", name + ".json"));
        return A330ReaderProtocol.ParseFrame(json, 0) ?? throw new InvalidOperationException(name);
    }

    private static A330EwdPage Page(string name) =>
        A330EwdPage.From(Fixture(name)) ?? throw new InvalidOperationException(name + " gave no page");

    private static A330Text Text(int order, float x, float baseline, string text, A330Rgb? colour = null) =>
        new(order, x, baseline, text, "A330_ecam_font", 26.4f, colour, new[] { x });

    private static A330Frame Ewd(params A330Text[] texts) => new(A330Gauge.Ewd, texts, true, 0, 0);

    /// <summary>A constructed text with every character's x, spaces included (the E/WD's upper font steps about 18).</summary>
    private static A330Text Spaced(int order, float x, float baseline, string text, float step = 18f) =>
        new(order, x, baseline, text, "A330_ecam_font", 28.4f, null, Enumerable.Range(0, text.Length).Select(i => x + step * i).ToArray());

    private static string[] Rows(IEnumerable<A330EcamLine> lines) => lines.Select(l => $"{l.Line}|{l.Colour}|{l.IsItem}|{l.Text}").ToArray();

    [Fact]
    public void The_ground_fixture_has_its_memos_on_the_left_and_right_as_measured()
    {
        foreach (string culture in new[] { "en-US", "de-DE" })
        {
            var rr = TestCulture.Run(culture, () => Page("p08_ewd_ground_rr"));
            Assert.Equal(new[] { "0||False|SEAT BELTS", "1||False|NO SMOKING" }, Rows(rr.Left));
            Assert.Equal(new[] { "0||False|PARK BRK", "1||False|N/WS DISC", "2||False|APU BLEED" }, Rows(rr.Right));

            var ge = TestCulture.Run(culture, () => Page("p02_ewd_ground"));
            Assert.Equal(new[] { "0|green|False|IR IN ALIGN 2 MN" }, Rows(ge.Left));
            Assert.Equal(new[] { "0|green|False|PARK BRK", "1|green|False|ELEC EXT PWR" }, Rows(ge.Right));
        }
    }

    [Fact]
    public void A_caution_line_is_amber_and_in_the_left_area()
    {
        var page = Page("p08_ewd_caution_ge");
        Assert.Equal(new[] { "0|amber|False|FUEL ZFW ZFCG DISAGREE", "1|cyan|True|FMGC VALUES.........CONFIRM" }, Rows(page.Left));
        Assert.Equal(new[] { "0|green|False|PARK BRK", "1|green|False|ELEC EXT PWR" }, Rows(page.Right));
    }

    [Fact]
    public void A_warning_line_is_red()
    {
        // Constructed: no coloured red E/WD capture exists, so the APU FIRE fixture's message texts get red here.
        var red = new A330Rgb(1f, 0f, 0f);
        var fixture = Fixture("p08_ewd_apu_fire_rr");
        var coloured = fixture with
        {
            Texts = fixture.Texts.Select(t => t.Baseline >= 530 ? t with { Colour = red } : t).ToList()
        };
        var page = A330EwdPage.From(coloured)!;
        Assert.Equal(new[]
        {
            "0|red|False|APU FIRE", "1|red|True|APU FIRE P/B...........PUSH",
            "2|red|True|AGENT AFTER 10S.......DISCH", "3|red|True|AGENT.................DISCH",
        }, Rows(page.Left));
    }

    [Fact]
    public void With_no_colour_no_colour_word_is_given()
    {
        foreach (string name in new[] { "p08_ewd_ground_rr", "p08_ewd_idle_rr", "p08_ewd_takeoff_memo_rr", "p08_ewd_apu_fire_rr" })
        {
            var page = Page(name);
            Assert.All(page.Left.Concat(page.Right), l => Assert.Null(l.Colour));
            Assert.All(page.EngineRows.SelectMany(r => r.Values), v => Assert.Null(v.Colour));
            Assert.All(page.Unlabelled, u => Assert.Null(u.Colour));
            Assert.Null(page.FuelOnBoard!.Colour);
        }
    }

    [Fact]
    public void Fuel_on_board_and_its_unit_are_read()
    {
        var rr = Page("p08_ewd_ground_rr");
        Assert.Equal(new A330EcamValue("141260", null), rr.FuelOnBoard);
        Assert.Equal("LBS", rr.FuelOnBoardUnit);

        var ge = Page("p08_ewd_caution_ge");
        Assert.Equal(new A330EcamValue("48440", "green"), ge.FuelOnBoard);
        Assert.Equal("KG", ge.FuelOnBoardUnit);
        Assert.Equal("KG/H", ge.FuelFlowUnit);
        Assert.DoesNotContain(ge.Unlabelled, u => u.Text is "48440" or "KG" or "KG/H");
    }

    [Fact]
    public void An_engine_field_showing_XX_is_kept_as_XX()
    {
        var rr = Page("p08_ewd_ground_rr");
        var epr = rr.EngineRows.Single(r => r.Label == "EPR");
        Assert.Equal(new[] { "XX", "XX" }, epr.Values.Select(v => v.Text));
        Assert.Contains(rr.Unlabelled, u => u.Text == "XX" && u.Place == "Upper left");
        Assert.Contains(rr.Unlabelled, u => u.Text == "XX" && u.Place == "Upper centre");

        var ge = Page("p02_ewd_ground");
        Assert.Contains(ge.Unlabelled, u => u.Text == "XX" && u.Colour == "amber" && u.Place == "Upper left");
    }

    [Fact]
    public void The_running_engines_are_named_from_the_table()
    {
        var page = Page("p08_ewd_idle_rr");
        string Row(string label) => string.Join(" ", page.EngineRows.Single(r => r.Label == label).Values.Select(v => v.Text));
        Assert.Equal("1.015 1.015", Row("EPR"));
        Assert.Equal("396 401", Row("EGT"));
        Assert.Equal("1500 1500", Row("FF"));
        Assert.Equal("57.6 57.6", Row("N3"));
        Assert.Equal("22.7 22.7", Row("N1"));
        Assert.Equal("FLX 1.528", Row("Thrust limit"));
        Assert.Equal("49°C", Row("Flex temperature"));
        Assert.Equal("1+F", Row("Flaps"));
        Assert.Equal("LBS/H", page.FuelFlowUnit);
        Assert.Equal(new[] { "Thrust limit", "Flex temperature", "EPR", "EGT", "FF", "N3", "N1", "Flaps" },
            page.EngineRows.Select(r => r.Label));
        Assert.Equal(new[] { ("Centre", "S"), ("Middle right", "F") }, page.Unlabelled.Select(u => (u.Place, u.Text)));
    }

    [Fact]
    public void An_upper_text_is_trimmed_and_placed_at_its_first_character()
    {
        // as the lower ECAM's texts: trimmed at both ends, dropped when blank, its x its first non-space character's
        var page = A330EwdPage.From(Ewd(
            Spaced(0, 590, 60, " 1.528"),          // padded: its first character, at 608, is in the thrust limit's place
            Spaced(1, 53, 262, " LBS/H", 14f),     // the Rolls-Royce fuel flow unit, padded
            Spaced(2, 224, 147, "   "),            // a blank text in the engine block
            Spaced(3, 524, 147, "1.015 "),
            Spaced(4, 150, 493, "48440"), Spaced(5, 246, 493, "KG "),
            Spaced(6, 22, 557, "    SIGNS ON")))!; // a message line is not trimmed first: its lead marks an item
        Assert.Equal(new[] { ("Thrust limit", "1.528"), ("EPR", "1.015") },
            page.EngineRows.Select(r => (r.Label, string.Join(", ", r.Values.Select(v => v.Text)))));
        Assert.Empty(page.Unlabelled);
        Assert.Equal("LBS/H", page.FuelFlowUnit);
        Assert.Equal(new A330EcamValue("48440", null), page.FuelOnBoard);
        Assert.Equal("KG", page.FuelOnBoardUnit);
        Assert.Equal(new[] { "0||True|SIGNS ON" }, Rows(page.Left));
        Assert.Equal(new[] { "Thrust limit: 1.528", "EPR: 1.015", "Fuel flow unit: LBS/H", "FOB: 48440 KG", "Left: SIGNS ON", "Right: none" },
            A330EwdText.Rows(page));
    }

    [Fact]
    public void The_ECAM_degree_sign_is_shown_as_a_degree_sign()
    {
        Assert.Equal("49°C", A330EcamCharacters.Display("49!C"));
        Assert.Equal("ABC 1.5", A330EcamCharacters.Display("ABC 1.5"));
    }

    [Fact]
    public void Texts_of_one_line_are_joined_in_x_order()
    {
        Assert.Equal("0||True|T.O AUTO BRK..........MAX", Rows(Page("p08_ewd_takeoff_memo_rr").Left)[0]);
        Assert.Equal("0|amber|False|FUEL ZFW ZFCG DISAGREE", Rows(Page("p08_ewd_caution_ge").Left)[0]);
        // Drawn out of order and at slightly different baselines: x decides.
        var page = A330EwdPage.From(Ewd(Text(0, 200, 560, "TWO"), Text(1, 22, 557, "ONE")))!;
        Assert.Equal(new[] { "0||False|ONE TWO" }, Rows(page.Left));
    }

    [Fact]
    public void A_line_of_two_colours_gives_two_stretches_on_one_line()
    {
        var amber = new A330Rgb(1f, 0.55f, 0f);
        var cyan = new A330Rgb(0.4f, 0.859f, 1f);
        var page = A330EwdPage.From(Ewd(Text(0, 22, 557, "FUEL", amber), Text(1, 120, 557, "CHECK", cyan)))!;
        Assert.Equal(new[] { "0|amber|False|FUEL", "0|cyan|False|CHECK" }, Rows(page.Left));
    }

    [Fact]
    public void A_stretch_of_only_blanks_is_no_line_and_takes_no_line_number()
    {
        var page = A330EwdPage.From(Ewd(Text(0, 22, 557, "ONE"), Text(1, 22, 588, "  "), Text(2, 22, 619, "TWO")))!;
        Assert.Equal(new[] { "0||False|ONE", "1||False|TWO" }, Rows(page.Left));
    }

    [Fact]
    public void Item_lines_are_marked()
    {
        var memo = Page("p08_ewd_takeoff_memo_rr");
        Assert.All(memo.Left, l => Assert.True(l.IsItem));
        Assert.Equal(6, memo.Left.Count);

        var apu = Page("p08_ewd_apu_fire_rr");
        Assert.Equal(new[] { false, true, true, true }, apu.Left.Select(l => l.IsItem));

        var incomplete = Fixture("p08_ewd_batteries_ge");
        var page = A330EwdPage.From(incomplete with { Complete = true, Missing = 0 })!;
        var byText = page.Left.ToDictionary(l => l.Text, l => l.IsItem);
        Assert.False(byText["VENT EXTRACT FAULT"]);
        Assert.True(byText["-EXTRACT..............OVRD"]);
        Assert.False(byText["FUEL FCMC 2 FAULT"]);
        Assert.True(byText["-FCMC 2........RESET"]);
        Assert.False(byText["DATALINK ATSU FAULT"]);
    }

    [Fact]
    public void A_self_test_frame_is_marked()
    {
        Assert.False(Page("p08_ewd_ground_rr").SelfTest);
        var page = A330EwdPage.From(Ewd(Text(0, 22, 557, "SELF TEST IN PROGRESS"), Text(1, 22, 588, "MAX 40 SECONDS")))!;
        Assert.True(page.SelfTest);
    }

    [Fact]
    public void An_incomplete_frame_gives_no_page()
    {
        Assert.Null(A330EwdPage.From(Fixture("p08_ewd_batteries_ge")));
    }

    [Fact]
    public void A_frame_of_another_display_gives_no_page()
    {
        Assert.Null(A330EwdPage.From(Fixture("p08_ewd_ground_rr") with { Gauge = A330Gauge.Sd }));
    }

    [Fact]
    public void Place_words_by_thirds()
    {
        Assert.Equal("Upper left", A330EcamPlace.Of(0, 0));
        Assert.Equal("Upper right", A330EcamPlace.Of(779, 0));
        Assert.Equal("Lower left", A330EcamPlace.Of(0, 779));
        Assert.Equal("Lower right", A330EcamPlace.Of(779, 779));
        Assert.Equal("Centre", A330EcamPlace.Of(390, 390));
        Assert.Equal("Upper centre", A330EcamPlace.Of(390, 0));
        Assert.Equal("Middle left", A330EcamPlace.Of(0, 390));
        Assert.Equal("Middle right", A330EcamPlace.Of(779, 390));
        Assert.Equal("Lower centre", A330EcamPlace.Of(390, 779));
    }
}

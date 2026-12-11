// The E/WD's warnings, cautions and memos called out: the pure announcer. Pages are built here for coloured lines; the
// colourless steps use the RR fixtures, which carry none.

using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.Aircraft.A330.Display;
using MSFSBlindAssist.Aircraft.A330.Ecam;
using Xunit;

namespace MSFSBlindAssist.Tests;

public class A330EcamAnnouncerTests
{
    private const string Warnings = A330CalloutRows.EwdWarningsKey, Cautions = A330CalloutRows.EwdCautionsKey, Memos = A330CalloutRows.EwdMemosKey;

    private static A330EcamLine L(string text, string? colour, int line = 0, bool item = false) => new(text, colour, line, item);

    private static A330EwdPage Page(IEnumerable<A330EcamLine>? left = null, IEnumerable<A330EcamLine>? right = null, bool selfTest = false) =>
        new(Array.Empty<(string, IReadOnlyList<A330EcamValue>)>(), Array.Empty<A330EcamPlaced>(), null, null, null,
            (left ?? Array.Empty<A330EcamLine>()).ToList(), (right ?? Array.Empty<A330EcamLine>()).ToList(), selfTest);

    private static A330EwdPage Fixture(string name)
    {
        string json = File.ReadAllText(Path.Combine(
            ClaudeContextBudgetTests.RepoRoot(), "tests", "MSFSBlindAssist.Tests", "A330", "Fixtures", name + ".json"));
        return A330EwdPage.From(A330ReaderProtocol.ParseFrame(json, 0)!)!;
    }

    private static bool None(string _) => false;

    private static string[] Texts(IReadOnlyList<(string Text, bool Interrupt, string RowKey)> said) => said.Select(s => s.Text).ToArray();

    private static A330EcamAnnouncer Started(A330EwdPage? first = null)
    {
        var a = new A330EcamAnnouncer();
        Assert.Empty(a.Next(first ?? Page(), 0, false, false, None));
        return a;
    }

    [Fact]
    public void The_first_page_after_start_is_silent()
    {
        var a = new A330EcamAnnouncer();
        Assert.Empty(a.Next(Page(new[] { L("ENG 1 FIRE", "red") }, new[] { L("PARK BRK", "green") }), 0, false, false, None));
        Assert.Empty(a.Next(Page(new[] { L("ENG 1 FIRE", "red") }, new[] { L("PARK BRK", "green") }), 1000, false, false, None));
    }

    [Fact]
    public void A_new_red_line_is_a_warning_and_interrupts_once()
    {
        var a = Started();
        var said = a.Next(Page(new[] { L("ENG 1 FIRE", "red"), L("ENG 2 FIRE", "red", 1) }), 1000, false, false, None);
        Assert.Equal(new[] { "ENG 1 FIRE, red", "ENG 2 FIRE, red" }, Texts(said));
        Assert.Equal(new[] { true, false }, said.Select(s => s.Interrupt).ToArray());
        Assert.All(said, s => Assert.Equal(Warnings, s.RowKey));
        Assert.Empty(a.Next(Page(new[] { L("ENG 1 FIRE", "red"), L("ENG 2 FIRE", "red", 1) }), 2000, false, false, None));
    }

    [Fact]
    public void A_new_amber_line_is_a_caution_and_does_not_interrupt()
    {
        var a = Started();
        var said = a.Next(Page(new[] { L("FUEL ZFW ZFCG DISAGREE", "amber") }), 1000, false, false, None);
        var one = Assert.Single(said);
        Assert.Equal("FUEL ZFW ZFCG DISAGREE, amber", one.Text);
        Assert.False(one.Interrupt);
        Assert.Equal(Cautions, one.RowKey);
    }

    [Fact]
    public void A_new_green_or_white_line_is_a_memo()
    {
        var a = Started();
        var said = a.Next(Page(new[] { L("SEAT BELTS", "white") }, new[] { L("PARK BRK", "green") }), 1000, false, false, None);
        Assert.Equal(new[] { "SEAT BELTS, white", "PARK BRK, green" }, Texts(said));
        Assert.All(said, s => { Assert.Equal(Memos, s.RowKey); Assert.False(s.Interrupt); });
    }

    [Fact]
    public void A_cyan_left_line_is_never_said()
    {
        var a = Started();
        Assert.Empty(a.Next(Page(new[] { L("FMGC VALUES", "cyan"), L("OTHER", "magenta", 1) }), 1000, true, true, None));
    }

    [Fact]
    public void A_right_area_line_of_any_colour_is_a_memo()
    {
        // T.O INHIBIT and LDG INHIBIT are drawn magenta on the right: memos, as a colourless right line is
        var a = Started();
        var said = a.Next(Page(null, new[] { L("T.O INHIBIT", "magenta"), L("REFUELG", "cyan", 1), L("APU BLEED", "amber", 2) }),
            1000, true, true, None);
        Assert.Equal(new[] { "T.O INHIBIT, magenta", "REFUELG, cyan", "APU BLEED, amber" }, Texts(said));
        Assert.All(said, s => { Assert.Equal(Memos, s.RowKey); Assert.False(s.Interrupt); });
        // and a memo: forgotten silently once gone
        Assert.Empty(a.Next(Page(), 2000, false, false, None));
        Assert.Empty(a.Next(Page(), 9000, false, false, None));
    }

    [Fact]
    public void An_item_line_is_never_said()
    {
        var a = Started();
        Assert.Empty(a.Next(Page(new[] { L("APU FIRE P/B...........PUSH", "red", 1, item: true) }), 1000, true, false, None));
        // and never cleared either
        Assert.Empty(a.Next(Page(), 10_000, false, false, None));
    }

    [Fact]
    public void A_line_that_only_moved_is_not_new()
    {
        var a = Started(Page(new[] { L("ENG 1 FIRE", "red", 0), L("FUEL LOW", "amber", 1) }));
        Assert.Empty(a.Next(Page(new[] { L("FUEL LOW", "amber", 0) }), 1000, false, false, None));
        Assert.Empty(a.Next(Page(new[] { L("FUEL LOW", "amber", 0) }), 2000, false, false, None));
    }

    [Fact]
    public void A_line_gone_for_4_5_seconds_is_cleared()
    {
        var a = Started();
        a.Next(Page(new[] { L("ENG 1 FIRE", "red"), L("FUEL LOW", "amber", 1) }), 1000, false, false, None);
        Assert.Empty(a.Next(Page(), 2000, false, false, None));
        Assert.Empty(a.Next(Page(), 6499, false, false, None));
        var said = a.Next(Page(), 6500, false, false, None);
        Assert.Equal(new[] { "ENG 1 FIRE cleared", "FUEL LOW cleared" }, Texts(said));
        Assert.Equal(new[] { Warnings, Cautions }, said.Select(s => s.RowKey).ToArray());
        Assert.All(said, s => Assert.False(s.Interrupt));
        Assert.Empty(a.Next(Page(), 20_000, false, false, None));
    }

    [Fact]
    public void A_memo_is_never_cleared()
    {
        var a = Started();
        a.Next(Page(null, new[] { L("PARK BRK", "green") }), 1000, false, false, None);
        Assert.Empty(a.Next(Page(), 2000, false, false, None));
        Assert.Empty(a.Next(Page(), 9000, false, false, None));
        // forgotten: said again as new when it returns later
        Assert.Equal(new[] { "PARK BRK, green" }, Texts(a.Next(Page(null, new[] { L("PARK BRK", "green") }), 10_000, false, false, None)));
    }

    [Fact]
    public void A_line_that_returns_within_the_hold_says_nothing()
    {
        var a = Started();
        a.Next(Page(new[] { L("ENG 1 FIRE", "red") }), 1000, false, false, None);
        Assert.Empty(a.Next(Page(), 2000, false, false, None));
        Assert.Empty(a.Next(Page(new[] { L("ENG 1 FIRE", "red") }), 5000, false, false, None));
        Assert.Empty(a.Next(Page(new[] { L("ENG 1 FIRE", "red") }), 20_000, false, false, None));
    }

    [Fact]
    public void Several_new_lines_are_each_said_in_screen_order()
    {
        var a = Started();
        var said = a.Next(Page(new[] { L("FUEL LOW", "amber", 0), L("ENG 1 FIRE", "red", 1), L("BAT 1 FAULT", "amber", 2) },
            new[] { L("PARK BRK", "green", 0) }), 1000, false, false, None);
        // new warnings, new cautions, then memos
        Assert.Equal(new[] { "ENG 1 FIRE, red", "FUEL LOW, amber", "BAT 1 FAULT, amber", "PARK BRK, green" }, Texts(said));
        Assert.Equal(new[] { true, false, false, false }, said.Select(s => s.Interrupt).ToArray());
    }

    [Fact]
    public void One_step_says_new_warnings_new_cautions_cleared_lines_then_new_memos()
    {
        var a = Started();
        a.Next(Page(new[] { L("FUEL LOW", "amber") }), 1000, false, false, None);
        Assert.Empty(a.Next(Page(), 2000, false, false, None));
        // FUEL LOW gone for the hold; a memo, a caution and a warning appear, the memo first on the screen
        var said = a.Next(Page(new[] { L("SEAT BELTS", "white", 0), L("BAT 1 FAULT", "amber", 1), L("ENG 1 FIRE", "red", 2) }),
            6500, false, false, None);
        Assert.Equal(new[] { "ENG 1 FIRE, red", "BAT 1 FAULT, amber", "FUEL LOW cleared", "SEAT BELTS, white" }, Texts(said));
        Assert.Equal(new[] { Warnings, Cautions, Cautions, Memos }, said.Select(s => s.RowKey).ToArray());
        Assert.Equal(new[] { true, false, false, false }, said.Select(s => s.Interrupt).ToArray());
    }

    [Fact]
    public void A_muted_row_says_nothing_but_keeps_tracking()
    {
        var a = Started();
        bool muted = true;
        Assert.Empty(a.Next(Page(new[] { L("ENG 1 FIRE", "red") }), 1000, false, false, k => muted && k == Warnings));
        muted = false;
        // unmuted: the line already present is not said again, and going away is cleared
        Assert.Empty(a.Next(Page(new[] { L("ENG 1 FIRE", "red") }), 2000, false, false, k => muted && k == Warnings));
        Assert.Empty(a.Next(Page(), 3000, false, false, None));
        Assert.Equal(new[] { "ENG 1 FIRE cleared" }, Texts(a.Next(Page(), 7500, false, false, None)));
    }

    [Fact]
    public void A_muted_warning_does_not_take_the_interrupt()
    {
        var a = Started();
        var said = a.Next(Page(new[] { L("ENG 1 FIRE", "red"), L("FUEL LOW", "amber", 1) }), 1000, false, false, k => k == Warnings);
        var one = Assert.Single(said);
        Assert.Equal("FUEL LOW, amber", one.Text);
        Assert.False(one.Interrupt);
    }

    [Fact]
    public void A_self_test_page_is_silent_and_so_is_the_next()
    {
        var a = Started();
        Assert.Empty(a.Next(Page(new[] { L("SELF TEST IN PROGRESS", "white") }, selfTest: true), 1000, false, false, None));
        Assert.Empty(a.Next(Page(new[] { L("ENG 1 FIRE", "red") }), 2000, false, false, None));
        Assert.Empty(a.Next(Page(new[] { L("ENG 1 FIRE", "red") }), 3000, false, false, None));
        Assert.Equal(new[] { "FUEL LOW, amber" },
            Texts(a.Next(Page(new[] { L("ENG 1 FIRE", "red"), L("FUEL LOW", "amber", 1) }), 4000, false, false, None)));
    }

    [Fact]
    public void Reset_starts_silent_again()
    {
        var a = Started();
        a.Next(Page(new[] { L("ENG 1 FIRE", "red") }), 1000, false, false, None);
        a.Reset();
        Assert.Empty(a.Next(Page(new[] { L("FUEL LOW", "amber") }), 2000, false, false, None));
        Assert.Empty(a.Next(Page(new[] { L("FUEL LOW", "amber") }), 3000, false, false, None));
    }

    [Fact]
    public void Without_colour_a_line_with_master_warning_is_a_warning()
    {
        var a = Started(Fixture("p08_ewd_idle_rr"));
        var said = a.Next(Fixture("p08_ewd_apu_fire_rr"), 1000, masterWarning: true, masterCaution: false, None);
        var one = Assert.Single(said);
        Assert.Equal("APU FIRE", one.Text);
        Assert.True(one.Interrupt);
        Assert.Equal(Warnings, one.RowKey);
        // back to idle past 4.5 s: cleared
        Assert.Empty(a.Next(Fixture("p08_ewd_idle_rr"), 2000, false, false, None));
        Assert.Equal(new[] { "APU FIRE cleared" }, Texts(a.Next(Fixture("p08_ewd_idle_rr"), 6500, false, false, None)));
    }

    [Fact]
    public void Without_colour_a_line_with_master_caution_is_a_caution()
    {
        var a = Started();
        var said = a.Next(Page(new[] { L("FUEL LOW", null) }), 1000, false, masterCaution: true, None);
        var one = Assert.Single(said);
        Assert.Equal(Cautions, one.RowKey);
        Assert.False(one.Interrupt);
        Assert.Equal("FUEL LOW", one.Text);
    }

    [Fact]
    public void Without_colour_a_line_with_no_master_lamp_is_a_memo()
    {
        var a = Started();
        var one = Assert.Single(a.Next(Page(new[] { L("SEAT BELTS", null) }), 1000, false, false, None));
        Assert.Equal(Memos, one.RowKey);
        // a master lamp lit later does not change a line's class
        Assert.Empty(a.Next(Page(new[] { L("SEAT BELTS", null) }), 2000, true, true, None));
    }

    [Fact]
    public void Without_colour_a_right_area_line_is_a_memo()
    {
        var a = Started();
        var one = Assert.Single(a.Next(Page(null, new[] { L("PARK BRK", null) }), 1000, true, true, None));
        Assert.Equal(Memos, one.RowKey);
    }

    [Fact]
    public void Without_colour_no_colour_word_is_said()
    {
        var a = Started(Fixture("p08_ewd_idle_rr"));
        var said = a.Next(Fixture("p08_ewd_takeoff_memo_rr"), 1000, false, false, None);
        Assert.All(said, s => Assert.DoesNotMatch(@",\s*(red|amber|green|white|cyan|magenta)$", s.Text));
        var fire = Started(Fixture("p08_ewd_idle_rr"));
        Assert.Equal("APU FIRE", Assert.Single(fire.Next(Fixture("p08_ewd_apu_fire_rr"), 1000, true, false, None)).Text);
    }
}

using MSFSBlindAssist.Aircraft.A330.Display;

namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// <summary>The lower ECAM's pages, by the number L:INI_ECAM_ACTIVE_PAGE reads while each shows (measured 2026-12-11:
/// every page key pressed once; CRUISE shows by itself in the climb).</summary>
internal enum A330SdPageId { Eng = 1, Hyd = 2, ElecAc = 3, ElecDc = 4, Bleed = 5, Cond = 6, Press = 7, Fuel = 8, Apu = 9, Fctl = 10, Door = 11, Wheel = 12, Cruise = 13, Status = 14 }

/// <summary>
/// One frame of the lower ECAM (the system display) as its page's rows. Every character is the display's own: nothing
/// here formats a number, so no culture reaches a row.
/// </summary>
/// <param name="Page">The page the page variable says shows; null for a number that is no page.</param>
/// <param name="Title">The page's title ("APU"; HYD and COND draw none and take their keys' names); "" when the page is
/// not known and the frame draws no title, and on a frame of the display's self test (a text holding "SELF TEST").</param>
/// <param name="Lines">The page's texts as screen lines, top to bottom and left to right: a value the label table names
/// reads "name: value" (the values of one name on one line together, "N2: 94.5, 94.5"), any other text "place: text";
/// a value not in its normal colour says its colour. On every known page but STATUS the last line is
/// <see cref="SymbolsNotRead"/>. Empty for a frame of the page before. A self-test frame lists every text with its
/// place: no names, no symbols row, and the page-before rule does not apply to it.</param>
/// <param name="Permanent">The band every page shares at its foot (temperatures, time, gross weight, centre of gravity),
/// read as the Fenix's system display window reads it. Empty for a frame of the page before.</param>
internal sealed record A330SdPage(A330SdPageId? Page, string Title, IReadOnlyList<string> Lines, IReadOnlyList<string> Permanent)
{
    /// <summary>The row that ends a known page's lines, STATUS's excepted: needles, arcs, flow lines and symbols are
    /// graphics the reader does not see, and which values a page draws only as symbols is not yet established, nor a
    /// variable proven for any of them, so the page says once that they are not read.</summary>
    internal const string SymbolsNotRead = "Not read: values shown as symbols";

    // A title: size 34 or more, at baseline 130 or less (titles measured at size 35, baselines 40-50, WHEEL's at 115;
    // APU N and EGT and the CAB PRESS page's big values are drawn at 34.5-35 too, so the words decide).
    private const float TitleMinSize = 34f;
    private const float TitleMaxBaseline = 130f;

    // The band every page shares starts here (its rows at 700 and 731; the lowest page text at 627, p08_sd_cruise).
    private const float BandBaseline = 690f;

    // A text joins a screen line within this many pixels of the line's first text's baseline.
    private const float LineTolerance = 8f;

    // A text joins the cluster before it when the gap is at most this many of the last text's character advance
    // (measured: a value and its unit 0.1-1.2, a label and its number 0.8-1.1; the wheel and spoiler digits 1.5-1.7).
    private const float ClusterGap = 1.25f;

    // The ECAM font steps 0.62-0.63 of its size: the advance of a text with one character.
    private const float OneCharacterAdvance = 0.63f;

    // The ENG page's names hold on the Rolls-Royce layout only, told by its N3 vibration drawn here (the GE layout draws
    // nothing at this baseline, p08_sd_eng_ge).
    private const float RrN3VibrationMinBaseline = 502f;
    private const float RrN3VibrationMaxBaseline = 518f;
    private const float RrN3VibrationMinX = 150f;
    private const float RrN3VibrationMaxX = 600f;

    // The band's rows, where they are drawn (every capture of 2026-12-11 and 2026-11-20).
    private const float BandUpperBaseline = 700f;
    private const float BandLowerBaseline = 731f;

    // A frame with a text holding these words is the display's self test ("SELF TEST IN PROGRESS").
    private const string SelfTestWords = "SELF TEST";

    /// <summary>Each page's title as the display draws it; HYD and COND draw none.</summary>
    private static readonly Dictionary<A330SdPageId, string> Titles = new()
    {
        [A330SdPageId.Eng] = "ENGINE",
        [A330SdPageId.Bleed] = "BLEED",
        [A330SdPageId.Press] = "CAB PRESS",
        [A330SdPageId.ElecAc] = "ELEC AC",
        [A330SdPageId.ElecDc] = "ELEC DC",
        [A330SdPageId.Apu] = "APU",
        [A330SdPageId.Door] = "DOOR/OXY",
        [A330SdPageId.Wheel] = "WHEEL",
        [A330SdPageId.Fctl] = "F/CTL",
        [A330SdPageId.Fuel] = "FUEL",
        [A330SdPageId.Status] = "STATUS",
        [A330SdPageId.Cruise] = "CRUISE",
    };

    /// <summary>The title of a page that draws none: its ECAM key's name.</summary>
    private static readonly Dictionary<A330SdPageId, string> KeyNames = new()
    {
        [A330SdPageId.Hyd] = "HYD",
        [A330SdPageId.Cond] = "COND",
    };

    private static readonly HashSet<string> TitleWords = new(Titles.Values, StringComparer.Ordinal);

    /// <summary>Null unless the frame is the lower ECAM's (A330Gauge.Sd) and complete. <paramref name="activePage"/> is
    /// L:INI_ECAM_ACTIVE_PAGE.</summary>
    public static A330SdPage? From(A330Frame frame, int activePage)
    {
        if (frame.Gauge != A330Gauge.Sd || !frame.Complete) return null;

        A330SdPageId? page = Enum.IsDefined((A330SdPageId)activePage) ? (A330SdPageId)activePage : null;
        var texts = frame.Texts.Select(Ink.Of).OfType<Ink>().ToList();

        // The display's self test is no page: every text is listed with its place and no title, whatever page the
        // variable says (the E/WD tells its own self test by the same words).
        if (texts.Any(t => t.Text.Contains(SelfTestWords, StringComparison.Ordinal)))
        {
            return new A330SdPage(page, "", Rows(texts.Where(t => t.Baseline < BandBaseline), null),
                Band(texts.Where(t => t.Baseline >= BandBaseline).ToList()));
        }

        var titleText = texts
            .Where(t => t.Source.Size >= TitleMinSize && t.Baseline <= TitleMaxBaseline && TitleWords.Contains(t.Text))
            .OrderBy(t => t.Baseline).ThenBy(t => t.X).FirstOrDefault();

        string title;
        if (page is { } known)
        {
            string? drawn = Titles.GetValueOrDefault(known);
            title = drawn ?? KeyNames[known];
            // The page variable changes before the display draws the new page: until then the frame is the page
            // before's, and the list shows the new page's title alone.
            bool before = drawn is null ? titleText is not null : titleText?.Text != drawn;
            if (before) return new A330SdPage(page, title, [], []);
        }
        else
            title = titleText?.Text ?? "";

        bool names = page is { } p && (p != A330SdPageId.Eng || IsRrLayout(texts));
        var lines = Rows(texts.Where(t => t != titleText && t.Baseline < BandBaseline), names ? page : null);
        if (page is { } shown && shown != A330SdPageId.Status) lines.Add(SymbolsNotRead);
        var permanent = Band(texts.Where(t => t.Baseline >= BandBaseline).ToList());
        return new A330SdPage(page, title, lines, permanent);
    }

    private static bool IsRrLayout(IEnumerable<Ink> texts) =>
        texts.Any(t => t.Baseline >= RrN3VibrationMinBaseline && t.Baseline <= RrN3VibrationMaxBaseline
            && t.X >= RrN3VibrationMinX && t.X <= RrN3VibrationMaxX);

    // ---- the page's lines ----

    /// <summary>The texts' rows: screen lines top to bottom, each line's clusters left to right. Names come from the
    /// label table only while <paramref name="page"/> is given.</summary>
    private static List<string> Rows(IEnumerable<Ink> texts, A330SdPageId? page)
    {
        var rows = new List<Row>();
        foreach (var line in ScreenLines(texts))
        {
            var named = new Dictionary<string, Row>(StringComparer.Ordinal);
            foreach (var cluster in Clusters(line, page))
            {
                var first = cluster.Texts[0];
                string text = string.Join(' ', cluster.Texts.Select(t => t.Text));
                if (cluster.Name is { } name)
                {
                    // a unit says no colour
                    string value = IsUnit(name) ? text : Said(text, first.Source);
                    if (named.TryGetValue(name, out var row)) row.Values.Add(value);
                    else
                    {
                        row = new Row(name, name);
                        row.Values.Add(value);
                        named[name] = row;
                        rows.Add(row);
                    }
                }
                else
                {
                    var row = new Row(null, A330EcamPlace.Of(first.X, first.Baseline));
                    row.Values.Add(Said(text, first.Source));
                    rows.Add(row);
                }
            }
        }

        // A unit's name ("Fuel used unit") goes after its value's row when the page has one ("Fuel used: 610, 560 LBS").
        foreach (var unit in rows.Where(r => r.Name is { } n && IsUnit(n)).ToList())
        {
            string stem = unit.Name![..^UnitSuffix.Length];
            if (rows.FirstOrDefault(r => r.Name == stem) is not { } valueRow) continue;
            valueRow.Suffix += " " + string.Join(", ", unit.Values);
            rows.Remove(unit);
        }

        return rows.Select(r => r.Lead + ": " + string.Join(", ", r.Values) + r.Suffix).ToList();
    }

    private const string UnitSuffix = " unit";

    private static bool IsUnit(string name) => name.EndsWith(UnitSuffix, StringComparison.Ordinal);

    /// <summary>Texts by baseline then x; a text joins the line while its baseline is within the tolerance of the
    /// line's first text's. Each line in x order.</summary>
    private static IEnumerable<List<Ink>> ScreenLines(IEnumerable<Ink> texts)
    {
        var sorted = texts.OrderBy(t => t.Baseline).ThenBy(t => t.X).ThenBy(t => t.Source.Order).ToList();
        int i = 0;
        while (i < sorted.Count)
        {
            float first = sorted[i].Baseline;
            var line = new List<Ink>();
            while (i < sorted.Count && sorted[i].Baseline - first <= LineTolerance) line.Add(sorted[i++]);
            yield return line.OrderBy(t => t.X).ThenBy(t => t.Source.Order).ToList();
        }
    }

    /// <summary>One line's clusters: a text joins the cluster before it when the gap from that cluster's last text is
    /// small and the text has no name of its own, or the cluster's name (a unit drawn inside its value's x range, the
    /// EL/DC page's V and A); a text of another name starts a cluster, and so do two values of one name far apart.</summary>
    private static List<Cluster> Clusters(List<Ink> line, A330SdPageId? page)
    {
        var clusters = new List<Cluster>();
        Cluster? current = null;
        foreach (var t in line)
        {
            string? name = page is { } p ? A330SdLabels.NameAt(p, t.X, t.Baseline) : null;
            if (current is not null && (name is null || name == current.Name))
            {
                var last = current.Texts[^1];
                if (t.X - last.End <= ClusterGap * last.Advance)
                {
                    current.Texts.Add(t);
                    continue;
                }
            }
            current = new Cluster(name, new List<Ink> { t });
            clusters.Add(current);
        }
        return clusters;
    }

    /// <summary>The text, then its colour word when it has a colour that is not a normal one (<see cref="A330EcamColours"/>,
    /// the set the E/WD's values share).</summary>
    private static string Said(string text, A330Text source) => A330EcamColours.Said(text, A330Colours.Word(source));

    // ---- the band ----

    /// <summary>The band's rows in the Fenix window's order (TAT, SAT, UTC, GW) with the centre of gravity after, each
    /// only when its text is there; any other band text after them, with its place.</summary>
    private static List<string> Band(List<Ink> band)
    {
        var used = new HashSet<Ink>();
        var rows = new List<string>();

        Ink? Take(float baseline, float minX, float maxX, Func<Ink, bool>? also = null)
        {
            var t = band
                .Where(k => !used.Contains(k) && Math.Abs(k.Baseline - baseline) <= LineTolerance && k.X >= minX && k.X < maxX
                    && (also is null || also(k)))
                .OrderBy(k => k.X).FirstOrDefault();
            if (t is not null) used.Add(t);
            return t;
        }

        // TOTAL AIR TEMPERATURE in °C read the same (drawn cut to the degree)
        if (Take(BandUpperBaseline, float.MinValue, 250f) is { } tat) rows.Add("TAT °C: " + Said(tat.Text, tat.Source));
        // AMBIENT TEMPERATURE in °C read the same
        if (Take(BandLowerBaseline, float.MinValue, 250f) is { } sat) rows.Add("SAT °C: " + Said(sat.Text, sat.Source));
        // ZULU TIME read the same hour and minute; both are needed
        var hour = Take(BandLowerBaseline, 300f, 380f);
        var minute = Take(BandLowerBaseline, 390f, 460f);
        if (hour is not null && minute is not null) rows.Add("UTC: " + Said(hour.Text + ":" + minute.Text, hour.Source));
        else
        {
            if (hour is not null) used.Remove(hour);
            if (minute is not null) used.Remove(minute);
        }
        // TOTAL WEIGHT read the same, in the unit drawn after it
        if (Take(BandUpperBaseline, 500f, 700f) is { } gw)
        {
            var unit = Take(BandUpperBaseline, 700f, float.MaxValue, k => k.Text is "LBS" or "KG");
            rows.Add((unit is null ? "GW" : "GW " + unit.Text) + ": " + Said(gw.Text, gw.Source));
        }
        // CG PERCENT read the same
        if (Take(BandLowerBaseline, 580f, float.MaxValue) is { } cg) rows.Add("CG %: " + Said(cg.Text, cg.Source));

        rows.AddRange(Rows(band.Where(t => !used.Contains(t)), null));
        return rows;
    }

    // ---- the texts ----

    /// <summary>A drawn text trimmed of spaces at both ends, with the ECAM font's stand-in characters shown. X is where
    /// its first character starts and End where its last one ends; Advance is its character step. A class: two texts
    /// drawn alike are two texts.</summary>
    private sealed class Ink(A330Text source, string text, float x, float end, float advance)
    {
        public A330Text Source { get; } = source;
        public string Text { get; } = text;
        public float X { get; } = x;
        public float End { get; } = end;
        public float Advance { get; } = advance;
        public float Baseline => Source.Baseline;

        /// <summary>Null for a text of nothing but spaces.</summary>
        public static Ink? Of(A330Text t)
        {
            string trimmed = t.Text.Trim();
            if (trimmed.Length == 0) return null;

            int lead = t.Text.Length - t.Text.TrimStart().Length;
            int last = lead + trimmed.Length - 1;
            var charX = t.CharX;
            float advance = charX.Count >= 2 ? (charX[^1] - charX[0]) / (charX.Count - 1) : OneCharacterAdvance * t.Size;
            bool each = charX.Count == t.Text.Length;
            float x = each ? charX[lead] : t.X;
            float end = (each ? charX[last] : x + advance * (trimmed.Length - 1)) + advance;
            return new Ink(t, A330EcamCharacters.Display(trimmed), x, end, advance);
        }
    }

    private sealed record Cluster(string? Name, List<Ink> Texts);

    /// <summary>One row being built: Lead is the name or the place, then the values, then a unit after them.</summary>
    private sealed class Row(string? name, string lead)
    {
        public string? Name { get; } = name;
        public string Lead { get; } = lead;
        public List<string> Values { get; } = new();
        public string Suffix { get; set; } = "";
    }
}

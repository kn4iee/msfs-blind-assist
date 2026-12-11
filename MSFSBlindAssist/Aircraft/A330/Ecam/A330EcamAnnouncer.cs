namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// <summary>
/// Turns the E/WD's message lines into spoken warnings, cautions and memos: the lines the page has now against the lines it
/// had, in the Fenix's sentence ("ENG 1 FIRE, red": the line's words, then its colour word when the frame has one) and
/// order (new warnings, new cautions, cleared lines, new memos). Pure: it reads no clock and speaks nothing; the caller's
/// time is in milliseconds, the same clock at every call.
/// </summary>
/// <remarks>
/// A line is its area, text and colour, counted as a multiset, never its line number, so a line that moved up when the one
/// above cleared is not new. An item line (an action or checklist line) is never tracked. A new line is classed once, when
/// it first appears. A right-area line is a memo whatever its colour, or with none. A left-area line goes by its colour (red
/// a warning, amber a caution, green or white a memo, any other colour never said), and while the frames carry no colour by
/// the master lamps (a warning with the master warning lit, a caution with the master caution, else a memo). A warning or a
/// caution gone for <see cref="ClearHoldMs"/> says "&lt;text&gt; cleared"; one back before then says nothing. A memo is
/// forgotten silently once gone for the hold. The first page, the first after <see cref="Reset"/> and the first after a
/// self-test page set what is present and say nothing. A muted row's lines are dropped before the interrupt is chosen, and
/// still tracked.
/// </remarks>
internal sealed class A330EcamAnnouncer
{
    internal const long ClearHoldMs = 4500;

    private enum Kind { Warning, Caution, Memo }

    private sealed class Tracked(bool left, string text, string? colour, Kind kind)
    {
        public bool Left { get; } = left;
        public string Text { get; } = text;
        public string? Colour { get; } = colour;
        public Kind Kind { get; } = kind;
        public long? OutSince { get; set; }
        public bool Matched { get; set; }
    }

    private readonly List<Tracked> _tracked = new();
    private bool _silentNext = true;

    public void Reset()
    {
        _tracked.Clear();
        _silentNext = true;
    }

    public IReadOnlyList<(string Text, bool Interrupt, string RowKey)> Next(
        A330EwdPage page, long nowMs, bool masterWarning, bool masterCaution, Func<string, bool> isMuted)
    {
        if (page.SelfTest)
        {
            _silentNext = true;
            return Array.Empty<(string, bool, string)>();
        }

        foreach (var t in _tracked) t.Matched = false;

        var newOnes = new List<Tracked>();
        foreach (var (lines, left) in new[] { (page.Left, true), (page.Right, false) })
        {
            foreach (var line in lines.Where(l => !l.IsItem).OrderBy(l => l.Line))
            {
                var held = _tracked.FirstOrDefault(t => !t.Matched && t.Left == left && t.Text == line.Text && t.Colour == line.Colour);
                if (held != null)
                {
                    held.Matched = true;
                    held.OutSince = null;
                    continue;
                }
                if (ClassOf(line.Colour, left, masterWarning, masterCaution) is not { } kind) continue;
                newOnes.Add(new Tracked(left, line.Text, line.Colour, kind) { Matched = true });
            }
        }

        var gone = new List<Tracked>();
        foreach (var t in _tracked.Where(t => !t.Matched).ToList())
        {
            t.OutSince ??= nowMs;
            if (_silentNext || nowMs - t.OutSince.Value >= ClearHoldMs)
            {
                _tracked.Remove(t);
                if (t.Kind != Kind.Memo) gone.Add(t);
            }
        }
        _tracked.AddRange(newOnes);

        if (_silentNext)
        {
            _silentNext = false;
            return Array.Empty<(string, bool, string)>();
        }

        var said = new List<(string Text, bool Interrupt, string RowKey)>();
        void Add(IEnumerable<Tracked> lines, Kind kind, bool cleared)
        {
            string row = RowOf(kind);
            if (isMuted(row)) return;
            foreach (var t in lines.Where(t => t.Kind == kind))
                said.Add((cleared ? t.Text + " cleared" : Words(t), false, row));
        }
        Add(newOnes, Kind.Warning, false);
        Add(newOnes, Kind.Caution, false);
        Add(gone, Kind.Warning, true);
        Add(gone, Kind.Caution, true);
        Add(newOnes, Kind.Memo, false);

        // the first new warning that is still there takes the interrupt; a cleared line never does
        string firstWarning = newOnes.FirstOrDefault(t => t.Kind == Kind.Warning) is { } w ? Words(w) : "";
        for (int i = 0; i < said.Count; i++)
        {
            if (said[i].RowKey == A330CalloutRows.EwdWarningsKey && said[i].Text == firstWarning)
            {
                said[i] = (said[i].Text, true, said[i].RowKey);
                break;
            }
        }
        return said;
    }

    private static string Words(Tracked t) => t.Colour is { } colour ? $"{t.Text}, {colour}" : t.Text;

    private static string RowOf(Kind kind) => kind switch
    {
        Kind.Warning => A330CalloutRows.EwdWarningsKey,
        Kind.Caution => A330CalloutRows.EwdCautionsKey,
        _ => A330CalloutRows.EwdMemosKey,
    };

    /// <summary>A right-area line is a memo whatever its colour (T.O INHIBIT and LDG INHIBIT are magenta); a left-area
    /// line by its colour, or by the master lamps while the frames carry none.</summary>
    private static Kind? ClassOf(string? colour, bool left, bool masterWarning, bool masterCaution) => !left ? Kind.Memo : colour switch
    {
        "red" => Kind.Warning,
        "amber" => Kind.Caution,
        "green" or "white" => Kind.Memo,
        null => masterWarning ? Kind.Warning : masterCaution ? Kind.Caution : Kind.Memo,
        _ => null,
    };
}

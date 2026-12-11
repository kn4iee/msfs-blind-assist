using MSFSBlindAssist.Aircraft.A330.Display;

namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// A drawn value and its colour word (A330Colours.Name), null when the frame has no colour.
internal sealed record A330EcamValue(string Text, string? Colour);

/// A text whose meaning is not established, listed as drawn with where it is ("Upper left").
internal sealed record A330EcamPlaced(string Place, string Text, string? Colour);

/// One colour stretch of one message line. Line: the screen line's 0-based index in its area, top first.
/// IsItem: an action or checklist line (never called out).
internal sealed record A330EcamLine(string Text, string? Colour, int Line, bool IsItem);

internal sealed record A330EwdPage(
    IReadOnlyList<(string Label, IReadOnlyList<A330EcamValue> Values)> EngineRows,
    IReadOnlyList<A330EcamPlaced> Unlabelled,
    A330EcamValue? FuelOnBoard, string? FuelOnBoardUnit, string? FuelFlowUnit,
    IReadOnlyList<A330EcamLine> Left, IReadOnlyList<A330EcamLine> Right,
    bool SelfTest)
{
    /// Null unless the frame is the E/WD's (A330Gauge.Ewd) and complete.
    public static A330EwdPage? From(A330Frame frame)
    {
        if (frame.Gauge != A330Gauge.Ewd || !frame.Complete) return null;

        // The upper texts as the lower ECAM's: trimmed, a blank one dropped, placed at the first non-space character. The
        // message lines are not trimmed first: a leading space marks an item line.
        var upper = frame.Texts.Where(t => t.Baseline < A330EwdLayout.MessageBaseline)
            .Select(A330EcamInk.Of).OfType<A330EcamInk>().ToList();
        var message = frame.Texts.Where(t => t.Baseline >= A330EwdLayout.MessageBaseline).ToList();
        bool selfTest = frame.Texts.Any(t => t.Text.Contains("SELF TEST", StringComparison.Ordinal));

        var used = new HashSet<A330EcamInk>();

        // Fuel on board: the text just left of KG or LBS at the fuel baseline.
        A330EcamValue? fob = null;
        string? fobUnit = null;
        var unit = upper.FirstOrDefault(t => (t.Text == "KG" || t.Text == "LBS")
            && Math.Abs(t.Baseline - A330EwdLayout.FuelBaseline) <= A330EwdLayout.FuelTolerance && t.X < A330EwdLayout.FuelMaxX);
        if (unit != null)
        {
            used.Add(unit);
            fobUnit = unit.Text;
            var value = upper.Where(t => t != unit && t.X < unit.X
                    && Math.Abs(t.Baseline - A330EwdLayout.FuelBaseline) <= A330EwdLayout.FuelTolerance)
                .OrderByDescending(t => t.X).FirstOrDefault();
            if (value != null)
            {
                used.Add(value);
                fob = new A330EcamValue(value.Text, A330Colours.Word(value.Source));
            }
        }

        // Fuel flow unit: a text ending "/H"; every copy is consumed, the first (by drawing order) is kept.
        string? flowUnit = null;
        foreach (var t in upper.Where(t => t.Text.EndsWith("/H", StringComparison.Ordinal)).OrderBy(t => t.Source.Order))
        {
            used.Add(t);
            flowUnit ??= t.Text;
        }

        bool rr = upper.Any(t => t.Text.EndsWith("/H", StringComparison.Ordinal)
            && Math.Abs(t.Baseline - A330EwdLayout.RrFuelFlowUnitBaseline) <= A330EwdLayout.LabelTolerance
            && t.X < A330EwdLayout.RrFuelFlowUnitMaxX);

        var named = new List<(string Name, A330EcamInk Text)>();
        var unlabelled = new List<A330EcamPlaced>();
        foreach (var t in upper.Where(t => !used.Contains(t)).OrderBy(t => t.Baseline).ThenBy(t => t.X))
        {
            string? name = A330EwdLabels.NameAt(t.X, t.Baseline, rr);
            if (name != null) named.Add((name, t));
            else unlabelled.Add(new A330EcamPlaced(A330EcamPlace.Of(t.X, t.Baseline), t.Text, A330Colours.Word(t.Source)));
        }

        var rows = named.GroupBy(n => n.Name)
            .Select(g => (Label: g.Key,
                Values: (IReadOnlyList<A330EcamValue>)g
                    .OrderBy(n => n.Text.Baseline).ThenBy(n => n.Text.X)
                    .Select(n => new A330EcamValue(n.Text.Text, A330Colours.Word(n.Text.Source))).ToList(),
                First: g.Min(n => n.Text.Baseline)))
            .OrderBy(r => r.First)
            .Select(r => (r.Label, r.Values))
            .ToList();

        return new A330EwdPage(rows, unlabelled, fob, fobUnit, flowUnit,
            Lines(message.Where(t => t.X < A330EwdLayout.RightAreaX)),
            Lines(message.Where(t => t.X >= A330EwdLayout.RightAreaX)),
            selfTest);
    }

    private static IReadOnlyList<A330EcamLine> Lines(IEnumerable<A330Text> area)
    {
        var result = new List<A330EcamLine>();
        var remaining = area.OrderBy(t => t.Baseline).ThenBy(t => t.X).ThenBy(t => t.Order).ToList();
        int line = 0;
        int i = 0;
        while (i < remaining.Count)
        {
            float first = remaining[i].Baseline;
            var group = new List<A330Text>();
            while (i < remaining.Count && remaining[i].Baseline - first <= A330EwdLayout.LineTolerance)
                group.Add(remaining[i++]);
            group = group.OrderBy(t => t.X).ThenBy(t => t.Order).ToList();

            string lead = group[0].Text;
            bool indented = lead.Length > 0 && (lead[0] == ' ' || lead[0] == '-');

            bool any = false;
            int s = 0;
            while (s < group.Count)
            {
                string? colour = A330Colours.Word(group[s]);
                var parts = new List<string>();
                while (s < group.Count && A330Colours.Word(group[s]) == colour)
                    parts.Add(A330EcamCharacters.Display(group[s++].Text.Trim()));
                string text = string.Join(' ', parts.Where(p => p.Length > 0));
                if (string.IsNullOrWhiteSpace(text)) continue;   // blanks are no line, and take no line number
                result.Add(new A330EcamLine(text, colour, line, indented || text.Contains("...", StringComparison.Ordinal)));
                any = true;
            }
            if (any) line++;
        }
        return result;
    }
}

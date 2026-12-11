namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// The E/WD page as the window's rows, top to bottom. Every character is the display's own: nothing here formats a
/// number, so no culture reaches a row. A value says its colour only when it is not a normal one (A330EcamColours, the
/// set the lower ECAM shares); a message line always says its colour.
internal static class A330EwdText
{
    public static IReadOnlyList<string> Rows(A330EwdPage page)
    {
        var rows = new List<string>();

        foreach (var (label, values) in page.EngineRows)
        {
            string row = label + ": " + string.Join(", ", values.Select(v => A330EcamColours.Said(v.Text, v.Colour)));
            if (label == "FF" && page.FuelFlowUnit is { } flowUnit) row += " " + flowUnit;
            rows.Add(row);
        }
        if (page.FuelFlowUnit is { } unit && page.EngineRows.All(r => r.Label != "FF"))
            rows.Add("Fuel flow unit: " + unit);

        foreach (var u in page.Unlabelled)
            rows.Add(u.Place + ": " + A330EcamColours.Said(u.Text, u.Colour));

        if (page.FuelOnBoard is { } fob)
        {
            string row = "FOB: " + A330EcamColours.Said(fob.Text, fob.Colour);
            if (page.FuelOnBoardUnit is { } fobUnit) row += " " + fobUnit;
            rows.Add(row);
        }

        Area(rows, "Left", page.Left);
        Area(rows, "Right", page.Right);
        return rows;
    }

    private static void Area(List<string> rows, string name, IReadOnlyList<A330EcamLine> lines)
    {
        if (lines.Count == 0)
        {
            rows.Add(name + ": none");
            return;
        }
        foreach (var screenLine in lines.GroupBy(l => l.Line).OrderBy(g => g.Key))
            rows.Add(name + ": " + string.Join(", ", screenLine.Select(l => l.Colour is null ? l.Text : l.Text + ", " + l.Colour)));
    }
}

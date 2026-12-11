namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// <summary>The lower ECAM page as the window's rows, top to bottom: its title, its lines, then the band every page
/// shares. Every character is the display's own: nothing here formats a number, so no culture reaches a row.</summary>
internal static class A330SdText
{
    public static IReadOnlyList<string> Rows(A330SdPage page)
    {
        var rows = new List<string>(page.Lines.Count + page.Permanent.Count + 1);
        if (page.Title.Length > 0) rows.Add(page.Title);
        rows.AddRange(page.Lines);
        rows.AddRange(page.Permanent);
        return rows;
    }
}

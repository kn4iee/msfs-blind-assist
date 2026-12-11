namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// The colours an ECAM value, title, label or unit is drawn in when nothing is wrong with it (spec D8): values green,
/// titles and labels white, units cyan. One set for both displays: the E/WD's engine rows, unlabelled texts and fuel on
/// board, and every lower ECAM text. The E/WD's message lines are not values: they always say their colour.
internal static class A330EcamColours
{
    private static readonly HashSet<string> Normal = new(StringComparer.Ordinal) { "green", "white", "cyan" };

    /// The text, then its colour word (A330Colours.Name) when it has a colour that is not a normal one.
    public static string Said(string text, string? colour) =>
        colour is not null && !Normal.Contains(colour) ? text + " " + colour : text;
}

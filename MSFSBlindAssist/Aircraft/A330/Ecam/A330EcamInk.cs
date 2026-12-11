using MSFSBlindAssist.Aircraft.A330.Display;

namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// <summary>A drawn ECAM text trimmed of spaces at both ends, with the ECAM font's stand-in characters shown. X is where
/// its first non-space character starts and End where its last one ends; Advance is its character step. Both displays
/// read their texts through it: every lower ECAM text and the E/WD's upper texts (its message lines keep their lead,
/// which marks an item line). A class: two texts drawn alike are two texts.</summary>
internal sealed class A330EcamInk(A330Text source, string text, float x, float end, float advance)
{
    // The ECAM font steps 0.62-0.63 of its size: the advance of a text with one character.
    private const float OneCharacterAdvance = 0.63f;

    public A330Text Source { get; } = source;
    public string Text { get; } = text;
    public float X { get; } = x;
    public float End { get; } = end;
    public float Advance { get; } = advance;
    public float Baseline => Source.Baseline;

    /// <summary>Null for a text of nothing but spaces.</summary>
    public static A330EcamInk? Of(A330Text t)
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
        return new A330EcamInk(t, A330EcamCharacters.Display(trimmed), x, end, advance);
    }
}

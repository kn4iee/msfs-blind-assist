namespace MSFSBlindAssist.Aircraft.A330;

internal static partial class A330CalloutRows
{
    public const string EwdWarningsKey = "A330_CALLOUT_EWD_WARNINGS";
    public const string EwdCautionsKey = "A330_CALLOUT_EWD_CAUTIONS";
    public const string EwdMemosKey = "A330_CALLOUT_EWD_MEMOS";

    /// <summary>The E/WD's call-outs: warnings, cautions and memos.</summary>
    public static readonly IReadOnlyList<(string Key, string Label)> Ecam = new[]
    {
        (EwdWarningsKey, "E/WD warnings"),
        (EwdCautionsKey, "E/WD cautions"),
        (EwdMemosKey, "E/WD memos"),
    };
}

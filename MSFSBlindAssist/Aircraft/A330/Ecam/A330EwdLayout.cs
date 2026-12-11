namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// Where the E/WD's areas lie, in the display's 780 x 780 pixels.
internal static class A330EwdLayout
{
    // Lowest upper text at baseline 505 (1+F), first message line at 557 (p08_ewd_idle_rr).
    public const float MessageBaseline = 530f;
    // Left message lines start at x 22, right ones at x 528 (p08_ewd_ground_rr).
    public const float RightAreaX = 400f;
    // Left line pitch 30.5, right 28 (p08_ewd_ground_rr): texts within this of the line's first text are one line.
    public const float LineTolerance = 12f;
    // The fuel on board and its unit are drawn at baseline 493 (p08_ewd_idle_rr, p08_ewd_caution_ge), unit at x 246.
    public const float FuelBaseline = 493f;
    public const float FuelTolerance = 8f;
    public const float FuelMaxX = 300f;
    // LBS/H drawn at baseline 262, x 71 on the Rolls-Royce layout (p08_ewd_idle_rr); the GE layout draws KG/H at 396 (p08_ewd_caution_ge).
    public const float RrFuelFlowUnitBaseline = 262f;
    public const float RrFuelFlowUnitMaxX = 160f;
    // Baseline match of a label-table entry: a label's value rows sit within this of its drawn baseline (p08_ewd_idle_rr).
    public const float LabelTolerance = 8f;
}

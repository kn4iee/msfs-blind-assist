namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// Where a text sits on an ECAM display, in thirds of its 780 x 780 pixels (the display size measured in p08_ewd_ground_rr).
internal static class A330EcamPlace
{
    // Thirds of 780: 260 and 520.
    private const float Third = 260f;
    private const float TwoThirds = 520f;

    /// "Upper left" ... "Lower right"; the middle of the display is "Centre".
    public static string Of(float x, float baseline)
    {
        int column = x < Third ? 0 : x < TwoThirds ? 1 : 2;
        int row = baseline < Third ? 0 : baseline < TwoThirds ? 1 : 2;
        string[] columns = { "left", "centre", "right" };
        string[] rows = { "Upper", "Middle", "Lower" };
        if (row == 1 && column == 1) return "Centre";
        return $"{rows[row]} {columns[column]}";
    }
}

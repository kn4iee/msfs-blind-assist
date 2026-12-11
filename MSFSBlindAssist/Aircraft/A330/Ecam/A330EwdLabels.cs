namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// The measured names of the E/WD's upper-part values (2026-12-11, p08_ewd_idle_rr against the simulator's own values).
internal static class A330EwdLabels
{
    private sealed record Entry(string Name, float[] Baselines, (float Min, float Max)[] XRanges, bool RrOnly);

    private static readonly (float, float)[] Right = { (600f, 780f) };
    private static readonly (float, float)[] EngineCentre = { (180f, 320f), (480f, 620f) };
    private static readonly (float, float)[] EngineOuter = { (0f, 160f), (620f, 780f) };

    private static readonly Entry[] Entries =
    {
        // FLX with 1.528 = INI_THRUST_FLEX_EPR 1.5286 (p08_ewd_idle_rr)
        new("Thrust limit", new[] { 30f, 60f }, Right, false),
        // 49!C = INI_FLEX_TEMPERATURE 49 (p08_ewd_idle_rr)
        new("Flex temperature", new[] { 91f }, Right, false),
        // 1.052 1.048 = INI_ENGINE1_EPR 1.0516, INI_ENGINE2_EPR 1.0476
        new("EPR", new[] { 147f }, EngineCentre, true),
        // 428 424 = INI_ENG1_EGT 428.7, INI_ENG2_EGT 424.1
        new("EGT", new[] { 261f }, EngineCentre, true),
        // 3880 3640 = INI_FUEL_FLOW1/2 0.49/0.46 kg/s as lb/h
        new("FF", new[] { 289f }, EngineOuter, true),
        // 66.7 65.9 = INI_ENG1_N3 66.66, INI_ENG2_N3 65.92
        new("N3", new[] { 373f }, EngineOuter, true),
        // 28.8 26.9 = INI_ENGINE1_N1 28.77, INI_ENGINE2_N1 26.87
        new("N1", new[] { 396f }, EngineCentre, true),
        // 1+F with FLAPS HANDLE INDEX 1 (p08_ewd_idle_rr)
        new("Flaps", new[] { 505f }, new[] { (420f, 620f) }, false),
    };

    /// The name of the value drawn at (x, baseline), or null when the table does not know that place.
    public static string? NameAt(float x, float baseline, bool rrLayout)
    {
        foreach (var e in Entries)
        {
            if (e.RrOnly && !rrLayout) continue;
            if (!e.Baselines.Any(b => Math.Abs(b - baseline) <= A330EwdLayout.LabelTolerance)) continue;
            if (e.XRanges.Any(r => x >= r.Min && x <= r.Max)) return e.Name;
        }
        return null;
    }
}

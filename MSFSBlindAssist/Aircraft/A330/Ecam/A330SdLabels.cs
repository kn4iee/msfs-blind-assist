namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// <summary>
/// The measured names of the lower ECAM's values that the display draws without a label (its labels are part of the
/// picture, not texts). Each entry was proven on 2026-12-11 by a simulator variable that read the same as the drawn
/// value, named in its comment with the fixture it was read in. Nothing else is named: any other text reads with its
/// place.
/// </summary>
internal static class A330SdLabels
{
    /// <summary>A value drawn within this many pixels of an entry's baseline is that entry's.</summary>
    private const float BaselineTolerance = 8f;

    /// <summary>One name: its page, its baseline and the x ranges it is drawn in (lower bound kept, upper left out).</summary>
    private sealed record Entry(A330SdPageId Page, string Name, float Baseline, (float Min, float Max)[] XRanges);

    private static (float, float)[] At(float min, float max) => new[] { (min, max) };

    private static readonly Entry[] Entries =
    {
        // p08_sd_apu: INI_APU_GEN_LOAD_NEW read 33, drawn 34
        new(A330SdPageId.Apu, "APU generator load", 179f, At(100f, 250f)),
        // p08_sd_apu: INI_APU_GEN_VOLTAGE read 115, drawn 116
        new(A330SdPageId.Apu, "APU generator voltage", 207f, At(100f, 250f)),
        // p08_sd_apu: INI_APU_GEN_FREQ read 400
        new(A330SdPageId.Apu, "APU generator frequency", 234f, At(100f, 250f)),
        // p08_sd_apu: INI_APU_PSI read 35
        new(A330SdPageId.Apu, "APU bleed pressure", 237f, At(450f, 650f)),
        // p08_sd_apu: INI_APU_N1 read 100
        new(A330SdPageId.Apu, "APU N", 450f, At(150f, 300f)),
        // p08_sd_apu: INI_APU_EGT read 452.7, drawn 450
        new(A330SdPageId.Apu, "APU EGT", 607f, At(150f, 300f)),
    };

    /// <summary>The name of a value the page draws without a label, by where it is drawn; null when none is established.</summary>
    public static string? NameAt(A330SdPageId page, float x, float baseline)
    {
        foreach (var e in Entries)
        {
            if (e.Page != page || Math.Abs(e.Baseline - baseline) > BaselineTolerance) continue;
            if (e.XRanges.Any(r => x >= r.Min && x < r.Max)) return e.Name;
        }
        return null;
    }
}

namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// <summary>
/// The measured names of the lower ECAM's values that the display draws without a label (its labels are part of the
/// picture, not texts). Each entry was proven on 2026-12-11 by a simulator variable that read the same as the drawn
/// value, named in its comment with the fixture it was read in, except "Fuel used unit" (the unit drawn under the fuel
/// used values) and the EL/AC page's APU generator entries (proven on the APU page by the same variables, the EL/AC
/// fixture showing the same values). Nothing else is named: any other text reads with its place.
/// </summary>
internal static class A330SdLabels
{
    /// <summary>A value drawn within this many pixels of an entry's baseline is that entry's.</summary>
    private const float BaselineTolerance = 8f;

    /// <summary>One name: its page, its baseline and the x ranges it is drawn in (lower bound kept, upper left out).</summary>
    private sealed record Entry(A330SdPageId Page, string Name, float Baseline, (float Min, float Max)[] XRanges);

    private static (float, float)[] At(float min, float max) => new[] { (min, max) };

    /// <summary>An engine page's two columns: engine 1 left, engine 2 right.</summary>
    private static readonly (float, float)[] EngineSides = { (150f, 300f), (450f, 600f) };

    private static readonly Entry[] Entries =
    {
        // ENG, Rolls-Royce layout only (A330SdPage tells it apart). p08_sd_eng_running: INI_ENGINE1_N2 and INI_ENGINE2_N2 read 94.5
        new(A330SdPageId.Eng, "N2", 56f, EngineSides),
        // p08_sd_eng_running: INI_ENG1_FUEL_USED and INI_ENG2_FUEL_USED read the same (kg, drawn in lb: 610, 560); drawn at 115 and 117
        new(A330SdPageId.Eng, "Fuel used", 116f, EngineSides),
        // p08_sd_eng_running: LBS, the unit the fuel used values are drawn in
        new(A330SdPageId.Eng, "Fuel used unit", 133f, At(300f, 450f)),
        // p08_sd_eng_running: INI_ENG1_OIL_QUANTITY and INI_ENG2_OIL_QUANTITY read the same (17.6, 18.9)
        new(A330SdPageId.Eng, "Oil quantity", 228f, EngineSides),
        // p08_sd_eng_running: INI_ENG1_OIL_PRESSURE and INI_ENG2_OIL_PRESSURE read the same (99)
        new(A330SdPageId.Eng, "Oil pressure", 312f, EngineSides),
        // p08_sd_eng_running: INI_ENGINE1_OIL_TEMPERATURE and INI_ENGINE2_OIL_TEMPERATURE read the same (48, 45)
        new(A330SdPageId.Eng, "Oil temperature", 364f, EngineSides),
        // p08_sd_eng_running: INI_ENG1_VIB_N1 and INI_ENG2_VIB_N1 read the same (1.3)
        new(A330SdPageId.Eng, "N1 vibration", 434f, EngineSides),
        // p08_sd_eng_running: INI_ENG1_VIB_N2 and INI_ENG2_VIB_N2 read the same (0.9)
        new(A330SdPageId.Eng, "N2 vibration", 472f, EngineSides),
        // p08_sd_eng_running: INI_ENG1_VIB_N3 and INI_ENG2_VIB_N3 read the same (0.8)
        new(A330SdPageId.Eng, "N3 vibration", 510f, EngineSides),

        // p08_sd_elac: the APU generator's load, voltage and frequency (32, 116, 400), proven by the APU page entries'
        // variables INI_APU_GEN_LOAD_NEW, INI_APU_GEN_VOLTAGE and INI_APU_GEN_FREQ
        new(A330SdPageId.ElecAc, "APU generator load", 426f, At(300f, 420f)),
        new(A330SdPageId.ElecAc, "APU generator voltage", 455f, At(300f, 420f)),
        new(A330SdPageId.ElecAc, "APU generator frequency", 482f, At(300f, 420f)),
        // p08_sd_elac: INI_IDG1_TEMPERATURE and INI_IDG2_TEMPERATURE read 12
        new(A330SdPageId.ElecAc, "IDG temperature", 565f, new[] { (0f, 150f), (600f, 800f) }),

        // p08_sd_eldc: INI_BATTERY1_CURR_VOLTAGE read 28
        new(A330SdPageId.ElecDc, "Battery 1 voltage", 248f, At(100f, 250f)),
        // p08_sd_eldc: INI_BATTERY2_CURR_VOLTAGE read 28
        new(A330SdPageId.ElecDc, "Battery 2 voltage", 248f, At(300f, 450f)),
        // p08_sd_eldc: INI_BATTERY3_CURR_VOLTAGE read 26.5, drawn 27
        new(A330SdPageId.ElecDc, "APU battery voltage", 248f, At(500f, 650f)),
        // p08_sd_eldc: INI_TR1_AMPS read 62.55, drawn 63
        new(A330SdPageId.ElecDc, "TR 1 current", 581f, At(0f, 150f)),
        // p08_sd_eldc: INI_TR2_AMPS read 74.55, drawn 75
        new(A330SdPageId.ElecDc, "TR 2 current", 581f, At(400f, 520f)),

        // p08_sd_bleed: INI_PACK1_TEMPERATURE read 179.6 (drawn 179), INI_PACK2_TEMPERATURE 181.8 (drawn 181)
        new(A330SdPageId.Bleed, "Pack temperature", 217f, new[] { (100f, 250f), (500f, 650f) }),

        // p08_sd_press: INI_LANDING_ELEVATION (997 in p08_sd_cruise), drawn 1000; AUTO is drawn beside it
        new(A330SdPageId.Press, "Landing elevation", 48f, At(480f, 600f)),
        // p08_sd_press: INI_CABIN_ALT read 360
        new(A330SdPageId.Press, "Cabin altitude", 251f, At(560f, 700f)),

        // p08_sd_fuel: FUEL TOTAL QUANTITY WEIGHT read 141246 lb, drawn 141240 (its unit LBS drawn after it, x 271)
        new(A330SdPageId.Fuel, "FOB", 621f, At(100f, 250f)),

        // CRUISE, on both layouts (only the Rolls-Royce one was captured). p08_sd_cruise: INI_ENG1_OIL_QUANTITY read 17.55, drawn 17
        new(A330SdPageId.Cruise, "Oil quantity", 251f, EngineSides),
        // p08_sd_cruise: INI_ENG1_VIB_N1 read 1.261, INI_ENG2_VIB_N1 1.262, drawn 1.3
        new(A330SdPageId.Cruise, "N1 vibration", 312f, EngineSides),
        // p08_sd_cruise: INI_ENG1_VIB_N2 and INI_ENG2_VIB_N2 read 0.877, drawn 0.9
        new(A330SdPageId.Cruise, "N2 vibration", 342f, EngineSides),
        // p08_sd_cruise: INI_LANDING_ELEVATION read 997, drawn 1000; AUTO is drawn beside it
        new(A330SdPageId.Cruise, "Landing elevation", 441f, At(560f, 700f)),
        // p08_sd_cruise: INI_DELTA_PSI read 2.409, drawn 2.4
        new(A330SdPageId.Cruise, "Cabin differential pressure", 481f, At(300f, 420f)),
        // p08_sd_cruise: INI_CABIN_VVI read 236.4, drawn 240
        new(A330SdPageId.Cruise, "Cabin vertical speed", 533f, At(540f, 660f)),
        // p08_sd_cruise: INI_CABIN_ALT read 1180.3, drawn 1180
        new(A330SdPageId.Cruise, "Cabin altitude", 624f, At(540f, 660f)),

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

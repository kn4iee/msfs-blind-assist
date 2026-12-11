namespace MSFSBlindAssist.Aircraft.A330.Ecam;

/// The ECAM font's stand-in characters, as the pilot reads them.
internal static class A330EcamCharacters
{
    /// "!" is the font's degree sign: "49!C" is drawn where the flex temperature read 49 (p08_ewd_idle_rr). Every other character is itself.
    public static string Display(string text) => text.Replace('!', '°');
}

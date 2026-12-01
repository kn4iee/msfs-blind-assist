namespace MSFSBlindAssist.Aircraft.A330;

/// <summary>What the settle step hands the shared FCU announcer for one window: the phrase it settled on (null while
/// the window shows dashes), under the window's Ctrl+M row key, and whether BA's own write moved it (then it is
/// recorded as the baseline, never announced).</summary>
internal sealed record A330FcuHandover(A330FcuWindow Window, string Key, string? Phrase, bool OwnWrite);

/// <summary>
/// The A330's step in FRONT of the shared FCU announcer (<see cref="FcuValueAnnouncer"/>, through
/// <c>BaseAircraftDefinition.AnnounceFcuValue</c>): it hands a window's phrase over only once the dial has stopped
/// changing. The shared announcer speaks a change at the end of the batch that delivered it, so a knob turned one
/// click a second would otherwise speak every second.
///
/// The tick is a SAMPLE of the sim: the definition calls <see cref="OnSample"/> at the end of batch 1, which
/// SimConnect delivers once a second whether anything changed or not (PERIOD.SECOND, no CHANGED flag), while a
/// variable's own delivery arrives only when its value changed. A window is settled after
/// <see cref="QuietSamplesToSettle"/> samples in a row with the same phrase: two full quiet samples, so one click a
/// second, which can leave a single sample without a change, never settles mid-turn.
///
/// BA's own writes are marked (<see cref="Mark"/>): the next phrase a marked window settles on is handed over as
/// <see cref="A330FcuHandover.OwnWrite"/>, whatever time it took, since the settle can outlast the shared
/// announcer's 2.5 s echo window. A mark that moved nothing lapses after <see cref="MarkHoldSamples"/> settled samples.
///
/// Pure: no SimConnect, no speech, no clock. UI thread only (deliveries, batch ends and BA's writes all run there).
/// </summary>
internal sealed class A330FcuCallouts
{
    /// <summary>Quiet samples, after the one that carried the last change, before a window is handed over.</summary>
    internal const int QuietSamplesToSettle = 2;

    /// <summary>Settled samples a mark waits for the write it was set for (about five seconds).</summary>
    internal const int MarkHoldSamples = 5;

    /// <summary>The press key of the HDG-V/S / TRK-FPA key (the heading window's button and its panel row).</summary>
    internal const string TrkFpaPress = "A330_TRK_FPA";

    /// <summary>The four knobs, in the Ctrl+M rows' order.</summary>
    internal static readonly A330FcuWindow[] Windows =
        { A330FcuWindow.Speed, A330FcuWindow.Heading, A330FcuWindow.Altitude, A330FcuWindow.VerticalSpeed };

    /// <summary>The values the phrases are read from (dials and dashes), as delivered.</summary>
    private static readonly HashSet<string> Inputs = new(StringComparer.Ordinal)
    {
        A330SharedKeys.FcuSpd, A330SharedKeys.FcuHdg, A330SharedKeys.FcuTrk, A330SharedKeys.FcuAlt,
        A330SharedKeys.FcuVs, A330SharedKeys.FcuFpa,
        A330FcuState.SpeedDashed, A330FcuState.HeadingDashed, A330FcuState.VerticalSpeedDashed,
    };

    private sealed class WindowState
    {
        public bool Seen;
        public string? Last;
        public int Quiet;
        public bool HasSettled;
        public string? Settled;
        public int MarkLeft;
    }

    private readonly Dictionary<string, double> _values = new(StringComparer.Ordinal);
    private readonly Dictionary<A330FcuWindow, WindowState> _state = Windows.ToDictionary(w => w, _ => new WindowState());

    /// <summary>The knob's Ctrl+M row, and the key the shared announcer knows the window by. The heading row covers
    /// the track, the V/S row the flight path angle.</summary>
    public static string RowKey(A330FcuWindow window) => window switch
    {
        A330FcuWindow.Speed => A330SharedKeys.FcuSpd,
        A330FcuWindow.Heading => A330SharedKeys.FcuHdg,
        A330FcuWindow.Altitude => A330SharedKeys.FcuAlt,
        _ => A330SharedKeys.FcuVs,
    };

    /// <summary>True for a variable the phrases are read from (the six dials and the three dashes).</summary>
    public static bool IsInput(string key) => Inputs.Contains(key);

    /// <summary>The press key of a value window's own typed set.</summary>
    public static string WindowSet(A330FcuWindow window) => "set:" + window;

    /// <summary>
    /// The windows an own press or write moves AND something else already confirms (the A32NX's FcuEchoKeys
    /// principle): a value window's set says its own read-back; a speed or heading push or pull is said by
    /// "FCU SPEED Mode" / "FCU HEADING Mode"; the TRK-FPA key by its own state call-out. A press nothing else
    /// confirms (the V/S push or pull, SPD/MACH, whose call-out says only the unit) marks none, so the dial
    /// call-out is its confirmation. The altitude push and pull, ALT, metric altitude and the engage buttons move
    /// no dial.
    /// </summary>
    public static IReadOnlyList<A330FcuWindow> MarkedBy(string press) => press switch
    {
        "A330_SPD_PUSH" or "A330_SPD_PULL" => new[] { A330FcuWindow.Speed },
        "A330_HDG_PUSH" or "A330_HDG_PULL" => new[] { A330FcuWindow.Heading },
        TrkFpaPress => new[] { A330FcuWindow.Heading, A330FcuWindow.VerticalSpeed },
        _ when press.StartsWith("set:", StringComparison.Ordinal)
               && Enum.TryParse(press[4..], out A330FcuWindow window) => new[] { window },
        _ => Array.Empty<A330FcuWindow>(),
    };

    /// <summary>A delivery of a dial or a dashes variable (or the TRK-FPA mode, which the definition reads itself).</summary>
    public void Record(string key, double value) => _values[key] = value;

    /// <summary>BA is about to write: the next phrase each window settles on is its own write's.</summary>
    public void Mark(IEnumerable<A330FcuWindow> windows)
    {
        foreach (var window in windows) _state[window].MarkLeft = MarkHoldSamples;
    }

    /// <summary>The write a mark was set for was refused before anything was sent: the next settled phrase of each
    /// window is a knob turn again.</summary>
    public void Unmark(IEnumerable<A330FcuWindow> windows)
    {
        foreach (var window in windows) _state[window].MarkLeft = 0;
    }

    /// <summary>A flight load or a reconnect: forget what was seen and settled (and every mark); the values are kept,
    /// since a value that did not change is not delivered again.</summary>
    public void Reset()
    {
        foreach (var window in Windows) _state[window] = new WindowState();
    }

    /// <summary>A sample of the sim has been delivered: the windows that have just settled on a new phrase.</summary>
    public IReadOnlyList<A330FcuHandover> OnSample()
    {
        List<A330FcuHandover>? due = null;
        foreach (var window in Windows)
        {
            if (!TryPhrase(window, Read, out string? phrase)) continue;   // unread: nothing to say yet
            var s = _state[window];
            if (!s.Seen || !string.Equals(s.Last, phrase, StringComparison.Ordinal))
            {
                s.Seen = true;
                s.Last = phrase;
                s.Quiet = 0;
                continue;
            }
            if (s.Quiet < QuietSamplesToSettle) s.Quiet++;
            if (s.Quiet < QuietSamplesToSettle) continue;
            if (!s.HasSettled || !string.Equals(s.Settled, phrase, StringComparison.Ordinal))
            {
                (due ??= new()).Add(new A330FcuHandover(window, RowKey(window), phrase, s.MarkLeft > 0));
                s.HasSettled = true;
                s.Settled = phrase;
                s.MarkLeft = 0;
            }
            else if (s.MarkLeft > 0)
            {
                s.MarkLeft--;   // settled and unchanged: the mark waits a while for its write, then lapses
            }
        }
        return due ?? (IReadOnlyList<A330FcuHandover>)Array.Empty<A330FcuHandover>();
    }

    private double? Read(string key) => _values.TryGetValue(key, out double v) ? v : null;

    /// <summary>
    /// The window's phrase in the A330's own value words (<see cref="A330FcuEntry.Say"/>, the words its value windows
    /// and panel rows use): null while the window shows dashes (<see cref="A330FcuState.IsDashed"/>); the heading dial
    /// only in HDG-V/S and the track dial only in TRK-FPA, likewise V/S and FPA. Speed is Mach below 10, else knots,
    /// read from the value itself as the A32NX does, so the unit flag and the dial may arrive on different samples.
    /// False while the dial is unread (or a speed of 0 or less: the FCU never selects one, as FcuValuePhrases.Speed).
    /// </summary>
    public static bool TryPhrase(A330FcuWindow window, Func<string, double?> read, out string? phrase)
    {
        phrase = null;
        bool trackFpa = (read(A330SharedKeys.MTrkfpa) ?? 0) > 0.5;   // unread reads as HDG-V/S, as A330FcuState
        string? dashKey = window switch
        {
            A330FcuWindow.Speed => A330FcuState.SpeedDashed,
            A330FcuWindow.Heading => A330FcuState.HeadingDashed,
            A330FcuWindow.VerticalSpeed => A330FcuState.VerticalSpeedDashed,
            _ => null,   // the altitude window never shows dashes
        };
        if (dashKey != null && read(dashKey) is double dashed && A330FcuState.IsDashed(dashed)) return true;

        string valueKey = window switch
        {
            A330FcuWindow.Speed => A330SharedKeys.FcuSpd,
            A330FcuWindow.Heading => trackFpa ? A330SharedKeys.FcuTrk : A330SharedKeys.FcuHdg,
            A330FcuWindow.Altitude => A330SharedKeys.FcuAlt,
            _ => trackFpa ? A330SharedKeys.FcuFpa : A330SharedKeys.FcuVs,
        };
        if (read(valueKey) is not double value || double.IsNaN(value)) return false;
        if (window == A330FcuWindow.Speed && value <= 0) return false;
        phrase = A330FcuEntry.Say(window, value, machShown: window == A330FcuWindow.Speed && value < 10, trackFpa);
        return true;
    }
}

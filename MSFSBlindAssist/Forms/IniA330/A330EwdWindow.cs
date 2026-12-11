using MSFSBlindAssist.Accessibility;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330.Display;
using MSFSBlindAssist.Aircraft.A330.Ecam;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Forms.IniA330;

/// <summary>
/// The E/WD window (upper ECAM): the display's engine values, texts, fuel on board and memo and message lines as one list
/// (<see cref="A330EwdText"/>), then the ECAM keys that change it. The colours are part of the reading, so the list says
/// "Colours not read yet" while the frame has none.
/// </summary>
internal sealed class A330EwdWindow : A330DisplayWindow
{
    internal const string Title = "A330 E/WD";
    internal const string ListName = "E/WD display";

    /// <summary>The ECAM panel's keys under the list, each pressed as the panel presses a button (value 1). The emergency
    /// cancel guard is no key of the window: a press is not refused for it.</summary>
    private static readonly IReadOnlyList<A330KeyRow> Keys =
    [
        new("A330_TO_CONFIG", 1),
        new("A330_ECAM_CLR", 1),
        new("A330_ECAM_RCL", 1),
        new("A330_ECAM_STS", 1),
        new("A330_ECAM_EMER_CANC", 1),
        new("A330_ECAM_ALL", 1),
    ];

    public A330EwdWindow(IniA330Definition aircraft, SimConnectManager sim, ScreenReaderAnnouncer announcer)
        : base(Title, ListName, aircraft, sim, announcer, A330Gauge.Ewd, 250)
    {
    }

    /// <summary>Shown without taking the focus (a test).</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal bool ShowInactive { get; set; }

    protected override bool ShowWithoutActivation => ShowInactive;

    protected override bool NeedsColours => true;

    protected override IReadOnlyList<A330KeyRow> KeyRows => Keys;

    protected override IReadOnlyList<string> Rows(A330Frame frame) =>
        A330EwdPage.From(frame) is { } page ? A330EwdText.Rows(page) : [];
}

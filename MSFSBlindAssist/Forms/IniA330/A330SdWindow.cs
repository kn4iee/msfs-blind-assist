using MSFSBlindAssist.Accessibility;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330.Display;
using MSFSBlindAssist.Aircraft.A330.Ecam;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Forms.IniA330;

/// <summary>
/// The system display window (lower ECAM): the page shown as one list (<see cref="A330SdText"/>: its title, its lines,
/// then the band every page shares), then the ECAM keys that change it. The page is the one the page variable says
/// shows; while the display still draws the page before, the list shows the new page's title alone. The colours are
/// part of the reading, so the list says "Colours not read yet" while the frame has none.
/// </summary>
internal sealed class A330SdWindow : A330DisplayWindow
{
    internal const string Title = "A330 system display";
    internal const string ListName = "System display";

    /// <summary>The ECAM panel's page keys in page-number order, then STS, ALL, CLR and RCL, each pressed as the panel
    /// presses a button (value 1). The C/B key is left out: measured, it left the page as it was.</summary>
    private static readonly IReadOnlyList<A330KeyRow> Keys =
    [
        new("A330_ECAM_ENG", 1),
        new("A330_ECAM_HYD", 1),
        new("A330_ECAM_ELAC", 1),
        new("A330_ECAM_ELDC", 1),
        new("A330_ECAM_BLEED", 1),
        new("A330_ECAM_COND", 1),
        new("A330_ECAM_PRESS", 1),
        new("A330_ECAM_FUEL", 1),
        new("A330_ECAM_APU", 1),
        new("A330_ECAM_FCTL", 1),
        new("A330_ECAM_DOOR", 1),
        new("A330_ECAM_WHEEL", 1),
        new("A330_ECAM_STS", 1),
        new("A330_ECAM_ALL", 1),
        new("A330_ECAM_CLR", 1),
        new("A330_ECAM_RCL", 1),
    ];

    private readonly Func<int?> _activePage;

    /// <param name="activePage">L:INI_ECAM_ACTIVE_PAGE as the simulator last sent it, null while unread (then no page
    /// is known and nothing is named).</param>
    public A330SdWindow(IniA330Definition aircraft, SimConnectManager sim, ScreenReaderAnnouncer announcer, Func<int?> activePage)
        : base(Title, ListName, aircraft, sim, announcer, A330Gauge.Sd, 250)
    {
        ArgumentNullException.ThrowIfNull(activePage);
        _activePage = activePage;
    }

    /// <summary>Shown without taking the focus (a test).</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal bool ShowInactive { get; set; }

    protected override bool ShowWithoutActivation => ShowInactive;

    protected override bool NeedsColours => true;

    protected override IReadOnlyList<A330KeyRow> KeyRows => Keys;

    protected override IReadOnlyList<string> Rows(A330Frame frame) =>
        A330SdPage.From(frame, _activePage() ?? 0) is { } page ? A330SdText.Rows(page) : [];
}

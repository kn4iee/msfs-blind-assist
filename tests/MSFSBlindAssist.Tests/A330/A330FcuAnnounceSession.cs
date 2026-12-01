using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Services;
using MSFSBlindAssist.Settings;
using MSFSBlindAssist.SimConnect;

namespace MSFSBlindAssist.Tests;

/// <summary>Shared by the A330 FCU call-out tests: a clean Ctrl+M mute list per test (restored after) and a
/// session that drives the app's generic announce path for a watched variable.</summary>
public abstract class A330FcuAnnounceTestBase : IDisposable
{
    private readonly List<string> _savedMutes;

    protected A330FcuAnnounceTestBase()
    {
        _savedMutes = SettingsManager.Current.A330DisabledMonitorVariables;
        SettingsManager.Current.A330DisabledMonitorVariables = new List<string>();
        SettingsManager.Current.RebuildDisabledMonitorVariableCaches();
    }

    public void Dispose()
    {
        SettingsManager.Current.A330DisabledMonitorVariables = _savedMutes;
        SettingsManager.Current.RebuildDisabledMonitorVariableCaches();
    }

    public static TheoryData<string> Cultures() => new() { "de-DE", "sv-SE", "en-US" };

    protected static void Mute(string key)
    {
        SettingsManager.Current.A330DisabledMonitorVariables.Add(key);
        SettingsManager.Current.RebuildDisabledMonitorVariableCaches();
    }

    /// <summary>MainForm's Step 6 for a Continuous announced variable: the definition first, the Ctrl+M mute, the
    /// description from the variable, the monitor's first-reading rule.</summary>
    protected sealed class Session
    {
        public readonly IniA330Definition Def = new();
        internal readonly SpeechCapture Speech = new();
        private readonly SimVarMonitor _monitor = new();
        private readonly Dictionary<string, SimVarDefinition> _vars;

        public Session()
        {
            _vars = Def.GetVariables();
            _monitor.EnableAnnouncements();
            _monitor.ValueChanged += (_, e) => { if (!e.IsInitialValue && e.Description.Length > 0) Speech.Announce(e.Description); };
        }

        public void Deliver(string key, double value)
        {
            if (Def.ProcessSimVarUpdate(key, value, Speech)) return;
            var d = _vars[key];
            if (!d.IsAnnounced || d.UpdateFrequency != UpdateFrequency.Continuous) return;
            if (IniA330Definition.DisabledMonitorSet.Contains(key)) return;
            string description = d.ValueDescriptions.TryGetValue(value, out string? text)
                ? $"{d.DisplayName}: {text}"
                : FormattableString.Invariant($"{d.DisplayName}: {value}");
            _monitor.ProcessUpdate(key, value, description);
        }
    }
}

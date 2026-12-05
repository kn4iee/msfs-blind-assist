using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MSFSBlindAssist.Accessibility;
using MSFSBlindAssist.Aircraft;
using MSFSBlindAssist.Aircraft.A330;
using MSFSBlindAssist.FirstOfficer.IniAirbus;
using MSFSBlindAssist.SimConnect;
using Xunit;

namespace MSFSBlindAssist.Tests.FirstOfficer;

/// <summary>
/// The A330's autobrake MAX is a press of the HI key, and a press of the level already armed turns it off. On the flight
/// of 2026-12-04 the Taxi checklist pressed MAX, the Brakes panel then pressed LO, MED and MAX, and a second First Officer
/// press of MAX five seconds later never read MAX again: a press over MAX, from a reading that did not match the aircraft.
/// So the First Officer reads the autobrake fresh just before it presses, and presses only over a level that read is
/// sure is not MAX.
/// </summary>
public class IniAirbusAutobrakePressTests
{
    private static readonly IniAirbusKeys Keys = IniAirbusKeys.A330;
    private const string MaxKey = "AIRLINER_AUTOBRK_HI";

    /// <summary>The definition, in a test: every write the executor hands it is recorded and lands at once (the read
    /// takes the value written), and nothing reaches a simulator.</summary>
    private sealed class Recording : IniA330Definition
    {
        public List<(string Key, double Value)> Writes { get; } = new();

        public override bool HandleUIVariableSet(string varKey, double value, SimVarDefinition varDef,
            SimConnectManager simConnect, ScreenReaderAnnouncer announcer)
        {
            Writes.Add((varKey, value));
            SeededSimConnectCache.Cache(simConnect)[varKey] = value;
            return true;
        }
    }

    private sealed record Rig(IniAirbusActionExecutor Exec, Recording Def, List<string> FreshReads);

    /// <summary>An executor over a connected manager whose cache holds <paramref name="cached"/>, where a fresh read of a
    /// key answers <paramref name="fresh"/> for it (and leaves it in the cache, as a delivery does), or nothing.</summary>
    private static Rig Build(IReadOnlyDictionary<string, double?> fresh, params (string Key, double Value)[] cached)
    {
        var sc = SeededSimConnectCache.ConnectedWith(cached);
        SeededSimConnectCache.InputEvents(sc)[MaxKey] = 1;
        foreach (var (c, i) in A330ControlMap.Embedded.Controls.Where(c => !string.IsNullOrEmpty(c.Event)).Select((c, i) => (c, i)))
            SeededSimConnectCache.InputEvents(sc).TryAdd(c.Event!, (ulong)(i + 2));
        var def = new Recording();
        var exec = new IniAirbusActionExecutor(Keys);
        exec.SetSimConnect(sc);
        exec.SetDefinition(def);
        exec.SetAnnouncer(new GatedSpeechCapture());
        exec.Wait = _ => Task.CompletedTask;
        var asked = new List<string>();
        exec.FreshRead = (manager, key) =>
        {
            asked.Add(key);
            double? answer = fresh.TryGetValue(key, out var a) ? a : null;
            if (answer is double v) SeededSimConnectCache.Cache(manager)[key] = v;
            return Task.FromResult(answer);
        };
        return new Rig(exec, def, asked);
    }

    [Fact]
    public async Task Max_is_not_pressed_when_the_fresh_read_already_shows_it_whatever_the_cache_said()
    {
        // the cache still says MED, the aircraft is at MAX: a press would turn it off
        var rig = Build(new Dictionary<string, double?> { [IniAirbusKeys.Autobrake] = 3 }, (IniAirbusKeys.Autobrake, 2));

        bool done = await rig.Exec.Set(IniAirbusKeys.Autobrake, IniAirbusKeys.AutobrakeMax);

        Assert.True(done);
        Assert.Empty(rig.Def.Writes);
        Assert.Equal(new[] { IniAirbusKeys.Autobrake }, rig.FreshReads);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Max_is_pressed_over_a_level_the_fresh_read_shows_is_not_max(double level)
    {
        // the cache said MAX (stale): the fresh read is what decides
        var rig = Build(new Dictionary<string, double?> { [IniAirbusKeys.Autobrake] = level }, (IniAirbusKeys.Autobrake, 3));

        bool done = await rig.Exec.Set(IniAirbusKeys.Autobrake, IniAirbusKeys.AutobrakeMax);

        Assert.True(done);
        Assert.Equal(new[] { (IniAirbusKeys.Autobrake, (double)IniAirbusKeys.AutobrakeMax) }, rig.Def.Writes);
    }

    [Fact]
    public async Task Nothing_is_pressed_when_the_fresh_read_does_not_answer()
    {
        var rig = Build(new Dictionary<string, double?>(), (IniAirbusKeys.Autobrake, 2));

        bool done = await rig.Exec.Set(IniAirbusKeys.Autobrake, IniAirbusKeys.AutobrakeMax);

        Assert.False(done);
        Assert.Empty(rig.Def.Writes);
    }

    [Fact]
    public async Task Only_the_autobrake_takes_a_fresh_read_first()
    {
        // a map switch: its press is planned from the cache as before, with no fresh read and no added wait
        var rig = Build(new Dictionary<string, double?>(), ("A330_BEACON", 0));

        await rig.Exec.Set("A330_BEACON", 1);

        Assert.Empty(rig.FreshReads);
        Assert.Equal(new[] { ("A330_BEACON", 1.0) }, rig.Def.Writes);
    }
}

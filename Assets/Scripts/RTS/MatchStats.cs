using System.Collections.Generic;
using UnityEngine;

public static class MatchStats
{
    public enum Kind { UnitsBuilt, UnitsLost, BuildingsBuilt, BuildingsLost, Kills, Earned, Research }
    public static readonly string[] Headers = { "UNITS\nBUILT", "UNITS\nLOST", "BUILDINGS\nBUILT", "BUILDINGS\nLOST", "KILLS", "CREDITS\nEARNED", "RESEARCH" };
    public static readonly int[] Values = new int[Headers.Length];

    public static void Add(Kind k, int n = 1) => Values[(int)k] += n;

    public class Series { public int team; public readonly List<Vector2> army = new(), earned = new(); }
    public static readonly List<Series> Timeline = new();
    const float SampleEvery = 5f;
    static float nextSample;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        System.Array.Clear(Values, 0, Values.Length);
        Timeline.Clear();
        nextSample = 0f;
    }

    public static void Tick(bool force = false)
    {
        float t = Skirmish.Elapsed;
        if (!force && t < nextSample) return;
        nextSample = t + SampleEvery;

        var army = new Dictionary<int, int>();
        foreach (var s in Timeline) army[s.team] = 0;
        foreach (var h in Health.All)
        {
            if (h == null || h.IsDead || h.team < 0 || h.team == Creep.Team) continue;
            army.TryGetValue(h.team, out int v);
            if (!h.TryGetComponent(out Harvester _) && h.TryGetComponent(out SelectableUnit u)) v += u.Cost;
            army[h.team] = v;
        }
        foreach (var (team, value) in army)
        {
            var s = Timeline.Find(x => x.team == team);
            if (s == null) Timeline.Add(s = new Series { team = team });
            s.army.Add(new Vector2(t, value));
            int earned = EarnedBy(team);
            if (earned >= 0) s.earned.Add(new Vector2(t, earned));
        }
    }

    public static int EarnedBy(int team)
    {
        if (!Net.Online) return team == 0 ? Values[(int)Kind.Earned] : TeamEconomy.Earned(team);
        var room = RoomState.Instance;
        int slot = Net.ToSlot(team);
        if (slot == Net.LocalSlot && !Net.Watching) return Values[(int)Kind.Earned];
        if (room == null || slot < 0 || slot >= RoomService.MaxPlayers) return -1;
        var rp = RoomPlayer.Of(room.Slots[slot]);
        if (rp != null) return rp.Stats[(int)Kind.Earned];
        return room.HasStateAuthority ? TeamEconomy.Earned(team) : -1;
    }
}

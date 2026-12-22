using System;
using System.Collections.Generic;
using DSP_AP.Archipelago;

namespace DSP_AP.Services;

internal static class MilestoneCheckService
{
    private static GameHistoryData history;
    private static MilestoneSettings settings;
    private static long lastTick;
    private static HashSet<long> reported = new();

    public static long[] GetCompletedLocations(MilestoneSettings current)
    {
        var milestones = GameMain.data?.milestoneSystem;
        return milestones == null
            ? Array.Empty<long>()
            : MilestoneLocations.GetCompleted(current.Milestones, milestones.MilestoneUnlocked);
    }

    public static void Update(ArchipelagoClient client)
    {
        if (!ArchipelagoClient.Authenticated || GameMain.history == null || client.Milestones.Milestones.Length == 0)
            return;

        var current = client.Milestones;
        long tick = GameMain.gameTick;
        if (!ReferenceEquals(history, GameMain.history) || !ReferenceEquals(settings, current))
        {
            history = GameMain.history;
            settings = current;
            lastTick = tick - 60;
            reported.Clear();
        }
        if (tick >= lastTick && tick - lastTick < 60)
            return;
        lastTick = tick;
        var completed = new HashSet<long>(GetCompletedLocations(current));
        if (!reported.SetEquals(completed))
        {
            client.CheckLocationsAsync();
            reported = completed;
        }
    }
}

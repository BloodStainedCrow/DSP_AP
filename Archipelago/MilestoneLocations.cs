using System;
using System.Collections.Generic;
using System.Linq;

namespace DSP_AP.Archipelago;

public static class MilestoneLocations
{
    public const int LocationOffset = 40000;

    public static long[] GetCompleted(IEnumerable<int> milestones, Func<int, bool> isUnlocked)
    {
        return milestones.Where(isUnlocked).Select(id => (long)LocationOffset + id).ToArray();
    }
}

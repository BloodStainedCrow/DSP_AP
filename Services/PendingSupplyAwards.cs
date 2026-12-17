using System;
using System.Collections.Generic;
using System.Linq;

namespace DSP_AP.Services;

public static class PendingSupplyAwards
{
    private const int SupplyKeyOffset = -400000000;

    public static void Add(IDictionary<int, int> values, int supplyId)
    {
        if (supplyId <= 46000 || supplyId >= 47000)
            throw new ArgumentOutOfRangeException(nameof(supplyId));
        int key = SupplyKeyOffset - supplyId;
        values.TryGetValue(key, out int pending);
        values[key] = checked(pending + 1);
    }

    public static void Resolve(IDictionary<int, int> values, IDictionary<int, int[]> supplies,
        Func<int, bool> isAvailable, Func<int, int> getStackSize)
    {
        foreach (var supply in supplies)
        {
            int key = SupplyKeyOffset - supply.Key;
            if (!values.TryGetValue(key, out int pending) || pending <= 0)
                continue;
            int itemId = supply.Value.LastOrDefault(isAvailable);
            if (itemId == 0)
                continue;
            int count = checked(pending * getStackSize(itemId));
            if (count <= 0)
                throw new InvalidOperationException($"Supply item {itemId} has no stack size.");
            PendingItemAwards.Add(values, itemId, count);
            values.Remove(key);
        }
    }
}

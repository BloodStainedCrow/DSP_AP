using System;
using System.Collections.Generic;
using System.Linq;

namespace DSP_AP.Services;

public static class PendingItemAwards
{
    private const int ItemKeyOffset = -300000000;
    private const int MaxItemId = 12000;

    public static void Add(IDictionary<int, int> values, int itemId, int count)
    {
        if (itemId <= 0 || itemId >= MaxItemId)
            throw new ArgumentOutOfRangeException(nameof(itemId));
        if (count <= 0)
            return;
        int key = ItemKeyOffset - itemId;
        values.TryGetValue(key, out int pending);
        values[key] = checked(pending + count);
    }

    public static Dictionary<int, int> Deliver(IDictionary<int, int> values, Func<int, int, int> insert)
    {
        var delivered = new Dictionary<int, int>();
        int[] keys = values.Keys.Where(key => key < ItemKeyOffset && key > ItemKeyOffset - MaxItemId).ToArray();
        foreach (int key in keys)
        {
            int itemId = ItemKeyOffset - key;
            int count = values[key];
            int inserted = insert(itemId, count);
            if (inserted < 0 || inserted > count)
                throw new InvalidOperationException("Inventory returned an invalid inserted item count.");
            if (inserted == count)
                values.Remove(key);
            else
                values[key] = count - inserted;
            if (inserted > 0)
                delivered[itemId] = inserted;
        }
        return delivered;
    }
}

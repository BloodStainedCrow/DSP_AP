using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace DSP_AP.Archipelago;

internal sealed class MilestoneSettings
{
    [JsonProperty("milestones")]
    public int[] Milestones = Array.Empty<int>();

    [JsonProperty("supplies")]
    public Dictionary<int, int[]> Supplies = new();

    public static bool IsSupplyId(int itemId) => itemId > 46000 && itemId < 47000;

    public static MilestoneSettings Parse(Dictionary<string, object> slotData)
    {
        var settings = JsonConvert.DeserializeObject<MilestoneSettings>(JsonConvert.SerializeObject(slotData))
            ?? new MilestoneSettings();
        if (settings.Milestones == null || settings.Milestones.Any(id => id < 1 || id > 42)
            || settings.Supplies == null || settings.Supplies.Any(supply => !IsSupplyId(supply.Key)
                || supply.Value == null || supply.Value.Length == 0
                || supply.Value.Any(id => id <= 0 || id >= 12000)))
            throw new InvalidOperationException("Invalid DSP milestone or supply data.");
        return settings;
    }
}

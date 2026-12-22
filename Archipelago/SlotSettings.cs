using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace DSP_AP.Archipelago;

public class SlotSettings
{
    private const int FreeSamplesKey = -900000001;
    private const int BuildingsOnlyKey = -900000002;

    [JsonProperty("free_samples")]
    public int FreeSamples;
    [JsonProperty("free_sample_buildings_only")]
    public bool FreeSampleBuildingsOnly = true;

    public static SlotSettings Parse(Dictionary<string, object> slotData)
    {
        var settings = JsonConvert.DeserializeObject<SlotSettings>(JsonConvert.SerializeObject(slotData)) ?? new SlotSettings();
        if (settings.FreeSamples < 0 || settings.FreeSamples > 3)
            throw new InvalidOperationException("Unknown free sample mode.");
        return settings;
    }

    public void Save(IDictionary<int, int> values)
    {
        values[FreeSamplesKey] = FreeSamples;
        values[BuildingsOnlyKey] = FreeSampleBuildingsOnly ? 1 : 0;
    }

    public static SlotSettings Load(IDictionary<int, int> values)
    {
        return new SlotSettings
        {
            FreeSamples = values.TryGetValue(FreeSamplesKey, out int samples) ? samples : 0,
            FreeSampleBuildingsOnly = !values.TryGetValue(BuildingsOnlyKey, out int buildings) || buildings != 0,
        };
    }
}

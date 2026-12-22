using System;
using System.IO;
using System.Linq;
using BepInEx;
using Newtonsoft.Json;

namespace DSP_AP.Partials;

public static class MilestoneProtoPartial
{
    public static void DumpMilestones()
    {
        var milestones = LDB.milestones.dataArray
            .Where(proto => proto != null)
            .OrderBy(proto => proto.ID)
            .Select(proto => new
            {
                id = proto.ID,
                name = Localization.CanTranslate(proto.Name) ? proto.Name.Translate() : proto.Name,
                determinator = proto.DeterminatorName,
                parameters = proto.DeterminatorParams ?? Array.Empty<long>(),
            });

        string filePath = Path.Combine(Paths.PluginPath, Plugin.PluginName, "Milestones.json");
        File.WriteAllText(filePath, JsonConvert.SerializeObject(milestones, Formatting.Indented));
    }
}

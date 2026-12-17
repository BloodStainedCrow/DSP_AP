using System;
using System.IO;
using BepInEx;
using Newtonsoft.Json;

namespace DSP_AP.Partials
{
    [Serializable]
    public class TechProtoPartial
    {
        #region Public Fields
        public int ID;
        public string Name;
        [JsonIgnore]
        public bool APReceived;
        public bool IsHiddenTech;
        public int[] Items;
        public int[] UnlockRecipes;
        public int[] UnlockFunctions;
        public int[] PreTechs;
        public int[] PreTechsImplicit;
        [JsonIgnore]
        public double[] UnlockValues;
        [JsonIgnore]
        public int[] AddItems;
        [JsonIgnore]
        public int[] AddItemCounts;
        [JsonIgnore]
        public int maxLevel;
        #endregion

        public TechProtoPartial(TechProto proto)
        {
            ID = proto.ID;
            Name = Localization.CanTranslate(proto.Name) ? proto.Name.Translate() : proto.Name;
            APReceived = false;
            IsHiddenTech = proto.IsHiddenTech;
            Items = (int[])proto.Items?.Clone();
            UnlockRecipes = (int[])proto.UnlockRecipes?.Clone();
            UnlockFunctions = (int[])proto.UnlockFunctions?.Clone();
            PreTechs = (int[])proto.PreTechs?.Clone() ?? Array.Empty<int>();
            PreTechsImplicit = (int[])proto.PreTechsImplicit?.Clone() ?? Array.Empty<int>();
            UnlockValues = (double[])proto.UnlockValues?.Clone();
            AddItems = (int[])proto.AddItems?.Clone();
            AddItemCounts = (int[])proto.AddItemCounts?.Clone();
            maxLevel = proto.MaxLevel;
        }

        public static void DumpAPTechs()
        {
            string filePath = Path.Combine(Paths.PluginPath, Plugin.PluginName, "APTechProtos.json");
            Plugin.BepinLogger.LogDebug($"filePath: {filePath}");

            foreach (TechProtoPartial proto in Plugin.APTechProtos)
            {
                proto.Name = Localization.CanTranslate(proto.Name) ? proto.Name.Translate() : proto.Name;
            }

            string json = JsonConvert.SerializeObject(Plugin.APTechProtos, Formatting.Indented);
            File.WriteAllText(filePath, json);
        }
    }
}

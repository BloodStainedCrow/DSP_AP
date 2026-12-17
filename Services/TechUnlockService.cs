using DSP_AP.Partials;
using DSP_AP.Utils;
using DSP_AP.Services;
using System.Collections.Generic;
using System.Linq;

namespace DSP_AP.GameLogic;

public static class TechUnlockService
{
    public static List<long> GetUnlockedTechIds() {
        var list = new List<long>();

        foreach (KeyValuePair<int, TechState> techStateKVP in GameMain.history.techStates)
        {
            int techId = techStateKVP.Key;
            TechState techState = techStateKVP.Value;
            bool unlocked = techState.unlocked;

            if (unlocked)
            {
                list.Add(techId);
            }
        }
        return list;
    }

    public static void ApplyTechRewards(GameHistoryData history, int techId)
    {
        Plugin.BepinLogger.LogDebug($"Unlocking rewards for research id: {techId}");

        TechProtoPartial techProto = Plugin.APTechProtos.FirstOrDefault(t => t.ID == techId);

        if (techProto == null)
        {
            Plugin.BepinLogger.LogInfo($"Partial copy of TechProto not found for id {techId}");
            return;
        }

        if (!history.techStates.ContainsKey(techId))
        {
            Plugin.BepinLogger.LogDebug($"No techstate found for id {techId}");
            return;
        }

        int maxLevel = history.techStates[techId].maxLevel;

        var newRecipes = new List<int>();
        foreach (int recipe in techProto.UnlockRecipes)
        {
            if (GameSettingsService.Current.FreeSamples != 0 && !history.recipeUnlocked.Contains(recipe))
                newRecipes.Add(recipe);
            history.UnlockRecipe(recipe);
        }

        for (int i = 0; i < techProto.UnlockFunctions.Length; i++)
        {
            history.UnlockTechFunction(techProto.UnlockFunctions[i], techProto.UnlockValues[i], maxLevel);
        }

        for (int k = 0; k < techProto.AddItems.Length; k++)
        {
            history.GainTechAwards(techProto.AddItems[k], techProto.AddItemCounts[k]);
        }

        FreeSampleService.Queue(techProto, newRecipes);
        Plugin.BepinLogger.LogDebug($"Unlocked research rewards for tech ID: {techId}");
    }
}

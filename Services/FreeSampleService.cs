using System.Collections.Generic;
using DSP_AP.Partials;

namespace DSP_AP.Services;

public static class FreeSampleService
{
    public static void Queue(TechProtoPartial technology, IEnumerable<int> newRecipes)
    {
        var settings = GameSettingsService.Current;
        if (settings.FreeSamples == 0)
            return;

        var desiredCounts = new Dictionary<int, int>();
        foreach (int recipeId in newRecipes)
        {
            RecipeProto recipe = LDB.recipes.Select(recipeId);
            if (recipe == null)
                continue;
            for (int i = 0; i < recipe.Results.Length; i++)
            {
                ItemProto item = LDB.items.Select(recipe.Results[i]);
                if (item == null || (settings.FreeSampleBuildingsOnly && !item.CanBuild))
                    continue;
                int desired = FreeSampleCalculator.GetExtraCount(
                    settings.FreeSamples, item.StackSize, recipe.ResultCounts[i], 0);
                desiredCounts.TryGetValue(item.ID, out int previous);
                desiredCounts[item.ID] = System.Math.Max(previous, desired);
            }
        }

        foreach (var award in desiredCounts)
        {
            int vanillaCount = 0;
            for (int i = 0; i < technology.AddItems.Length; i++)
            {
                if (technology.AddItems[i] == award.Key)
                    vanillaCount += technology.AddItemCounts[i];
            }
            PendingItemAwards.Add(GameMain.history.featureValues, award.Key, award.Value - vanillaCount);
        }
    }
}

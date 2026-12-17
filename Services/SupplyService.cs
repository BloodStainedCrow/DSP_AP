using System.Linq;
using DSP_AP.Archipelago;

namespace DSP_AP.Services;

internal static class SupplyService
{
    private static GameHistoryData lastHistory;
    private static MilestoneSettings lastSettings;
    private static long lastTick;
    private static bool IsAvailable(int itemId)
    {
        GameHistoryData history = GameMain.history;
        bool recipeAvailable = LDB.recipes.dataArray.Any(recipe => recipe != null
            && recipe.Results.Contains(itemId) && history.recipeUnlocked.Contains(recipe.ID));
        if (!recipeAvailable)
            return false;
        int fuelId = itemId == 2211 ? 1802 : itemId == 2210 ? 1803 : 0;
        return fuelId == 0 || IsAvailable(fuelId);
    }

    public static void Update(MilestoneSettings settings)
    {
        var history = GameMain.history;
        if (history == null || settings.Supplies.Count == 0)
            return;

        long tick = GameMain.gameTick;
        if (ReferenceEquals(lastHistory, history) && ReferenceEquals(lastSettings, settings)
            && tick >= lastTick && tick - lastTick < 60)
            return;
        lastHistory = history;
        lastSettings = settings;
        lastTick = tick;
        PendingSupplyAwards.Resolve(history.featureValues, settings.Supplies,
            IsAvailable, itemId => LDB.items.Select(itemId).StackSize);
    }
}

namespace DSP_AP.Services;

public static class ItemDeliveryService
{
    private static GameHistoryData lastHistory;
    private static long lastDeliveryTick;

    public static void Update()
    {
        var history = GameMain.history;
        var player = GameMain.mainPlayer;
        if (history == null || player == null)
            return;

        long tick = GameMain.gameTick;
        if (ReferenceEquals(lastHistory, history) && tick >= lastDeliveryTick && tick - lastDeliveryTick < 60)
            return;

        lastHistory = history;
        lastDeliveryTick = tick;
        var delivered = PendingItemAwards.Deliver(history.featureValues,
            (itemId, count) => player.TryAddItemToPackage(itemId, count, 0, throwTrash: false));
        foreach (var award in delivered)
            UIItemup.Up(award.Key, award.Value);
    }
}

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
            (itemId, count) =>
            {
                int inserted = player.package.AddItemStacked(itemId, count, 0, out int remainingInc);
                player.NotifyPackageAddItem(itemId, inserted, -remainingInc);
                int remaining = count - inserted;
                if (remaining > 0 && player.deliveryPackage.unlocked)
                {
                    int deliveredToStorage = player.deliveryPackage.AddItem(itemId, remaining, remainingInc,
                        out int deliveryRemainingInc);
                    player.NotifyDeliveryPackageAddItem(itemId, deliveredToStorage, remainingInc - deliveryRemainingInc);
                    inserted += deliveredToStorage;
                }
                return inserted;
            });
        foreach (var award in delivered)
            UIItemup.Up(award.Key, award.Value);
    }
}

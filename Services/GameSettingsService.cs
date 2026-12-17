using DSP_AP.Archipelago;

namespace DSP_AP.Services;

public static class GameSettingsService
{
    private static GameHistoryData history;
    private static SlotSettings settings;

    public static SlotSettings Current
    {
        get
        {
            if (settings == null || !ReferenceEquals(history, GameMain.history))
            {
                history = GameMain.history;
                settings = history == null ? new SlotSettings() : SlotSettings.Load(history.featureValues);
            }
            return settings;
        }
    }

    public static void Configure(SlotSettings slotSettings)
    {
        history = GameMain.history;
        settings = slotSettings;
        settings.Save(history.featureValues);
    }
}

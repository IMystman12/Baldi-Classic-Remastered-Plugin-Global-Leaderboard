using HarmonyLib;

[HarmonyPatch]
public static class Patch
{
    [HarmonyPatch(typeof(HighScoreManager), "Load"), HarmonyPostfix]
    public static void Postfix(HighScoreManager __instance)
    {
        LeaderboardManager.PrintBase("HighScoreManager is LOADING data AND I'm tring to UPLOADING them!");
        LeaderboardManager.Instance.UploadScore(__instance);
    }

    [HarmonyPatch(typeof(HighScoreManager), "Save"), HarmonyPostfix]
    public static void Postfix0(HighScoreManager __instance)
    {
        LeaderboardManager.PrintBase("HighScoreManager is SAVING data AND I'm tring to UPLOADING them!");
        LeaderboardManager.Instance.UploadScore(__instance);
    }

    [HarmonyPatch(typeof(EndlessMapOverview), "LoadScores"), HarmonyPostfix]
    public static void Postfix(EndlessMapOverview __instance, string scoreKey)
    {
        LeaderboardManager.PrintBase("EndlessMapOverview is LoadScores AND I'm tring to LOADING them!");
        EndlessScoreUpdater updater = __instance.GetComponent<EndlessScoreUpdater>();
        if (!updater)
        {
            updater = __instance.gameObject.AddComponent<EndlessScoreUpdater>();
        }
        updater.Set(__instance, scoreKey);
    }
}
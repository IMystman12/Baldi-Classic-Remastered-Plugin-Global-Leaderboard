using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using BepInEx;
using HarmonyLib;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;

[BepInPlugin("baldiclassic.global.leaderboard", "Baldi Classic Global Leaderboard", "1.0")]
public class LeaderboardManager : BaseUnityPlugin
{
    public static LeaderboardManager Instance => instance;
    private static LeaderboardManager instance;
    WaitForSecondsRealtime waitGeneral = new WaitForSecondsRealtime(60f);
    static bool log;
    public static ScoreUpdater scoreUpdater;
    UpdatePlayerStatisticsRequest requestSetter = new UpdatePlayerStatisticsRequest() { Statistics = new List<StatisticUpdate>() };
    public static string playfabId { get; private set; }

    #region "Basics"
    public void Awake()
    {
        name = "";
        instance = this;
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("Baldi Classic TitleId")))
        {
            Environment.SetEnvironmentVariable("Baldi Classic TitleId", "153093");
        }
        PlayFabSettings.staticSettings.TitleId = Environment.GetEnvironmentVariable("Baldi Classic TitleId");

        log = Config.Bind<bool>(new BepInEx.Configuration.ConfigDefinition("", "Debug Log"), false).Value;
        new Harmony("baldiclassic.global.leaderboard").PatchAll();

        StartCoroutine(Getter());
    }
    IEnumerator Getter()
    {
        Stopwatch sw = Stopwatch.StartNew();

        //login to server
        using (var task = PlayFabClientAPI.LoginWithCustomIDAsync(new LoginWithCustomIDRequest() { CustomId = "Player", CreateAccount = true }))
        {
            while (!task.IsCompleted && !task.IsCompletedSuccessfully)
            {
                yield return task;
            }
            if (task.Result.Error != null)
            {
                PrintBase($"LoginWithCustomIDAsync:{task.Result.Error.Error.ToString()}");
            }
            else
            {
                playfabId = task.Result.Result.PlayFabId;
            }
        }

        using (var task = PlayFabClientAPI.UpdateUserTitleDisplayNameAsync(new UpdateUserTitleDisplayNameRequest() { DisplayName = "Player" }))
        {
            while (!task.IsCompleted && !task.IsCompletedSuccessfully)
            {
                yield return task;
            }
            if (task.Result.Error != null)
            {
                PrintBase($"UpdateUserTitleDisplayNameAsync:{task.Result.Error.Error.ToString()}");
            }
        }

        PrintBase($"Player logged successfully! Used Time:{sw.ElapsedMilliseconds}!");

        while (true)
        {
            while (!PlayFabClientAPI.IsClientLoggedIn() || requestSetter.Statistics.Count == 0)
            {
                yield return null;
            }
            PrintBase($"Name:{name} uploading all scores to servers");
            foreach (var stat in requestSetter.Statistics)
            {
                PrintBase($"stat:{stat.StatisticName}:{stat.Value}");
            }
            sw = Stopwatch.StartNew();
            using (var task = PlayFabClientAPI.UpdatePlayerStatisticsAsync(requestSetter))
            {
                while (!task.IsCompleted && !task.IsCompletedSuccessfully)
                {
                    yield return task;
                }
                if (task.Result.Error != null)
                {
                    PrintBase($"UpdatePlayerStatisticsAsync:{task.Result.Error.Error.ToString()}");
                }
            }
            PrintBase($"Name:{name} uploading successfully Used Time:{sw.ElapsedMilliseconds}");
            requestSetter.Statistics.Clear();
            scoreUpdater?.LoadScore();
            yield return waitGeneral;
        }
    }

    IEnumerator uploader;
    public static void PrintBase(string logNew)
    {
        if (log)
        {
            UnityEngine.Debug.Log($"GLM:{logNew}");
        }
    }
    #endregion

    #region "Upload"
    public void UploadScore(HighScoreManager highScoreManager)
    {
        if (uploader != null)
        {
            StopCoroutine(uploader);
        }
        uploader = UploadScoreBase(highScoreManager);
        StartCoroutine(uploader);
    }

    IEnumerator UploadScoreBase(HighScoreManager highScoreManager)
    {
        while (!PlayFabClientAPI.IsClientLoggedIn())
        {
            yield return null;
        }

        requestSetter.Statistics.Clear();
        int c = 0;
        foreach (var item in highScoreManager.csd.classicScores)
        {
            c = Mathf.Max(item, c);
        }
        if (c != 0)
        {
            requestSetter.Statistics.Add(new StatisticUpdate() { StatisticName = "Classic", Value = c });
        }

        c = 0;
        foreach (var item in highScoreManager.csd.partyScores)
        {
            c = Mathf.Max(item, c);
        }
        if (c != 0)
        {
            requestSetter.Statistics.Add(new StatisticUpdate() { StatisticName = "Party", Value = c });
        }

        c = 0;
        foreach (var item in highScoreManager.csd.demoScores)
        {
            c = Mathf.Max(item, c);
        }
        if (c != 0)
        {
            requestSetter.Statistics.Add(new StatisticUpdate() { StatisticName = "Demo", Value = c });
        }
    }
    #endregion
}
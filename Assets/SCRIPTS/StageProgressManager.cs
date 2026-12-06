using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mengelola penyimpanan bintang tertinggi per stage melalui PlayerPrefs
/// sehingga status tiap portal di Overworld selalu mencerminkan rekor terbaik terbaru.
/// </summary>
public static class StageProgressManager
{
    private const string SaveFlagKey = "BioFeed_HasSaveData";
    private const string KnownKeysRegistry = "BioFeed_SavedStageKeys";
    private const string StageStarsPrefix = "BioFeed_StageStars_";

    public static int GetBestStars(DifficultyPreset preset)
    {
        if (preset == null) return 0;
        return Mathf.Clamp(PlayerPrefs.GetInt(GetStageKey(preset), 0), 0, 3);
    }

    public static void SaveStageResult(DifficultyPreset preset, int earnedStars)
    {
        if (preset == null) return;

        string key = GetStageKey(preset);
        RegisterKey(key);

        int clampedStars = Mathf.Clamp(earnedStars, 0, 3);
        int currentBest = Mathf.Clamp(PlayerPrefs.GetInt(key, 0), 0, 3);
        if (clampedStars > currentBest)
        {
            PlayerPrefs.SetInt(key, clampedStars);
        }

        PlayerPrefs.SetInt(SaveFlagKey, 1);
        PlayerPrefs.Save();
    }

    public static int GetTotalStars(IEnumerable<DifficultyPreset> presets)
    {
        if (presets == null) return 0;

        int total = 0;
        foreach (DifficultyPreset preset in presets)
        {
            if (preset != null)
            {
                total += GetBestStars(preset);
            }
        }
        return total;
    }

    public static void ResetAllProgress()
    {
        string registry = PlayerPrefs.GetString(KnownKeysRegistry, string.Empty);
        if (!string.IsNullOrEmpty(registry))
        {
            string[] keys = registry.Split('|');
            for (int i = 0; i < keys.Length; i++)
            {
                if (!string.IsNullOrEmpty(keys[i]))
                {
                    PlayerPrefs.DeleteKey(keys[i]);
                }
            }
        }

        PlayerPrefs.DeleteKey(KnownKeysRegistry);
        PlayerPrefs.DeleteKey(SaveFlagKey);
        PlayerPrefs.Save();
    }

    private static string GetStageKey(DifficultyPreset preset)
    {
        string id = !string.IsNullOrEmpty(preset.name) ? preset.name : preset.difficultyName;
        return StageStarsPrefix + id;
    }

    private static void RegisterKey(string key)
    {
        string registry = PlayerPrefs.GetString(KnownKeysRegistry, string.Empty);
        if (string.IsNullOrEmpty(registry))
        {
            PlayerPrefs.SetString(KnownKeysRegistry, key);
            return;
        }

        string[] existing = registry.Split('|');
        for (int i = 0; i < existing.Length; i++)
        {
            if (existing[i] == key) return;
        }

        PlayerPrefs.SetString(KnownKeysRegistry, registry + "|" + key);
    }
}

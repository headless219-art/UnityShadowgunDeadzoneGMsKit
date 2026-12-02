//
// By using or accessing the source codes or any other information of the Game SHADOWGUN: DeadZone ("Game"),
// you ("You" or "Licensee") agree to be bound by all the terms and conditions of SHADOWGUN: DeadZone Public
// License Agreement (the "PLA") starting the day you access the "Game" under the Terms of the "PLA".
// Review: http://madfingergames.com/pla/deadzone
//
using System;
using UnityEngine;

/// <summary>
/// Local-only Deathmatch setup data. This class does not create bots or start a match.
/// All percentages are stored as tenths of one percent to avoid float rounding.
/// </summary>
[Serializable]
public class OfflineMatchConfig
{
    public enum BotDifficultyMode
    {
        CustomMix = 0,
        RandomMix = 1,
        RandomPreset = 2,
        FixedPreset = 3
    }

    public const int MaxBots = 25;
    public const int TierCount = 6;
    public const int WeightTotal = 1000; // 100.0% in tenths

    public BotDifficultyMode DifficultyMode = BotDifficultyMode.CustomMix;
    public int RequestedBotCount = 11;
    public int FixedPresetTier = 1;
    public int[] TierWeights = new int[] { 200, 300, 400, 50, 25, 25 };
    public int MatchRandomSeed = 0;
    public int SchemaVersion = 1;
    [NonSerialized] private bool RandomPresetResolved = false;

    public int GetEffectiveBotCount(int mapCapacity, int deviceValidatedLimit)
    {
        int requested = Mathf.Clamp(RequestedBotCount, 1, MaxBots);
        int mapLimit = Mathf.Clamp(mapCapacity, 0, MaxBots);
        int deviceLimit = Mathf.Clamp(deviceValidatedLimit, 0, MaxBots);
        return Mathf.Min(requested, Mathf.Min(mapLimit, deviceLimit));
    }

    public bool HasValidCustomWeights()
    {
        if (TierWeights == null || TierWeights.Length != TierCount)
            return false;

        int total = 0;
        for (int i = 0; i < TierWeights.Length; i++)
        {
            if (TierWeights[i] < 0 || TierWeights[i] > WeightTotal)
                return false;
            total += TierWeights[i];
        }
        return total == WeightTotal;
    }

    public bool Validate()
    {
        if (RequestedBotCount < 1 || RequestedBotCount > MaxBots)
            return false;
        if (FixedPresetTier < 1 || FixedPresetTier > TierCount)
            return false;
        if (DifficultyMode == BotDifficultyMode.CustomMix && !HasValidCustomWeights())
            return false;
        if ((int)DifficultyMode < (int)BotDifficultyMode.CustomMix ||
            (int)DifficultyMode > (int)BotDifficultyMode.FixedPreset)
            return false;
        return true;
    }

    /// <summary>Returns a 1-based tier for a Custom Mix bot using the supplied random generator.</summary>
    public int PickCustomTier(System.Random random)
    {
        if (random == null)
            throw new ArgumentNullException("random");
        if (!HasValidCustomWeights())
            throw new InvalidOperationException("Custom bot weights must total exactly 100.0%.");

        int roll = random.Next(0, WeightTotal);
        int cumulative = 0;
        for (int i = 0; i < TierCount; i++)
        {
            cumulative += TierWeights[i];
            if (roll < cumulative)
                return i + 1;
        }
        return TierCount;
    }

    /// <summary>Returns a tier for Random Mix or Random Preset; caller retains tier for bot respawns.</summary>
    public int PickRandomTier(System.Random random)
    {
        if (random == null)
            throw new ArgumentNullException("random");
        return random.Next(1, TierCount + 1);
    }

    public int GetTierForBot(System.Random random)
    {
        switch (DifficultyMode)
        {
            case BotDifficultyMode.CustomMix:
                return PickCustomTier(random);
            case BotDifficultyMode.RandomMix:
                return PickRandomTier(random);
            case BotDifficultyMode.RandomPreset:
                if (!RandomPresetResolved)
                {
                    FixedPresetTier = PickRandomTier(random);
                    RandomPresetResolved = true;
                }
                return FixedPresetTier;
            case BotDifficultyMode.FixedPreset:
                return FixedPresetTier;
            default:
                throw new InvalidOperationException("Unknown bot difficulty mode.");
        }
    }

    public void SaveLocal(string keyPrefix)
    {
        if (string.IsNullOrEmpty(keyPrefix))
            keyPrefix = "OfflineMatch";
        PlayerPrefs.SetInt(keyPrefix + ".Version", SchemaVersion);
        PlayerPrefs.SetInt(keyPrefix + ".BotCount", RequestedBotCount);
        PlayerPrefs.SetInt(keyPrefix + ".DifficultyMode", (int)DifficultyMode);
        PlayerPrefs.SetInt(keyPrefix + ".PresetTier", FixedPresetTier);
        for (int i = 0; i < TierCount; i++)
            PlayerPrefs.SetInt(keyPrefix + ".TierWeight" + i, TierWeights != null && TierWeights.Length == TierCount ? TierWeights[i] : 0);
        PlayerPrefs.Save();
    }

    public static OfflineMatchConfig LoadLocal(string keyPrefix)
    {
        if (string.IsNullOrEmpty(keyPrefix))
            keyPrefix = "OfflineMatch";

        OfflineMatchConfig config = new OfflineMatchConfig();
        int version = PlayerPrefs.GetInt(keyPrefix + ".Version", 0);
        if (version != config.SchemaVersion)
            return config;

        config.RequestedBotCount = PlayerPrefs.GetInt(keyPrefix + ".BotCount", 11);
        config.DifficultyMode = (BotDifficultyMode)PlayerPrefs.GetInt(keyPrefix + ".DifficultyMode", 0);
        config.FixedPresetTier = PlayerPrefs.GetInt(keyPrefix + ".PresetTier", 1);
        for (int i = 0; i < TierCount; i++)
            config.TierWeights[i] = PlayerPrefs.GetInt(keyPrefix + ".TierWeight" + i, config.TierWeights[i]);

        if (!config.Validate())
            return new OfflineMatchConfig();

        return config;
    }
}

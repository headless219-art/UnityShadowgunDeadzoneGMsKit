using System;

public static class OfflineMatchConfigTests
{
    private static int assertions;
    private static void Assert(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception("FAIL: " + message);
        Console.WriteLine("PASS: " + message);
    }

    private sealed class FixedRandom : Random
    {
        private readonly int value;
        public FixedRandom(int value) { this.value = value; }
        public override int Next(int minValue, int maxValue)
        {
            if (value < minValue || value >= maxValue)
                throw new Exception("FixedRandom value outside requested range.");
            return value;
        }
    }

    public static int Main()
    {
        OfflineMatchConfig c = new OfflineMatchConfig();
        Assert(c.Validate(), "default configuration validates");
        Assert(c.RequestedBotCount == 11, "default requested bot count is 11");
        Assert(c.HasValidCustomWeights(), "default six-tier weights total 100.0%");
        Assert(c.TierWeights.Length == 6, "exactly six difficulty tiers configured");

        Assert(c.GetEffectiveBotCount(30, 30) == 11, "requested count is respected");
        Assert(c.GetEffectiveBotCount(8, 30) == 8, "map capacity limits bot count");
        Assert(c.GetEffectiveBotCount(30, 6) == 6, "device limit caps bot count");
        c.RequestedBotCount = 99;
        Assert(c.GetEffectiveBotCount(30, 30) == 25, "global bot count clamps at 25");
        Assert(c.GetEffectiveBotCount(0, 30) == 0, "zero map capacity produces zero bots");
        c.RequestedBotCount = 11;

        c.TierWeights = new int[] { 200, 300, 400, 50, 25, 25 };
        Assert(c.PickCustomTier(new FixedRandom(0)) == 1, "custom weighted picker selects tier 1 at lower boundary");
        Assert(c.PickCustomTier(new FixedRandom(199)) == 1, "custom weighted picker respects tier 1 upper boundary");
        Assert(c.PickCustomTier(new FixedRandom(200)) == 2, "custom weighted picker advances to tier 2");
        Assert(c.PickCustomTier(new FixedRandom(999)) == 6, "custom weighted picker reaches tier 6 at upper boundary");

        c.TierWeights = new int[] { 200, 300, 400, 50, 25, 24 };
        Assert(!c.HasValidCustomWeights(), "rejects weights totaling 99.9%");
        c.TierWeights = new int[] { 200, 300, -1, 50, 25, 426 };
        Assert(!c.HasValidCustomWeights(), "rejects negative weights");
        c.TierWeights = new int[] { 1000, 0 };
        Assert(!c.HasValidCustomWeights(), "rejects wrong number of tiers");
        c.TierWeights = new int[] { 200, 300, 400, 50, 25, 25 };

        c.FixedPresetTier = 6;
        c.DifficultyMode = OfflineMatchConfig.BotDifficultyMode.FixedPreset;
        Assert(c.GetTierForBot(new FixedRandom(0)) == 6, "fixed preset returns selected tier");
        c.DifficultyMode = OfflineMatchConfig.BotDifficultyMode.RandomMix;
        int randomTier = c.GetTierForBot(new Random(1234));
        Assert(randomTier >= 1 && randomTier <= 6, "random mix returns tier 1 through 6");
        c.DifficultyMode = OfflineMatchConfig.BotDifficultyMode.RandomPreset;
        int preset = c.GetTierForBot(new Random(42));
        Assert(preset >= 1 && preset <= 6, "random preset selects a valid tier");
        for (int i = 0; i < 50; i++)
            Assert(c.GetTierForBot(new Random(i)) == preset, "random preset remains fixed for the same config instance");

        c.DifficultyMode = OfflineMatchConfig.BotDifficultyMode.CustomMix;
        c.RequestedBotCount = 14;
        c.FixedPresetTier = 4;
        c.SaveLocal("TestOffline");
        OfflineMatchConfig loaded = OfflineMatchConfig.LoadLocal("TestOffline");
        Assert(loaded.Validate(), "saved configuration reloads as valid");
        Assert(loaded.RequestedBotCount == 14, "bot count persists");
        Assert(loaded.FixedPresetTier == 4, "preset tier persists");
        Assert(loaded.TierWeights[2] == 400, "custom weights persist");

        loaded.RequestedBotCount = 26;
        loaded.SaveLocal("InvalidOffline");
        OfflineMatchConfig fallback = OfflineMatchConfig.LoadLocal("InvalidOffline");
        Assert(fallback.Validate() && fallback.RequestedBotCount == 11, "invalid saved configuration falls back to defaults");

        c.RequestedBotCount = 0;
        Assert(!c.Validate(), "validation rejects bot count below 1");
        c.RequestedBotCount = 11;
        c.FixedPresetTier = 7;
        Assert(!c.Validate(), "validation rejects preset tier above 6");
        c.FixedPresetTier = 1;
        c.DifficultyMode = (OfflineMatchConfig.BotDifficultyMode)99;
        Assert(!c.Validate(), "validation rejects unknown difficulty mode");

        Console.WriteLine("TOTAL ASSERTIONS: " + assertions);
        return 0;
    }
}
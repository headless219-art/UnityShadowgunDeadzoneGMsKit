//
// Offline bot difficulty profiles.
// This component only describes decision/skill tuning. It does not replace
// AgentHuman, GOAP, A*, weapon handling, animation, or damage systems.
//
using UnityEngine;

public class OfflineBotDifficulty : MonoBehaviour
{
    public enum SkillLevel
    {
        Amateur,
        Intermediate,
        Advanced,
        Pro,
        Elite,
        Nightmare
    }

    [System.Serializable]
    public class Profile
    {
        public float ReactionDelayMin;
        public float ReactionDelayMax;
        public float AimErrorDegrees;
        public float AwarenessRange;
        public int BurstShotsMin;
        public int BurstShotsMax;
        public float Aggression;
        public float CoverPreference;
        public float DodgePreference;
        public float TacticalDecisionInterval;
    }

    [Header("Random difficulty")]
    public bool RandomizeOnAwake = true;
    public SkillLevel Level = SkillLevel.Amateur;

    [Range(0f, 100f)] public float AmateurWeight = 40f;
    [Range(0f, 100f)] public float IntermediateWeight = 25f;
    [Range(0f, 100f)] public float AdvancedWeight = 20f;
    [Range(0f, 100f)] public float ProWeight = 9.5f;
    [Range(0f, 100f)] public float EliteWeight = 5f;
    [Range(0f, 100f)] public float NightmareWeight = 0.5f;

    [Header("Runtime profile (read-only at runtime)")]
    [SerializeField] private Profile Current = new Profile();

    public SkillLevel CurrentLevel { get { return Level; } }
    public Profile CurrentProfile { get { return Current; } }

    void Awake()
    {
        if (RandomizeOnAwake)
            RandomizeLevel();

        ApplyProfile();
    }

    public void RandomizeLevel()
    {
        float total = AmateurWeight + IntermediateWeight + AdvancedWeight + ProWeight + EliteWeight + NightmareWeight;
        if (total <= 0)
        {
            Level = SkillLevel.Amateur;
            return;
        }

        float roll = Random.Range(0f, total);
        if (roll < AmateurWeight)
            Level = SkillLevel.Amateur;
        else if ((roll -= AmateurWeight) < IntermediateWeight)
            Level = SkillLevel.Intermediate;
        else if ((roll -= IntermediateWeight) < AdvancedWeight)
            Level = SkillLevel.Advanced;
        else if ((roll -= AdvancedWeight) < ProWeight)
            Level = SkillLevel.Pro;
        else if ((roll -= ProWeight) < EliteWeight)
            Level = SkillLevel.Elite;
        else
            Level = SkillLevel.Nightmare;
    }

    public void SetLevel(SkillLevel level)
    {
        Level = level;
        ApplyProfile();
    }

    public void ApplyProfile()
    {
        Current = new Profile();

        switch (Level)
        {
            case SkillLevel.Amateur:
                Current.ReactionDelayMin = 1.35f;
                Current.ReactionDelayMax = 2.10f;
                Current.AimErrorDegrees = 11.0f;
                Current.AwarenessRange = 22.0f;
                Current.BurstShotsMin = 2;
                Current.BurstShotsMax = 3;
                Current.Aggression = 0.25f;
                Current.CoverPreference = 0.15f;
                Current.DodgePreference = 0.05f;
                Current.TacticalDecisionInterval = 1.25f;
                break;

            case SkillLevel.Intermediate:
                Current.ReactionDelayMin = 0.80f;
                Current.ReactionDelayMax = 1.25f;
                Current.AimErrorDegrees = 6.0f;
                Current.AwarenessRange = 32.0f;
                Current.BurstShotsMin = 3;
                Current.BurstShotsMax = 5;
                Current.Aggression = 0.45f;
                Current.CoverPreference = 0.35f;
                Current.DodgePreference = 0.20f;
                Current.TacticalDecisionInterval = 0.85f;
                break;

            case SkillLevel.Advanced:
                Current.ReactionDelayMin = 0.38f;
                Current.ReactionDelayMax = 0.68f;
                Current.AimErrorDegrees = 3.0f;
                Current.AwarenessRange = 44.0f;
                Current.BurstShotsMin = 4;
                Current.BurstShotsMax = 7;
                Current.Aggression = 0.60f;
                Current.CoverPreference = 0.65f;
                Current.DodgePreference = 0.45f;
                Current.TacticalDecisionInterval = 0.50f;
                break;

            case SkillLevel.Pro:
                Current.ReactionDelayMin = 0.16f;
                Current.ReactionDelayMax = 0.32f;
                Current.AimErrorDegrees = 1.25f;
                Current.AwarenessRange = 58.0f;
                Current.BurstShotsMin = 5;
                Current.BurstShotsMax = 9;
                Current.Aggression = 0.72f;
                Current.CoverPreference = 0.85f;
                Current.DodgePreference = 0.70f;
                Current.TacticalDecisionInterval = 0.28f;
                break;

            case SkillLevel.Elite:
                Current.ReactionDelayMin = 0.10f;
                Current.ReactionDelayMax = 0.20f;
                Current.AimErrorDegrees = 0.75f;
                Current.AwarenessRange = 68.0f;
                Current.BurstShotsMin = 6;
                Current.BurstShotsMax = 10;
                Current.Aggression = 0.80f;
                Current.CoverPreference = 0.90f;
                Current.DodgePreference = 0.82f;
                Current.TacticalDecisionInterval = 0.20f;
                break;

            default: // Nightmare
                Current.ReactionDelayMin = 0.05f;
                Current.ReactionDelayMax = 0.12f;
                Current.AimErrorDegrees = 0.35f;
                Current.AwarenessRange = 80.0f;
                Current.BurstShotsMin = 7;
                Current.BurstShotsMax = 12;
                Current.Aggression = 0.88f;
                Current.CoverPreference = 0.95f;
                Current.DodgePreference = 0.92f;
                Current.TacticalDecisionInterval = 0.12f;
                break;
        }
    }

    public float GetRandomReactionDelay()
    {
        return Random.Range(Current.ReactionDelayMin, Current.ReactionDelayMax);
    }

    public int GetRandomBurstLength()
    {
        return Random.Range(Current.BurstShotsMin, Current.BurstShotsMax + 1);
    }

    public bool ShouldUseCover()
    {
        return Random.value < Current.CoverPreference;
    }

    public bool ShouldDodge()
    {
        return Random.value < Current.DodgePreference;
    }
}

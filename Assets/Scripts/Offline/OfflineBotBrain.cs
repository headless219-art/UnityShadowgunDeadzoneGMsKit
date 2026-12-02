//
// Offline bot decision layer.
// Drives the original AgentHuman Blackboard and original AgentActionAttack path.
// It does not implement a replacement weapon, projectile, damage, or animation system.
//
using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(AgentHuman))]
[RequireComponent(typeof(OfflineAgentRegistration))]
[RequireComponent(typeof(OfflineBotDifficulty))]
public class OfflineBotBrain : MonoBehaviour
{
    public float PreferredCombatDistance = 9.0f;
    public float StopMovingDistance = 6.0f;
    public float MaximumFireDistance = 38.0f;
    public float AimTurnSpeed = 360.0f;

    AgentHuman Owner;
    OfflineBotDifficulty Difficulty;
    AgentHuman Target;

    float NextDecisionTime;
    float ReactionReadyTime;
    float NextBurstTime;
    int BurstShotsRemaining;
    int ShotsFiredInBurst;
    bool TargetVisible;

    void Awake()
    {
        Owner = GetComponent<AgentHuman>();
        Difficulty = GetComponent<OfflineBotDifficulty>();
    }

    void Start()
    {
        if (GetComponent<ComponentWeaponsProxy>() == null)
        {
            Debug.LogError("OfflineBotBrain requires the original ComponentWeaponsProxy component to handle AgentActionAttack.", this);
            enabled = false;
            return;
        }

        if (Owner.SensorsComponent == null)
        {
            Debug.LogError("OfflineBotBrain requires the original ComponentSensors component.", this);
            enabled = false;
        }
    }

    void Update()
    {
        if (Owner == null || Difficulty == null || Owner.BlackBoard == null || !Owner.IsAlive)
        {
            ClearCombatDesires();
            return;
        }

        if (Time.time < NextDecisionTime)
            return;

        OfflineBotDifficulty.Profile profile = Difficulty.CurrentProfile;
        NextDecisionTime = Time.time + profile.TacticalDecisionInterval;

        AgentHuman newTarget = FindTarget(profile.AwarenessRange);
        if (newTarget != Target)
        {
            Target = newTarget;
            ReactionReadyTime = Time.time + Difficulty.GetRandomReactionDelay();
            BurstShotsRemaining = 0;
            ShotsFiredInBurst = 0;
        }

        if (Target == null)
        {
            TargetVisible = false;
            ClearCombatDesires();
            return;
        }

        Vector3 toTarget = Target.ChestPosition - Owner.Position;
        float distance = toTarget.magnitude;
        Vector3 flatDirection = toTarget;
        flatDirection.y = 0;

        if (flatDirection.sqrMagnitude > 0.001f)
        {
            Quaternion wantedRotation = Quaternion.LookRotation(flatDirection.normalized);
            Owner.BlackBoard.Desires.Rotation = Quaternion.RotateTowards(
                Owner.BlackBoard.Desires.Rotation,
                wantedRotation,
                AimTurnSpeed * profile.TacticalDecisionInterval);
        }

        TargetVisible = HasLineOfSight(Target);

        float preferredDistance = Mathf.Lerp(PreferredCombatDistance * 1.35f, PreferredCombatDistance * 0.70f, profile.Aggression);

        if (distance > preferredDistance && flatDirection.sqrMagnitude > 0.001f)
        {
            Owner.BlackBoard.Desires.MoveDirection = flatDirection.normalized;
            Owner.BlackBoard.Desires.MoveSpeedModifier = 1.0f;
            Owner.WorldState.SetWSProperty(E_PropKey.AtTargetPos, false);
        }
        else
        {
            Owner.BlackBoard.Desires.MoveDirection = Vector3.zero;
            Owner.BlackBoard.Desires.MoveSpeedModifier = 0.0f;
            Owner.WorldState.SetWSProperty(E_PropKey.AtTargetPos, true);
        }

        if (Time.time < ReactionReadyTime || !TargetVisible || distance > MaximumFireDistance ||
            Owner.IsBusy || Owner.IsInKnockdown || Owner.IsEnteringToCover || Owner.IsLeavingToCover)
        {
            StopFiring();
            return;
        }

        UpdateAim(profile, Target);
        StartOrContinueBurst(profile);
    }

    AgentHuman FindTarget(float range)
    {
        List<AgentHuman> candidates = new List<AgentHuman>();
        OfflineAgentRegistry.CopyAgents(candidates);

        AgentHuman best = null;
        float bestDistance = range * range;

        for (int i = 0; i < candidates.Count; i++)
        {
            AgentHuman candidate = candidates[i];

            if (candidate == null || candidate == Owner || !candidate.IsAlive || Owner.IsFriend(candidate))
                continue;

            float distance = (candidate.Position - Owner.Position).sqrMagnitude;
            if (distance > bestDistance)
                continue;

            if (!HasLineOfSight(candidate))
                continue;

            best = candidate;
            bestDistance = distance;
        }

        return best;
    }

    bool HasLineOfSight(AgentHuman candidate)
    {
        if (candidate == null)
            return false;

        WeaponBase weapon = Owner.WeaponComponent != null ? Owner.WeaponComponent.GetCurrentWeapon() : null;
        Vector3 origin = weapon != null ? weapon.ShotPos : Owner.Position + Vector3.up;
        Vector3 destination = candidate.ChestPosition;
        Vector3 direction = destination - origin;
        float distance = direction.magnitude;

        if (distance <= 0.01f)
            return true;

        RaycastHit hit;
        int mask = ~(ObjectLayerMask.IgnoreRayCast | ObjectLayerMask.Ragdoll | ObjectLayerMask.Hat);

        if (!Physics.Raycast(origin, direction.normalized, out hit, distance + 0.1f, mask))
            return false;

        AgentHuman hitAgent = hit.transform.GetComponent<AgentHuman>();
        return hitAgent == candidate;
    }

    void UpdateAim(OfflineBotDifficulty.Profile profile, AgentHuman candidate)
    {
        WeaponBase weapon = Owner.WeaponComponent.GetCurrentWeapon();
        Vector3 origin = weapon != null ? weapon.ShotPos : Owner.Position + Vector3.up;
        Vector3 direction = candidate.ChestPosition - origin;

        float error = profile.AimErrorDegrees;
        Vector3 randomOffset = new Vector3(
            Random.Range(-error, error),
            Random.Range(-error, error),
            Random.Range(-error, error));

        direction = Quaternion.Euler(randomOffset) * direction.normalized;
        Owner.BlackBoard.Desires.FireDirection = direction.normalized;
        Owner.BlackBoard.Desires.FireTargetPlace = origin + direction.normalized * 1000.0f;
    }

    void StartOrContinueBurst(OfflineBotDifficulty.Profile profile)
    {
        if (Time.time < NextBurstTime)
        {
            StopFiring();
            return;
        }

        if (BurstShotsRemaining <= 0)
        {
            BurstShotsRemaining = Difficulty.GetRandomBurstLength();
            ShotsFiredInBurst = 0;
        }

        Owner.BlackBoard.Desires.WeaponTriggerOn = true;
        Owner.BlackBoard.Desires.WeaponTriggerUp = true;
        Owner.BlackBoard.Desires.WeaponTriggerUpDisabled = false;
    }

    // Called by the original weapon driver component below, after it has
    // successfully queued an AgentActionAttack.
    public void NotifyShotQueued()
    {
        if (BurstShotsRemaining > 0)
            BurstShotsRemaining--;

        ShotsFiredInBurst++;

        if (BurstShotsRemaining <= 0)
        {
            OfflineBotDifficulty.Profile profile = Difficulty.CurrentProfile;
            NextBurstTime = Time.time + Random.Range(0.18f, 0.65f) +
                            profile.TacticalDecisionInterval;
            StopFiring();
        }
    }

    void StopFiring()
    {
        Owner.BlackBoard.Desires.WeaponTriggerOn = false;
        Owner.BlackBoard.Desires.WeaponTriggerUp = false;
        Owner.BlackBoard.Desires.WeaponTriggerUpDisabled = true;
    }

    void ClearCombatDesires()
    {
        if (Owner == null || Owner.BlackBoard == null)
            return;

        Owner.BlackBoard.Desires.MoveDirection = Vector3.zero;
        Owner.BlackBoard.Desires.MoveSpeedModifier = 0.0f;
        StopFiring();
    }

    void OnDisable()
    {
        ClearCombatDesires();
    }
}

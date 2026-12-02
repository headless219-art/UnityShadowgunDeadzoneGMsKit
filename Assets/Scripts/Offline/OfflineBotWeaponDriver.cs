//
// Bridges offline bot fire decisions into the original AgentActionAttack pipeline.
// ComponentWeaponsProxy receives the action and calls the original WeaponBase.Fire.
//
using UnityEngine;

[RequireComponent(typeof(AgentHuman))]
[RequireComponent(typeof(OfflineBotBrain))]
[RequireComponent(typeof(ComponentWeaponsProxy))]
public class OfflineBotWeaponDriver : MonoBehaviour
{
    AgentHuman Owner;
    OfflineBotBrain Brain;

    void Awake()
    {
        Owner = GetComponent<AgentHuman>();
        Brain = GetComponent<OfflineBotBrain>();
    }

    void LateUpdate()
    {
        if (Owner == null || Brain == null || Owner.BlackBoard == null || !Owner.IsAlive)
            return;

        // This driver is only valid while the explicit offline match authority
        // is active and this character is registered as a local combatant.
        if (!OfflineMatchAuthority.IsOfflineCombatant(Owner))
            return;

        WeaponBase weapon = Owner.WeaponComponent != null ? Owner.WeaponComponent.GetCurrentWeapon() : null;
        if (weapon == null)
            return;

        if (weapon.IsBusy())
        {
            weapon.PrepareForFire(false);
            Owner.BlackBoard.Desires.WeaponTriggerUp = false;
            return;
        }

        if (weapon.ClipAmmo <= 0)
        {
            weapon.PrepareForFire(false);
            Owner.BlackBoard.Desires.WeaponTriggerOn = false;
            Owner.BlackBoard.Desires.WeaponTriggerUp = false;
            Owner.BlackBoard.Desires.WeaponTriggerUpDisabled = true;
            Owner.WorldState.SetWSProperty(E_PropKey.WeaponLoaded, false);
            return;
        }

        bool triggerOn = Owner.BlackBoard.Desires.WeaponTriggerOn;
        bool triggerUp = Owner.BlackBoard.Desires.WeaponTriggerUp;

        bool shouldQueueAttack =
            (triggerOn && !weapon.UseFireUp) ||
            (triggerUp && weapon.UseFireUp && Owner.CanFire());

        if (shouldQueueAttack)
        {
            if (weapon.ClipAmmo > 0 && weapon.PreparedForFire)
            {
                AgentActionAttack attack = AgentActionFactory.Create(AgentActionFactory.E_Type.Attack) as AgentActionAttack;
                if (attack == null)
                    return;

                // Match the original ComponentWeaponsOwner fallback path:
                // non-MPOwner characters fire along BlackBoard.FireDir.
                Vector3 fireDirection = Owner.BlackBoard.FireDir;
                if (fireDirection.sqrMagnitude < 0.0001f)
                    fireDirection = Owner.BlackBoard.Desires.FireDirection;

                if (fireDirection.sqrMagnitude < 0.0001f)
                    return;

                attack.AttackDir = fireDirection.normalized;
                attack.FromPos = weapon.ShotPos;
                Owner.BlackBoard.ActionAdd(attack);

                Brain.NotifyShotQueued();

                if (!weapon.IsFullAuto)
                    Owner.BlackBoard.Desires.WeaponTriggerOn = false;

                Owner.BlackBoard.Desires.WeaponTriggerUp = false;
            }
            else
            {
                weapon.PrepareForFire(true);
                Owner.BlackBoard.Desires.WeaponTriggerUp = false;
            }
        }
        else if (triggerOn && weapon.UseFireUp)
        {
            weapon.PrepareForFire(true);
        }
        else
        {
            weapon.PrepareForFire(false);
        }
    }
}

//
// Registers the original DeadZone GOAP action/goal set for an offline bot.
// Attach this and OfflineAgentRegistration to an offline AgentHuman prefab.
// This does not yet provide offline damage authority, weapon profile setup,
// or the full ranged-combat decision layer.
//
using UnityEngine;

[RequireComponent(typeof(AgentHuman))]
[RequireComponent(typeof(ComponentSensors))]
public class OfflineBotGOAPSetup : MonoBehaviour
{
    AgentHuman Owner;
    bool Initialized;

    void Awake()
    {
        Owner = GetComponent<AgentHuman>();
    }

    void Start()
    {
        if (Owner == null)
            Owner = GetComponent<AgentHuman>();

        if (Owner == null || Owner.SensorsComponent == null)
        {
            Debug.LogError("OfflineBotGOAPSetup: AgentHuman or sensors component is missing.", this);
            enabled = false;
            return;
        }

        // Reuse the original sensor implementations.
        Owner.SensorsComponent.AddSensor(E_SensorType.CoverPlayer, true);
        Owner.SensorsComponent.AddSensor(E_SensorType.EyePlayer, true);

        // Same original GOAP actions registered by ComponentPlayerMPOwner.
        Owner.AddGOAPAction(E_GOAPAction.Goto);
        Owner.AddGOAPAction(E_GOAPAction.Move);
        Owner.AddGOAPAction(E_GOAPAction.CoverEnter);
        Owner.AddGOAPAction(E_GOAPAction.CoverMove);
        Owner.AddGOAPAction(E_GOAPAction.CoverLeave);
        Owner.AddGOAPAction(E_GOAPAction.CoverFire);
        Owner.AddGOAPAction(E_GOAPAction.CoverJumpOverPlayer);
        Owner.AddGOAPAction(E_GOAPAction.CoverLeaveRightLeft);
        Owner.AddGOAPAction(E_GOAPAction.Use);
        Owner.AddGOAPAction(E_GOAPAction.WeaponReload);
        Owner.AddGOAPAction(E_GOAPAction.Roll);
        Owner.AddGOAPAction(E_GOAPAction.UseGadget);
        Owner.AddGOAPAction(E_GOAPAction.Melee);

        // Same original GOAP goals registered by ComponentPlayerMPOwner.
        Owner.AddGOAPGoal(E_GOAPGoals.Move);
        Owner.AddGOAPGoal(E_GOAPGoals.CoverEnter);
        Owner.AddGOAPGoal(E_GOAPGoals.CoverLeave);
        Owner.AddGOAPGoal(E_GOAPGoals.CoverFire);
        Owner.AddGOAPGoal(E_GOAPGoals.CoverMove);
        Owner.AddGOAPGoal(E_GOAPGoals.UseWorldObject);
        Owner.AddGOAPGoal(E_GOAPGoals.WeaponReload);
        Owner.AddGOAPGoal(E_GOAPGoals.Roll);
        Owner.AddGOAPGoal(E_GOAPGoals.UseGadget);
        Owner.AddGOAPGoal(E_GOAPGoals.Melee);

        Owner.InitializeGOAP();
        Initialized = true;
    }

    public bool IsInitialized
    {
        get { return Initialized; }
    }
}

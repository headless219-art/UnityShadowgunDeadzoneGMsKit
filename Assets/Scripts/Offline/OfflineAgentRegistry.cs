//
// Local registry for offline AgentHuman instances.
// It deliberately does not alter uLink registration or multiplayer Player.Players.
//
using System.Collections.Generic;
using UnityEngine;

public static class OfflineAgentRegistry
{
    static readonly List<AgentHuman> Agents = new List<AgentHuman>();

    public static int Count
    {
        get { return Agents.Count; }
    }

    public static bool IsRegistered(AgentHuman agent)
    {
        return agent != null && Agents.Contains(agent);
    }

    public static void Register(AgentHuman agent)
    {
        if (agent == null)
            return;

        if (Agents.Contains(agent) == false)
            Agents.Add(agent);
    }

    public static void Unregister(AgentHuman agent)
    {
        if (agent == null)
            return;

        Agents.Remove(agent);
    }

    public static void Clear()
    {
        Agents.Clear();
    }

    public static AgentHuman FindNearestEnemy(AgentHuman owner, float maxRange)
    {
        if (owner == null || maxRange < 0)
            return null;

        AgentHuman best = null;
        float bestDistance = maxRange * maxRange;

        for (int i = Agents.Count - 1; i >= 0; i--)
        {
            AgentHuman candidate = Agents[i];

            if (candidate == null)
            {
                Agents.RemoveAt(i);
                continue;
            }

            if (candidate == owner || candidate.IsAlive == false || owner.IsFriend(candidate))
                continue;

            float distance = (candidate.Position - owner.Position).sqrMagnitude;
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }

        return best;
    }

    public static void CopyAgents(List<AgentHuman> destination)
    {
        if (destination == null)
            return;

        destination.Clear();

        for (int i = Agents.Count - 1; i >= 0; i--)
        {
            if (Agents[i] == null)
                Agents.RemoveAt(i);
            else
                destination.Add(Agents[i]);
        }
    }
}

[RequireComponent(typeof(AgentHuman))]
public class OfflineAgentRegistration : MonoBehaviour
{
    AgentHuman Owner;

    void Awake()
    {
        Owner = GetComponent<AgentHuman>();
    }

    void OnEnable()
    {
        if (Owner == null)
            Owner = GetComponent<AgentHuman>();

        OfflineAgentRegistry.Register(Owner);
    }

    void OnDisable()
    {
        OfflineAgentRegistry.Unregister(Owner);
    }

    void OnDestroy()
    {
        OfflineAgentRegistry.Unregister(Owner);
    }
}

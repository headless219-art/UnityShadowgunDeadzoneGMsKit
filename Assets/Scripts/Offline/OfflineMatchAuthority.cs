//
// Explicit opt-in local match authority.
// Offline damage is accepted only for AgentHuman instances registered in the
// local registry and only while a future offline match controller has activated it.
//
public static class OfflineMatchAuthority
{
    static bool Active;

    public static bool IsActive
    {
        get { return Active; }
    }

    public static void Activate()
    {
        Active = true;
    }

    public static void Deactivate()
    {
        Active = false;
    }

    public static bool IsAuthorityFor(AgentHuman victim)
    {
        return Active && victim != null && OfflineAgentRegistry.IsRegistered(victim);
    }

    public static bool IsOfflineCombatant(AgentHuman agent)
    {
        return Active && agent != null && OfflineAgentRegistry.IsRegistered(agent);
    }
}

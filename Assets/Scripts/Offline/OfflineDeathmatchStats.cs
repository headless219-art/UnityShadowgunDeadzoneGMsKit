//
// Local-only Deathmatch counters. Does not write network PPI/profile statistics.
//
using System.Collections.Generic;

public static class OfflineDeathmatchStats
{
    public class Entry
    {
        public int Kills;
        public int Deaths;
    }

    static readonly Dictionary<AgentHuman, Entry> Scores = new Dictionary<AgentHuman, Entry>();

    public static void Reset()
    {
        Scores.Clear();
    }

    public static Entry Get(AgentHuman agent)
    {
        if (agent == null)
            return null;

        Entry entry;
        if (!Scores.TryGetValue(agent, out entry))
        {
            entry = new Entry();
            Scores.Add(agent, entry);
        }

        return entry;
    }

    public static void RecordDeath(AgentHuman victim, AgentHuman killer)
    {
        if (victim == null)
            return;

        Get(victim).Deaths++;

        if (killer != null && killer != victim && OfflineAgentRegistry.IsRegistered(killer))
            Get(killer).Kills++;
    }

    public static void Unregister(AgentHuman agent)
    {
        if (agent != null)
            Scores.Remove(agent);
    }
}

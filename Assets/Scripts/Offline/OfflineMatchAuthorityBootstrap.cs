//
// Attach only to the root object of the offline Deathmatch scene.
// This explicitly enables local damage authority and resets local match counters.
//
using UnityEngine;

public class OfflineMatchAuthorityBootstrap : MonoBehaviour
{
    void OnEnable()
    {
        OfflineDeathmatchStats.Reset();
        OfflineMatchAuthority.Activate();
    }

    void OnDisable()
    {
        OfflineMatchAuthority.Deactivate();
    }

    void OnDestroy()
    {
        OfflineMatchAuthority.Deactivate();
    }
}

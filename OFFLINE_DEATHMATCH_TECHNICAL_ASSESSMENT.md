# Offline Deathmatch Port — Technical Assessment

Branch: `offline-deathmatch-prototype`
Base: original Game Master's Kit snapshot (Unity 5.3.5f1)

## Goal

Create a private, Android-only offline mode: one local human player versus AI-controlled opponents in a Deathmatch match, using the supplied Game Master's Kit content. Do not modify the upstream repository.

## Verified project facts

- `ProjectSettings/ProjectVersion.txt` identifies Unity Editor `5.3.5f1`.
- The checked-in scenes include `mp_core` and `mp_vortex`, plus menu/loading/dedicated-server scenes. The recursive project tree does not contain a `tutorial.unity` scene, although `Game.StartTutorial()` requests a scene named `tutorial`.
- Deathmatch scene logic is represented by `GameZoneDeathMatch : GameZoneMP`; it has a list of player spawn points and selects spawn positions based on the registered players.
- `Mission` loads the in-game GUI additively and contains focus/pause handling that assumes a uLink client.
- `Game.StartNewMultiplayerGame()` creates `Client` and connects through uLink. `Client.ConnectToServer()` passes identity values from `CloudUser.instance`; this is not an offline entry point.
- `GameZoneMP` derives its spawn-distance calculations from `Player.Players`, a dictionary keyed by `uLink.NetworkPlayer`.
- `Agent` derives from `uLink.MonoBehaviour` and caches a uLink `NetworkView`. `AgentHuman` relies on uLink state for owner/server/proxy identity, spawning, damage, death, and network synchronization.
- A GOAP/A* framework is present, but the inspected setup does not establish an autonomous Deathmatch bot system. `ComponentPlayerMPOwner.Start()` registers GOAP actions and goals on the multiplayer owner-player component. Separately, `AgentHuman.UpdateAgent()` only advances GOAP goals when `PlayerComponent == Player.LocalInstance`. This is not evidence that NPC/bot characters are spawned or run as autonomous opponents. The only separately named simple-AI actor found in the script tree is `Spider`; it is an environmental enemy that targets `Player.Instance.Owner` and explodes, not a weapon-equipped Deathmatch soldier.
- `ComponentPlayerLocal` is the local-input component. The multiplayer owner/proxy/server components are separate variants. The local component alone does not prove that weapon, damage, death, spawn, score, and HUD flows can work without uLink.
- `PlayerCache` pools the owner and proxy player prefabs and activates them through separate callbacks. The existing lifecycle therefore assumes network roles rather than a simple local bot/player object.
- Weapon initialization is not self-contained: `ComponentWeapons.Activate()` obtains the player's loadout from `PPIManager` using `Owner.NetworkView.owner`, then creates weapons through `WeaponManager`. Weapon upgrades also look up persistent player information through that network owner.
- The weapon component variants split responsibilities by network role: `ComponentWeaponsOwner` is tied to player HUD and local fire input; `ComponentWeaponsServer` handles server-side ammo pickup and weapon use; `ComponentWeaponsProxy` handles replicated proxy actions.
- `AgentHuman.TakeDamage()` applies damage/death only when `uLink.Network.isServer` is true. Projectile raycast masks and hit validation also branch on uLink server/client state. This is a central blocker for an offline match: merely spawning local prefabs will not make kills work.
- Match spawn selection uses registered network players and network-aware GameZone code. The source includes good-guy/bad-guy spawn-point component types, but no matching bot spawn manager or Deathmatch bot roster was found in the inspected script tree. The spawn point assets exist, but a local offline registration and respawn loop still needs to be implemented.

## Engineering conclusion

Do not try to solve offline play by merely pointing the client at localhost or by starting the dedicated-server scene. The game simulation is coupled to uLink in multiple layers, and the normal client connection path also assumes an authenticated CloudUser.

The safest implementation is an isolated offline runtime path on this branch, with the multiplayer path left intact:

1. Introduce an explicit offline match/session state and entry point.
2. Build a local player registration path that does not require a real `uLink.NetworkPlayer` connection.
3. Provide a local player profile/loadout source or a carefully scoped local PPI adapter, so weapon setup does not require a cloud-backed player identity.
4. Add an offline match controller for team/deathmatch state, score, kill/death, timer, respawn, and local persistence.
5. Add an offline bot controller that can drive an existing AgentHuman safely, or use a separate local bot actor if the AgentHuman/uLink coupling is too invasive.
6. Route projectile hit validation and damage through a local authoritative simulation path, without weakening or changing the existing multiplayer server checks.
7. Adapt only the scene/UI and combat interfaces needed by offline play; preserve the existing multiplayer code path.
8. Validate in the Unity Editor before attempting Android packaging.

## Immediate technical risks

- Unity 5.3.5f1 is very old relative to Android 15 and current Android toolchains. A successful Android build cannot be assumed.
- uLink runtime binaries/licensing and old Unity Android support may block a modern-device build even after gameplay code is adapted.
- Scene and prefab assets are Unity-serialized binary/text assets; their object references and component wiring must be inspected in a compatible Unity editor before changing them.
- No APK has been built or tested. This repository inspection is static source analysis only.

## Next inspection tasks

- Inspect the prefab activation lifecycle and serialized component wiring for owner/proxy/server character variants.
- Identify all player-profile/PPI assumptions in weapon, gadgets, match HUD, score and respawn code.
- Inspect Deathmatch scene spawn points, navigation data, and HUD wiring in a Unity-compatible editor.
- Map the remaining uLink dependencies touched by movement, weapon firing, projectile collision, damage, death, respawn, and statistics before implementing the offline runtime.


## Offline character prototype — first implementation

A new isolated script has been added at `Assets/Scripts/Offline/OfflineCharacterController.cs`.

Current prototype capabilities:

- Has no direct references to uLink, `NetworkView`, RPC, `Client`, or `Server`.
- Supports Player and Bot control modes.
- Supports team IDs and automatic nearest-enemy acquisition for bots.
- Supports basic movement, turning, raycast firing, magazine/reserve ammunition, reload, health, death notification, and respawn positioning.
- Uses optional legacy `Animation` clips when the supplied character model exposes compatible clip names.
- Uses an optional `NavMeshAgent` for bot movement; a baked NavMesh is needed for reliable navigation.

Important limitations:

- This is an isolated offline character foundation, not yet wired into the original Assassin/Soldier/etc. prefabs or any scene.
- The current firing implementation is a generic raycast prototype. It does not yet instantiate the original DeadZone weapon classes, muzzle effects, recoil, hit zones, or weapon-specific behavior.
- The bot currently pursues the nearest opposing character and fires at close range. It does not yet use cover, tactical GOAP, obstacle-aware target selection, or squad behavior.
- The script has not been compiled in Unity 5.3.5f1 or run on Android. Unity API compatibility and prefab integration remain unverified.
- Do not add this script to a live original network prefab until its legacy `AgentHuman`/uLink components are safely removed or isolated in a Unity Editor pass. The new script alone cannot neutralize those components' lifecycle callbacks.

This first code commit establishes a clean local character behavior path without changing the existing multiplayer implementation. The next step is to inspect and adapt the original character prefab serialization and animation setup, then replace the generic raycast weapon stub with a local weapon interface.


## Non-negotiable preservation requirement (clarified by project owner)

The objective is NOT to recreate or simplify Shadowgun DeadZone gameplay. Preserve the original game implementation and content wherever possible. The offline port must retain original character prefabs, skeletons, animation clips/state behavior, movement, aiming, weapon classes, recoil, reload, hit zones, projectile behavior, damage reactions, ragdoll, effects, sound, GOAP/A* behavior, Deathmatch HUD, scoring and respawn flow.

Only replace online/session infrastructure with local equivalents: player identity/registration, RPC and state replication, server authority, matchmaking/session entry, cloud authentication/profile dependencies, and network-dependent spawn/score bookkeeping. Keep the multiplayer code path intact and isolated; do not globally remove uLink or rewrite original gameplay classes wholesale.

The first generic `OfflineCharacterController` was an exploratory standalone prototype and does NOT satisfy this preservation requirement. It must not be attached to original character prefabs or treated as the final player/bot implementation. Its simplified raycast combat, movement, and AI are not substitutes for the original systems. Subsequent implementation should first map the original character prefab's serialized component graph and activation lifecycle, then introduce narrow offline adapters at the network boundary so original gameplay components can continue to run.

## Revised implementation order

1. Stop expanding the generic controller. Retain it only as an isolated experiment until a decision is made to remove it or repurpose it strictly as a test harness.
2. Inspect the original owner/proxy/server prefab component graphs and their GUID references in a compatible Unity editor. Identify exactly which components are gameplay and which are network-role adapters.
3. Introduce a local identity/session abstraction that replaces `NetworkPlayer` ownership for offline entities without changing character assets.
4. Make `AgentHuman` use a local authority/role provider in offline mode, while preserving its existing network behavior in multiplayer mode.
5. Replace only the online PPI lookup with a local profile/loadout adapter, so original `ComponentWeapons` and `WeaponManager` can instantiate the original weapons.
6. Route original projectile/hit-zone damage and death/statistics through a local authoritative match controller instead of the uLink server checks.
7. Drive original GOAP/agent actions for offline bots, with offline target registration and navigation. Do not substitute a simplified chase-and-fire AI unless the original behavior proves unusable.
8. Wire the original Deathmatch scene, HUD, spawn points, score, and respawn into the local session.
9. Validate compile, prefab lifecycle, animations, weapon behavior, bot behavior, and match loop in Unity before Android packaging.

No original gameplay class should be broadly rewritten until the above dependency map is complete. Each patch should be narrow, separately committed, and validated before the next.


## Random Deathmatch bot skill profiles — first module

Added `Assets/Scripts/Offline/OfflineBotDifficulty.cs`. Each bot can be assigned a random skill level using weighted selection. Current default weights are Amateur 40%, Intermediate 25%, Advanced 20%, Pro 9.5%, Elite 5%, and Nightmare 0.5% (total 100%); all weights are configurable in the Inspector. Elite and Nightmare use faster reaction/decision intervals, tighter aim error, wider awareness, longer bursts, and stronger cover/dodge preferences than Pro.

The profile exposes tuning values for reaction delay, aim error, awareness range, burst length, aggression, cover preference, dodge preference, and tactical decision interval. The intent is to vary decision quality and consistency—not health, weapon damage, or other unfair combat statistics.

This is a tuning/profile module only. It is not yet connected to AgentHuman or the GOAP action loop, and therefore does not yet make a spawned character behave as a functioning bot.

## Original AI integration findings

- The original GOAP framework has usable goals/actions for movement, cover entry/exit/movement, cover fire, reload, roll, melee, gadgets, and interaction.
- `ComponentPlayerMPOwner.Start()` registers many of these original actions and goals, then calls `AgentHuman.InitializeGOAP()`. Its activation and input handling also call Client/GameCamera/HUD paths, so it cannot simply be reused as-is for an offline NPC.
- `AgentHuman.UpdateAgent()` currently advances GOAP only when `PlayerComponent == Player.LocalInstance`. An offline bot needs a narrow, explicit eligibility path to run the same GOAP planner.
- `SensorEyesPlayer` iterates `Player.Players`, a dictionary keyed by `uLink.NetworkPlayer`, and depends on GameCamera for some target checks. The offline bot needs a local AgentHuman registry/target query to feed equivalent observations into existing behavior.
- Added `OfflineAgentRegistry` and `OfflineAgentRegistration` as a local-only AgentHuman registry. `SensorEyesPlayer` now falls back to the character's forward direction when no `GameCamera` exists and queries this local registry when populated; its original `Player.Players` path remains the multiplayer fallback.
- Added `OfflineBotGOAPSetup`, which registers the same original sensor, GOAP action, and GOAP goal set used by `ComponentPlayerMPOwner`. `AgentHuman.UpdateAgent()` now permits registered offline agents to advance that same GOAP planner; the existing local-player condition remains intact for multiplayer. The registry and GOAP setup components still need to be attached to an offline character prefab and validated in Unity.
- Added `OfflineBotBrain`, which selects the nearest visible registered opponent, applies profile-based reaction delay and aim error, writes movement/aim/fire desires to the original Blackboard, and adjusts preferred engagement distance using the aggression profile.
- Added `OfflineBotWeaponDriver`, which queues the original `AgentActionAttack` and relies on `ComponentWeaponsProxy` to call the original `WeaponBase.Fire()` implementation. It also marks an empty clip as not loaded so the existing GOAP reload goal can become relevant.
- These components must be attached to the offline bot prefab together with `OfflineAgentRegistration`, `OfflineBotDifficulty`, `OfflineBotGOAPSetup`, `AgentHuman`, `ComponentSensors`, and the original `ComponentWeaponsProxy`/weapon setup. Every offline combatant—including the human player—must be registered in `OfflineAgentRegistry` to be discoverable.
- Added `OfflineMatchAuthority` as an explicit opt-in gate. `AgentHuman` now accepts projectile/explosion/knockdown damage for locally registered victims only while that gate is active, while retaining the original uLink server path. The original damage amount, armor modifier, hit-zone multiplier, injury/death actions, and weapon hit/kill counters remain in the existing damage pipeline. Offline mode skips network-keyed damage attribution and PPI kill writes, and updates `LastHitTime` locally.
- Updated `Projectile` to use the original character hit-zone raycast mask while offline authority is active, including pooled projectiles initialized after match activation.
- Added `OfflineDeathmatchStats` for local kills/deaths and wired it into the actual `AgentHuman.Die()` method. Added `OfflineMatchAuthorityBootstrap`, which resets local counters and activates/deactivates authority when attached to the offline Deathmatch scene root.
- The bootstrap is not attached to a scene yet, and the human player plus every bot must carry `OfflineAgentRegistration` to participate. Original weapon activation/loadout still depends on `PPIManager` and prefab lifecycle; offline spawn/respawn, match timer/score limit, and HUD scoreboard are not implemented. Cover preference and dodge preference are not yet consumed by the brain. This code has not been compiled or tested in Unity and must not be treated as a playable bot yet.
- `SensorCoverPlayer` obtains cover through `Mission.Instance.GameZone`, so the original map/cover graph must be active and initialized for cover behavior.
- `GOAPGoalCoverFire` requires the weapon trigger desire and valid cover state; a bot decision layer must set the original Blackboard desires rather than directly simulating a different weapon system.

Next implementation step: create an offline bot brain that registers the original GOAP action/goal set, provides locally registered AgentHuman targets to perception, and sets original Blackboard desires according to the randomized difficulty profile. This must be tested against the original prefab lifecycle before it is treated as working AI.


## Offline lifecycle audit — next blocker (static source inspection)

The current branch has progressed beyond several earlier statements above. In particular, `AgentHuman.UpdateAgent()` now allows registered offline agents to advance the original GOAP planner while retaining the `Player.LocalInstance` multiplayer condition. This is a source-level change only; it has not been compiled or exercised in Unity.

A focused audit of the current `AgentHuman.cs` reveals the following lifecycle constraints:

- `Activate()` is a private message handler. It marks the character alive, initializes desired rotation/fire direction, resets timing, enables the GameObject layer, restores the hat/ragdoll state, enables Blackboard updates, and records `RespawnedTime`. For non-proxy characters it also calls `Player.Register(NetworkView.owner, PlayerComponent)`, which is not a safe offline registration mechanism.
- `Reset()` calls private `ResetAgent()` and re-enables collisions. `ResetAgent()` stops coroutines, resets GOAP and Blackboard/WorldState state, clears cover/material state, and sets `BlackBoard.DontUpdate = true`. It does not itself revive the character or restore its health/loadout.
- `Die()` marks the character dead, starts the original `Fadeout()` coroutine, disables weapon trigger desires, queues the original death action, and now records local offline kill/death stats when offline authority is active.
- `Fadeout()` waits 0.2 seconds and calls `WeaponComponent.GetCurrentWeapon().Drop()`, waits another 1.8 seconds, applies the fade only on a uLink client, then waits 2 seconds. Destruction is performed only when `uLink.Network.isServer` is true. Thus, in an offline session it will not destroy the object through this branch, but it still drops the weapon and runs the death delay. A respawn implementation must deliberately coordinate with this coroutine; simply setting health or `IsAliveInternal` back to true risks a delayed drop/fade or stale death action.
- The original `Activate()` and `Deactivate()` methods are private and coupled to network player registration. An offline lifecycle controller cannot safely call them directly or assume that toggling GameObject active state recreates the original network prefab lifecycle.
- `ShowModel()`, material reset, and death fade routines also access the current original weapon and renderer. The original weapon must exist and be initialized before these lifecycle paths run.

Consequently, the next code change should not yet implement a guessed timer-based respawn. First resolve the offline identity and original weapon initialization path, then add a narrowly scoped public offline lifecycle adapter inside/alongside `AgentHuman` that can safely reset the original agent state, health, ragdoll, collisions, and GOAP without invoking `Player.Register` or changing multiplayer behavior. The adapter must also cancel/coordinate death coroutines and verify that the original weapon drop/re-equip lifecycle is valid.

### Remaining verification gate

The current source inspection still does not establish that `ComponentWeaponsProxy` can serve as a complete local weapon action handler. The earlier bot driver queues `AgentActionAttack` and assumes this component will invoke the original weapon fire path; that assumption remains unverified. Likewise, the local stats are not yet connected to the original Deathmatch HUD or score limit. No scene has been wired and no Unity compile, runtime test, or Android build has been performed.


## Offline bot perception correction

A source review of `OfflineBotBrain.HasLineOfSight()` found that the raycast hit test used `hit.transform.GetComponent<AgentHuman>()`. Original character hit zones are child colliders, so the hit transform may not be the root object carrying `AgentHuman`. That could incorrectly reject a valid visible target. The lookup now uses `GetComponentInParent<AgentHuman>()` so a hit on a child hit-zone can resolve to its owning character. This is a narrowly scoped perception fix; it still requires Unity 5.3.5f1 compilation and in-scene testing.

The weapon bridge remains an unresolved verification item. `OfflineBotWeaponDriver` queues `AgentActionAttack` and is currently declared to require `ComponentWeaponsProxy`, but the source file for that component has not yet been located and inspected in the checked-out project tree. Do not treat original weapon firing as confirmed until its action handler is verified. In particular, the driver must not be considered validated merely because it creates an `AgentActionAttack`.


## Offline AI capability audit — profile fields versus active behavior

A further static review of the current offline bot scripts separates implemented behavior from profile data that is only prepared for later use:

- Active in OfflineBotBrain: nearest registered enemy selection, line-of-sight raycast, target reacquisition reaction delay, aim error, awareness range, burst-length counter, aggression-scaled preferred distance, and Blackboard movement/aim/fire desires.
- Defined but not yet consumed by the brain: CoverPreference and DodgePreference. The profile helper methods ShouldUseCover() and ShouldDodge() exist, but there are no calls to them in the current brain. Therefore Advanced/Pro/Elite/Nightmare are not yet demonstrably using cover or dodge more intelligently than lower tiers.
- OfflineBotGOAPSetup registers original cover/movement/reload/melee actions and goals, but registration alone does not prove that the bot planner will select or execute them correctly in an offline scene. The cover sensor still depends on the original active Mission.Instance.GameZone and map cover data.
- The current brain directly writes movement desires toward its target. It is not yet a tactical planner that chooses flanks, retreats, suppressive fire, or cover routes. The high-tier probability weights describe profile selection, not a verified win-rate or 5–0.5% performance guarantee.

No code change is made from this audit because the missing behavior depends on original GOAP, map, and character lifecycle details that have not yet been verified. Next, inspect the original weapon action handler and persistent player/loadout initialization before changing firing, respawn, or match setup. All findings remain static-source observations pending Unity 5.3.5f1 compilation and runtime testing.


## AgentActionAttack bridge — source handler verified and offline cooldown corrected

The exact original source files have now been located in the feature branch:

- Assets/Scripts/Agents/AgentActions/AgentActionAttack.cs
- Assets/Scripts/Agents/ComponentWeapons/ComponentWeaponsProxy.cs
- Assets/Scripts/Agents/ComponentWeapons/ComponentWeaponsOwner.cs
- Assets/Scripts/Agents/ComponentWeapons/ComponentWeapons.cs
- Assets/Scripts/Weapons/WeaponBase.cs
- Assets/Scripts/Networking/ComponentNetworkAction.cs

Static source trace confirms the original local dispatch path:

1. OfflineBotWeaponDriver creates the original AgentActionAttack and calls BlackBoard.ActionAdd.
2. BlackBoard.ActionAdd adds the action and synchronously invokes ActionHandler.
3. ComponentWeaponsProxy subscribes HandleAction to that event in Awake.
4. For AgentActionAttack, ComponentWeaponsProxy reads Weapons[CurrentWeapon] and calls WeaponBase.Fire(AttackDir). It does not require an RPC for this local action path.
5. ComponentNetworkAction sends AttackS only when Owner.IsOwner is true. In an offline session without a uLink client-owned player, that condition is false, so this component does not forward the shot to a remote server. The local ComponentWeaponsProxy handler is therefore the intended execution route.

A concrete offline-specific issue was found: WeaponBase.IsBusy() and IsFiring() previously reported timers only for Owner.IsOwner. Offline combatants are not uLink owners, so the original cooldown timer appeared inactive to the bot driver and WeaponBase.Fire(), potentially allowing shots to bypass the weapon's original fire cadence. WeaponBase now treats an explicitly registered offline combatant as locally authoritative for these two timer queries, but only while OfflineMatchAuthority is active. Existing multiplayer ownership behavior remains unchanged. The bot weapon driver is also gated by OfflineMatchAuthority.IsOfflineCombatant so it cannot drive a weapon outside an active registered offline match.

Important remaining prerequisites and limits:

- ComponentWeaponsProxy.HandleAction indexes Weapons[CurrentWeapon] directly. The offline character must have a valid initialized weapon dictionary and selected CurrentWeapon before an attack action is queued.
- ComponentWeapons.Activate() obtains its loadout from PPIManager.Instance.GetPPI(Owner.NetworkView.owner). This remains network-identity keyed and is not yet an offline loadout solution. WeaponBase.InitializeModifiersFromUpgrades() also queries PPIManager, although it logs and returns when no PPI is found.
- WeaponBase.LinkToOwner() must have run so WeaponBase.Owner, the shot transform, animation timing, and owner-specific weapon state are initialized. The source trace confirms the method, not that the offline prefab lifecycle invokes it.
- AgentActionAttack itself starts ACTIVE. Its subsequent lifecycle is coordinated by the existing animation/action system; no custom SetSuccess/SetFailed behavior has been added to the offline bridge without proving the original contract.
- No Unity 5.3.5f1 compilation or runtime test has been performed. Thus the event dispatch and weapon call are confirmed by static source inspection, while actual projectile spawning, animation, ammo cadence, and damage remain unverified in an offline scene.


The attack action's animation lifecycle was also traced. `AnimComponent.HandleAction()` forwards the event to `AnimFSM.DoAction()`. `AnimFSM` routes the Attack type to the existing idle animation state; `AnimStateIdle.HandleNewAction()` starts the original fire animation when present and retains the action, then marks it successful when its existing animation timing expires. The offline driver therefore leaves `AgentActionAttack` status management to this original animation state and does not force success immediately.

The bot aim layer now writes the normalized aim vector to both `BlackBoard.FireDir` and `Desires.FireDirection`. The weapon driver reads `BlackBoard.FireDir` first, falling back to `Desires.FireDirection`, matching the original `ComponentWeaponsOwner` behavior for characters without `ComponentPlayerMPOwner`. It validates the vector before allocating an action, avoiding an unused pooled action if no valid aim direction exists.

# Offline AgentActionAttack Design

Status: source inspection and implementation plan only. No gameplay code has been changed and no Unity compilation has been performed.

## Findings from the existing code

- `AgentActionAttack` is a small action payload. It already carries the two values required by the authoritative weapon path: `FromPos` and `AttackDir`. It should remain unchanged unless later call-site inspection proves otherwise.
- `ComponentNetworkAction.HandleAction` forwards an attack to the server only when `Owner.IsOwner` is true, using the `AttackS` RPC. In an offline session there is no server RPC endpoint, so this forwarding step must be bypassed for local simulation.
- The server-side `AttackS` path currently performs important checks: `DontUpdate`, spawn protection, current weapon existence, clip ammo, server anticheat validation, and fire-rate postponement.
- `ProcessServerAttack` broadcasts `AttackC` to remote proxies and queues an `AgentActionAttack` locally with both `FromPos` and `AttackDir`.
- `ComponentWeaponsServer.HandleAction` consumes the queued action through `weapon.Fire(a.FromPos, a.AttackDir)`. This is the strongest existing candidate for the offline authoritative firing path.
- `ComponentWeaponsProxy.HandleAction` uses `weapon.Fire(a.AttackDir)`, which is a presentation/proxy path and does not provide the origin position.

## Proposed offline routing

1. Keep the existing multiplayer path intact behind an explicit offline/standalone mode check.
2. In standalone mode, route an owner attack directly into the local authoritative action queue; do not call `NetworkView.RPC`.
3. Reuse the existing weapon server consumer so projectile creation, hit detection, ammo behavior, and weapon-specific logic remain centralized.
4. Extract or share the server-side validation needed in offline mode (weapon exists, alive/not disabled, ammo available, fire-rate limit). Do not run network anticheat or rely on RPC metadata in standalone mode.
5. Keep the online RPC path unchanged. Do not send standalone bot actions through the proxy firing consumer.
6. Add regression checks for: empty clip, weapon switch while a shot is postponed, rapid-fire limit, invalid/dead owner, muzzle origin/direction, reload, and a valid hit registering damage.

## Additional findings: weapon and projectile internals

- `WeaponBase.Fire(fromPos, direction)` performs the final local weapon gate: for non-proxies it refuses to fire with an empty clip or while busy. On a successful shot it calls `SpawnProjectile`, then decreases clip ammo (except while controlling a drone), and sets both busy and firing timers.
- Ammunition is therefore consumed inside `WeaponBase.Fire`; the offline action handler must not also decrement ammo or it will double-consume.
- `WeaponBase.SpawnProjectile` derives dispersion, accuracy and damage modifiers from the owner, fills `Projectile.InitSettings` with the owning agent and ignore transform, then calls the existing `ProjectileManager`. Reusing this path preserves weapon-specific behavior and upgrades.
- `Projectile.ProjectileUpdate` performs raycasts and sends `OnProjectileHit` to hit objects. Hit validation and raycast masks branch on `uLink.Network.isServer`.
- `ProjectileManager.Update` advances projectiles only while the game state is Game or IngameMenu; its projectile spawn path also uses `uLink.Network.isServer` to decide whether to apply camera-frustum culling.
- `WeaponBase.PlaySoundFire` returns immediately when `Owner.IsServer` is true. A local standalone authority that reuses the server weapon component may therefore need a separate local-audio treatment, rather than assuming server-side firing will automatically play player audio.

## Consequence for implementation

Do not simply set `Owner.IsServer = true` or globally force `uLink.Network.isServer` to make offline mode work. Those flags affect projectile collision masks, anticheat validation, frustum culling, and sound behavior. The next implementation step must define a deliberate standalone authority mode and test projectile hits against both world geometry and agents before enabling bots.

## Important open dependencies

- Confirm where the blackboard action queue is drained and the order in which action handlers are invoked.
- Confirm how standalone mode is represented (do not infer it from `Owner.IsServer` alone).
- Confirm the exact damage/health/death path and whether it requires server-only state.
- Confirm whether `WeaponBase.Fire(Vector3, Vector3)` consumes ammunition internally or whether another layer does.
- Confirm bot ownership/authority before allowing AI agents to enqueue attacks.

## Safety boundary

This file is a design note, not an implementation. It intentionally avoids editing the original networking and weapon classes until the action lifecycle, weapon ammo semantics, and standalone-mode flag are verified. The repository contains source governed by the SHADOWGUN: DeadZone Public License Agreement; review and comply with that agreement before building, modifying, or redistributing the game.

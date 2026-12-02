# Offline Deathmatch Bot Population and Map-Aware Capacity

## Status
Design specification only. This document does not claim that bot-count controls, spawn logic, navigation changes, or runtime limits have been implemented or tested. Target branch: `offline-cloud-alpha`.

## Match population target
- Human player: 1
- Configurable AI bots: 1–25
- Maximum total participants: 26 (1 human + 25 bots)
- Preserve the original 12-participant scale as the conservative baseline where appropriate.
- The configured bot count is a requested count, not a promise that every map can safely host it.

## Map-aware capacity rule
Every map must have a validated offline bot capacity. At match setup, calculate:

`effectiveBotCount = min(requestedBotCount, mapBotCapacity, deviceValidatedBotLimit)`

The match must never spawn more bots than the smallest of these limits. Show the effective count before the match starts, for example:
- Requested: 25 bots
- Map capacity: 15 bots
- Device-tested limit: 20 bots
- Actual match: 15 bots

If the selected map has not yet been profiled, use a conservative fallback capacity rather than assuming it can host 25 bots.

## Per-map spawn and navigation profile
For each supported Deathmatch map, record:
- map identifier and version
- number of valid player/bot spawn points
- spawn-point groups / zones
- walkable navigation area and narrow choke points
- safe minimum separation between newly spawned agents
- map-specific bot capacity
- whether any spawn points or routes are disabled for offline play

Do not infer capacity from map size alone. A large-looking map with few valid spawn points or narrow routes may have a lower safe capacity than a compact map with several separated combat zones.

## Spawn distribution
- Divide valid spawn points into spatial zones where possible.
- Distribute initial bot spawns across available zones; avoid placing many bots at one point or in one small cluster.
- Use a short-lived spawn reservation so simultaneous bot creation cannot select the same point.
- Reject spawn points that are blocked, outside the walkable area, too close to another newly spawned agent, or inside an invalid hazard/kill volume.
- If no safe spawn is available, delay the spawn briefly and retry; do not force-spawn into an occupied location.
- Avoid spawning bots directly in the player's immediate line of sight or within an unfair close-combat distance when alternative valid points exist.
- Preserve each bot's assigned difficulty tier when it respawns; population management must not reroll difficulty.

## Crowd and movement control
- Use the existing navigation system and map collision geometry; do not invent routes through walls or props.
- Add local separation / avoidance so agents do not occupy the same position or continuously block one another.
- Prefer multiple target areas and route choices instead of directing every bot to the player through one choke point.
- When a zone is congested, bots should select another reachable objective/route where the game mode permits it.
- Avoid spawning extra bots just because some bots are temporarily outside the player's view.
- Do not teleport living bots to different zones to solve congestion.

## Runtime safety and performance
- Bot count must be capped by measured performance on target Android devices.
- Profile CPU, memory, frame time, navigation updates, physics queries, projectile activity, and worst-case combat density.
- Increase the device-validated limit in steps (e.g. 11, 15, 19, 22, then 25) only after stable tests.
- If runtime load exceeds a validated threshold, do not silently create additional bots. Prefer a clear warning before match start and a lower safe cap.
- Any runtime throttling must preserve gameplay correctness: never disable damage, hit detection, or critical combat logic simply to keep a high bot count.

## Match setup UI
Add a Bot Count control to offline Deathmatch setup:
- Presets: 5, 8, 11, 15, 19, 22, 25
- Custom value: 1–25
- Display selected map capacity and actual effective bot count.
- If requested count exceeds map capacity, show a clear note such as: `This map supports up to 15 bots. Match will start with 15.`
- Do not hide or silently rewrite the requested value; show both requested and effective counts.
- The difficulty distribution/preset configuration is applied to the bots that actually spawn.

## Acceptance criteria
- Offline Deathmatch accepts a requested bot count from 1 to 25.
- Total participants never exceed 26 including the human player.
- Each map enforces its own tested capacity.
- A small map automatically limits the actual bot count and explains why before match start.
- Initial spawns are distributed across valid zones and do not overlap.
- Respawns use safe, reserved spawn points and preserve the bot's assigned difficulty.
- No online server, matchmaking, or RPC dependency is introduced for local population management.
- Device performance is tested before 25 bots are marked supported.

## Implementation sequence
1. Inspect each map's existing spawn points, navigation data, kill volumes, and offline compatibility.
2. Build a map profile table with conservative capacities.
3. Add the 1–25 bot-count selector and requested/effective count summary to offline Deathmatch setup.
4. Implement local spawn reservation and zone-aware distribution.
5. Add crowd avoidance / alternate route behavior using the existing navigation stack.
6. Test gradually on Android at increasing counts and on each map.
7. Set 25 as the global maximum only; advertise lower per-map and device-tested capacities when necessary.

## Legal and build boundary
The repository source contains a requirement to accept the SHADOWGUN: DeadZone Public License Agreement. Preserve original assets and code, and do not redistribute the game or a modified APK without confirming the license terms. This design document is not a build, APK, or proof of in-game behavior.

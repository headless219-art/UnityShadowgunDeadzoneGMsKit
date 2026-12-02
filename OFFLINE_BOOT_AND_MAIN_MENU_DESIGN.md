# Offline Boot and Main Menu Design

Status: architecture specification only. This change does not remove UI messages or modify executable game code. No Unity build or device test has been performed.

## Goal

Launch the game into a usable local main menu and allow a player to start a local Deathmatch without contacting the original matchmaking/login/game servers. Preserve original maps, characters, weapons, UI art, and gameplay assets where the applicable license permits their use.

## Required behavior

1. **Boot mode selection**
   - Introduce an explicit Standalone/Offline game mode selected before any network-dependent menu initialization.
   - Do not infer offline mode merely because a connection attempt failed. A failed online connection and an intentional offline session are different states.
   - Do not globally fake `uLink.Network.isClient`, `uLink.Network.isServer`, or `NetworkView` state.

2. **Local profile**
   - Load a local player profile with a locally generated stable ID, display name, default equipment, and local progression storage.
   - Provide safe defaults when no account or remote profile exists.
   - Keep remote login, purchases, cloud inventory, analytics, and matchmaking out of the offline boot path.

3. **Main menu**
   - In Standalone mode, do not start the remote server-status/login/matchmaking flow.
   - Replace the unavailable-server blocking state with a local-ready state.
   - Keep menu navigation and settings usable.
   - Provide a local Play/Deathmatch entry point; hide or disable only features that truly require remote services.
   - Do not merely hide the warning label while leaving its blocking state machine active.

4. **Local match session**
   - Create a local match/session controller that owns the selected map, game mode, match timer, score limit, spawn points, player and bot roster.
   - Start the original map/gameplay scene through its normal scene-loading path where possible.
   - Assign one local authority to the match and route player/bot actions to it without RPC.
   - Reuse existing weapon, projectile, hit-zone, damage, death, respawn, and scoring systems after their server-only assumptions are isolated behind the explicit standalone mode.

5. **Persistence**
   - Save only local settings and offline progression to local storage.
   - Never represent offline progression as verified online account progress or attempt to upload it as such.

## Implementation phases

### A. Trace boot and menu dependencies (not yet implemented)
- Identify the first scene and startup/bootstrap scripts.
- Trace the menu state machine from application launch through server status, login, profile, lobby and Play.
- Identify the exact condition and UI object that displays the server-unavailable message.
- Find every blocking dependency that prevents local menu navigation.
- Map all remote-service calls and separate optional services from required local initialization.

### B. Add explicit offline bootstrap
- Add a single explicit game-mode setting (Online / Standalone).
- Initialize local profile and local service substitutes before main menu initialization.
- Ensure no online request is required to enter the menu.
- Preserve online behavior when Online mode is selected.

### C. Local main-menu route
- Add local Play/Deathmatch navigation and local map selection.
- Do not route the player through matchmaking or remote lobby creation.
- Load a local match scene and hand off to the standalone session controller.

### D. Gameplay authority and validation
- Continue the separate `OFFLINE_AGENT_ATTACK_DESIGN.md` work.
- Verify projectile collision, damage, death, respawn, scoring and bot actions in standalone mode.
- Add regression checks for online mode to ensure the original network path remains unchanged.

## Acceptance criteria

- Cold launch with network disabled reaches the main menu without a server-unavailable blocking dialog.
- Main-menu navigation works without login or matchmaking.
- Player can start a local Deathmatch on a selected original map.
- Local weapons consume ammo once, projectiles hit world and agents, damage/death/respawn work, and score updates.
- Bots join the local match and use the same authoritative damage path.
- Returning to the menu and restarting a match does not require a network connection.
- Online mode remains unchanged when selected.

## Current repository limitation

The connected GitHub interface available for this task can fetch known file paths and search code, but its code search did not return usable results for broad menu/bootstrap symbols, and it does not expose a repository directory-tree listing action in the available tool set. Therefore the exact startup scene, menu controller, server-status UI component and blocking state machine have not yet been identified. No source file should be patched by guessing these paths or class names.

The source repository is governed by the SHADOWGUN: DeadZone Public License Agreement. Review its terms before modifying, building, or redistributing the game.

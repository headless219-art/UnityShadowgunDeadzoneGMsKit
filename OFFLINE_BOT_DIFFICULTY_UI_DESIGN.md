# Offline Bot Difficulty Selection UI

## Status
Design specification only. This document does not claim that a Unity UI screen, bot AI, or runtime difficulty logic has been implemented or tested. Target branch: `offline-cloud-alpha`.

## Player-facing entry point
Add a new **BOT DIFFICULTY** panel to the offline Deathmatch setup flow, before map loading / match creation. It must be reachable from the local Play > Deathmatch setup screen and must not require login, matchmaking, or a remote server response.

The panel has three mutually exclusive selection modes:

1. **CUSTOM MIX**
2. **RANDOM**
3. **PRESET**

The selected mode and its parameters are shown in the match summary before the player starts the match.

## Six bot tiers
Use six ordered tiers. The labels are descriptive names for the offline bot profiles; they do not imply that the six AI implementations already exist.

| Tier | Display name | Intended behavior |
|---|---|---|
| 1 | Amateur | Slow reactions, basic aim, simple movement and low tactical awareness |
| 2 | Advanced | More reliable aim and movement, occasional use of cover |
| 3 | Pro | Strong tracking, better positioning and weapon selection |
| 4 | Elite | Fast reactions, deliberate use of cover and flanking |
| 5 | Master | Very high consistency, aggressive pressure and tactical adaptation |
| 6 | Extreme | Highest intended challenge; strongest reaction, aim and decision profile |

Actual bot behavior must be implemented and balanced separately. Difficulty must be applied through explicit bot parameters, not by globally changing player/network authority or spoofing server state.

## Mode A — Custom Mix
Show six percentage controls, one for each tier, with numeric entry and a slider/stepper where supported by the existing UI framework.

- Each value is between 0% and 100%.
- Values may use 0.5% increments so the example distribution is representable.
- The six values must total exactly 100.0% before Start is enabled.
- Show a live total and remaining amount.
- If the total is below 100%, show how many percentage points remain.
- If the total exceeds 100%, show the excess and prevent saving/starting.
- Include **Reset**, **Normalize**, and **Apply** actions.
- Normalize scales the six non-negative values proportionally to 100%; if all six are zero, use an even distribution (16.5%, 16.5%, 16.5%, 16.5%, 17%, 17%) or ask the player to choose values. Implementation must use integer tenths of a percent to avoid floating-point sum errors.

Example default / sample profile:
- Tier 1 Amateur: 20.0%
- Tier 2 Advanced: 30.0%
- Tier 3 Pro: 40.0%
- Tier 4 Elite: 5.0%
- Tier 5 Master: 2.5%
- Tier 6 Extreme: 2.5%
- Total: 100.0%

Selection algorithm:
- Convert each percentage to integer tenths (e.g. 2.5% = 25 units).
- Build cumulative thresholds from 0 to 1000.
- For each bot created in the initial roster, draw one uniform integer in [0, 999] and assign the tier whose cumulative interval contains it.
- Use a match-local random seed. Do not re-roll a bot's tier on every respawn; preserve its assigned tier for the whole match unless the player explicitly chooses a future feature to randomize on respawn.
- Store the six values and the selected mode in local settings.

## Mode B — Random
Offer two clear variants so the word Random is not ambiguous:
- **Random Mix**: each bot independently receives one of the six tiers with equal 1/6 probability.
- **Random Preset**: choose one of the six tiers once at match start and apply that same tier to every bot.

Default Random button should use **Random Mix**. The selected variant must be visible in the match summary. The random seed is generated locally; no online service is required.

## Mode C — Preset
Offer a single global difficulty applied to all bots:
- Amateur
- Advanced
- Pro
- Elite
- Master
- Extreme

The selected preset is applied consistently to every bot in that match.

## UI layout and interaction
Suggested panel structure:
- Header: BOT DIFFICULTY
- Mode selector: CUSTOM MIX | RANDOM | PRESET
- Context area changes according to selected mode
- For Custom Mix: six rows with tier name, percentage input, and visual share bar
- Footer: total percentage / validation state
- Buttons: Back, Reset (custom only), Apply, Start Match
- Match summary: e.g. `Custom Mix — A 20% / Adv 30% / Pro 40% / Elite 5% / Master 2.5% / Extreme 2.5%`

The screen should support the project's existing mobile aspect ratios and input conventions. Reuse existing menu visual assets and UI components where possible rather than introducing a new UI framework. Do not alter the existing online menu flow.

## Runtime configuration contract
Introduce a serializable offline-only settings model with:
- selection mode (CustomMix, RandomMix, RandomPreset, FixedPreset)
- six integer weights in tenths of a percent
- fixed preset tier (1–6) when applicable
- random seed for the current match
- schema/version field for future settings migration

The offline match setup passes an immutable snapshot of this configuration to the local bot roster creator. The roster creator assigns one tier to each bot and stores that tier on the bot instance. Respawns reuse the stored tier.

Use local persistence (e.g. PlayerPrefs or the project's existing local settings mechanism) for the player's last selection. Validate settings again when loading them; invalid or old data falls back to a safe default. No remote profile, server API, RPC, or matchmaking dependency is allowed.

## Acceptance criteria
- Player can open the panel from offline Deathmatch setup without network connectivity.
- All three modes can be selected and their settings are summarized before match start.
- Custom Mix cannot be applied or started unless the six values total exactly 100.0%.
- The sample 20 / 30 / 40 / 5 / 2.5 / 2.5 distribution is accepted.
- A zero-weight tier is never assigned in Custom Mix.
- A bot keeps its assigned tier through death and respawn.
- Random Mix and Random Preset produce their documented behaviors.
- The selection persists locally after restarting the game.
- Existing online menu and online bot/gameplay behavior remain untouched.

## Implementation sequence
1. Trace the actual offline menu screen, menu controller, scene composition, and existing UI widget patterns.
2. Add the panel/prefab using the project's existing GUI architecture.
3. Add the serializable offline settings model and exact 0.1% integer arithmetic.
4. Connect the selected configuration to offline bot roster creation.
5. Implement tier-specific AI parameter profiles and validate each tier in gameplay.
6. Test UI scaling, persistence, distribution frequencies, respawn consistency, and online-path regression.

## Repository inspection note
The repository tree identifies relevant existing menu files and prefabs, including:
- `Assets/Levels/MainMenu.unity`
- `Assets/Scripts/Gui/MenuController.cs`
- `Assets/Scripts/Gui/Frontend/Menus/GuiMenuMain.cs`
- `Assets/Scripts/Gui/MenuScreens/MainScreen.cs`
- `Assets/GameAssets/_Prefabs/Gui/Menu/MenuMain.prefab`

The startup scene list could not be read through the current GitHub text-file fetch because `ProjectSettings/EditorBuildSettings.asset` was rejected as non-UTF-8 by the connector. The files above are identified from the repository tree, but their runtime wiring still needs inspection before editing executable scripts or prefabs. No executable game files were modified in this step.

## Legal and build boundary
The repository source contains a requirement to accept the SHADOWGUN: DeadZone Public License Agreement. Preserve original assets and code, and do not redistribute the game or a modified APK without confirming the license terms. This design document is not a build, APK, or proof of in-game behavior.

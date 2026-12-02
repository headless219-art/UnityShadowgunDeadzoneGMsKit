# Shadowgun DeadZone Offline — Cloud Build Preparation

## Current baseline
- Unity editor version recorded in ProjectSettings/ProjectVersion.txt: 5.3.5f1
- Android target: APK (not AAB) for initial device testing
- Planned builds:
  - Alpha 0.1: technical offline boot/playability validation
  - Alpha 0.2: local Deathmatch gameplay with AI bots

## Important compatibility gate
The project uses an old Unity editor (5.3.5f1). Before choosing a cloud runner or Unity container image, verify that the exact editor version and Android build support are available. Do not silently upgrade the project because that may break legacy assets, scripts, shaders, or serialization.

## License and secrets
A Unity Personal license/account is not yet confirmed. Do not commit Unity credentials or license files.
When a supported runner is selected, configure required Unity license values as encrypted GitHub Actions secrets, following the runner's current documentation.

## Implementation order
1. Preserve AgentActionAttack data contract (AttackDir and FromPos).
2. Trace weapon firing through ComponentNetworkAction and ComponentWeaponsServer.
3. Introduce a local-authority path for offline player and AI actions, without deleting the network path until offline tests pass.
4. Preserve WeaponBase, Projectile, HitZone and existing damage calculations.
5. Add local deathmatch scoring, death and respawn.
6. Add bot decision/action logic and difficulty tiers.

## Status
Preparation only. No APK has been built or device-tested. This file does not claim the cloud build is configured or working.

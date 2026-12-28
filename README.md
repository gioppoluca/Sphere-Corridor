# Sphere Corridor

Sphere Corridor is a finite procedural 2.5D vehicle action-platformer for
Windows PC. The current production target is a geometric MVP built with Unity
6.6 and the Universal Render Pipeline.

## Gameplay

The movement prototype uses the Input System and a finite plan of authored
corridor segments. Start Play through Bootstrap and select **Start Run**.
See [setup and acceptance checks](Docs/Development/OSS2-Gameplay.md),
[segment rules](Docs/Development/M2.3-Segment-Catalog.md) and
[input configuration](Docs/Development/OSS1-Input.md).

## Inspector validation

Outside Play mode, select **Assets → _Project → Editor → GameplayValidation**
and click **Run**. Keep the global SaintsEditor override disabled.
See the [setup, checks and limitations](Docs/Development/OSS4-SaintsField.md).

## Development console

Press **F12** in Play mode or Windows Development. Try `game.info` and
`corridor.status`. See [OSS3 setup and acceptance checks](Docs/Development/OSS3-Console.md).
Build Windows players from **Tools → Sphere Corridor → Build**.

## Projectile pooling

In a development session, use `pool.status` before and after firing.
The player starts with 12 projectiles and retains up to 32 idle instances.
See [projectile pool checks](Docs/Development/OSS5-Projectile-Pool.md).

## Development guidelines

- Follow .editorconfig. Review Unity analyzer warnings in changed code.
  Validate object lifetimes with Unity equality and keep physics in FixedUpdate.
- Edit the Input Actions asset and regenerate its wrapper through Unity.
  Keep generated project files out of patches.
- Use role-based names and stable IDs. Update all affected references and
  regression tests together. Preserve GUIDs when moving assets.
- Verify changes with the actual catalog and both Test Runner suites.
  Document any checks that still need the Editor or a player build.

## Repository contents

The source-controlled Unity project consists primarily of:

- `Assets` — authored game assets and source code.
- `Packages` — the exact Unity package manifest and lock file.
- `ProjectSettings` — project-wide Unity configuration.

Generated directories such as `Library`, `Temp`, `Logs`, `UserSettings`, and
`Builds` must not be committed.

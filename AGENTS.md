# AGENTS.md

SMAPI mod for Stardew Valley 1.6.15 (SMAPI 4.5.2, C#, .NET 6) adding industrial farm buildings through `Data/Buildings`.

## Commands

- Gate (tests, mod build, package): `scripts/gate.sh`
- Tests only (no game install needed): `SKIP_MOD_BUILD=1 scripts/gate.sh`
- Redraw art: `python3 scripts/draw_assets.py` (Pillow), then commit `assets/` and `media/`

## Conventions

- `Core/` holds game-independent rules (catalog, config resolution) compiled into both the mod and the tests. Keep game types out of it.
- Sprite sheets hold four season columns; the game shifts draw layers by the season offset too, so each column has its own smoke frames underneath. Tests check sheet sizes against `BuildingSpec`.
- Draw layer `DrawPosition` is in sprite pixels from the sprite's top-left corner.
- Switched-off buildings stay in `Data/Buildings` with `BuildCondition: FALSE` so built ones keep working.
- The mod project needs a local Stardew Valley install; CI runs tests only.
- No em or en dashes in any text.

## Standards

- `repo-standards`

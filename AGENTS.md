# AGENTS.md

SMAPI mod for Stardew Valley 1.6.15 (SMAPI 4.5.2, C#, .NET 6) adding four industrial farm buildings through `Data/Buildings`. The factory's building chests take ore, iron bars and coal (item conversions with `MaxDailyConversions: 0` only validate the input door); the host refines them each `DayStarted` in `ModEntry.RunFactoryNight` from `Core/FactoryRecipes`, and a smokestack within reach doubles the limit. The storage tank holds hay through `HayCapacity`.

## Commands

- Setup: `dotnet restore tests/IndustrialFarmBuildings.Tests --locked-mode`
- Gate (tests, mod build, package): `scripts/gate.sh`
- Tests only (no game install needed): `SKIP_MOD_BUILD=1 scripts/gate.sh`
- Capture: `scripts/capture.sh` runs the game on Xvfb with a repo-local profile, creates a fresh farm at runtime (no save files in the repo), and rebuilds `docs/screenshots/`
- Redraw art: `python3 scripts/draw_assets.py` (Pillow) rebuilds `assets/`, and `python3 scripts/icon.py` draws `media/icon-400.png` from a hand-placed 40x40 grid; commit both
- Release: update the version in `IndustrialFarmBuildings/manifest.json`, `IndustrialFarmBuildings/IndustrialFarmBuildings.csproj` and `CHANGELOG.md`, run `scripts/gate.sh`, commit, then push a signed `vX.Y.Z` tag. The release workflow publishes the GitHub release; attach `dist/industrial-farm-buildings.zip` with `gh release upload vX.Y.Z dist/industrial-farm-buildings.zip`.

## Conventions

- `Core/` holds game-independent rules (catalog, config resolution, plan descriptions) compiled into both the mod and the tests. Keep game types out of it.
- Player-facing building, material, console and config menu text lives in `IndustrialFarmBuildings/i18n/default.json`; use `ModText` keys and `helper.Translation`.
- Sprite sheets hold four season columns; the game shifts draw layers by the season offset too, so each column has its own smoke frames underneath. Tests check sheet sizes against `BuildingSpec`.
- Draw layer `DrawPosition` is in sprite pixels from the sprite's top-left corner.
- Switched-off buildings stay in `Data/Buildings` with `BuildCondition: FALSE` so built ones keep working.
- Wizard construction ignores `BuildDays` and builds instantly with magical construction.
- The mod project needs a local Stardew Valley install; CI runs tests only.
- No em or en dashes in any text.

## Standards

- `repo-standards`
- `game-mod`
- `stardew-mod`

## Waivers

- MOD-13: SMAPI has no headless mode; unit tests cover the Core rules and the local gate builds against the game install.
- MOD-15: the game DLLs cannot be fetched in CI; `scripts/gate.sh` builds and packages locally.

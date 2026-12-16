# Industrial Farm Buildings

Industrial Farm Buildings adds four industrial buildings to the Stardew Valley construction menu: a corrugated steel warehouse you can walk into, a red brick factory with a smoking chimney, a steel storage tank and a brick smokestack. Visit Robin at the Carpenter's Shop and choose **Construct Farm Buildings** to build them, or set `Builder` to `Wizard` to have the Wizard construct them instantly.

[![CI](https://github.com/cjber/industrial-farm-buildings/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/industrial-farm-buildings/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/cjber/industrial-farm-buildings)](https://github.com/cjber/industrial-farm-buildings/releases)

![The warehouse, factory, storage tank and smokestack on a farm in spring](docs/screenshots/farm-buildings.png)

*The warehouse, factory, storage tank and smokestack on a farm in spring.*

## Prerequisites

- Stardew Valley 1.6.15
- [SMAPI](https://smapi.io) 4.5.2 or later

## Install

1. Download `industrial-farm-buildings.zip` from the releases page.
2. Unzip it into your `Stardew Valley/Mods` folder, so you have `Mods/IndustrialFarmBuildings/manifest.json`.
3. Launch the game through SMAPI.

## Usage

Visit Robin at the Carpenter's Shop, choose **Construct Farm Buildings** and scroll to the new buildings:

| Building | Footprint | Cost | Materials |
| --- | --- | --- | --- |
| Industrial Warehouse | 7x4 | 15,000g | 350 Wood, 150 Stone, 10 Iron Bar |
| Brick Factory | 6x4 | 20,000g | 400 Stone, 50 Clay, 20 Iron Bar, 10 Refined Quartz |
| Storage Tank | 3x3 | 6,000g | 15 Iron Bar, 100 Stone |
| Smokestack | 2x2 | 4,000g | 200 Stone, 40 Clay, 10 Hardwood |

The warehouse's roller door opens into a Big Shed interior, so you can use it for chests and machines. The factory, storage tank and smokestack are decorative; the factory chimney and smokestack puff animated smoke. The sprites are original pixel art, with snow on the roofs in winter.

![The same buildings in winter, with snow on the roofs](docs/screenshots/winter.png)

*The same buildings in winter, with snow on the roofs.*

Run `industrial_buildings` in the SMAPI console to list each building with its builder, cost and materials.

## Configuration

Run the game once to create `Mods/IndustrialFarmBuildings/config.json`:

| Setting | Default | Effect |
| --- | --- | --- |
| `Builder` | `Robin` | `Robin`, or `Wizard` for instant magical construction from the Wizard's tower. |
| `BuildDays` | `2` | Days of construction, 0 to 28. Ignored when `Builder` is `Wizard`. |
| `PriceMultiplier` | `1.0` | Multiplies every gold cost, 0 to 100, rounded to 10g. |
| `RequireMaterials` | `true` | Set `false` to build with gold only. |
| `WinterSnow` | `true` | Snow on the roofs in winter. |
| `AnimatedSmoke` | `true` | Smoke from the factory chimney and smokestack. |
| `Buildings` | all `true` | Set a building to `false` to hide it from the menu. Buildings already on the farm stay. |

## Compatibility

Works in single-player and multiplayer; install it on every player's game in multiplayer. Adds new buildings and does not replace vanilla ones, so it works alongside building reskins and other building mods. Safe to add to an existing save. Demolish industrial buildings before uninstalling so the game does not keep missing buildings.

## Development

Requires the .NET 6 and .NET 8 SDKs and a local Stardew Valley install with SMAPI to build the mod.

```sh
scripts/gate.sh                    # tests, mod build, dist/industrial-farm-buildings.zip
SKIP_MOD_BUILD=1 scripts/gate.sh   # tests only, no game install needed
python3 scripts/draw_assets.py     # redraw assets/*.png and media/icon-400.png (needs Pillow)
```

## Contributing

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and report security issues per [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md).

## License

[MIT](LICENSE). Credits and build dependencies are listed in [THIRD_PARTY.md](THIRD_PARTY.md).

# Industrial Farm Buildings

Industrial Farm Buildings adds four industrial buildings to the Stardew Valley construction menu: a corrugated steel warehouse you can walk into, a red brick factory that refines ore into bars, a steel storage tank that holds hay and a brick smokestack. Visit Robin at the Carpenter's Shop and choose **Construct Farm Buildings** to build them, or set `Builder` to `Wizard` to have the Wizard construct them instantly.

[![CI](https://github.com/cjber/industrial-farm-buildings/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/industrial-farm-buildings/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/cjber/industrial-farm-buildings)](https://github.com/cjber/industrial-farm-buildings/releases)

![The four industrial buildings on a spring farm](docs/screenshots/farm-buildings.png)

*The Industrial Warehouse, Brick Factory, Storage Tank and Smokestack standing on a spring farm among crops, trees and a stone road.*

## Prerequisites

- Stardew Valley 1.6.15
- [SMAPI](https://smapi.io) 4.5.2 or later

## Install

1. Download `industrial-farm-buildings.zip` from the releases page.
2. Unzip it into your `Stardew Valley/Mods` folder, so you have `Mods/IndustrialFarmBuildings/manifest.json`.
3. Launch the game through SMAPI.

## Usage

Visit Robin at the Carpenter's Shop, choose **Construct Farm Buildings** and scroll to the new buildings:

![Robin's construction menu showing the Brick Factory](docs/screenshots/robin-build-menu-factory.png)

*Robin's construction menu showing the Brick Factory at 20,000g, built in 2 days from 400 Stone, 50 Clay and 20 Iron Bar.*

![Robin's construction menu showing the Smokestack](docs/screenshots/robin-build-menu-smokestack.png)

*Robin's construction menu showing the Smokestack at 4,000g, built in 2 days from 200 Stone, 40 Clay and 10 Hardwood.*

| Building | Footprint | Cost | Materials |
| --- | --- | --- | --- |
| Industrial Warehouse | 7x4 | 15,000g | 350 Wood, 150 Stone, 10 Iron Bar |
| Brick Factory | 6x4 | 20,000g | 400 Stone, 50 Clay, 20 Iron Bar |
| Storage Tank | 3x3 | 6,000g | 15 Iron Bar, 100 Stone |
| Smokestack | 2x2 | 4,000g | 200 Stone, 40 Clay, 10 Hardwood |

The warehouse's roller door opens into a Big Shed interior, so you can use it for chests and machines. The smokestack is decorative; the factory chimney and smokestack puff animated smoke. The sprites are original pixel art, with snow on the roofs in winter.

### Brick Factory

The factory has two doors. Click the left door to open its input chest and the right door to open its output chest. Put copper, iron, gold or iridium ore in the input chest: every five ore of one kind become one bar of that metal overnight, with no coal. The factory makes up to 25 bars of each metal per night (`FactoryDailyLimit`), and leftover ore waits for the next night. Anything that is not one of those four ores is refused.

![The factory's output chest holding 8 copper, 6 iron, 4 gold and 2 iridium bars](docs/screenshots/factory-output.png)

*The factory's output chest the morning after 40 copper, 30 iron, 20 gold and 10 iridium ore went in: 8 copper, 6 iron, 4 gold and 2 iridium bars.*

### Storage Tank

The storage tank holds 480 hay, twice what a silo holds, and adds to the hay your silos already hold. Grass you cut fills it, and the hay is shared with your silos for filling animal feed hoppers. Click the tank to see how much hay your farm has stored, or click it while holding hay to add it by hand. Set `TankHayCapacity` to `0` to make it decorative.

![The dialogue shown when clicking the Storage Tank: 300 of 480 pieces of hay](docs/screenshots/storage-tank.png)

*Click the Storage Tank to see how much hay your farm has stored, here 300 of 480.*

### Warehouse

![Inside the Industrial Warehouse with kegs, furnaces, preserves jars and chests](docs/screenshots/warehouse-interior.png)

*Inside the Industrial Warehouse: kegs, furnaces, preserves jars and chests on the Big Shed floor.*

![The same farm in winter, with snow on the roofs](docs/screenshots/winter.png)

*The same farm in winter, with snow on the roofs.*

Run `industrial_buildings` in the SMAPI console to list each building with its builder, cost and materials. Run `industrial_buildings reload` to reload `config.json` without restarting the game.

## Configuration

With Generic Mod Config Menu installed, you can change these settings in game from the mod's config menu. Changes apply when you save the menu. Without that mod, edit `Mods/IndustrialFarmBuildings/config.json` after the first launch and run `industrial_buildings reload`.

![The Industrial Farm Buildings page in Generic Mod Config Menu](docs/screenshots/gmcm-settings.png)

*The top of the Industrial Farm Buildings page in Generic Mod Config Menu, showing Builder set to Robin, Build days 2, Price multiplier 1, Require materials, Winter snow and Animated smoke on, then the Factory and tank section with Tank hay capacity at 480.*

Out of range values in `config.json` are corrected on load and logged to the SMAPI console.

| Setting | Default | Effect |
| --- | --- | --- |
| `Builder` | `Robin` | `Robin`, or `Wizard` for instant magical construction from the Wizard's tower. |
| `BuildDays` | `2` | Days of construction, 0 to 28. Ignored when `Builder` is `Wizard`. |
| `PriceMultiplier` | `1.0` | Multiplies every gold cost, 0 to 100, rounded to 10g. |
| `RequireMaterials` | `true` | Set `false` to build with gold only. |
| `WinterSnow` | `true` | Snow on the roofs in winter. |
| `AnimatedSmoke` | `true` | Smoke from the factory chimney and smokestack. |
| `TankHayCapacity` | `480` | Hay the storage tank holds, 0 to 9999. `0` makes it decorative. |
| `FactoryDailyLimit` | `25` | Bars of each metal the factory refines per night, 1 to 999. |
| `Buildings` | all `true` | Set a building to `false` to hide it from the menu. Buildings already on the farm stay. |

## Compatibility

Works in single-player and multiplayer; install it on every player's game in multiplayer. In multiplayer the host's config applies to everyone, and farmhands receive it when they join and when the host changes it. Adds new buildings and does not replace vanilla ones, so it works alongside building reskins and other building mods; reskin mods can replace the building textures. The warehouse falls back to the vanilla Shed interior if Big Shed data is missing. Safe to add to an existing save. Demolish industrial buildings before uninstalling so the game does not keep missing buildings. SMAPI checks GitHub releases for updates.

## Development

Building names, descriptions, console output and config labels live in `IndustrialFarmBuildings/i18n/default.json`.

Requires the .NET 6 and .NET 8 SDKs and a local Stardew Valley install with SMAPI to build the mod.

```sh
scripts/gate.sh                    # tests, mod build, dist/industrial-farm-buildings.zip
SKIP_MOD_BUILD=1 scripts/gate.sh   # tests only, no game install needed
scripts/capture.sh                 # rebuild docs/screenshots on Xvfb
python3 scripts/draw_assets.py     # redraw assets/*.png (needs Pillow)
python3 scripts/icon.py            # draw media/icon-400.png from a hand-placed 40x40 grid
```

## Contributing

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and report security issues per [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md).

## License

[MIT](LICENSE). Credits and build dependencies are listed in [THIRD_PARTY.md](THIRD_PARTY.md).

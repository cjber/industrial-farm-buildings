# Industrial Farm Buildings

[![CI](https://github.com/cjber/industrial-farm-buildings/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/industrial-farm-buildings/actions/workflows/ci.yml) [![Release](https://img.shields.io/github/v/release/cjber/industrial-farm-buildings)](https://github.com/cjber/industrial-farm-buildings/releases) [![Discord](https://img.shields.io/badge/help-Discord-5865F2?logo=discord&logoColor=white)](https://discord.gg/FpHugGxRJY)

The Brick Factory turns ore into bars and iron bars and coal into steel overnight. A nearby Smokestack doubles the nightly limit for each bar type. The Storage Tank holds hay and the Warehouse gives you a shed floor for machines.

![The Brick Factory at dusk with lit windows, chimney smoke and a smokestack beside it](docs/screenshots/factory-dusk.png)

*The Brick Factory at dusk with its windows lit and its chimney smoking while ore waits inside, a smokestack beside it and a crate of finished bars by the output door.*

## Refine ore and make steel

The Brick Factory has two doors. Load the input chest at the left door and collect bars from the output chest at the right door the next morning:

- 5 copper, iron, gold or iridium ore make 1 bar of that metal, with no coal.
- 2 Iron Bars and 1 Coal make 1 Steel Bar, a new bar that sells for 400g and that Clint loves as a gift.

The factory makes up to 25 of each bar a night, and whatever it cannot use waits for the next night. It refuses anything else. While the input chest holds anything, the windows glow and the chimney smokes, and after dark the windows light the ground in front. When bars are waiting, a crate of them sits by the output door.

![The factory's output chest holding copper, iron, gold, iridium and steel bars](docs/screenshots/factory-output.png)

*The output chest the morning after: 30 copper, 6 iron, 4 gold and 2 iridium bars, and 10 Steel Bars made from iron bars and coal.*

## Power it with a smokestack

A Smokestack within 2 tiles of a Brick Factory doubles the nightly limit for each bar type, from 25 to 50 by default. You only get more bars if you supply enough materials to exceed the original limit. For example, 10 copper ore still makes 2 bars. With 150 copper ore, the factory makes 30 bars in one night instead of 25.

Click the factory wall to see its nightly limit and what waits in its input chest, and click a smokestack to see whether it is powering a factory.

![The factory's status dialogue explaining the smokestack's boost](docs/screenshots/factory-info.png)

*Click the factory wall to see its nightly limit, doubled by the smokestack beside it, and what waits in the input chest.*

## Four industrial buildings

Visit Robin at the Carpenter's Shop and choose **Construct Farm Buildings**, or set `Builder` to `Wizard` to have the Wizard build them instantly. The sprites are original pixel art.

| Building | Footprint | Cost | Materials |
| --- | --- | --- | --- |
| Warehouse | 7x4 | 15,000g | 350 Wood, 150 Stone, 10 Iron Bar |
| Brick Factory | 6x4 | 20,000g | 400 Stone, 50 Clay, 20 Iron Bar |
| Storage Tank | 3x3 | 6,000g | 15 Iron Bar, 100 Stone |
| Smokestack | 2x2 | 4,000g | 200 Stone, 40 Clay, 10 Hardwood |

![The four industrial buildings on a spring farm in the early evening](docs/screenshots/farm-buildings.png)

*The Warehouse, Brick Factory, Smokestack and Storage Tank on a spring farm in the early evening, among crops, trees and a stone road.*

![Robin's construction menu showing the Brick Factory](docs/screenshots/robin-build-menu-factory.png)

*Robin's construction menu showing the Brick Factory at 20,000g, built in 2 days from 400 Stone, 50 Clay and 20 Iron Bar.*

## Store hay in the tank

The Storage Tank holds 960 hay, four times what a silo holds, on top of what your silos hold. Grass you cut fills it, and your feed hoppers draw from it like a silo. Click the tank to see how much hay your farm has stored, or click it while holding hay to add it by hand.

![The Storage Tank's hay dialogue showing 300 of 960](docs/screenshots/storage-tank.png)

*Click the Storage Tank to see how much hay your farm has stored, here 300 of 960.*

## Work inside the warehouse

The warehouse's roller door opens into a Big Shed floor for chests, kegs, furnaces and other machines.

![Inside the Warehouse with kegs, furnaces, preserves jars and chests](docs/screenshots/warehouse-interior.png)

*Inside the Warehouse: kegs, furnaces, preserves jars and chests on the Big Shed floor.*

## Snow in winter

Every building has its own winter sprite with snow on the roofs.

![The industrial buildings in winter with snow on the roofs](docs/screenshots/winter.png)

*The same farm in winter, with snow on the roofs.*

## Settings

Change these in game with Generic Mod Config Menu, or edit `Mods/IndustrialFarmBuildings/config.json` after the first launch and run `industrial_buildings reload` in the SMAPI console. Changes apply without restarting, and out of range values are corrected on load.

![The Industrial Farm Buildings page in Generic Mod Config Menu](docs/screenshots/gmcm-settings.png)

*The mod's page in Generic Mod Config Menu: builder, build days, price multiplier, materials, winter snow, animated smoke and tank hay capacity.*

| Setting | Default | Effect |
| --- | --- | --- |
| `Builder` | `Robin` | `Robin`, or `Wizard` for instant magical construction from the Wizard's tower. |
| `BuildDays` | `2` | Days of construction, 0 to 28. Ignored when `Builder` is `Wizard`. |
| `PriceMultiplier` | `1.0` | Multiplies every gold cost, 0 to 100, rounded to 10g. |
| `RequireMaterials` | `true` | Set `false` to build with gold only. |
| `WinterSnow` | `true` | Snow on the roofs in winter. |
| `AnimatedSmoke` | `true` | Smoke from the factory chimney and smokestack. |
| `TankHayCapacity` | `960` | Hay the storage tank holds, 0 to 9999. `0` makes it decorative. |
| `FactoryDailyLimit` | `25` | Maximum bars of each kind per night, 1 to 999. A smokestack within 2 tiles doubles it. |
| `Buildings` | all `true` | Set a building to `false` to hide it from the menu. Buildings already on the farm stay. |

Run `industrial_buildings` in the SMAPI console to list each building with its builder, cost and materials.

## Languages

The mod is available in English, French, German, Hungarian, Italian, Japanese, Korean, Brazilian Portuguese, Russian, Simplified Chinese, Spanish and Turkish. All languages except English are machine translated. Corrections are welcome.

## Compatibility

Requires Stardew Valley 1.6.15 and SMAPI 4.5.2 or later. Works in single-player and multiplayer; install it on every player's game. The host runs the factories each night, and the host's settings apply to everyone. It adds new buildings and replaces no vanilla ones, so it works alongside building reskins and other building mods. Safe to add to an existing save; demolish the industrial buildings before uninstalling.

## Install

1. Install [SMAPI](https://smapi.io).
2. Download `industrial-farm-buildings.zip` from the releases page and unzip it into your `Stardew Valley/Mods` folder, so you have `Mods/IndustrialFarmBuildings/manifest.json`.
3. Launch the game through SMAPI.

## Development

Building names, descriptions, console output and config labels live in `IndustrialFarmBuildings/i18n/default.json`. Building the mod needs the .NET 6 and .NET 8 SDKs and a local Stardew Valley install with SMAPI.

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

## Support

Free, with nothing locked behind it. If it saves you time, you can [sponsor me on GitHub](https://github.com/sponsors/cjber), which takes no fees, or [buy me a coffee on Ko-fi](https://ko-fi.com/cjber). For help or bug reports, [join me on Discord](https://discord.gg/FpHugGxRJY) or [open an issue](https://github.com/cjber/industrial-farm-buildings/issues).

[![Join me on Discord](https://raw.githubusercontent.com/cjber/forever-core/main/docs/discord-button.png)](https://discord.gg/FpHugGxRJY) [![Sponsor me on GitHub](https://raw.githubusercontent.com/cjber/forever-core/main/docs/github-sponsors-button.png)](https://github.com/sponsors/cjber) [![Support me on Ko-fi](https://raw.githubusercontent.com/cjber/forever-core/main/docs/kofi-button.png)](https://ko-fi.com/cjber)

Made by Cillian Berragan · [cillian.dev](https://cillian.dev/) · [GitHub](https://github.com/cjber)

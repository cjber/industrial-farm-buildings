# Industrial Farm Buildings

Industrial Farm Buildings adds four industrial buildings to the Stardew Valley construction menu: a corrugated steel warehouse you can walk into, a red brick factory that refines ore into bars, a steel storage tank that holds hay and a brick smokestack. Visit Robin at the Carpenter's Shop and choose **Construct Farm Buildings** to build them.

Requires Stardew Valley 1.6.15 and SMAPI 4.5.2 or later.

![The four industrial buildings on a spring farm](https://raw.githubusercontent.com/cjber/industrial-farm-buildings/main/docs/screenshots/farm-buildings.png)

*The Industrial Warehouse, Brick Factory, Storage Tank and Smokestack standing on a spring farm among crops, trees and a stone road.*

## Buildings

| Building | Footprint | Cost | Materials |
| --- | --- | --- | --- |
| Industrial Warehouse | 7x4 | 15,000g | 350 Wood, 150 Stone, 10 Iron Bar |
| Brick Factory | 6x4 | 20,000g | 400 Stone, 50 Clay, 20 Iron Bar |
| Storage Tank | 3x3 | 6,000g | 15 Iron Bar, 100 Stone |
| Smokestack | 2x2 | 4,000g | 200 Stone, 40 Clay, 10 Hardwood |

The warehouse's roller door opens into a Big Shed interior for chests and machines. The smokestack is decorative; the factory chimney and smokestack puff animated smoke. The sprites are original pixel art, with snow on the roofs in winter.

## Factory and storage tank

The factory has two doors. Click the left door to open its input chest and the right door to open its output chest. Put copper, iron, gold or iridium ore in the input chest: every five ore of one kind become one bar of that metal overnight, with no coal. The factory makes up to 25 bars of each metal per night, and leftover ore waits for the next night. Anything that is not one of those four ores is refused.

![The factory's output chest holding 8 copper, 6 iron, 4 gold and 2 iridium bars](https://raw.githubusercontent.com/cjber/industrial-farm-buildings/main/docs/screenshots/factory-output.png)

*The factory's output chest the morning after 40 copper, 30 iron, 20 gold and 10 iridium ore went in: 8 copper, 6 iron, 4 gold and 2 iridium bars.*

The storage tank holds 480 hay, twice what a silo holds, and adds to the hay your silos already hold. Grass you cut fills it, and the hay is shared with your silos for filling animal feed hoppers. Click the tank to see how much hay your farm has stored, or click it while holding hay to add it by hand. Set `TankHayCapacity` to `0` to make it decorative.

![The dialogue shown when clicking the Storage Tank: 300 of 480 pieces of hay](https://raw.githubusercontent.com/cjber/industrial-farm-buildings/main/docs/screenshots/storage-tank.png)

*Click the Storage Tank to see how much hay your farm has stored, here 300 of 480.*

![Inside the Industrial Warehouse with kegs, furnaces, preserves jars and chests](https://raw.githubusercontent.com/cjber/industrial-farm-buildings/main/docs/screenshots/warehouse-interior.png)

*Inside the Industrial Warehouse: kegs, furnaces, preserves jars and chests on the Big Shed floor.*

Robin's construction menu shows each building's cost and materials.

![Robin's construction menu showing the Brick Factory](https://raw.githubusercontent.com/cjber/industrial-farm-buildings/main/docs/screenshots/robin-build-menu-factory.png)

*Robin's construction menu showing the Brick Factory at 20,000g, built in 2 days from 400 Stone, 50 Clay and 20 Iron Bar.*

![Robin's construction menu showing the Smokestack](https://raw.githubusercontent.com/cjber/industrial-farm-buildings/main/docs/screenshots/robin-build-menu-smokestack.png)

*Robin's construction menu showing the Smokestack at 4,000g, built in 2 days from 200 Stone, 40 Clay and 10 Hardwood.*

![The same farm in winter, with snow on the roofs](https://raw.githubusercontent.com/cjber/industrial-farm-buildings/main/docs/screenshots/winter.png)

*The same farm in winter, with snow on the roofs.*

## Install

1. Install [SMAPI](https://smapi.io) if you do not have it already.
2. Unzip the download into your `Stardew Valley/Mods` folder so you have `Mods/IndustrialFarmBuildings/manifest.json`.
3. Launch the game through SMAPI, visit Robin and choose **Construct Farm Buildings**.

## Configuration

Change these settings in game with Generic Mod Config Menu, or edit `Mods/IndustrialFarmBuildings/config.json` after the first launch and run `industrial_buildings reload` in the SMAPI console. Changes apply without restarting the game. Out of range values are corrected on load.

![The Industrial Farm Buildings page in Generic Mod Config Menu](https://raw.githubusercontent.com/cjber/industrial-farm-buildings/main/docs/screenshots/gmcm-settings.png)

*The top of the Industrial Farm Buildings page in Generic Mod Config Menu, showing Builder set to Robin, Build days 2, Price multiplier 1, Require materials, Winter snow and Animated smoke on, then the Factory and tank section with Tank hay capacity at 480.*

- `Builder`: `Robin` (default), or `Wizard` for instant magical construction from the Wizard's tower.
- `BuildDays`: days of construction, 0 to 28 (default 2). Ignored when `Builder` is `Wizard`.
- `PriceMultiplier`: multiplies every gold cost, 0 to 100, rounded to 10g (default 1.0).
- `RequireMaterials`: set `false` to build with gold only (default on).
- `WinterSnow`: snow on the roofs in winter (default on).
- `AnimatedSmoke`: smoke from the factory chimney and smokestack (default on).
- `TankHayCapacity`: hay the storage tank holds, 0 to 9999 (default 480). `0` makes it decorative.
- `FactoryDailyLimit`: bars of each metal the factory refines per night, 1 to 999 (default 25).
- `Buildings`: set a building to `false` to hide it from the menu. Buildings already on the farm stay.

## Console command

Run `industrial_buildings` in the SMAPI console to list each building with its builder, cost and materials. Run `industrial_buildings reload` to reload `config.json`.

## Compatibility

Works in single-player and multiplayer; install it on every player's game in multiplayer. In multiplayer the host's config applies to everyone, and farmhands receive it when they join and when the host changes it. Adds new buildings and does not replace vanilla ones, so it works alongside building reskins and other building mods; reskin mods can replace the building textures. The warehouse falls back to the vanilla Shed interior if Big Shed data is missing. Safe to add to an existing save. Demolish industrial buildings before uninstalling so the game does not keep missing buildings. SMAPI checks GitHub releases for updates. Only English text is included; translation files are ready for other languages.

Source and issues: https://github.com/cjber/industrial-farm-buildings

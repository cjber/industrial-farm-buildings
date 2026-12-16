# Industrial Farm Buildings

Give your farm an industrial edge. This mod adds four new buildings to Robin's construction menu: a corrugated steel warehouse you can walk into, a red brick factory with a smoking chimney, a steel storage tank and a brick smokestack. All art is original pixel art made to sit alongside the vanilla buildings, with snow on the roofs in winter.

For Stardew Valley 1.6.15 on SMAPI 4.5.2.

![The warehouse, factory, storage tank and smokestack on a farm in spring](https://raw.githubusercontent.com/cjber/industrial-farm-buildings/main/docs/screenshots/farm-buildings.png)

## Buildings

| Building | Footprint | Cost | Materials |
| --- | --- | --- | --- |
| Industrial Warehouse | 7x4 | 15,000g | 350 Wood, 150 Stone, 10 Iron Bar |
| Brick Factory | 6x4 | 20,000g | 400 Stone, 50 Clay, 20 Iron Bar, 10 Refined Quartz |
| Storage Tank | 3x3 | 6,000g | 15 Iron Bar, 100 Stone |
| Smokestack | 2x2 | 4,000g | 200 Stone, 40 Clay, 10 Hardwood |

- The warehouse's roller door leads into a Big Shed interior, ready for chests, machines or decor.
- The factory, tank and smokestack are decorative. The factory chimney and the smokestack puff animated smoke.

![The same buildings in winter, with snow on the roofs](https://raw.githubusercontent.com/cjber/industrial-farm-buildings/main/docs/screenshots/winter.png)

## Install

1. Install [SMAPI](https://smapi.io) 4.5.2 or later.
2. Unzip the download into your `Stardew Valley/Mods` folder.
3. Launch the game through SMAPI, visit Robin and choose Construct Farm Buildings.

## Configuration

Edit `Mods/IndustrialFarmBuildings/config.json` after the first launch:

- `Builder`: `Robin` (default) or `Wizard` for instant magical construction.
- `BuildDays`: days of construction, 0 to 28 (default 2).
- `PriceMultiplier`: multiplies every gold cost (default 1.0).
- `RequireMaterials`: set `false` to build with gold only.
- `WinterSnow`: snow on the roofs in winter (default on).
- `AnimatedSmoke`: chimney smoke (default on).
- `Buildings`: set any building to `false` to hide it from the menu. Ones already built stay on your farm.

## Console command

- `industrial_buildings`: lists each building with its builder, cost and materials.

## Compatibility

Adds new entries to `Data/Buildings` and does not replace any vanilla building, so it works alongside building reskins and other building mods. Safe to add to an existing save. Remove the buildings in Robin's menu before uninstalling.

Source and issues: https://github.com/cjber/industrial-farm-buildings

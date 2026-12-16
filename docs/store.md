# Industrial Farm Buildings

Industrial Farm Buildings adds four industrial buildings to the Stardew Valley construction menu: a corrugated steel warehouse you can walk into, a red brick factory with a smoking chimney, a steel storage tank and a brick smokestack. Visit Robin at the Carpenter's Shop and choose **Construct Farm Buildings** to build them.

Requires Stardew Valley 1.6.15 and SMAPI 4.5.2 or later.

![The warehouse, factory, storage tank and smokestack on a farm in spring](https://raw.githubusercontent.com/cjber/industrial-farm-buildings/main/docs/screenshots/farm-buildings.png)

*The warehouse, factory, storage tank and smokestack on a farm in spring.*

## Buildings

| Building | Footprint | Cost | Materials |
| --- | --- | --- | --- |
| Industrial Warehouse | 7x4 | 15,000g | 350 Wood, 150 Stone, 10 Iron Bar |
| Brick Factory | 6x4 | 20,000g | 400 Stone, 50 Clay, 20 Iron Bar, 10 Refined Quartz |
| Storage Tank | 3x3 | 6,000g | 15 Iron Bar, 100 Stone |
| Smokestack | 2x2 | 4,000g | 200 Stone, 40 Clay, 10 Hardwood |

The warehouse's roller door opens into a Big Shed interior for chests and machines. The factory, storage tank and smokestack are decorative; the factory chimney and smokestack puff animated smoke. The sprites are original pixel art, with snow on the roofs in winter.

![The same buildings in winter, with snow on the roofs](https://raw.githubusercontent.com/cjber/industrial-farm-buildings/main/docs/screenshots/winter.png)

*The same buildings in winter, with snow on the roofs.*

## Install

1. Install [SMAPI](https://smapi.io) if you do not have it already.
2. Unzip the download into your `Stardew Valley/Mods` folder so you have `Mods/IndustrialFarmBuildings/manifest.json`.
3. Launch the game through SMAPI, visit Robin and choose **Construct Farm Buildings**.

## Configuration

Edit `Mods/IndustrialFarmBuildings/config.json` after the first launch:

- `Builder`: `Robin` (default), or `Wizard` for instant magical construction from the Wizard's tower.
- `BuildDays`: days of construction, 0 to 28 (default 2). Ignored when `Builder` is `Wizard`.
- `PriceMultiplier`: multiplies every gold cost, 0 to 100, rounded to 10g (default 1.0).
- `RequireMaterials`: set `false` to build with gold only (default on).
- `WinterSnow`: snow on the roofs in winter (default on).
- `AnimatedSmoke`: smoke from the factory chimney and smokestack (default on).
- `Buildings`: set a building to `false` to hide it from the menu. Buildings already on the farm stay.

## Console command

Run `industrial_buildings` in the SMAPI console to list each building with its builder, cost and materials.

## Compatibility

Works in single-player and multiplayer; install it on every player's game in multiplayer. Adds new buildings and does not replace vanilla ones, so it works alongside building reskins and other building mods. Safe to add to an existing save. Demolish industrial buildings before uninstalling so the game does not keep missing buildings.

Source and issues: https://github.com/cjber/industrial-farm-buildings

# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Fixed

- Saving the config menu as a farmhand keeps the host's prices and materials in force and keeps your own settings in `config.json`.
- Leaving a host's game returns your own settings.

## [1.3.0] - 2026-12-30

### Added

- Machine translations for French, German, Hungarian, Italian, Japanese, Korean, Brazilian Portuguese, Russian, Simplified Chinese, Spanish and Turkish.

### Changed

- The Industrial Warehouse is now called "Warehouse", so its title leaves the construction menu's close button visible.
- The Storage Tank's default hay capacity is now 960, four times what a silo holds. An existing `config.json` keeps its saved `TankHayCapacity`, so set it to 960 there or in the config menu, then reload the save, to get the new capacity.

## [1.2.1] - 2026-12-21

### Fixed

- The game saves corrected prices, build times, builder names, storage capacities and factory limits when it loads your settings.

## [1.2.0] - 2026-12-18

### Added

- The Brick Factory refines ore: put copper, iron, gold or iridium ore in the input chest at its left door and collect bars from the output chest at its right door the next morning. Five ore make one bar, with no coal, up to 25 bars of each metal per night.
- The Storage Tank holds 480 hay, twice what a silo holds. Click it to see how much hay your farm has stored, or click it while holding hay to add it by hand.
- Steel Bar: load 2 Iron Bars and 1 Coal into the Brick Factory for each Steel Bar, a new 400g bar that Clint loves as a gift.
- A Smokestack within 2 tiles of a Brick Factory doubles the factory's nightly limit for each bar type, from 25 to 50 by default. Click the factory to see its nightly limit and what waits inside, or a smokestack to see whether it powers one.
- The factory's windows glow and its chimney smokes while its input chest holds anything, its windows light the ground after dark, and a crate of bars sits by the output door while bars wait.
- `FactoryDailyLimit` and `TankHayCapacity` settings, in the config menu and in `config.json`, synced to farmhands in multiplayer.

### Changed

- The store icon is now hand-placed pixel art of the factory.
- The Brick Factory no longer needs Refined Quartz.

### Fixed

- The Brick Factory and Storage Tank descriptions no longer run into the costs in Robin's construction menu, and every material is visible.

## [1.1.0] - 2026-12-17

### Added

- Scripted screenshot pipeline (`scripts/capture.sh` and a test-only capture mod) that rebuilds real in-game screenshots of the farm buildings in spring and winter, Robin's construction menu, the warehouse interior and the config menu.
- Generic Mod Config Menu support, so settings and building toggles can be changed in game and apply without restarting.
- `industrial_buildings reload` in the SMAPI console reloads `config.json` without restarting the game.
- In multiplayer, the host's config is sent to farmhands when they join and whenever the host changes it.
- Building names, descriptions, console output and config labels use translation keys, so other languages can be added.
- SMAPI checks GitHub releases for updates.

### Changed

- The store icon is composed from the mod's own factory sprite on a plain background.
- The `industrial_buildings` console command now shows material names instead of item IDs.
- Requires SMAPI 4.5.2, matching the documented requirement.
- Out of range values in `config.json` are corrected on load and logged as warnings.
- The warehouse falls back to the vanilla Shed interior if Big Shed data is missing.
- Reskin mods can replace the building textures.

### Fixed

- The mod registers its settings page in Generic Mod Config Menu.

## [1.0.0] - 2026-12-16

### Added

- Industrial Warehouse (7x4) with a Big Shed interior, Brick Factory (6x4), Storage Tank (3x3) and Smokestack (2x2), built by Robin.
- Original pixel art with snowy roofs in winter and animated smoke from the factory chimney and smokestack.
- Config for builder (Robin or Wizard), build days, price multiplier, materials, winter snow, smoke and which buildings are offered.
- `industrial_buildings` console command listing each building's builder, cost and materials.

#!/usr/bin/env bash
# Package the built mod as dist/industrial-farm-buildings.zip.
set -euo pipefail
cd "$(dirname "$0")/.."

out=IndustrialFarmBuildings/bin/Release/net6.0
stage=dist/stage/IndustrialFarmBuildings
rm -rf dist/stage
mkdir -p "$stage/assets" "$stage/i18n"
cp "$out/IndustrialFarmBuildings.dll" IndustrialFarmBuildings/manifest.json "$stage/"
cp assets/Warehouse.png assets/Factory.png assets/StorageTank.png assets/Smokestack.png "$stage/assets/"
cp IndustrialFarmBuildings/i18n/*.json "$stage/i18n/"
rm -f dist/industrial-farm-buildings.zip
(cd dist/stage && zip -qr ../industrial-farm-buildings.zip IndustrialFarmBuildings)
rm -rf dist/stage
echo "Packaged dist/industrial-farm-buildings.zip"

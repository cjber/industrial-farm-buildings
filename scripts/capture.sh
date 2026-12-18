#!/usr/bin/env bash
# Rebuild docs/screenshots from a real game session on Xvfb.
set -euo pipefail
cd "$(dirname "$0")/.."

if [ -z "${IFB_CAPTURE_XVFB:-}" ]; then
  # Run xvfb-run in its own process group so INT and TERM stop Xvfb and the game too.
  setsid xvfb-run -n $((300 + RANDOM % 600)) -a -s "-screen 0 ${IFB_CAPTURE_SCREEN:-1600x900x24}" env IFB_CAPTURE_XVFB=1 SDL_AUDIODRIVER=dummy ALSOFT_DRIVERS=null "$0" "$@" &
  child=$!
  trap 'kill -TERM -- "-$child" 2>/dev/null || true' INT TERM
  status=0
  wait "$child" || status=$?
  if kill -0 "$child" 2>/dev/null; then wait "$child" || status=$?; fi
  exit "$status"
fi

GAME_PATH="${GAME_PATH:-$HOME/.local/share/Steam/steamapps/common/Stardew Valley}"
if [ -x "$HOME/.dotnet/dotnet" ] && ! command -v dotnet >/dev/null 2>&1; then
  export PATH="$HOME/.dotnet:$PATH"
fi
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$HOME}"
DOTNET="$(command -v dotnet)"

if [ ! -x "$GAME_PATH/StardewModdingAPI" ]; then
  echo "Stardew Valley with SMAPI not found at '$GAME_PATH' (set GAME_PATH)." >&2
  exit 1
fi

CACHE="$PWD/.cache"
MODS="$CACHE/mods"
DATA="$CACHE/sdv-data"
GMCM="$CACHE/gmcm/GenericModConfigMenu"
SHOTS="$CACHE/capture-shots"
LOG="$CACHE/capture.log"
FIFO="$CACHE/capture-stdin"

mkdir -p "$CACHE"

if [ -d "$GAME_PATH/Mods/GenericModConfigMenu" ] && [ -f "$GAME_PATH/Mods/GenericModConfigMenu/GenericModConfigMenu.dll" ]; then
  rm -rf "$GMCM"
  mkdir -p "$GMCM"
  cp -a "$GAME_PATH/Mods/GenericModConfigMenu/." "$GMCM/"
elif [ ! -f "$GMCM/GenericModConfigMenu.dll" ]; then
  GMCM_COMMIT="c1f7c3f8d8ce6e4d79425ab97ac011008883553d"
  GMCM_SRC="$CACHE/gmcm-src"
  rm -rf "$GMCM_SRC" "$GMCM"
  mkdir -p "$GMCM_SRC" "$GMCM"
  git -C "$GMCM_SRC" init -q
  git -C "$GMCM_SRC" remote add origin https://github.com/spacechase0/StardewValleyMods.git
  git -C "$GMCM_SRC" fetch -q --depth 1 origin "$GMCM_COMMIT"
  git -C "$GMCM_SRC" checkout -q FETCH_HEAD
  (cd "$GMCM_SRC/shared" && ln -sfn APIs SpaceShared.Mods/apis && ln -sfn UI SpaceShared.Mods/ui && ln -sfn ContentAssets SpaceShared.SourceGen/contentassets && ln -sfn Content SpaceShared.SourceGen/content)
  "$DOTNET" build "$GMCM_SRC/framework/GenericModConfigMenu/GenericModConfigMenu.csproj" -c Release --nologo -v q -clp:ErrorsOnly \
    -p:GamePath="$GAME_PATH" -p:SolutionDir="$GMCM_SRC/"
  cp "$GMCM_SRC/framework/GenericModConfigMenu/manifest.json" \
    "$GMCM_SRC/framework/GenericModConfigMenu/bin/Release/GenericModConfigMenu.dll" \
    "$GMCM/"
  cp -a "$GMCM_SRC/framework/GenericModConfigMenu/i18n" "$GMCM_SRC/framework/GenericModConfigMenu/assets" "$GMCM/"
fi

"$DOTNET" build IndustrialFarmBuildings -c Release --nologo -v q -p:GamePath="$GAME_PATH"
"$DOTNET" build tests/capture/IndustrialFarmBuildings.Capture -c Release --nologo -v q -p:GamePath="$GAME_PATH"

rm -rf "$MODS" "$DATA" "$SHOTS"
mkdir -p "$MODS/IndustrialFarmBuildings" "$MODS/IndustrialFarmBuildingsCapture" "$MODS/GenericModConfigMenu" \
  "$DATA/StardewValley" "$SHOTS"
out=IndustrialFarmBuildings/bin/Release/net6.0
cp "$out/IndustrialFarmBuildings.dll" IndustrialFarmBuildings/manifest.json "$MODS/IndustrialFarmBuildings/"
cp -a "$out/assets" "$out/i18n" "$MODS/IndustrialFarmBuildings/"
cp tests/capture/IndustrialFarmBuildings.Capture/bin/Release/net6.0/IndustrialFarmBuildingsCapture.dll \
  tests/capture/IndustrialFarmBuildings.Capture/manifest.json "$MODS/IndustrialFarmBuildingsCapture/"
cp -a "$GMCM/." "$MODS/GenericModConfigMenu/"

rm -f "$LOG" "$FIFO"
mkfifo "$FIFO"

export XDG_CONFIG_HOME="$DATA"
export IFB_CAPTURE_OUT="$SHOTS"

setsid "$GAME_PATH/StardewModdingAPI" --mods-path "$MODS" < "$FIFO" > "$LOG" 2>&1 &
pid=$!
exec 3>"$FIFO"
cleanup() {
  exec 3>&- 2>/dev/null || true
  if kill -0 "$pid" 2>/dev/null; then
    kill -TERM -- "-$pid" 2>/dev/null || true
    sleep 1
    kill -KILL -- "-$pid" 2>/dev/null || true
  fi
  rm -f "$FIFO"
}
trap cleanup EXIT INT TERM

win=""
for _ in $(seq 1 60); do
  candidate=$(xdotool search --onlyvisible --name 'Stardew Valley' 2>/dev/null | head -1 || true)
  if [ -n "$candidate" ] \
    && xdotool windowmove "$candidate" 0 0 2>/dev/null \
    && xdotool windowsize "$candidate" 1600 900 2>/dev/null; then
    win="$candidate"
    break
  fi
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep 1
done
if [ -z "$win" ]; then
  echo "capture: game window did not appear" >&2
  tail -40 "$LOG" >&2
  exit 1
fi
xdotool windowfocus "$win" 2>/dev/null || true
sleep 2
xdotool mousemove 1580 890 2>/dev/null || true
sleep 1

for _ in $(seq 1 300); do
  if grep -q "capture complete" "$LOG" 2>/dev/null; then break; fi
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep 1
done

SMAPI_LOG="$DATA/StardewValley/ErrorLogs/SMAPI-latest.txt"
if [ ! -f "$SMAPI_LOG" ]; then
  echo "capture: SMAPI log missing at $SMAPI_LOG" >&2
  exit 1
fi
# The game's own Steam and Galaxy sign-in errors are expected here, so only SMAPI and these mods count.
if grep -E '^\[[0-9:]+ (ERROR|FATAL|ALERT) +(SMAPI|Industrial Farm Buildings( Capture)?)\]' "$SMAPI_LOG"; then
  echo "capture: SMAPI reported an error" >&2
  exit 1
fi
if ! grep -q "capture complete" "$LOG"; then
  echo "capture: game did not finish the capture sequence" >&2
  tail -60 "$LOG" >&2
  exit 1
fi

python3 - "$SHOTS" <<'PY'
import sys
from pathlib import Path
from PIL import Image, ImageStat

shots = Path(sys.argv[1])
names = [
    "factory-dusk",
    "factory-dusk-wide",
    "factory-output",
    "factory-info",
    "farm-buildings",
    "winter",
    "robin-build-menu-factory",
    "storage-tank",
    "warehouse-interior",
    "gmcm-settings",
]
failed = False
for name in names:
    path = shots / f"{name}.png"
    if not path.exists():
        print(f"capture: missing {path.name}", file=sys.stderr)
        failed = True
        continue
    image = Image.open(path).convert("RGB")
    width, height = image.size
    stat = ImageStat.Stat(image)
    mean = sum(stat.mean) / 3
    std = sum(stat.stddev) / 3
    print(f"{name}.png {width}x{height} mean={mean:.1f} std={std:.1f}")
    if width < 1600 or height < 900:
        print(f"capture: {path.name} is too small", file=sys.stderr)
        failed = True
    if mean < 55 or std < 15:
        print(f"capture: {path.name} looks dark or blank", file=sys.stderr)
        failed = True
if failed:
    sys.exit(1)
PY

# Only gallery images ship; the other lead candidate stays in .cache/capture-shots for comparison.
mkdir -p docs/screenshots
python3 - "$SHOTS" <<'PY'
import json, shutil, sys
from pathlib import Path

shots = Path(sys.argv[1])
for entry in json.loads(Path("docs/store.json").read_text())["gallery"]:
    shutil.copy(shots / Path(entry["file"]).name, entry["file"])
PY
echo "Captured docs/screenshots"
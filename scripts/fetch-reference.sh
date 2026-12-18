#!/usr/bin/env bash
# Fetches the original GMod TTT (and the base gamemode it derives from) into reference/gmod/.
# Pinned so every agent and contributor reads the same source. Bump GMOD_COMMIT deliberately.
set -euo pipefail

GMOD_COMMIT="48bccb31365af42b231b329ad0a53e94a6846790"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DEST="$ROOT/reference/gmod"

if [ ! -d "$DEST/.git" ]; then
	git clone --filter=blob:none --no-checkout --sparse https://github.com/Facepunch/garrysmod.git "$DEST"
fi

cd "$DEST"
git sparse-checkout set garrysmod/gamemodes/terrortown garrysmod/gamemodes/base
git fetch --depth 1 origin "$GMOD_COMMIT"
git checkout --quiet --detach "$GMOD_COMMIT"

echo "TTT source: $DEST/garrysmod/gamemodes/terrortown (commit $GMOD_COMMIT)"

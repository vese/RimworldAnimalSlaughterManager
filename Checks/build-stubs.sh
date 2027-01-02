#!/usr/bin/env bash
# Builds the stand-ins of one game version; prints only their build errors.
#   bash Checks/build-stubs.sh <1.6|1.7>
# The 1.7 stand-ins need RIMWORLD_GAME_DIR in .env: asm-stub17 takes Unity's types from the game's UnityStubs.dll.
set -u
v="${1:?usage: build-stubs.sh <1.6|1.7>}"
checks="$(cd "$(dirname "$0")" && pwd)"
. "$checks/env.sh"
solo "$0" "$@" || exit 2
props=()

case "$v" in
  1.6)
    # unity-stub too: preset-check and preset-browser-check take Unity's types from the stand-in on 1.6 (on 1.7 - from
    # the game's own UnityStubs.dll)
    stubs="unity-stub asm-stub ats-stub ag-stub vge-stub"
    ;;
  1.7)
    unity="$(env_value RIMWORLD_GAME_DIR)"
    [ -n "$unity" ] || { echo "RIMWORLD_GAME_DIR is not set in .env: the 1.7 stand-ins need UnityStubs.dll of the game"; exit 2; }
    stubs="unity-stub asm-stub17 ats-stub17 ag-stub17 vge-stub17"
    props=("-p:UnityStubsReal=$(cygpath -m "$unity")/UnityStubs.dll")
    ;;
  *)
    echo "unknown version: $v (1.6 or 1.7)"
    exit 2
    ;;
esac

for stub in $stubs; do
  errors=$(dotnet build "$checks/Stubs/$stub/$stub.csproj" -c Release "${props[@]}" 2>&1 | grep -E ": error " | head -3 | cut -c1-200)
  if [ -n "$errors" ]; then
    echo "$errors"
    exit 1
  fi
done

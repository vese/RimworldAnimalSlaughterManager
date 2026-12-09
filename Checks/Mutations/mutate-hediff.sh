#!/usr/bin/env bash
# Runs every mutation of mutate-hediff.js against the hediff-groups harness: each must turn it red.
#   bash Checks/Mutations/mutate-hediff.sh <worktree> [1.6|1.7] [harness]
# MUTATIONS="M3 M4" runs those mutations only.
# The worktree's sources are backed up and restored; its assemblies are rebuilt from them at the end.
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"; H="${3:-hediff-groups-check}"
T="$(cd "$(dirname "$0")/.." && pwd)"
. "$T/env.sh"
run_harness() { # the harness against the assemblies of version $A: on 1.7 through run-net10.sh
  if [ "$A" = 1.7 ]; then
    bash "$T/run-net10.sh" "$1" "$W/$A/Assemblies" "$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")/UnityStubs.dll"
  else
    dotnet run --project "$T/Harnesses/$1" -c Release -p:AsmDir="$W/$A/Assemblies"
  fi
}
bash "$T/build-stubs.sh" "$A" || { echo "the stand-ins of $A do not build"; exit 2; }
cd "$W" || exit 2
B="$(mktemp -d)"
trap 'rm -rf "$B"' EXIT
caught=0
survived=0

git status --short -- Source > "$B/status-before.txt"
for id in M1 M2 M3 M4 M5 M8 M9 M10 M11 M12 M13 M14 M15 M16 M17 M18 M19 M20; do
  file="$W/$(node "$T/Mutations/mutate-hediff.js" "$W" "$id" --file)"
  [ -n "${MUTATIONS:-}" ] && ! grep -qw "$id" <<< "$MUTATIONS" && continue
  [ ! -f "$file" ] && { echo "$id: no file [$file]"; survived=$((survived + 1)); continue; }
  cp "$file" "$B/backup.cs"
  node "$T/Mutations/mutate-hediff.js" "$W" "$id" > "$B/applied.txt" 2>&1 || { echo "$id: not applied: $(cat "$B/applied.txt")"; cp "$B/backup.cs" "$file"; survived=$((survived + 1)); continue; }
  dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1 || { echo "$id: BUILD FAILED"; grep -E ' error ' "$B/build.log" | head -3; }
  run_harness "$H" > "$B/run.txt" 2>&1
  if grep -qE '^FAIL|Unhandled' "$B/run.txt"; then caught=$((caught + 1)); else survived=$((survived + 1)); fi
  echo "$id: $(grep -E '^[0-9]+ checks' "$B/run.txt") | $(cut -c1-100 "$B/applied.txt") | first: $(grep '^FAIL' "$B/run.txt" | head -1 | cut -c1-150)"
  cp "$B/backup.cs" "$file"
done
dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; echo "restored: build exit $?"
git status --short -- Source > "$B/status-after.txt"
if diff "$B/status-before.txt" "$B/status-after.txt" > /dev/null; then echo "restored: the tree is as before"; else echo "RESTORE MISMATCH"; diff "$B/status-before.txt" "$B/status-after.txt"; fi
echo "mutate-hediff $A: caught $caught, not caught $survived (not applied, not built, or the harness stayed green)"
[ "$survived" -eq 0 ]

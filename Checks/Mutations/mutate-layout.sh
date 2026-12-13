#!/usr/bin/env bash
# Runs the four mutations of mutate-layout.js against the scroll layout harness: each must turn it red.
#   bash Checks/Mutations/mutate-layout.sh <worktree> [1.6|1.7]
# MUTATIONS="M1 M2" runs those mutations only. The stand-ins of the version are built first. The helper's file is backed
# up and restored (on an interrupt too); the worktree's assemblies are rebuilt from the file at the end.
# The last line is `mutate-layout <version>: caught N, not caught M`; exit code 0 only when every mutation is caught.
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"
T="$(cd "$(dirname "$0")/.." && pwd)"
. "$T/env.sh"
F="$W/Source/AnimalSlaughterManager/Ui/ScrollViewLayout.cs"
unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")/UnityStubs.dll"
B="$(mktemp -d)"
restore() { if [ -f "$B/backup.cs" ]; then cp "$B/backup.cs" "$F"; fi; }
trap 'restore; rm -rf "$B"' EXIT
caught=0
survived=0

bash "$T/build-stubs.sh" "$A" || { echo "the stand-ins of $A do not build"; exit 2; }

run_harness() { # the harness against the assemblies of version $A: on 1.7 through run-net10.sh
  if [ "$A" = 1.7 ]; then
    bash "$T/run-net10.sh" scrolllayout-check "$W/$A/Assemblies" "$unity"
  else
    dotnet run --project "$T/Harnesses/scrolllayout-check" -c Release -p:AsmDir="$W/$A/Assemblies"
  fi
}

# The harness without a mutation must be green: a red one "catches" every mutation (baseline.sh).
run_harness > "$B/baseline.txt" 2>&1; code=$?
bash "$T/Tools/baseline.sh" layout "$A" "$code" "$B/baseline.txt" || exit 1

cd "$W" || exit 2
for id in M1 M2 M3 M4; do
  [ -n "${MUTATIONS:-}" ] && ! grep -qw "$id" <<< "$MUTATIONS" && continue
  cp "$F" "$B/backup.cs"
  node "$T/Mutations/mutate-layout.js" "$F" "$id" > "$B/applied.txt" 2>&1 || { echo "$id: NOT APPLIED: $(tail -1 "$B/applied.txt")"; survived=$((survived + 1)); continue; }
  if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
    echo "$id: BUILD FAILED | $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
    survived=$((survived + 1))
  else
    run_harness > "$B/run.txt" 2>&1
    code=$?
    # Caught is a harness that turned red; one that did not run at all (a failed restore, a busy file) proves nothing.
    if grep -qE '^FAIL|Unhandled' "$B/run.txt"; then
      caught=$((caught + 1))
      echo "$id: caught | $(grep -E '^[0-9]+ checks' "$B/run.txt" | tail -1) | $(grep -E '^FAIL|Unhandled' "$B/run.txt" | head -1 | cut -c1-170)"
    elif [ $code -ne 0 ]; then
      survived=$((survived + 1))
      echo "$id: RUN FAILED (exit $code) | $(tail -1 "$B/run.txt" | cut -c1-170)"
    else
      survived=$((survived + 1))
      echo "$id: SURVIVED | $(tail -1 "$B/run.txt")"
    fi
  fi
  cp "$B/backup.cs" "$F"
done
dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; echo "restored: build exit $?"
git status --short -- Source | head -n 3
echo "mutate-layout $A: caught $caught, not caught $survived (not applied, not built, the harness stayed green or did not run)"
[ "$survived" -eq 0 ]

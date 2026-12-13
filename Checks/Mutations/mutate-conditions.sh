#!/usr/bin/env bash
# Runs every mutation of mutate-conditions.js against the special-conditions harness: each must turn it red.
#   bash Checks/Mutations/mutate-conditions.sh <worktree> [1.6|1.7]
# MUTATIONS="M3 M4" runs those mutations only. The stand-ins of the version are built first. The file a mutation breaks
# is backed up and restored (on an interrupt too); the worktree's assemblies are rebuilt from the files at the end.
# The last line is `mutate-conditions <version>: caught N, not caught M`; exit code 0 only when every mutation is caught.
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"; S="$W/Source/AnimalSlaughterManager"
T="$(cd "$(dirname "$0")/.." && pwd)"
. "$T/env.sh"
R="$S/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs"
unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")/UnityStubs.dll"
B="$(mktemp -d)"
file=""
restore_last() { if [ -n "$file" ] && [ -f "$B/backup.cs" ]; then cp "$B/backup.cs" "$file"; fi; }
trap 'restore_last; rm -rf "$B"' EXIT
caught=0
survived=0

bash "$T/build-stubs.sh" "$A" || { echo "the stand-ins of $A do not build"; exit 2; }

run_harness() { # the harness against the assemblies of version $A: on 1.7 through run-net10.sh
  if [ "$A" = 1.7 ]; then
    bash "$T/run-net10.sh" special-conditions-check "$W/$A/Assemblies" "$unity"
  else
    dotnet run --project "$T/Harnesses/special-conditions-check" -c Release -p:AsmDir="$W/$A/Assemblies"
  fi
}

# The harness without a mutation must be green: a red one "catches" every mutation (baseline.sh).
run_harness > "$B/baseline.txt" 2>&1; code=$?
bash "$T/Tools/baseline.sh" conditions "$A" "$code" "$B/baseline.txt" || exit 1

cd "$W" || exit 2
while read -r id file; do
  [ -n "${MUTATIONS:-}" ] && ! grep -qw "$id" <<< "$MUTATIONS" && continue
  cp "$file" "$B/backup.cs"
  node "$T/Mutations/mutate-conditions.js" "$W" "$id" > "$B/applied.txt" 2>&1 || { echo "$id: NOT APPLIED: $(cat "$B/applied.txt")"; survived=$((survived + 1)); continue; }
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
  cp "$B/backup.cs" "$file"
done <<LIST
M1 $S/Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs
M2 $R
M3 $W/Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Legacy/TraitProtectRule.cs
M4 $R
M5 $R
M6 $R
LIST
dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; echo "restored: build exit $?"
echo "mutate-conditions $A: caught $caught, not caught $survived (not applied, not built, the harness stayed green or did not run)"
[ "$survived" -eq 0 ]

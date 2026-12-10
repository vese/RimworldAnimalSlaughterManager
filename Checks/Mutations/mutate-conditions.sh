#!/usr/bin/env bash
# Runs every mutation of mutate-conditions.js against the special-conditions harness: each must turn it red.
#   bash Checks/Mutations/mutate-conditions.sh <worktree> [1.6|1.7]
# MUTATIONS="M3 M4" runs those mutations only.
# The worktree's sources are backed up and restored; its assemblies are rebuilt from them at the end.
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"; S="$W/Source/AnimalSlaughterManager"
R="$S/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs"
P="$S/AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/ConditionReplacements.cs"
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

while read -r id file; do
  [ -n "${MUTATIONS:-}" ] && ! grep -qw "$id" <<< "$MUTATIONS" && continue
  cp "$file" "$B/backup.cs"
  node "$T/Mutations/mutate-conditions.js" "$W" "$id" || { echo "$id: not applied"; survived=$((survived + 1)); cp "$B/backup.cs" "$file"; continue; }
  dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1 || { echo "$id: BUILD FAILED"; grep -E ' error ' "$B/build.log" | head -3; }
  run_harness special-conditions-check > "$B/run.txt" 2>&1
  if grep -qE '^FAIL|Unhandled' "$B/run.txt"; then caught=$((caught + 1)); else survived=$((survived + 1)); fi
  echo "$id: $(grep -E '^[0-9]+ checks' "$B/run.txt") | first: $(grep '^FAIL' "$B/run.txt" | head -1 | cut -c1-140)"
  cp "$B/backup.cs" "$file"
done <<LIST
M1 $S/Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs
M2 $R
M3 $W/Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Legacy/TraitProtectRule.cs
M4 $P
M5 $R
M6 $P
LIST
dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; echo "restored: build exit $?"
echo "mutate-conditions $A: caught $caught, not caught $survived (not applied, not built, or the harness stayed green)"
[ "$survived" -eq 0 ]

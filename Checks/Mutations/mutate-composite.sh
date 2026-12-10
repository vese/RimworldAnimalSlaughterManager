#!/usr/bin/env bash
# Runs every mutation of mutate-composite.js against the composite-conditions harness: each must turn it red.
#   bash Checks/Mutations/mutate-composite.sh <worktree> [1.6|1.7] [harness] [extra dotnet run arguments...]
# MUTATIONS="M7 M21" runs those mutations only.
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"; H="${3:-composite-conditions-check}"
if [ $# -lt 3 ]; then shift $#; else shift 3; fi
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
S="$W/Source/AnimalSlaughterManager"
K="$S/Settings/KindSettings/KindPrioritySettings"
P="$S/AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings"
FILES=("$K/Rules/Composite/CompositePriorityRule.cs" "$K/Rules/Composite/Presets/V2CompositeRuleConverter.cs" "$P/Dialog_CompositeCondition.cs" "$P/ConditionSpecialRulesSource.cs" "$K/KindPrioritySettingsRegistration.cs")

B=$(mktemp -d)
for f in "${FILES[@]}"; do cp "$f" "$B/$(basename "$f")"; done
restore() { for f in "${FILES[@]}"; do cp "$B/$(basename "$f")" "$f"; done; }

survived=0
caught=0
for id in ${MUTATIONS:-$(node "$T/Mutations/mutate-composite.js" "$W" --list)}; do
  restore
  node "$T/Mutations/mutate-composite.js" "$W" "$id" > /dev/null || { echo "$id: NOT APPLIED"; survived=$((survived + 1)); continue; }
  if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
    echo "$id: BUILD FAILED | $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
    survived=$((survived + 1))
  else
    run_harness "$H" "$@" > "$B/run.txt" 2>&1
    code=$?
    if grep -qE '^FAIL|Unhandled' "$B/run.txt" || [ $code -ne 0 ]; then
      caught=$((caught + 1))
      echo "$id: caught | $(grep -E '^[0-9]+ checks' "$B/run.txt" | tail -1) | $(grep -E '^FAIL|Unhandled' "$B/run.txt" | head -1 | cut -c1-170)"
    else
      survived=$((survived + 1))
      echo "$id: SURVIVED | $(tail -1 "$B/run.txt")"
    fi
  fi
done

restore
dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1
echo "restored: build exit $?"
rm -rf "$B"
echo "mutate-composite $A: caught $caught, not caught $survived (not applied, not built, or the harness stayed green)"
[ "$survived" -eq 0 ]

#!/usr/bin/env bash
# Runs every mutation of mutate-sexless.js against the sexless-animals harness: each must turn it red.
#   bash Checks/Mutations/mutate-sexless.sh <worktree> [1.6|1.7] [harness] [extra dotnet run arguments...]
# MUTATIONS="M3 M4" runs those mutations only. The worktree's files are backed up and restored.
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"; H="${3:-sexless-animals-check}"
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
C="$W/Source/AnimalSlaughterManager"
FILES=(
  "$C/Slaughter/SlaughterListBuilder.cs" "$C/Slaughter/CullBucket.cs" "$C/Settings/Shared/KindSex.cs"
  "$C/AnimalsTab/SlaughterManager/Elements/SlaughterTable.cs"
  "$C/Settings/KindSettings/KindPrioritySettings/KindPrioritySettings.cs"
  "$C/Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/PregnancyPriorityRule.cs"
  "$C/Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/PregnancyRuleOptionsSource.cs"
  "$C/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs"
  "$C/AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/ConditionSpecialRulesSource.cs"
)

B=$(mktemp -d)
for f in "${FILES[@]}"; do cp "$f" "$B/$(basename "$f")"; done
restore() { for f in "${FILES[@]}"; do cp "$B/$(basename "$f")" "$f"; done; }

survived=0
caught=0
for id in ${MUTATIONS:-$(node "$T/Mutations/mutate-sexless.js" "$W" --list)}; do
  restore
  node "$T/Mutations/mutate-sexless.js" "$W" "$id" > /dev/null || { echo "$id: NOT APPLIED"; survived=$((survived + 1)); continue; }
  if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
    echo "$id: BUILD FAILED | $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
    survived=$((survived + 1))
  else
    run_harness "$H" "$@" > "$B/run.txt" 2>&1
    code=$?
    if grep -qE '^FAIL|Unhandled' "$B/run.txt" || [ $code -ne 0 ]; then
      caught=$((caught + 1))
      echo "$id: caught | $(grep -E 'checks, |mismatch' "$B/run.txt" | tail -1) | $(grep -E '^FAIL|Unhandled' "$B/run.txt" | head -1 | cut -c1-150)"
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
echo "mutate-sexless $A: caught $caught, not caught $survived (not applied, not built, or the harness stayed green)"
[ "$survived" -eq 0 ]

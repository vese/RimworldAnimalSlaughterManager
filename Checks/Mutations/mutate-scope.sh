#!/usr/bin/env bash
# Runs every mutation of mutate-scope.js (the scope a condition takes, and the condition as a rule of the special lists' own) against the condition-scope harness: each must turn it red.
#   bash Checks/Mutations/mutate-scope.sh <worktree> [1.6|1.7]
# MUTATIONS="M3 M4" runs those mutations only. The stand-ins of the version are built first. The file a mutation breaks
# is backed up and restored (on an interrupt too); the worktree's assemblies are rebuilt from the files at the end.
# The last line is `mutate-scope <version>: caught N, not caught M`; exit code 0 only when every mutation is caught.
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"
T="$(cd "$(dirname "$0")/.." && pwd)"
. "$T/env.sh"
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
    bash "$T/run-net10.sh" condition-scope-check "$W/$A/Assemblies" "$unity"
  else
    dotnet run --project "$T/Harnesses/condition-scope-check" -c Release -p:AsmDir="$W/$A/Assemblies"
  fi
}

# The harness without a mutation must be green: a red one "catches" every mutation (baseline.sh).
run_harness > "$B/baseline.txt" 2>&1; code=$?
bash "$T/Tools/baseline.sh" scope "$A" "$code" "$B/baseline.txt" || exit 1

cd "$W" || exit 2
while read -r id file; do
  [ -n "${MUTATIONS:-}" ] && ! grep -qw "$id" <<< "$MUTATIONS" && continue
  cp "$file" "$B/backup.cs"
  file="$file"
  node "$T/Mutations/mutate-scope.js" "$W" "$id" > "$B/applied.txt" 2>&1 || { echo "$id: NOT APPLIED: $(tail -1 "$B/applied.txt")"; survived=$((survived + 1)); continue; }
  if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
    echo "$id: BUILD FAILED | $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
    survived=$((survived + 1))
  else
    # Caught is a harness that turned red; one that did not run at all (a failed restore, a busy file) proves nothing.
    run_harness > "$B/run.txt" 2>&1
    code=$?
    if grep -qE '^FAIL|Unhandled' "$B/run.txt"; then
      caught=$((caught + 1))
      echo "$id: caught | $(grep -E '^[0-9]+ checks' "$B/run.txt" | tail -1) | $(grep -E '^FAIL|Unhandled' "$B/run.txt" | head -1 | cut -c1-170)"
    elif [ $code -ne 0 ]; then
      survived=$((survived + 1))
      echo "$id: RUN FAILED (exit $code) | $(tail -1 "$B/run.txt" | cut -c1-170)"
    else
      survived=$((survived + 1))
      echo "$id: SURVIVED | $(tail -1 "$B/run.txt" | cut -c1-170)"
    fi
  fi
  cp "$B/backup.cs" "$file"
done <<LIST
M1 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Pregnancy/PregnancyCondition.cs
M2 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Pregnancy/PregnancyCondition.cs
M3 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs
M4 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs
M5 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs
M6 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs
M7 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs
M8 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs
M9 $W/Source/AnimalSlaughterManager/Settings/KindSettings/KindSettings.cs
M10 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs
M11 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs
M12 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/SpecialListCondition.cs
M13 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs
M14 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Bond/BondCondition.cs
M15 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Disease/DiseaseCondition.cs
M16 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Training/TrainingGeneralCondition.cs
M17 $W/Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Settings/KindSettings/SpecialSettings/Conditions/Trait/TraitGeneralCondition.cs
M18 $W/Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Settings/KindSettings/SpecialSettings/Conditions/Trait/TraitGeneralCondition.cs
M19 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/SpecialSettingsRegistration.cs
M20 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Pregnancy/PregnancyCondition.cs
M21 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs
M22 $W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs
LIST
dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; echo "restored: build exit $?"
git status --short -- Source | head -n 3
echo "mutate-scope $A: caught $caught, not caught $survived (not applied, not built, the harness stayed green or did not run)"
[ "$survived" -eq 0 ]

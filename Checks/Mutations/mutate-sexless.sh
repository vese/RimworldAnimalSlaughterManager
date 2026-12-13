#!/usr/bin/env bash
# Runs every mutation of mutate-sexless.js against the sexless-animals harness: each must turn it red — of what the
# mod reads of the kinds without a sex and of the two buckets such a kind has of its own.
#   bash Checks/Mutations/mutate-sexless.sh <worktree> [1.6|1.7] [harness] [extra dotnet run arguments...]
# MUTATIONS="M3 M4" runs those mutations only. The stand-ins of the version are built first. The worktree's files are
# backed up and restored (on an interrupt too); its assemblies are rebuilt from the files at the end.
# The last line is `mutate-sexless <version>: caught N, not caught M`; exit code 0 only when every mutation is caught.
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"; H="${3:-sexless-animals-check}"
T="$(cd "$(dirname "$0")/.." && pwd)"
. "$T/env.sh"
if [ $# -lt 3 ]; then shift $#; else shift 3; fi
unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")/UnityStubs.dll"
C="$W/Source/AnimalSlaughterManager"
FILES=(
  "$C/Slaughter/SlaughterListBuilder.cs" "$C/Slaughter/CullBucket.cs" "$C/System/KindSexHelper.cs"
  "$C/Slaughter/Patches/Patch_AutoSlaughter.cs"
  "$C/AnimalsTab/SlaughterManager/Elements/SlaughterTable.cs"
  "$C/Settings/KindSettings/KindPrioritySettings/KindPrioritySettings.cs"
  "$C/Settings/KindSettings/KindPrioritySettings/RuleBuckets.cs"
  "$C/Settings/KindSettings/KindPrioritySettings/PriorityRuleSet.cs"
  "$C/Settings/KindSettings/KindPrioritySettings/Presets/PrioritySettingsPreset.cs"
  "$C/Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/PregnancyPriorityRule.cs"
  "$C/Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/PregnancyRuleOptionsSource.cs"
  "$C/Settings/KindSettings/KindPreferenceSettings/KindPreferenceSettings.cs"
  "$C/Settings/Shared/PreferenceSettings/BasePreferenceSettings.cs"
  "$C/Settings/Shared/PreferenceSettings/Presets/PreferenceSettingsPreset.cs"
  "$C/Settings/GlobalSettings/GlobalPreferenceSettings.cs"
  "$C/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs"
  "$C/Settings/KindSettings/SpecialSettings/Conditions/SpecialListCondition.cs"
  "$C/Settings/KindSettings/KindPrioritySettings/Rules/BasePriorityRule.cs"
  "$C/AnimalsTab/SlaughterManager/Elements/SlaughterTableRow.cs"
  "$C/AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/ConditionSpecialRulesSource.cs"
  "$C/Presets/Windows/KindPriorities/Dialog_KindPrioritiesListPresetBrowser.cs"
  "$C/Settings/KindSettings/SpecialSettings/Conditions/Pregnancy/PregnancyCondition.cs"
  "$C/Settings/KindSettings/SpecialSettings/Conditions/Pregnancy/PregnancyConditionOptionsSource.cs"
  "$C/Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs"
  "$C/Settings/KindSettings/KindSettings.cs"
  "$C/Settings/SlaughterSettings.cs"
  "$C/Presets/Models/V2/V2KindPreset.cs"
  "$C/Presets/Converters/V2/V2KindPresetConverter.cs"
  "$C/Presets/Windows/KindPriorities/Helpers/PriorityPresetBuckets.cs"
  "$C/Settings/KindSettings/Presets/KindPreset.cs"
  "$C/Presets/Converters/V1/V1KindPresetConverter.cs"
  "$C/Presets/Converters/V1/V1KindSlicesHelper.cs"
  "$C/Presets/Converters/V1/V1AllKindsPresetConverter.cs"
  "$C/Presets/PresetRepository.cs"
)
caught=0
survived=0

for f in "${FILES[@]}"; do
  [ -f "$f" ] || { echo "no file $f: the tree does not hold the code these mutations break"; exit 2; }
done
B="$(mktemp -d)"
for f in "${FILES[@]}"; do cp "$f" "$B/$(basename "$f")"; done
restore() { for f in "${FILES[@]}"; do cp "$B/$(basename "$f")" "$f"; done; }
trap 'restore; rm -rf "$B"' EXIT

bash "$T/build-stubs.sh" "$A" || { echo "the stand-ins of $A do not build"; exit 2; }

run_harness() { # the harness against the assemblies of version $A: on 1.7 through run-net10.sh
  if [ "$A" = 1.7 ]; then
    bash "$T/run-net10.sh" "$1" "$W/$A/Assemblies" "$unity" "$@"
  else
    dotnet run --project "$T/Harnesses/$1" -c Release -p:AsmDir="$W/$A/Assemblies" "$@"
  fi
}

# The harness without a mutation must be green: a red one "catches" every mutation (baseline.sh).
run_harness "$H" > "$B/baseline.txt" 2>&1; code=$?
bash "$T/Tools/baseline.sh" sexless "$A" "$code" "$B/baseline.txt" || exit 1

cd "$W" || exit 2
for id in ${MUTATIONS:-$(node "$T/Mutations/mutate-sexless.js" "$W" --list)}; do
  restore
  node "$T/Mutations/mutate-sexless.js" "$W" "$id" > /dev/null || { echo "$id: NOT APPLIED"; survived=$((survived + 1)); continue; }
  if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
    echo "$id: BUILD FAILED | $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
    survived=$((survived + 1))
  else
    run_harness "$H" "$@" > "$B/run.txt" 2>&1
    code=$?
    # Caught is a harness that turned red; one that did not run at all (a failed restore, a busy file) proves nothing.
    if grep -qE '^FAIL|Unhandled' "$B/run.txt"; then
      caught=$((caught + 1))
      echo "$id: caught | $(grep -E 'checks, |mismatch' "$B/run.txt" | tail -1) | $(grep -E '^FAIL|Unhandled' "$B/run.txt" | head -1 | cut -c1-150)"
    elif [ $code -ne 0 ]; then
      survived=$((survived + 1))
      echo "$id: RUN FAILED (exit $code) | $(tail -1 "$B/run.txt" | cut -c1-170)"
    else
      survived=$((survived + 1))
      echo "$id: SURVIVED | $(tail -1 "$B/run.txt")"
    fi
  fi
done

restore
dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; echo "restored: build exit $?"
echo "mutate-sexless $A: caught $caught, not caught $survived (not applied, not built, the harness stayed green or did not run)"
[ "$survived" -eq 0 ]

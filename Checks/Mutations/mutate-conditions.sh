#!/usr/bin/env bash
# Runs every mutation of mutate-conditions.js against the special-conditions harness: each must turn it red.
#   bash Checks/Mutations/mutate-conditions.sh <worktree> [1.6|1.7]
# MUTATIONS="M3 M4" runs those mutations only. The stand-ins of the version are built first. The file a mutation breaks
# is backed up and restored (on an interrupt too); the worktree's assemblies are rebuilt from the files at the end.
# The last line is `mutate-conditions <version>: caught N, not caught M`; exit code 0 only when every mutation is caught, the tree is as it was before the run and its assemblies are rebuilt from its files. A stop is a non-zero code too: 2 - the table or
# MUTATIONS names no mutation (known before any build); 3 - the tree is not as it was (a failed restore); 4 - the tree is restored, but its
# assemblies are not rebuilt (the last build failed).
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"
T="$(cd "$(dirname "$0")/.." && pwd)"
. "$T/env.sh"
solo "$0" "$@" || exit 2; S="$W/Source/AnimalSlaughterManager"
R="$S/Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs"
unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")/UnityStubs.dll"
B="$(mktemp -d)"
file=""
restore_last() { if [ -n "$file" ] && [ -f "$B/backup.cs" ]; then cp "$B/backup.cs" "$file"; fi; }
trap 'restore_last; rm -rf "$B"' EXIT
caught=0
survived=0

# The content of every file of Source and Languages of the worktree (without bin and obj): taken before the first mutation and
# compared after the restore. A copy that did not return leaves a mutant in the tree and in its assemblies.
tree_hashes() { (cd "$W" && find Source Languages -type f -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort | xargs -d '\n' sha256sum); }
# An empty list is not a passed table: it did not run (a broken script, a tree without the file, MUTATIONS naming none of its
# mutations) - until 18.12.2026 the run wrote «caught 0, not caught 0» and exited 0, as if every mutation were caught. Known before
# any build; the list of this runner is read from its own heredoc below.
ids="$(awk '/^done <<LIST$/{f=1; next} /^LIST$/{f=0} f{print $1}' "${BASH_SOURCE[0]}")" || { echo "mutate-conditions: STOP $A the table does not list its mutations"; exit 2; }
[ -n "$ids" ] || { echo "mutate-conditions: STOP $A the table lists no mutations"; exit 2; }
if [ -n "${MUTATIONS:-}" ]; then
  picked=""
  for id in $ids; do grep -qw "$id" <<< "$MUTATIONS" && picked="$picked $id"; done
  [ -n "$picked" ] || { echo "mutate-conditions: STOP $A MUTATIONS names no mutation of the table: $MUTATIONS"; exit 2; }
fi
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
tree_hashes > "$B/before.sha"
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
M7 $S/Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs
M8 $S/Settings/KindSettings/KindSettings.cs
M9 $S/Slaughter/SlaughterListBuilder.cs
M10 $S/Slaughter/SlaughterListBuilder.cs
M11 $S/Slaughter/SlaughterListBuilder.cs
M12 $S/Slaughter/SlaughterListBuilder.cs
M13 $S/Settings/KindSettings/SpecialSettings/Conditions/Pregnancy/PregnancyConditionOptionsSource.cs
M14 $S/Presets/PresetRepository.cs
M15 $S/Presets/PresetRepository.cs
M16 $S/AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/SpecialSettingsTab.cs
M17 $S/AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/SpecialRulesListSection.cs
M18 $S/Settings/KindSettings/SpecialSettings/Conditions/Pregnancy/PregnancyConditionOptionsSource.cs
M19 $S/Settings/KindSettings/SpecialSettings/Conditions/Pregnancy/PregnancyConditionOptionsSource.cs
M20 $S/AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/SpecialRulesListSection.cs
M21 $S/Slaughter/SlaughterListBuilder.cs
M22 $S/Slaughter/SlaughterListBuilder.cs
M23 $S/Settings/KindSettings/SpecialSettings/Conditions/Unconditional/UnconditionalCondition.cs
M24 $S/Settings/KindSettings/SpecialSettings/Conditions/SpecialListCondition.cs
M25 $S/Settings/KindSettings/SpecialSettings/Conditions/Unconditional/UnconditionalConditionOptionsSource.cs
M26 $S/AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/ConditionSpecialRulesSource.cs
M27 $S/AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/ConditionSpecialRulesSource.cs
M28 $S/Settings/KindSettings/SpecialSettings/SpecialSettingsRegistration.cs
M29 $S/Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs
M30 $S/Settings/KindSettings/KindSettings.cs
M31 $S/Settings/KindSettings/SpecialSettings/Conditions/Unconditional/UnconditionalCondition.cs
M32 $S/Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs
M33 $S/Settings/KindSettings/SpecialSettings/Conditions/Unconditional/UnconditionalCondition.cs
M34 $S/Settings/KindSettings/SpecialSettings/SpecialSettingsRegistration.cs
M35 $S/Settings/KindSettings/SpecialSettings/Conditions/DragonGenome/DragonGenomeCondition.cs
M36 $S/System/DragonGenomeHelper.cs
M37 $S/System/DragonGenomeHelper.cs
LIST
# Every file must be as it was before the run: the restore is checked by content, not by the status lines of git.
tree_hashes > "$B/after.sha"
if diff -q "$B/before.sha" "$B/after.sha" > /dev/null; then
  echo "restored: the tree is as before"
else
  echo "RESTORE MISMATCH: the tree is not as it was before the run"
  diff "$B/before.sha" "$B/after.sha" | grep '^[<>]' | cut -c1-200 | head -20
  echo "mutate-conditions $A: caught $caught, not caught $survived (STOP: the tree is not as it was before the run)"
  exit 3
fi
if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
  echo "restore: STOP - the tree is as it was, but its assemblies are not rebuilt from its files: $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
  echo "mutate-conditions $A: caught $caught, not caught $survived (STOP: the assemblies of the tree are not rebuilt from its files)"
  exit 4
fi
echo "restored: build exit 0"
echo "mutate-conditions $A: caught $caught, not caught $survived (not applied, not built, the harness stayed green or did not run)"
[ "$survived" -eq 0 ]

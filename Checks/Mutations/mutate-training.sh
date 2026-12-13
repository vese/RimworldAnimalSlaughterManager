#!/usr/bin/env bash
# Runs every mutation of mutate-training.js against the training-applicability harness: each must turn it red.
#   bash Checks/Mutations/mutate-training.sh <worktree> [1.6|1.7] [harness] [extra dotnet run arguments...]
# MUTATIONS="M3 M4" runs those mutations only. The stand-ins of the version are built first. The worktree's files are
# backed up and restored (on an interrupt too); its assemblies are rebuilt from the files at the end.
# The last line is `mutate-training <version>: caught N, not caught M`; exit code 0 only when every mutation is caught.
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"; H="${3:-training-applicability-check}"
T="$(cd "$(dirname "$0")/.." && pwd)"
. "$T/env.sh"
if [ $# -lt 3 ]; then shift $#; else shift 3; fi
unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")/UnityStubs.dll"
Y="$W/Source/AnimalSlaughterManager/System"
S="$W/Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/Training"
C="$W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Training"
FILES=("$Y/TrainingApplicabilityHelper.cs" "$S/TrainingPriorityRule.cs" "$S/TrainingGeneralPriorityRule.cs" "$S/TrainingRuleOptionsSource.cs"
  "$C/TrainingCondition.cs" "$C/TrainingGeneralCondition.cs" "$C/TrainingConditionOptionsSource.cs"
  "$W/Languages/Russian/Keyed/ASM.xml" "$W/Languages/English/Keyed/ASM.xml")
caught=0
survived=0

for f in "${FILES[@]}"; do
  [ -f "$f" ] || { echo "no file $f: the tree does not hold the code these mutations break"; exit 2; }
done
B="$(mktemp -d)"
# The copies are numbered, not named: two files of the list share a name (the language files of the two languages).
for i in "${!FILES[@]}"; do cp "${FILES[$i]}" "$B/$i.src"; done
restore() { for i in "${!FILES[@]}"; do cp "$B/$i.src" "${FILES[$i]}"; done; }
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
bash "$T/Tools/baseline.sh" training "$A" "$code" "$B/baseline.txt" || exit 1

cd "$W" || exit 2
for id in ${MUTATIONS:-$(node "$T/Mutations/mutate-training.js" "$W" --list)}; do
  restore
  node "$T/Mutations/mutate-training.js" "$W" "$id" > /dev/null || { echo "$id: NOT APPLIED"; survived=$((survived + 1)); continue; }
  if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
    echo "$id: BUILD FAILED | $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
    survived=$((survived + 1))
  else
    run_harness "$H" "$@" > "$B/run.txt" 2>&1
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
done

restore
# Every file must be as it was before the run, one by one: a copy lost to a namesake must not pass for a restore.
same=0
for i in "${!FILES[@]}"; do cmp -s "$B/$i.src" "${FILES[$i]}" && same=$((same + 1)); done
echo "restored: $same of ${#FILES[@]} files as they were"
[ "$same" -eq "${#FILES[@]}" ] || { echo "restore: STOP — the tree is not as it was before the run"; exit 3; }
dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; echo "restored: build exit $?"
echo "mutate-training $A: caught $caught, not caught $survived (not applied, not built, the harness stayed green or did not run)"
[ "$survived" -eq 0 ]

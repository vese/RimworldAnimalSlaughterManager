#!/usr/bin/env bash
# Runs every mutation of mutate-age-threshold.js (the age threshold — the rule of the priority lists and the condition of the special lists, ASM-0145) against
# the harness each mutation is caught by: hediff-groups-check (the default), sexless-animals-check, special-conditions-check, preset-check;
# the group's mutations run against closed-sets-check too. Each must turn it red.
# MUTATIONS="G1 G2" runs those mutations only. The stand-ins of the version are built first. The worktree's files are
# backed up and restored (on an interrupt too); its assemblies are rebuilt from the files at the end.
# The last line is `mutate-age-threshold <version>: caught N, not caught M`; exit code 0 only when every mutation is caught, the tree is as it was before the run and its assemblies are rebuilt from its files. A stop is a non-zero code too: 2 - the table or
# MUTATIONS names no mutation (known before any build); 3 - the tree is not as it was (a failed restore); 4 - the tree is restored, but its
# assemblies are not rebuilt (the last build failed).
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"
T="$(cd "$(dirname "$0")/.." && pwd)"
. "$T/env.sh"
solo "$0" "$@" || exit 2; H="${3:-hediff-groups-check}"
# The mutation of the rule's matching is caught by sexless-animals-check (rank-log-check of the kit crashes on this build before its section),
# of the rule's threshold of a file — by preset-check, of the condition — by special-conditions-check, the rest by hediff-groups-check;
# the group's ones by closed-sets-check too, the file conversion by preset-check, the field's reception by the rule's and the condition's
# own harnesses, the post-load pass by the harness of the save round; a harness named by the caller takes the whole table.
harness_of() {
  if [ "$named" -eq 0 ]; then
    case "$1" in
      M1) echo sexless-animals-check; return ;;
      M3) echo preset-check; return ;;
      M6|M7|M8|M18|M20) echo special-conditions-check; return ;;
      M13|M14|M15|M16) echo preset-check; return ;;
      M17|M21) echo sexless-animals-check; return ;;
      M10|M11|M12|M19) echo "hediff-groups-check closed-sets-check"; return ;;
    esac
  fi
  echo "$H"
}
named=$(( $# >= 3 ? 1 : 0 ))
if [ $# -lt 3 ]; then shift $#; else shift 3; fi
unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")/UnityStubs.dll"
C="$W/Source/AnimalSlaughterManager"
FILES=("$W/Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/AgeThreshold/AgeThresholdPriorityRule.cs" "$W/Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/AgeThreshold/AgeThresholdRuleOptionsSource.cs" "$W/Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/AgeThreshold/Validation/AgeThresholdRuleGroup.cs" "$W/Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/AgeThreshold/Presets/V2AgeThresholdRuleConverter.cs" "$W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/AgeThreshold/AgeThresholdCondition.cs" "$W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/AgeThreshold/AgeThresholdConditionOptionsSource.cs" "$W/Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/AgeThreshold/Presets/V2AgeThresholdConditionConverter.cs")
caught=0
survived=0

for f in "${FILES[@]}"; do
  [ -f "$f" ] || { echo "no file $f: the tree does not hold the code these mutations break"; exit 2; }
done
B="$(mktemp -d)"
for i in "${!FILES[@]}"; do cp "${FILES[$i]}" "$B/$i.src"; done
restore() { for i in "${!FILES[@]}"; do cp "$B/$i.src" "${FILES[$i]}"; done; }
trap 'restore; rm -rf "$B"' EXIT

# The content of every file of Source and Languages of the worktree (without bin and obj): taken before the first mutation and
# compared after the restore. A copy that did not return leaves a mutant in the tree and in its assemblies.
tree_hashes() { (cd "$W" && find Source Languages -type f -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort | xargs -d '\n' sha256sum); }
# An empty list is not a passed table: it did not run (a broken script, a tree without the file, MUTATIONS naming none of its
# mutations) - until 18.12.2026 the run wrote «caught 0, not caught 0» and exited 0, as if every mutation were caught. Known before
# any build.
ids="$(node "$T/Mutations/mutate-age-threshold.js" "$W" --list)" || { echo "mutate-age-threshold: STOP $A the table does not list its mutations"; exit 2; }
[ -n "$ids" ] || { echo "mutate-age-threshold: STOP $A the table lists no mutations"; exit 2; }
if [ -n "${MUTATIONS:-}" ]; then
  picked=""
  for id in $ids; do grep -qw "$id" <<< "$MUTATIONS" && picked="$picked $id"; done
  [ -n "$picked" ] || { echo "mutate-age-threshold: STOP $A MUTATIONS names no mutation of the table: $MUTATIONS"; exit 2; }
fi
bash "$T/build-stubs.sh" "$A" || { echo "the stand-ins of $A do not build"; exit 2; }

run_harness() { # the harness against the assemblies of version $A: on 1.7 through run-net10.sh. The arguments after
  local h="$1" # its name go to the harness — the harness reads its first one, so the name itself must not reach it.
  shift
  if [ "$A" = 1.7 ]; then
    bash "$T/run-net10.sh" "$h" "$W/$A/Assemblies" "$unity" "$@"
  else
    dotnet run --project "$T/Harnesses/$h" -c Release -p:AsmDir="$W/$A/Assemblies" "$@"
  fi
}

# The harness without a mutation must be green: a red one "catches" every mutation (baseline.sh).
used=""
for id in ${MUTATIONS:-$ids}; do for h in $(harness_of "$id"); do case " $used " in *" $h "*) ;; *) used="$used $h" ;; esac; done; done
for h in $used; do
  run_harness "$h" > "$B/baseline.txt" 2>&1; code=$?
  bash "$T/Tools/baseline.sh" age-threshold "$A" "$code" "$B/baseline.txt" || exit 1
done

cd "$W" || exit 2
tree_hashes > "$B/before.sha"
for id in ${MUTATIONS:-$ids}; do
  restore
  node "$T/Mutations/mutate-age-threshold.js" "$W" "$id" > /dev/null || { echo "$id: NOT APPLIED"; survived=$((survived + 1)); continue; }
  if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
    echo "$id: BUILD FAILED | $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
    survived=$((survived + 1))
  else
    : > "$B/run.txt"
    red=0
    code=0
    for h in $(harness_of "$id"); do
      run_harness "$h" "$@" >> "$B/run.txt" 2>&1 || code=$?
      grep -qE '^FAIL|Unhandled' "$B/run.txt" && red=1
    done
    # Caught is a harness that turned red; one that did not run at all (a failed restore, a busy file) proves nothing.
    if [ "$red" -eq 1 ]; then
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
# Every file must be as it was before the run: the restore is checked by content, not by the status lines of git.
tree_hashes > "$B/after.sha"
if diff -q "$B/before.sha" "$B/after.sha" > /dev/null; then
  echo "restored: the tree is as before"
else
  echo "RESTORE MISMATCH: the tree is not as it was before the run"
  diff "$B/before.sha" "$B/after.sha" | grep '^[<>]' | cut -c1-200 | head -20
  echo "mutate-age-threshold $A: caught $caught, not caught $survived (STOP: the tree is not as it was before the run)"
  exit 3
fi
if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
  echo "restore: STOP - the tree is as it was, but its assemblies are not rebuilt from its files: $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
  echo "mutate-age-threshold $A: caught $caught, not caught $survived (STOP: the assemblies of the tree are not rebuilt from its files)"
  exit 4
fi
echo "restored: build exit 0"
echo "mutate-age-threshold $A: caught $caught, not caught $survived (not applied, not built, the harness stayed green or did not run)"
[ "$survived" -eq 0 ]

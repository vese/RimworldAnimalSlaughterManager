#!/usr/bin/env bash
# Runs every mutation of mutate-menulabels.js against the hediff-groups harness: each must turn it red — of the names of
# the general options of the add menus of the lists of priorities and of the special lists (the spec rules «Названия
# пунктов общих правил» of kind-settings.md and «Названия пунктов общих условий» of special-rules.md): a general option
# is named by the common name of what the rule or the condition checks, never by a variant and never by both.
#   bash Checks/Mutations/mutate-menulabels.sh <worktree> [1.6|1.7] [harness] [extra dotnet run arguments...]
# MUTATIONS="M3 M4" runs those mutations only. The stand-ins of the version are built first. The worktree's files are
# backed up and restored (on an interrupt too); the assemblies are rebuilt from the files at the end.
# The last line is `mutate-menulabels <version>: caught N, not caught M`; exit code 0 only when every mutation is caught, the tree is as it was before the run and its assemblies are rebuilt from its files. A stop is a non-zero code too: 2 - a wrong
# argument (no worktree, a folder that is not a tree of the mod, a version other than 1.6 or 1.7, no such harness folder — all known
# before the machine lock and any build), the table or MUTATIONS names no mutation, a file of the list or a stand-in is missing
# (known before the first mutation); 3 - the tree is not as it was before the run (a failed restore): the backup folder is kept
# and its path is printed — the files are put back from it by hand; 4 - the tree is restored, but its assemblies are not rebuilt
# (the last build failed). The backup folder is removed only after a restore confirmed file by file.
# A table that named no mutations is a stop (`mutate-menulabels: STOP <version> …`, exit code 2), not a passed set.
set -u
T="$(cd "$(dirname "$0")/.." && pwd)"
usage() { echo "usage: bash Checks/Mutations/mutate-menulabels.sh <worktree> [1.6|1.7] [harness] [extra dotnet run arguments...]"; }
# The arguments are checked before the machine lock and any build: a wrong one is the usage, the reason and exit code 2.
[ $# -ge 1 ] && [ -n "$1" ] || { usage; echo "mutate-menulabels: STOP the worktree is not given"; exit 2; }
[ -d "$1" ] && [ -f "$1/AnimalSlaughterManager.sln" ] || { usage; echo "mutate-menulabels: STOP $1 is not a folder of the mod's tree: there is no AnimalSlaughterManager.sln in it"; exit 2; }
A="${2:-1.6}"
case "$A" in
  1.6|1.7) ;;
  *) usage; echo "mutate-menulabels: STOP the version is \"$A\", expected 1.6 or 1.7"; exit 2 ;;
esac
if [ $# -ge 3 ]; then
  [ -d "$T/Harnesses/$3" ] || { usage; echo "mutate-menulabels: STOP there is no harness folder \"$3\" in Harnesses/"; exit 2; }
fi
W="$(cygpath -m "$(cd "$1" && pwd)")"
. "$T/env.sh"
solo "$0" "$@" || exit 2; H="${3:-hediff-groups-check}"
if [ $# -lt 3 ]; then shift $#; else shift 3; fi
unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")/UnityStubs.dll"
C="$W/Source/AnimalSlaughterManager"
R="$C/Settings/KindSettings/KindPrioritySettings/Rules"
D="$C/Settings/KindSettings/SpecialSettings/Conditions"
I="$W/Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Settings/KindSettings"
FILES=(
  "$R/Bond/BondRuleOptionsSource.cs"
  "$R/Hediff/HediffRuleOptionsSource.cs"
  "$R/Pregnancy/PregnancyRuleOptionsSource.cs"
  "$R/Training/TrainingRuleOptionsSource.cs"
  "$R/AgeThreshold/AgeThresholdRuleOptionsSource.cs"
  "$D/Bond/BondConditionOptionsSource.cs"
  "$D/Hediff/HediffConditionOptionsSource.cs"
  "$D/Pregnancy/PregnancyConditionOptionsSource.cs"
  "$D/Training/TrainingConditionOptionsSource.cs"
  "$D/AgeThreshold/AgeThresholdConditionOptionsSource.cs"
  "$I/KindPrioritySettings/Rules/Trait/TraitRuleOptionsSource.cs"
  "$I/SpecialSettings/Conditions/Trait/TraitConditionOptionsSource.cs"
)
caught=0
survived=0

for f in "${FILES[@]}"; do
  [ -f "$f" ] || { echo "no file $f: the tree does not hold the code these mutations break"; exit 2; }
done
B="$(mktemp -d)"
for i in "${!FILES[@]}"; do cp "${FILES[$i]}" "$B/$i.src"; done
restore() { for i in "${!FILES[@]}"; do cp "$B/$i.src" "${FILES[$i]}"; done; }
# keep=1 — the run found the tree not as it was before it (exit code 3).
keep=0
# The trap runs on every exit, an interrupt too. The backup folder goes away only after a restore that is confirmed here file
# by file and that the run did not report as failed: a copy that did not return leaves a mutant in the tree and in its
# assemblies, and the backup is then the one copy of the source that is left.
finish() {
  restore
  same=1
  for i in "${!FILES[@]}"; do cmp -s "$B/$i.src" "${FILES[$i]}" || same=0; done
  if [ "$keep" -eq 1 ] || [ "$same" -eq 0 ]; then
    echo "the backup of the worktree's files is kept in $B: the run did not confirm that the tree is as it was before it — put the files back from it by hand"
    for i in "${!FILES[@]}"; do cmp -s "$B/$i.src" "${FILES[$i]}" || echo "  $B/$i.src -> ${FILES[$i]}"; done
  else
    rm -rf "$B"
  fi
}
trap finish EXIT

# The content of every file of Source and Languages of the worktree (without bin and obj): taken before the first mutation and
# compared after the restore. A copy that did not return leaves a mutant in the tree and in its assemblies.
tree_hashes() { (cd "$W" && find Source Languages -type f -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort | xargs -d '\n' sha256sum); }
# An empty list is not a passed table: it did not run (a broken script, a tree without the file, MUTATIONS naming none of its
# mutations) - until 18.12.2026 the run wrote «caught 0, not caught 0» and exited 0, as if every mutation were caught. Known before
# any build.
ids="$(node "$T/Mutations/mutate-menulabels.js" "$W" --list)" || { echo "mutate-menulabels: STOP $A the table does not list its mutations"; exit 2; }
[ -n "$ids" ] || { echo "mutate-menulabels: STOP $A the table lists no mutations"; exit 2; }
if [ -n "${MUTATIONS:-}" ]; then
  picked=""
  for id in $ids; do grep -qw "$id" <<< "$MUTATIONS" && picked="$picked $id"; done
  [ -n "$picked" ] || { echo "mutate-menulabels: STOP $A MUTATIONS names no mutation of the table: $MUTATIONS"; exit 2; }
fi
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
bash "$T/Tools/baseline.sh" menulabels "$A" "$code" "$B/baseline.txt" || exit 1

cd "$W" || exit 2
tree_hashes > "$B/before.sha"
for id in ${MUTATIONS:-$ids}; do
  restore
  node "$T/Mutations/mutate-menulabels.js" "$W" "$id" > /dev/null || { echo "$id: NOT APPLIED"; survived=$((survived + 1)); continue; }
  if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
    echo "$id: BUILD FAILED | $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
    survived=$((survived + 1))
  else
    run_harness "$H" "$@" > "$B/run.txt" 2>&1
    code=$?
    # Caught is a harness that turned red; one that did not run at all (a failed restore, a busy file) proves nothing.
    if grep -qE '^FAIL|Unhandled' "$B/run.txt"; then
      caught=$((caught + 1))
      echo "$id: caught | $(grep -E 'checks, |mismatch' "$B/run.txt" | tail -1) | $(grep -E '^FAIL|Unhandled' "$B/run.txt" | head -1 | cut -c1-170)"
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
# Every file must be as it was before the run, one by one.
same=0
for i in "${!FILES[@]}"; do cmp -s "$B/$i.src" "${FILES[$i]}" && same=$((same + 1)); done
echo "restored: $same of ${#FILES[@]} files as they were"
[ "$same" -eq "${#FILES[@]}" ] || { echo "restore: STOP — the tree is not as it was before the run"; keep=1; exit 3; }
# Every file must be as it was before the run: the restore is checked by content, not by the status lines of git.
tree_hashes > "$B/after.sha"
if diff -q "$B/before.sha" "$B/after.sha" > /dev/null; then
  echo "restored: the tree is as before"
else
  echo "RESTORE MISMATCH: the tree is not as it was before the run"
  diff "$B/before.sha" "$B/after.sha" | grep '^[<>]' | cut -c1-200 | head -20
  echo "mutate-menulabels $A: caught $caught, not caught $survived (STOP: the tree is not as it was before the run)"
  keep=1
  exit 3
fi
if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
  echo "restore: STOP - the tree is as it was, but its assemblies are not rebuilt from its files: $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
  echo "mutate-menulabels $A: caught $caught, not caught $survived (STOP: the assemblies of the tree are not rebuilt from its files)"
  exit 4
fi
echo "restored: build exit 0"
echo "mutate-menulabels $A: caught $caught, not caught $survived (not applied, not built, the harness stayed green or did not run)"
[ "$survived" -eq 0 ]

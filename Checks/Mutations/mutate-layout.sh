#!/usr/bin/env bash
# Runs the twelve mutations of mutate-layout.js against the scroll layout harness: four break the layout
# (ASM.ScrollViewLayout.GetLayout), eight the limit column of the slaughter manager's table (SlaughterTableRow.MaxCol:
# its bounds M5 and M9, the zeros in front M6, applying the field's number M7 and M12, the buffer M8, «∞» M10, «✕» M11);
# each must turn it red.
#   bash Checks/Mutations/mutate-layout.sh <worktree> [1.6|1.7]
# MUTATIONS="M1 M2" runs those mutations only. The stand-ins of the version are built first. The three files of the table
# are backed up and restored (on an interrupt too); the worktree's assemblies are rebuilt from its files at the end.
# The last line is `mutate-layout <version>: caught N, not caught M`; exit code 0 only when every mutation is caught, the tree is as it was before the run and its assemblies are rebuilt from its files. A stop is a non-zero code too: 2 - the table or
# MUTATIONS names no mutation (known before any build); 3 - the tree is not as it was (a failed restore); 4 - the tree is restored, but its
# assemblies are not rebuilt (the last build failed).
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"
T="$(cd "$(dirname "$0")/.." && pwd)"
. "$T/env.sh"
solo "$0" "$@" || exit 2
F="$W/Source/AnimalSlaughterManager/Ui/ScrollViewLayout.cs"
R="$W/Source/AnimalSlaughterManager/AnimalsTab/SlaughterManager/Elements/SlaughterTableRow.cs"
H="$W/Source/AnimalSlaughterManager/Ui/DigitsOnlyTextHelper.cs"
unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")/UnityStubs.dll"
B="$(mktemp -d)"
restore() { if [ -f "$B/backup-layout.cs" ]; then cp "$B/backup-layout.cs" "$F"; fi; if [ -f "$B/backup-row.cs" ]; then cp "$B/backup-row.cs" "$R"; fi; if [ -f "$B/backup-helper.cs" ]; then cp "$B/backup-helper.cs" "$H"; fi; }
trap 'restore; rm -rf "$B"' EXIT
caught=0
survived=0

# The content of every file of Source and Languages of the worktree (without bin and obj): taken before the first mutation and
# compared after the restore. A copy that did not return leaves a mutant in the tree and in its assemblies.
tree_hashes() { (cd "$W" && find Source Languages -type f -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort | xargs -d '\n' sha256sum); }
# An empty list is not a passed table: it did not run (a broken script, a tree without the file, MUTATIONS naming none of its
# mutations) - until 18.12.2026 the run wrote «caught 0, not caught 0» and exited 0, as if every mutation were caught. Known before
# any build.
ids="$(echo "M1 M2 M3 M4 M5 M6 M7 M8 M9 M10 M11 M12")" || { echo "mutate-layout: STOP $A the table does not list its mutations"; exit 2; }
[ -n "$ids" ] || { echo "mutate-layout: STOP $A the table lists no mutations"; exit 2; }
if [ -n "${MUTATIONS:-}" ]; then
  picked=""
  for id in $ids; do grep -qw "$id" <<< "$MUTATIONS" && picked="$picked $id"; done
  [ -n "$picked" ] || { echo "mutate-layout: STOP $A MUTATIONS names no mutation of the table: $MUTATIONS"; exit 2; }
fi
bash "$T/build-stubs.sh" "$A" || { echo "the stand-ins of $A do not build"; exit 2; }

run_harness() { # the harness against the assemblies of version $A: on 1.7 through run-net10.sh
  if [ "$A" = 1.7 ]; then
    bash "$T/run-net10.sh" scrolllayout-check "$W/$A/Assemblies" "$unity"
  else
    dotnet run --project "$T/Harnesses/scrolllayout-check" -c Release -p:AsmDir="$W/$A/Assemblies"
  fi
}

# The harness without a mutation must be green: a red one "catches" every mutation (baseline.sh).
run_harness > "$B/baseline.txt" 2>&1; code=$?
bash "$T/Tools/baseline.sh" layout "$A" "$code" "$B/baseline.txt" || exit 1

cd "$W" || exit 2
tree_hashes > "$B/before.sha"
for id in $ids; do
  [ -n "${MUTATIONS:-}" ] && ! grep -qw "$id" <<< "$MUTATIONS" && continue
  cp "$F" "$B/backup-layout.cs"; cp "$R" "$B/backup-row.cs"; cp "$H" "$B/backup-helper.cs"
  node "$T/Mutations/mutate-layout.js" "$W" "$id" > "$B/applied.txt" 2>&1 || { echo "$id: NOT APPLIED: $(tail -1 "$B/applied.txt")"; survived=$((survived + 1)); continue; }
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
  cp "$B/backup-layout.cs" "$F"; cp "$B/backup-row.cs" "$R"; cp "$B/backup-helper.cs" "$H"
done
# Every file must be as it was before the run: the restore is checked by content, not by the status lines of git.
tree_hashes > "$B/after.sha"
if diff -q "$B/before.sha" "$B/after.sha" > /dev/null; then
  echo "restored: the tree is as before"
else
  echo "RESTORE MISMATCH: the tree is not as it was before the run"
  diff "$B/before.sha" "$B/after.sha" | grep '^[<>]' | cut -c1-200 | head -20
  echo "mutate-layout $A: caught $caught, not caught $survived (STOP: the tree is not as it was before the run)"
  exit 3
fi
if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
  echo "restore: STOP - the tree is as it was, but its assemblies are not rebuilt from its files: $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
  echo "mutate-layout $A: caught $caught, not caught $survived (STOP: the assemblies of the tree are not rebuilt from its files)"
  exit 4
fi
echo "restored: build exit 0"
echo "mutate-layout $A: caught $caught, not caught $survived (not applied, not built, the harness stayed green or did not run)"
[ "$survived" -eq 0 ]

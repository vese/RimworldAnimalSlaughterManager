#!/usr/bin/env bash
# Runs every mutation of mutate-composite.js against the composite-conditions harness: each must turn it red.
#   bash Checks/Mutations/mutate-composite.sh <worktree> [1.6|1.7] [harness] [extra dotnet run arguments...]
# MUTATIONS="M7 M21" runs those mutations only. INCREMENTAL=1 builds a mutant without --no-incremental: the same binaries
# from the changed source, in a fraction of the time. The stand-ins of the version are built first. The file a mutation
# breaks is backed up and restored (on an interrupt too); the worktree's assemblies are rebuilt from the files at the
# end, and the tree is compared with what it was before the run.
# The last line is `mutate-composite <version>: caught N, not caught M`; exit code 0 only when every mutation is caught.
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"; H="${3:-composite-conditions-check}"
T="$(cd "$(dirname "$0")/.." && pwd)"
. "$T/env.sh"
if [ $# -lt 3 ]; then shift $#; else shift 3; fi
unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")/UnityStubs.dll"
caught=0
survived=0
file=""
B="$(mktemp -d)"
restore_last() { if [ -n "$file" ] && [ -f "$B/backup.cs" ]; then cp "$B/backup.cs" "$file"; fi; }
trap 'restore_last; rm -rf "$B"' EXIT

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
bash "$T/Tools/baseline.sh" composite "$A" "$code" "$B/baseline.txt" || exit 1

cd "$W" || exit 2
git status --short -- Source > "$B/status-before.txt"
build="dotnet build AnimalSlaughterManager.sln -c Release --no-incremental"
[ "${INCREMENTAL:-}" = 1 ] && build="dotnet build AnimalSlaughterManager.sln -c Release"
for id in $(node "$T/Mutations/mutate-composite.js" "$W" --ids); do
  [ -n "${MUTATIONS:-}" ] && ! grep -qw "$id" <<< "$MUTATIONS" && continue
  file="$W/$(node "$T/Mutations/mutate-composite.js" "$W" "$id" --file)"
  [ -f "$file" ] || { echo "$id: NOT APPLIED: no file [$file]"; survived=$((survived + 1)); file=""; continue; }
  cp "$file" "$B/backup.cs"
  node "$T/Mutations/mutate-composite.js" "$W" "$id" > "$B/applied.txt" 2>&1 || { echo "$id: NOT APPLIED: $(cat "$B/applied.txt")"; cp "$B/backup.cs" "$file"; survived=$((survived + 1)); continue; }
  if ! $build > "$B/build.log" 2>&1; then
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
  cp "$B/backup.cs" "$file"
done

dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; echo "restored: build exit $?"
git status --short -- Source > "$B/status-after.txt"
if diff "$B/status-before.txt" "$B/status-after.txt" > /dev/null; then echo "restored: the tree is as before"; else echo "RESTORE MISMATCH"; diff "$B/status-before.txt" "$B/status-after.txt"; fi
echo "mutate-composite $A: caught $caught, not caught $survived (not applied, not built, the harness stayed green or did not run)"
[ "$survived" -eq 0 ]

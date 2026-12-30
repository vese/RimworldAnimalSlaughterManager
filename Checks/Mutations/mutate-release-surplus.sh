#!/usr/bin/env bash
# Runs every mutation of mutate-release-surplus.js against the release-surplus harness: each must turn it red — of the
# release mode of a kind's surplus (Specs/surplus-release.md): the release list, the designations of the game, the
# kind's settings, the save and the preset.
#   bash mutate-release-surplus.sh <worktree> <asm-tools> [1.6|1.7] [harness] [extra dotnet run arguments...]
# MUTATIONS="M3 M4" runs those mutations only. The stand-ins of the version are built first. The worktree's files are
# backed up and restored (on an interrupt too); its assemblies are rebuilt from the files at the end.
# The last line is `mutate-release-surplus <version>: caught N, not caught M`; exit code 0 only when every mutation is caught, the tree is as it was before the run and its assemblies are rebuilt.
# MUTATIONS names no mutation (known before any build); 3 - the tree is not as it was (a failed restore); 4 - the tree is restored, but its
# assemblies are not rebuilt (the last build failed).
# A table that named no mutations is a stop (`mutate-release-surplus: STOP <version> …`, exit code 2), not a passed set.
# For trees that hold Checks/ use `bash Checks/Mutations/mutate-release-surplus.sh <worktree> [1.6|1.7]` of the tree instead.
set -u
# Heavy work (builds, harnesses) runs under the machine-wide lock (common\machine-lock.md), solo since 18.12.2026 (parallel
# task executors: builds, harnesses and mutations go one at a time): until the parent process
# holds it, the script starts itself again under the wrapper. The kit is found by tools/machine-lock.mjs upwards from
# this file; a personal copy of the kit (kit-copy.sh) has none — the shared place is taken then
if [ -z "${MACHINE_LOCK_HELD:-}" ]; then
  ml=""; d="$(cd "$(dirname "$0")" && pwd)"
  while [ -n "$d" ] && [ "$d" != "/" ]; do [ -f "$d/tools/machine-lock.mjs" ] && { ml="$d"; break; }; d="$(dirname "$d")"; done
  ml="${ml:-${AGENTSDOCS_ROOT:-C:/Data/AgentInstructions}}"
  [ -f "$ml/tools/machine-lock.mjs" ] || { echo "machine-lock: STOP tools/machine-lock.mjs is not found under $ml" >&2; exit 2; }
  exec node "$ml/tools/machine-lock.mjs" solo --label asm -- bash "$(cygpath -u "$0")" "$@"
fi
export DOTNET_ROLL_FORWARD="${DOTNET_ROLL_FORWARD:-Major}" DOTNET_CLI_UI_LANGUAGE=en # the dotnet environment of the kit: docs/checks-kit.md
W="$(cygpath -m "$(cd "$1" && pwd)")"; T="$2"; A="${3:-1.6}"; H="${4:-release-surplus-check}"
if [ $# -lt 4 ]; then shift $#; else shift 4; fi
unity="C:/Program Files (x86)/Steam/steamapps/common/RimWorld/UnityStubs.dll"
C="$W/Source/AnimalSlaughterManager"
FILES=("$C/Slaughter/SlaughterListBuilder.cs" "$C/Slaughter/Release/ReleaseDesignationHelper.cs" "$C/Settings/KindSettings/KindSettings.cs" "$C/Presets/Converters/V2/V2KindPresetConverter.cs")
caught=0
survived=0

for f in "${FILES[@]}"; do
  [ -f "$f" ] || { echo "no file $f: the tree does not hold the code these mutations break"; exit 2; }
done
B="$(mktemp -d)"
for f in "${FILES[@]}"; do cp "$f" "$B/$(basename "$f")"; done
restore() { for f in "${FILES[@]}"; do cp "$B/$(basename "$f")" "$f"; done; }
trap 'restore; rm -rf "$B"' EXIT

# The content of every file of Source and Languages of the worktree (without bin and obj): taken before the first mutation and
# compared after the restore. A copy that did not return leaves a mutant in the tree and in its assemblies.
tree_hashes() { (cd "$W" && find Source Languages -type f -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort | xargs -d '\n' sha256sum); }
# An empty list is not a passed table: it did not run (a broken script, a tree without the file, MUTATIONS naming none of its
# mutations) - until 18.12.2026 the run wrote «caught 0, not caught 0» and exited 0, as if every mutation were caught. Known before
# any build.
ids="$(node "$T/mutate-release-surplus.js" "$W" --list)" || { echo "mutate-release-surplus: STOP $A the table does not list its mutations"; exit 2; }
[ -n "$ids" ] || { echo "mutate-release-surplus: STOP $A the table lists no mutations"; exit 2; }
if [ -n "${MUTATIONS:-}" ]; then
  picked=""
  for id in $ids; do grep -qw "$id" <<< "$MUTATIONS" && picked="$picked $id"; done
  [ -n "$picked" ] || { echo "mutate-release-surplus: STOP $A MUTATIONS names no mutation of the table: $MUTATIONS"; exit 2; }
fi
cd "$T" || exit 2
stubs="asm-stub ats-stub"
[ "$A" = 1.7 ] && stubs="asm-stub17 ats-stub17"
for stub in $stubs; do
  if ! dotnet build "$stub/$stub.csproj" -c Release > "$B/stub.txt" 2>&1; then
    echo "the stand-in $stub does not build | $(grep -E ' error ' "$B/stub.txt" | head -1 | sed 's/.*error /error /' | cut -c1-150)"
    exit 2
  fi
done

run_harness() { # the harness against the assemblies of version $A: on 1.7 through run-net10.sh
  if [ "$A" = 1.7 ]; then
    bash "$T/run-net10.sh" "$(cygpath -m "$T")" "$H" "$W/$A/Assemblies" "$unity" "$@"
  else
    dotnet run --project "$T/$H" -c Release -p:AsmDir="$W/$A/Assemblies" "$@"
  fi
}

# The harness without a mutation must be green: a red one "catches" every mutation (baseline.sh).
run_harness > "$B/baseline.txt" 2>&1; code=$?
bash "$T/baseline.sh" release-surplus "$A" "$code" "$B/baseline.txt" || exit 1

cd "$W" || exit 2
tree_hashes > "$B/before.sha"
for id in ${MUTATIONS:-$ids}; do
  restore
  node "$T/mutate-release-surplus.js" "$W" "$id" > /dev/null || { echo "$id: NOT APPLIED"; survived=$((survived + 1)); continue; }
  if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
    echo "$id: BUILD FAILED | $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
    survived=$((survived + 1))
  else
    run_harness > "$B/run.txt" 2>&1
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
# Every file must be as it was before the run: the restore is checked by content, not by the status lines of git.
tree_hashes > "$B/after.sha"
if diff -q "$B/before.sha" "$B/after.sha" > /dev/null; then
  echo "restored: the tree is as before"
else
  echo "RESTORE MISMATCH: the tree is not as it was before the run"
  diff "$B/before.sha" "$B/after.sha" | grep '^[<>]' | cut -c1-200 | head -20
  echo "mutate-release-surplus $A: caught $caught, not caught $survived (STOP: the tree is not as it was before the run)"
  exit 3
fi
if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
  echo "restore: STOP - the tree is as it was, but its assemblies are not rebuilt from its files: $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
  echo "mutate-release-surplus $A: caught $caught, not caught $survived (STOP: the assemblies of the tree are not rebuilt from its files)"
  exit 4
fi
echo "restored: build exit 0"
echo "mutate-release-surplus $A: caught $caught, not caught $survived (not applied, not built, the harness stayed green or did not run)"
[ "$survived" -eq 0 ]

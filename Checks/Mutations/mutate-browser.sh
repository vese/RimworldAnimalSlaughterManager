#!/usr/bin/env bash
# Runs every mutation of mutate-browser.js against the preset-browser-check harness: each must turn it red — of the
# rule «Чтение папок пресетов» of Specs/presets.md (the preset folders are read at opening and after a save, an
# overwrite, a delete or an apply; a frame only sorts and filters what was read).
# Since ASM-0044 (M29…) the table also breaks the window rules of the same spec — «Скоупы окна», «Метки чужих скоупов»,
# «SpecialList», «Перезапись», «Удаление», «Имя файла», «Вид без пола» и «Нет среза» — in the windows of the kind, of the list,
# of the special list, in the entry and in the row of the name: those files are backed up and restored too.
#   bash Checks/Mutations/mutate-browser.sh <worktree> [1.6|1.7] [harness] [extra dotnet run arguments...]
# MUTATIONS="M3 M4" runs those mutations only. The stand-ins of the version are built first. The worktree's file is
# backed up and restored (on an interrupt too); its assemblies are rebuilt from the file at the end.
# The last line is `mutate-browser <version>: caught N, not caught M`; exit code 0 only when every mutation is caught, the tree is as it was before the run and its assemblies are rebuilt from its files. A stop is a non-zero code too: 2 - the table or
# MUTATIONS names no mutation (known before any build); 3 - the tree is not as it was (a failed restore); 4 - the tree is restored, but its
# assemblies are not rebuilt (the last build failed).
# A table that named no mutations is a stop (`mutate-browser: STOP <version> …`, exit code 2), not a passed set.
set -u
W="$(cygpath -m "$(cd "$1" && pwd)")"; A="${2:-1.6}"
T="$(cd "$(dirname "$0")/.." && pwd)"
. "$T/env.sh"
solo "$0" "$@" || exit 2; H="${3:-preset-browser-check}"
if [ $# -lt 3 ]; then shift $#; else shift 3; fi
unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")/UnityStubs.dll"
FILES=(
  "$W/Source/AnimalSlaughterManager/Presets/Windows/Base/Dialog_PresetBrowser.cs"
  "$W/Source/AnimalSlaughterManager/Presets/Windows/Dialog_KindSettingsPresetBrowser.cs"
  "$W/Source/AnimalSlaughterManager/Presets/Windows/Dialog_SettingsPresetBrowser.cs"
  "$W/Source/AnimalSlaughterManager/Presets/Windows/KindPriorities/Dialog_KindPrioritiesListPresetBrowser.cs"
  "$W/Source/AnimalSlaughterManager/Presets/Windows/Dialog_SpecialSettingsListPresetBrowser.cs"
  "$W/Source/AnimalSlaughterManager/Presets/Models/PresetEntry.cs"
  "$W/Source/AnimalSlaughterManager/Presets/Windows/Base/Elements/SaveRow.cs"
  "$W/Source/AnimalSlaughterManager/Presets/PresetRepository.cs"
  "$W/Source/AnimalSlaughterManager/Presets/Windows/Base/PresetLoadChoice.cs"
  "$W/Source/AnimalSlaughterManager/Presets/Windows/Base/PresetLoadRow.cs"
  "$W/Source/AnimalSlaughterManager/Presets/Windows/Base/Dialog_ConfirmPresetLoad.cs"
)
caught=0
survived=0

for f in "${FILES[@]}"; do
  [ -f "$f" ] || { echo "no file $f: the tree does not hold the code these mutations break"; exit 2; }
done
B="$(mktemp -d)"
# The copies are numbered by the file's place in the list.
for i in "${!FILES[@]}"; do cp "${FILES[$i]}" "$B/$i.src"; done
restore() { for i in "${!FILES[@]}"; do cp "$B/$i.src" "${FILES[$i]}"; done; }
trap 'restore; rm -rf "$B"' EXIT

# The content of every file of Source and Languages of the worktree (without bin and obj): taken before the first mutation and
# compared after the restore. A copy that did not return leaves a mutant in the tree and in its assemblies.
tree_hashes() { (cd "$W" && find Source Languages -type f -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort | xargs -d '\n' sha256sum); }
# An empty list is not a passed table: it did not run (a broken script, a tree without the file, MUTATIONS naming none of its
# mutations) - until 18.12.2026 the run wrote «caught 0, not caught 0» and exited 0, as if every mutation were caught. Known before
# any build.
ids="$(node "$T/Mutations/mutate-browser.js" "$W" --list)" || { echo "mutate-browser: STOP $A the table does not list its mutations"; exit 2; }
[ -n "$ids" ] || { echo "mutate-browser: STOP $A the table lists no mutations"; exit 2; }
if [ -n "${MUTATIONS:-}" ]; then
  picked=""
  for id in $ids; do grep -qw "$id" <<< "$MUTATIONS" && picked="$picked $id"; done
  [ -n "$picked" ] || { echo "mutate-browser: STOP $A MUTATIONS names no mutation of the table: $MUTATIONS"; exit 2; }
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
bash "$T/Tools/baseline.sh" browser "$A" "$code" "$B/baseline.txt" || exit 1

cd "$W" || exit 2
tree_hashes > "$B/before.sha"
for id in ${MUTATIONS:-$ids}; do
  restore
  node "$T/Mutations/mutate-browser.js" "$W" "$id" > /dev/null || { echo "$id: NOT APPLIED"; survived=$((survived + 1)); continue; }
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
# Every file must be as it was before the run: the restore is checked by content, not by the status lines of git.
tree_hashes > "$B/after.sha"
if diff -q "$B/before.sha" "$B/after.sha" > /dev/null; then
  echo "restored: the tree is as before"
else
  echo "RESTORE MISMATCH: the tree is not as it was before the run"
  diff "$B/before.sha" "$B/after.sha" | grep '^[<>]' | cut -c1-200 | head -20
  echo "mutate-browser $A: caught $caught, not caught $survived (STOP: the tree is not as it was before the run)"
  exit 3
fi
if ! dotnet build AnimalSlaughterManager.sln -c Release --no-incremental > "$B/build.log" 2>&1; then
  echo "restore: STOP - the tree is as it was, but its assemblies are not rebuilt from its files: $(grep -E ' error ' "$B/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-170)"
  echo "mutate-browser $A: caught $caught, not caught $survived (STOP: the assemblies of the tree are not rebuilt from its files)"
  exit 4
fi
echo "restored: build exit 0"
echo "mutate-browser $A: caught $caught, not caught $survived (not applied, not built, the harness stayed green or did not run)"
[ "$survived" -eq 0 ]

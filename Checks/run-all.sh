#!/usr/bin/env bash
# Runs the harnesses of one game version against the mod assemblies of a worktree, the stand-ins first:
#   bash Checks/run-all.sh <1.6|1.7> [<harness>...]
# Without harness names the default set of the tree runs. Every harness prints its summary line and, when there are
# failures, up to 14 of them. A harness that does not build against these assemblies (it names types of a branch this tree
# does not hold) is reported as BUILD FAILED and is not run on a stale binary.
# The worktree is the repository holding this script; WORKTREE=<folder> names another one. The 1.7 stand-ins need
# RIMWORLD_GAME_DIR in .env, sexless-animals-check reads the game's decompiled source (RIMWORLD_DECOMPILED in .env).
# Exit code is 0 only when the static checks and every harness passed; the last line is the tally.
set -u
checks="$(cd "$(dirname "$0")" && pwd)"
. "$checks/env.sh"
solo "$0" "$@" || exit 2   # the machine lock: builds and harnesses go one at a time per machine (env.sh)
v="${1:?usage: run-all.sh <1.6|1.7> [<harness>...]}"
shift
asm="$(cygpath -m "$REPO_ROOT/$v/Assemblies")"
log="$(mktemp -d)"
trap 'rm -rf "$log"' EXIT

bash "$checks/build-stubs.sh" "$v" || exit 2
unity="$(cygpath -m "$REPO_ROOT")"
[ "$v" = 1.7 ] && unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")"

DEFAULT="composite-conditions-check training-applicability-check hediff-groups-check special-conditions-check save-roundtrip applicability-check marks-check kind-notice-check preset-check scrolllayout-check sexless-animals-check condition-scope-check mapwindow-check rule-row-tips-check mapcomp-lifetime-check named-rules-check columnlayout-check map-log-check reset-confirm-check global-change-check preset-browser-check pregnant-flag-check trait-pairs-check rank-log-check alert-maps-check closed-sets-check training-kind-closure-check gravship-settings-check genetic-trait-rule-check genetic-trait-signals-check hidden-elements-check signal-weights-check hybrid-quality-rule-check"
# The set of the external kit plus two of the tree: trait-pairs-check (the kit runs it by name alone) and rank-log-check.
# preset-browser-check and pregnant-flag-check came with the kit patches of ASM-0058 and ASM-0061 (18.12.2026),
# alert-maps-check — with the kit patch of ASM-0065 (19.12.2026).
# closed-sets-check — with the kit patch of ASM-0028 (19.12.2026): the sets a closure message tells of.
# training-kind-closure-check — with the kit patch of ASM-0070 (20.12.2026): the training closure that knows the kind's skills.
# genetic-trait-rule-check — with the kit patch of ASM-0096 (20.12.2026): the rule by a genetic trait of Animal Genetics; its stand-in ag-stub is built by build-stubs.sh.
# genetic-trait-signals-check — came with the port of ASM-0116 (27.12.2026): the sources of the slaughter tie-breaker signal — the genetic traits of Animal Genetics and the traits of Animal Traits System — and the signal of the core; its stand-in ag-stub is built by build-stubs.sh.
# hybrid-quality-rule-check — the rule and the condition by the hybrid quality of Vanilla Genetics Expanded (ASM-0149): the reader of
# the mod's comp by its full name, both directions on every grade, the validation group, the save and the preset forms; its stand-in
# vge-stub is built by build-stubs.sh.

# hidden-elements-check (23.12.2026, ASM-0042): the vanilla button hidden from the Animals tab.
# kind-notice-check — with the kit patch of ASM-0078 (20.12.2026): the kind's notices on the rule rows and on the conditions of the special lists — one icon, two texts.
# rank-log-check loads the mod assembly from the folder given on its command line (one build serves both sides of a
# before and an after): the loop hands it the assemblies folder of the version after the other arguments.
# Run by name, not in DEFAULT: closure-test prints the closure problems of synthetic rule lists and asserts nothing.
# composite-conditions-check names the composite conditions, which the release does not hold until PR #60/#61: there it
# is BUILD FAILED — the known red one of the default set. The oracles run by their own run.sh (Checks/README.md).

# Static checks of the tree go first: a broken key, a stale line of a spec's section «Проверка», an operator outside the
# Lua subset of the bridge or a line ending is cheaper to read than a red harness.
node "$checks/Tools/static.js" "$REPO_ROOT"
static=$?
node "$checks/Tools/spec-checks.js" "$REPO_ROOT"
specs=$?
node "$checks/Tools/lua-subset-check.js" "$REPO_ROOT"
subset=$?

[ $# -eq 0 ] && set -- $DEFAULT

units=$(( $# + 3 ))
failed=0
[ $static -ne 0 ] && failed=$((failed + 1 ))
[ $specs -ne 0 ] && failed=$((failed + 1 ))
[ $subset -ne 0 ] && failed=$((failed + 1 ))
for harness in "$@"; do
  extra=()
  [ "$harness" = rank-log-check ] && extra=("$asm")
  if [ "$v" = 1.7 ]; then
    out=$(bash "$checks/run-net10.sh" "$harness" "$asm" "$(cygpath -m "$unity")/UnityStubs.dll" "${extra[@]}" 2>&1); code=$?
  else
    if ! dotnet build "$checks/Harnesses/$harness/$harness.csproj" -c Release "-p:AsmDir=$asm" > "$log/build.txt" 2>&1; then
      echo "== $harness: BUILD FAILED | $(grep -E ' error ' "$log/build.txt" | head -1 | sed 's/.*error /error /' | cut -c1-150)"
      failed=$((failed + 1))
      continue
    fi
    out=$(dotnet run --project "$checks/Harnesses/$harness/$harness.csproj" -c Release --no-build "-p:AsmDir=$asm" "${extra[@]}" 2>&1); code=$?
  fi
  # A harness fails by its exit code or by a FAIL line; its summary is its last line.
  if [ $code -ne 0 ] || echo "$out" | grep -qE '^FAIL'; then
    error=$(echo "$out" | grep -E ': error ' | head -1 | sed 's/.*error /error /' | cut -c1-150)
    if [ $code -ne 0 ] && [ -n "$error" ]; then
      echo "== $harness: BUILD FAILED | $error"
    else
      echo "== $harness: FAILED (exit $code) | $(echo "$out" | grep -vE '^\s*$' | tail -1 | cut -c1-110)"
      echo "$out" | grep -E '^FAIL|Unhandled' | head -14 | cut -c1-230
    fi
    failed=$((failed + 1))
  else
    echo "== $harness: $(echo "$out" | grep -vE '^\s*$' | tail -1 | cut -c1-120)"
  fi
done

total=$#
echo "run-all $v: $((units - failed))/$units passed (static 3 + $total harness(es))"
[ $failed -eq 0 ]

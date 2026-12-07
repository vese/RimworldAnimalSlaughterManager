#!/usr/bin/env bash
# Runs the harnesses of one game version against the mod assemblies of a worktree, the stand-ins first:
#   bash Checks/run-all.sh <1.6|1.7> [<harness>...]
# Without harness names the default set of the tree runs. Every harness prints its summary line and, when there are
# failures, up to 14 of them. A harness that does not build against these assemblies (it names types of a branch this tree
# does not hold) is reported as BUILD FAILED and is not run on a stale binary.
# The worktree is the repository holding this script; WORKTREE=<folder> names another one. The 1.7 stand-ins need
# RIMWORLD_GAME_DIR in .env. Exit code is 0 only when the static checks and every harness passed; the last line is
# the tally.
set -u
v="${1:?usage: run-all.sh <1.6|1.7> [<harness>...]}"
shift
checks="$(cd "$(dirname "$0")" && pwd)"
. "$checks/env.sh"
asm="$(cygpath -m "$REPO_ROOT/$v/Assemblies")"
log="$(mktemp -d)"
trap 'rm -rf "$log"' EXIT

bash "$checks/build-stubs.sh" "$v" || exit 2
unity="$(cygpath -m "$REPO_ROOT")"
[ "$v" = 1.7 ] && unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")"

DEFAULT="composite-conditions-check training-applicability-check hediff-groups-check special-conditions-check save-roundtrip applicability-check marks-check preset-check scrolllayout-check sexless-animals-check"
# Harnesses of features a tree may not hold: trait-pairs-check names the general validators of trait rules,
# traittable-layout-check the scroll layout of the trait table. They are run by name; a tree that holds both features
# moves them into DEFAULT. So are the two that are no regression: closure-test prints the closure problems of synthetic
# rule lists and asserts nothing, rank-log-check takes the mod assemblies folder on its command line — one build serves
# both sides of a before and an after.

# Static checks of the tree go first: a broken key or line ending is cheaper to read than a red harness.
node "$checks/Tools/static.js" "$REPO_ROOT"
static=$?

[ $# -eq 0 ] && set -- $DEFAULT

units=$(( $# + 1 ))
failed=0
[ $static -ne 0 ] && failed=1
for harness in "$@"; do
  if [ "$v" = 1.7 ]; then
    out=$(bash "$checks/run-net10.sh" "$harness" "$asm" "$(cygpath -m "$unity")/UnityStubs.dll" 2>&1); code=$?
  else
    if ! dotnet build "$checks/Harnesses/$harness/$harness.csproj" -c Release "-p:AsmDir=$asm" > "$log/build.txt" 2>&1; then
      echo "== $harness: BUILD FAILED | $(grep -E ' error ' "$log/build.txt" | head -1 | sed 's/.*error /error /' | cut -c1-150)"
      failed=$((failed + 1))
      continue
    fi
    out=$(dotnet run --project "$checks/Harnesses/$harness/$harness.csproj" -c Release --no-build "-p:AsmDir=$asm" 2>&1); code=$?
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
echo "run-all $v: $((units - failed))/$units passed (static + $total harness(es))"
[ $failed -eq 0 ]

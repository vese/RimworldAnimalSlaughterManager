#!/usr/bin/env bash
# The closure validator of the trait group against a plain enumeration of every set of traits an animal may carry:
# three ATS modes (off; ats — the named traits may be inheritable; noinherit — ATS runs, inheritance is off) x every
# pair, triple and quadruple of the 26 kinds of rules + random lists of 4 to 8 rules, then a table of lists through
# the whole validation of a bucket. Needs the closure of PR #50 / #51: before it the validator and the enumeration
# disagree, and the run is red.
#   bash Checks/Harnesses/closure-oracle/run.sh <worktree> [1.6|1.7] [random sets]
# The last line is `closure-oracle <version>: N/3 modes passed`; exit code 0 only when all three agree.
set -uo pipefail
W="$(cygpath -m "$(cd "$1" && pwd)")"
A="${2:-1.6}"
N="${3:-20000}"
T="$(cd "$(dirname "$0")/../.." && pwd)"
. "$T/env.sh"
solo "$0" "$@" || exit 2
log="$(mktemp -d)"
trap 'rm -rf "$log"' EXIT

if [ "$A" = 1.7 ]; then
  # As run-net10.sh does: the harness is restored for net10 for the run and restored back after it.
  asm="$W/1.7/Assemblies"
  # The 1.7 assemblies take Unity's types from the game's own UnityStubs.dll; as run-net10.sh does, the script passes it.
  unity="$(cygpath -m "$(env_value RIMWORLD_GAME_DIR)")/UnityStubs.dll"
  net=(-p:TargetFramework=net10.0 "-p:MSBuildProjectExtensionsPath=$(cygpath -m "$T/Harnesses/closure-oracle")/obj-net10/" --no-restore -p:GameStub="$(cygpath -m "$T")/Stubs/asm-stub17/bin/Release/net10.0/Assembly-CSharp.dll" -p:AtsStub="$(cygpath -m "$T")/Stubs/ats-stub17/bin/Release/net10.0/AnimalTraits.dll" -p:UnityStubReal="$unity")
else
  asm="$W/1.6/Assemblies"
  net=()
fi

[ -d "$asm" ] || { echo "no assemblies: $asm"; exit 2; }

bash "$T/build-stubs.sh" "$A" || { echo "the stand-ins of $A do not build"; exit 2; }

[ "$A" != 1.7 ] || dotnet restore "$T/Harnesses/closure-oracle" -p:TargetFramework=net10.0 "-p:MSBuildProjectExtensionsPath=$(cygpath -m "$T/Harnesses/closure-oracle")/obj-net10/" > "$log/restore.txt" 2>&1
failed=0

for mode in off ats noinherit; do
  out=$(dotnet run --project "$T/Harnesses/closure-oracle" -c Release "${net[@]}" -p:AsmDir="$asm" -- "$A" "$mode" "$N" 2>&1)
  code=$?
  last="$(echo "$out" | grep -E '^[0-9]+ enumerated lists' | tail -1)"
  mismatches="$(echo "$out" | grep -E '^(MISMATCH|FAIL|Unhandled exception)' | head -6 | cut -c1-230)"

  if [ $code -ne 0 ] || [ -z "$last" ]; then
    failed=$((failed + 1))
    echo "== closure-oracle $A ATS $mode: exit $code | ${last:-no summary line}"
    [ -n "$mismatches" ] && echo "$mismatches"
    [ -n "$mismatches" ] || echo "$out" | grep -E ' error [A-Z]+[0-9]+ ' | head -1 | cut -c1-200
  else
    echo "== closure-oracle $A ATS $mode: $last"
  fi
done

[ "$A" != 1.7 ] || dotnet restore "$T/Harnesses/closure-oracle" > "$log/restore.txt" 2>&1
echo "closure-oracle $A: $((3 - failed))/3 modes passed"
[ $failed -eq 0 ]

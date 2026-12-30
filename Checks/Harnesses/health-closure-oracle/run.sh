#!/usr/bin/env bash
# The closure validator of the health rule group against a plain enumeration of every set of diseases an animal may
# carry: every list of 1 to the given length out of the 8 kinds of rules, random longer lists, then the lists from the
# game through the whole validation of a bucket. Needs the health group that counts a disease no rule names
# (PR #50 / #51); before it the validator and the enumeration disagree, and the run is red.
#   bash Checks/Harnesses/health-closure-oracle/run.sh <worktree> [1.6|1.7] [max length] [random sets]
# The last line is `health-closure-oracle <version>: N sets, M failures`; exit code 0 only when M is 0.
set -uo pipefail
W="$(cygpath -m "$(cd "$1" && pwd)")"
A="${2:-1.6}"
L="${3:-6}"
N="${4:-20000}"

# The lists are enumerated to the given length: above ten the run grows beyond memory.
[ "$L" -ge 1 ] && [ "$L" -le 10 ] || { echo "max length is 1 to 10, got $L"; exit 2; }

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
  net=(-p:TargetFramework=net10.0 "-p:MSBuildProjectExtensionsPath=$(cygpath -m "$T/Harnesses/health-closure-oracle")/obj-net10/" --no-restore -p:GameStub="$(cygpath -m "$T")/Stubs/asm-stub17/bin/Release/net10.0/Assembly-CSharp.dll" -p:UnityStubReal="$unity")
else
  asm="$W/1.6/Assemblies"
  net=()
fi

[ -d "$asm" ] || { echo "no assemblies: $asm"; exit 2; }

bash "$T/build-stubs.sh" "$A" || { echo "the stand-ins of $A do not build"; exit 2; }

[ "$A" != 1.7 ] || dotnet restore "$T/Harnesses/health-closure-oracle" -p:TargetFramework=net10.0 "-p:MSBuildProjectExtensionsPath=$(cygpath -m "$T/Harnesses/health-closure-oracle")/obj-net10/" > "$log/restore.txt" 2>&1
out=$(dotnet run --project "$T/Harnesses/health-closure-oracle" -c Release "${net[@]}" -p:AsmDir="$asm" -- "$A" "$L" "$N" 2>&1)
code=$?
[ "$A" != 1.7 ] || dotnet restore "$T/Harnesses/health-closure-oracle" > "$log/restore.txt" 2>&1

last="$(echo "$out" | grep -E '^[0-9]+ enumerated lists' | tail -1)"

if [ $code -eq 0 ] && [ -n "$last" ]; then
  echo "health-closure-oracle $A: $last"
  exit 0
fi

echo "health-closure-oracle $A: exit $code | ${last:-no summary line}"
echo "$out" | grep -E '^(MISMATCH|FAIL|Unhandled exception)' | head -8 | cut -c1-230
[ -n "$(echo "$out" | grep -E '^(MISMATCH|FAIL|Unhandled exception)' | head -1)" ] || echo "$out" | grep -E ' error [A-Z]+[0-9]+ ' | head -1 | cut -c1-200
exit 1

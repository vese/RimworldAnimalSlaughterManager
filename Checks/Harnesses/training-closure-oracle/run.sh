#!/usr/bin/env bash
# The closure validator of the training rule group against a plain enumeration of every animal there may be (a set of
# skills the kind learns x a set the animal has learned): every ordered pair of the 8 kinds of rules, every list of 1
# to 5 rules, random longer lists. Needs the training closure of PR #50 / #51; before it the closure and the
# enumeration disagree, and the run is red.
#   bash Checks/Harnesses/training-closure-oracle/run.sh <worktree> [1.6|1.7] [random sets]
# The last line is `training-closure-oracle <version>: N lists, M with a difference`; exit code 0 only when M is 0.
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
  net=(-p:TargetFramework=net10.0 "-p:MSBuildProjectExtensionsPath=$(cygpath -m "$T/Harnesses/training-closure-oracle")/obj-net10/" --no-restore -p:GameStub="$(cygpath -m "$T")/Stubs/asm-stub17/bin/Release/net10.0/Assembly-CSharp.dll" -p:UnityStubReal="$unity")
else
  asm="$W/1.6/Assemblies"
  net=()
fi

[ -d "$asm" ] || { echo "no assemblies: $asm"; exit 2; }

bash "$T/build-stubs.sh" "$A" || { echo "the stand-ins of $A do not build"; exit 2; }

[ "$A" != 1.7 ] || dotnet restore "$T/Harnesses/training-closure-oracle" -p:TargetFramework=net10.0 "-p:MSBuildProjectExtensionsPath=$(cygpath -m "$T/Harnesses/training-closure-oracle")/obj-net10/" > "$log/restore.txt" 2>&1
out=$(dotnet run --project "$T/Harnesses/training-closure-oracle" -c Release "${net[@]}" -p:AsmDir="$asm" -- "$A" "$N" 2>&1)
code=$?
[ "$A" != 1.7 ] || dotnet restore "$T/Harnesses/training-closure-oracle" > "$log/restore.txt" 2>&1

last="$(echo "$out" | grep -E '^[0-9]+ lists, [0-9]+ with a difference' | tail -1)"

if [ $code -eq 0 ] && [ -n "$last" ]; then
  echo "training-closure-oracle $A: $last"
  exit 0
fi

echo "training-closure-oracle $A: exit $code | ${last:-no summary line}"
echo "$out" | grep -E '^(DIFF|Unhandled exception)' | head -8 | cut -c1-230
[ -n "$(echo "$out" | grep -E '^(DIFF|Unhandled exception)' | head -1)" ] || echo "$out" | grep -E ' error [A-Z]+[0-9]+ ' | head -1 | cut -c1-200
exit 1

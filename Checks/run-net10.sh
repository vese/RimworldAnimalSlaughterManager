#!/usr/bin/env bash
# Runs a harness against the 1.7 assemblies: restored for net10, run, restored back.
#   bash Checks/run-net10.sh <harness> <1.7 assemblies dir> [UnityStubs.dll of the game] [extra dotnet run arguments...]
# The stand-ins are asm-stub17 and ats-stub17, built by build-stubs.sh.
set -u
H="$1"; A="$2"; U="${3:-}"
shift 3
checks="$(cd "$(dirname "$0")" && pwd)"
cd "$checks" || exit 2
log="$(mktemp -d)"
trap 'rm -rf "$log"' EXIT

dotnet restore "Harnesses/$H" -p:TargetFramework=net10.0 > "$log/restore.txt" 2>&1
PROPS=(-p:TargetFramework=net10.0 --no-restore -p:AsmDir="$A" -p:GameStub="$(cygpath -m "$checks")/Stubs/asm-stub17/bin/Release/net10.0/Assembly-CSharp.dll" -p:AtsStub="$(cygpath -m "$checks")/Stubs/ats-stub17/bin/Release/net10.0/AnimalTraits.dll")
[ -n "$U" ] && PROPS+=(-p:UnityStubReal="$U")
dotnet run --project "Harnesses/$H" -c Release "${PROPS[@]}" "$@"
code=$?
dotnet restore "Harnesses/$H" > "$log/restore.txt" 2>&1
exit $code

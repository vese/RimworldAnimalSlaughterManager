#!/usr/bin/env bash
# Runs a harness against the 1.7 assemblies: restored for net10, run.
#   bash Checks/run-net10.sh <harness> <1.7 assemblies dir> [UnityStubs.dll of the game] [extra dotnet run arguments...]
# Exit code: that of the harness; 2 when the restore failed.
# The net10 restore keeps its assets in Harnesses/<harness>/obj-net10, apart from the net8 ones in obj: a table of one
# version run next to a table of the other (12.12.2026) rewrote the shared project.assets.json between the restore and
# the run — the run failed with NETSDK1005 without starting the harness, and the mutation runner took the non-zero
# code for a catch, in its line neither a FAIL nor a summary.
# The stand-ins are asm-stub17 and ats-stub17, built by build-stubs.sh.
set -u
T="$(cd "$(dirname "$0")" && pwd)"
. "$T/env.sh"
solo "$0" "$@" || exit 2   # before the arguments are read: the restart under the lock passes them all
H="${1:?usage: run-net10.sh <harness> <1.7 assemblies dir> [UnityStubs.dll of the game] [extra dotnet run arguments...]}"
A="${2:?the folder of the 1.7 assemblies}"
U="${3:-}"
if [ $# -lt 3 ]; then shift $#; else shift 3; fi
log="$(mktemp -d)"
trap 'rm -rf "$log"' EXIT
own=(-p:TargetFramework=net10.0 "-p:MSBuildProjectExtensionsPath=$(cygpath -m "$T/Harnesses/$H")/obj-net10/")
dotnet restore "$T/Harnesses/$H" "${own[@]}" > "$log/restore.txt" 2>&1 || { echo "run-net10: STOP the net10 restore of $H failed | $(grep -E ' error [A-Z]+[0-9]+' "$log/restore.txt" | head -1 | sed 's/.*error /error /' | cut -c1-170)"; exit 2; }
PROPS=("${own[@]}" --no-restore -p:AsmDir="$A" -p:GameStub="$(cygpath -m "$T")/Stubs/asm-stub17/bin/Release/net10.0/Assembly-CSharp.dll" -p:AtsStub="$(cygpath -m "$T")/Stubs/ats-stub17/bin/Release/net10.0/AnimalTraits.dll" -p:VgeStub="$(cygpath -m "$T")/Stubs/vge-stub17/bin/Release/net10.0/GeneticRim.dll")
[ -n "$U" ] && PROPS+=(-p:UnityStubReal="$U")
dotnet run --project "$T/Harnesses/$H" -c Release "${PROPS[@]}" "$@"

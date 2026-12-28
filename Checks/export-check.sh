#!/usr/bin/env bash
# Checks that the assemblies committed at a worktree's HEAD are a clean build of its tree: exports HEAD with git archive
# into a new empty folder, builds there and compares the DLLs of the version. The build needs ATS_MOD_DIR (and AG_MOD_DIR for a tree with the Animal Genetics integration) in the
# worktree's .env.
#   bash Checks/export-check.sh <worktree> <1.6|1.7>
# Prints SAME or DIFF per DLL; exit code is 1 when the export does not build, a DLL differs or the version built no DLL.
set -u
checks="$(cd "$(dirname "$0")" && pwd)"
. "$checks/env.sh"
solo "$0" "$@" || exit 2
wt="$1"
v="$2"
cd "$wt" || exit 2
E="$(cygpath -m "$(mktemp -d)")"
ATS="$(grep '^ATS_MOD_DIR=' .env | cut -d= -f2- | tr -d '\r')"
[ -n "$ATS" ] || { echo "ATS_MOD_DIR is not set in $wt/.env"; exit 2; }
# ASM-0096: the Animal Genetics integration compiles against AnimalGenetics.dll — AG_MOD_DIR of the same .env; a tree
# whose HEAD has no such project needs none.
AG="$(grep '^AG_MOD_DIR=' .env | cut -d= -f2- | tr -d '\r')"
AGPROPS=()
if git cat-file -e "HEAD:Source/AnimalSlaughterManager.Integrations.AnimalGenetics/AnimalSlaughterManager.Integrations.AnimalGenetics.csproj" 2>/dev/null; then
  # A tree without the line in its .env: the environment variable AG_MOD_DIR, as the integration reads it.
  AG="${AG:-${AG_MOD_DIR:-}}"
  [ -n "$AG" ] || { echo "AG_MOD_DIR is neither set in $wt/.env nor in the environment"; exit 2; }
  AGPROPS=("-p:AgModDir=$AG")
fi

git archive HEAD | tar -x -C "$E"
if ! (cd "$E" && dotnet build AnimalSlaughterManager.sln -c Release --no-incremental "-p:AtsModDir=$ATS" ${AGPROPS[@]+"${AGPROPS[@]}"} > build.log 2>&1); then
  echo "EXPORT BUILD FAILED: $(grep -E ' error ' "$E/build.log" | head -1 | sed 's/.*error /error /' | cut -c1-160)"
  rm -rf "$E"
  exit 1
fi
echo "export build: warnings $(grep -c 'warning ' "$E/build.log"), errors $(grep -c ' error ' "$E/build.log")"

result=0
dlls=("$E/$v/Assemblies/"*.dll)
if [ ! -e "${dlls[0]}" ]; then
  echo "NO DLLS: the export built none in $v/Assemblies"
  rm -rf "$E"
  exit 1
fi

for f in "${dlls[@]}"; do
  d=$(basename "$f")
  if cmp -s "$f" "$v/Assemblies/$d"; then echo "SAME $v/$d"; else echo "DIFF $v/$d"; result=1; fi
done
rm -rf "$E"
exit $result

#!/usr/bin/env bash
# Loads the 1.7 assemblies of the worktree the way the game does and prepares every method (Harnesses/jitcheck17): a type
# or member that is missing at runtime shows here. Needs RIMWORLD_GAME_DIR, HARMONY_MOD_DIR and ATS_MOD_DIR in .env (and AG_MOD_DIR there or in the environment for the assemblies with the Animal Genetics integration).
# Exit code: that of the check — 1 when a method fails to prepare or the folder holds no assemblies.
#   bash Checks/jit17.sh [1.7 assemblies dir]
set -u
checks="$(cd "$(dirname "$0")" && pwd)"
. "$checks/env.sh"
solo "$0" "$@" || exit 2
dir="${1:-$REPO_ROOT/1.7/Assemblies}"
game="$(env_value RIMWORLD_GAME_DIR)"
harmony="$(env_value HARMONY_MOD_DIR)"
ats="$(env_value ATS_MOD_DIR)"

need() { [ -n "$2" ] || { echo "$1 is not set in .env"; exit 2; }; }
need RIMWORLD_GAME_DIR "$game"
need HARMONY_MOD_DIR "$harmony"
need ATS_MOD_DIR "$ats"

# ASM-0096: the Animal Genetics integration resolves AnimalGenetics.dll — AG_MOD_DIR of the same .env or of the environment;
# a tree whose assemblies hold the integration hands the DLL to the check, another passes nothing.
ag="$(env_value AG_MOD_DIR)"
[ -n "$ag" ] || ag="${AG_MOD_DIR:-}"
agarg=()
if [ -f "$dir/AnimalSlaughterManager.Integrations.AnimalGenetics.dll" ]; then
  [ -n "$ag" ] || { echo "AG_MOD_DIR is neither set in .env nor in the environment"; exit 2; }
  agarg=("$(cygpath -m "$ag")/1.7/Assemblies/AnimalGenetics.dll")
fi

cd "$checks" || exit 2
out=$(dotnet run --project Harnesses/jitcheck17 -c Release -- "$(cygpath -m "$game")" "$(cygpath -m "$harmony")/1.7/Assemblies" "$(cygpath -m "$ats")/1.6/Assemblies/AnimalTraits.dll" "$(cygpath -m "$dir")" ${agarg[@]+"${agarg[@]}"} 2>&1)
code=$?
echo "exit $code"
echo "$out" | tr -d '\r' | grep -E 'prepared|fail|\[jit\]|redirect-body|no assemblies' | tail -6
exit $code

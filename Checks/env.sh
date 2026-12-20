#!/usr/bin/env bash
# Machine paths of the checks: the .env of the repository (KEY=VALUE; lines starting with «;» are comments; in .gitignore).
# Source it from a script of this folder:
#   . "$(dirname "$0")/env.sh"        → REPO_ROOT (the repository of the script, or $WORKTREE), env_value <KEY> and
#                                       RIMWORLD_DECOMPILED in the environment
# env_value prints the value of the key, empty when .env or the key is absent.
REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
[ -n "${WORKTREE:-}" ] && REPO_ROOT="$(cd "$WORKTREE" && pwd)"
env_value() { grep "^$1=" "$REPO_ROOT/.env" 2>/dev/null | head -1 | cut -d= -f2- | tr -d '\r'; }
# The decompiled game's source, for the harnesses that read it (sexless-animals-check): its project file takes the
# path from this environment variable. The variable of the shell wins, the .env of the repository stands in when the
# shell has none.
[ -n "${RIMWORLD_DECOMPILED:-}" ] || export RIMWORLD_DECOMPILED="$(env_value RIMWORLD_DECOMPILED)"

# The machine lock (common\machine-lock.md of the instructions repository): builds, harnesses and mutations go one at a
# time per machine and wait for a run of the game. The tool is tools\machine-lock.mjs of that repository; its root is
# AGENTSDOCS_ROOT — the environment, then .env of the tree (the game runner looks it up the same way). A heavy script of
# Checks/ started without the lock held starts itself again under the wrapper; the scripts it calls see the lock of their
# parent in MACHINE_LOCK_HELD and go on.
#   solo "$0" "$@" || exit 2     → the first line after env.sh, before the arguments are read: returns under a held
#                                   lock; else execs the script under machine-lock.mjs solo; 2 when the tool is not found
AGENTSDOCS_ROOT="${AGENTSDOCS_ROOT:-$(env_value AGENTSDOCS_ROOT)}"
solo() {
  [ -n "${MACHINE_LOCK_HELD:-}" ] && return 0
  [ -n "$AGENTSDOCS_ROOT" ] || { echo "machine-lock: STOP AGENTSDOCS_ROOT is not set (the environment or .env of the tree, see .env.example)" >&2; return 2; }
  local root script
  root="$(cygpath -m "$AGENTSDOCS_ROOT")"
  [ -f "$root/tools/machine-lock.mjs" ] || { echo "machine-lock: STOP tools/machine-lock.mjs is not found under $root" >&2; return 2; }
  script="$1"
  shift
  exec node "$root/tools/machine-lock.mjs" solo --label "asm:$(basename "$script")" -- bash "$script" "$@"
}
# The dotnet environment of the harnesses: they target net8.0 and run on the machine's single runtime; the runners of
# the tree read dotnet's English summary.
export DOTNET_ROLL_FORWARD="${DOTNET_ROLL_FORWARD:-Major}" DOTNET_CLI_UI_LANGUAGE=en

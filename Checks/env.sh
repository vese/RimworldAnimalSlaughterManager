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

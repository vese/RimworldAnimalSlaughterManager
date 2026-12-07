#!/usr/bin/env bash
# Machine paths of the checks: the .env of the repository (KEY=VALUE; lines starting with «;» are comments; in .gitignore).
# Source it from a script of this folder:
#   . "$(dirname "$0")/env.sh"        → REPO_ROOT (the repository of the script, or $WORKTREE) and env_value <KEY>
# env_value prints the value of the key, empty when .env or the key is absent.
REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
[ -n "${WORKTREE:-}" ] && REPO_ROOT="$(cd "$WORKTREE" && pwd)"
env_value() { grep "^$1=" "$REPO_ROOT/.env" 2>/dev/null | head -1 | cut -d= -f2- | tr -d '\r'; }

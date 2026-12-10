#!/usr/bin/env bash
# Stop hook: if .cs files have uncommitted changes, make Claude verify (run the
# PlayMode tests) and report real evidence before claiming the work is done.
# Reads the hook JSON from stdin. Exit 2 = block (message goes back to Claude).
input=$(cat)

# Avoid an infinite loop: if this hook already forced a continuation, let it stop.
echo "$input" | grep -qE '"stop_hook_active"[[:space:]]*:[[:space:]]*true' && exit 0

cd "${CLAUDE_PROJECT_DIR:-.}" 2>/dev/null || exit 0

changed=$(git status --porcelain -- '*.cs' 2>/dev/null)
[ -z "$changed" ] && exit 0

echo "C# files have uncommitted changes. Before finishing: run the PlayMode tests (unity command test run), report the real result, or state clearly that you did not verify." >&2
exit 2

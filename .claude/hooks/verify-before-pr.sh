#!/usr/bin/env bash
# PreToolUse (Bash): before `gh pr create`, if the branch changes .cs files, ask
# Claude to confirm the PlayMode tests passed. Blocks ONCE per commit (HEAD);
# the retry for the same HEAD goes through, so it never loops.
# Reads the hook JSON from stdin. Exit 2 = block (message goes back to Claude).
input=$(cat)

echo "$input" | grep -qE 'gh[[:space:]]+pr[[:space:]]+create' || exit 0

cd "${CLAUDE_PROJECT_DIR:-.}" 2>/dev/null || exit 0

base=""
for ref in origin/main main; do
  git rev-parse --verify -q "$ref" >/dev/null 2>&1 && { base="$ref"; break; }
done
[ -z "$base" ] && exit 0
mb=$(git merge-base HEAD "$base" 2>/dev/null) || exit 0

# Only when the branch touches C# files.
git diff --name-only "$mb" HEAD 2>/dev/null | grep -qE '\.cs$' || exit 0

head=$(git rev-parse HEAD 2>/dev/null) || exit 0
gitdir=$(git rev-parse --git-dir 2>/dev/null) || exit 0
marker="$gitdir/claude-pr-verified"

# Already reminded for this exact commit: let it through.
[ "$(cat "$marker" 2>/dev/null)" = "$head" ] && exit 0
echo "$head" > "$marker"

echo "Blocked once: this branch changes C# files. Before opening the PR, run the PlayMode tests (unity command test run) and report the real result. If they pass, retry gh pr create." >&2
exit 2

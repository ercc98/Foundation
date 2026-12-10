#!/usr/bin/env bash
# PreToolUse (Bash): before `gh pr create`, if the branch changes .cs files, ask
# Claude to confirm the PlayMode tests passed. Blocks ONCE per commit (HEAD);
# the retry for the same HEAD goes through, so it never loops.
# Reads the hook JSON from stdin. Exit 2 = block (message goes back to Claude).
input=$(cat)

# Only a real `gh pr create` command counts, not text that merely mentions it
# (commit message, grep, echo). Needs jq; without it, fall back to a substring match.
if command -v jq >/dev/null 2>&1; then
  raw=$(echo "$input" | jq -r '.tool_input.command // empty' 2>/dev/null)
  # Quoted text is ignored, except the script of `bash -c '...'` / `sh -c "..."`.
  inner=$(echo "$raw" | grep -oE "(bash|sh|zsh)[[:space:]]+-c[[:space:]]+(\"[^\"]*\"|'[^']*')" | sed -E 's/^[a-z]+[[:space:]]+-c[[:space:]]+.//; s/.$//')
  cmd=$(echo "$raw" | sed -E "s/\"[^\"]*\"//g; s/'[^']*'//g"; echo "$inner")
  # Global gh flags (`-R owner/repo`, `--repo x`) may sit between `gh` and `pr`.
  echo "$cmd" | grep -qE '(^|[;&|(`])[[:space:]]*(env[[:space:]]+)?gh[[:space:]]+(-[^[:space:]]+[[:space:]]+([^-[:space:]][^[:space:]]*[[:space:]]+)?)*pr[[:space:]]+create([[:space:]]|$)' || exit 0
else
  echo "$input" | grep -qE 'gh[[:space:]]+pr[[:space:]]+create' || exit 0
fi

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

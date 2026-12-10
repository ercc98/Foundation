#!/usr/bin/env bash
# PreToolUse (Bash): before `gh pr create`, keeps package.json "version" and the
# top entry of CHANGELOG.md in sync (the release rule in CLAUDE.md).
# Looks at the branch as a whole (HEAD vs. its merge-base with main), so commits
# made along the way are never blocked: only the PR that would reach main.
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

# Base branch: origin/main if present, otherwise local main. No base = nothing to compare.
base=""
for ref in origin/main main; do
  git rev-parse --verify -q "$ref" >/dev/null 2>&1 && { base="$ref"; break; }
done
[ -z "$base" ] && exit 0
mb=$(git merge-base HEAD "$base" 2>/dev/null) || exit 0

# Only check when the branch touches package.json or CHANGELOG.md.
git diff --name-only "$mb" HEAD 2>/dev/null | grep -qxE 'package\.json|CHANGELOG\.md' || exit 0

pkg=$(git show HEAD:package.json 2>/dev/null | grep -m1 '"version"' | sed -E 's/.*"version"[[:space:]]*:[[:space:]]*"([^"]+)".*/\1/')
log=$(git show HEAD:CHANGELOG.md 2>/dev/null | grep -m1 -E '^##[[:space:]]*\[' | sed -E 's/^##[[:space:]]*\[([^]]+)\].*/\1/')

[ -z "$pkg" ] || [ -z "$log" ] && exit 0
[ "$pkg" = "$log" ] && exit 0
[ "$(echo "$log" | tr '[:upper:]' '[:lower:]')" = "unreleased" ] && exit 0

echo "Blocked: before opening the PR, package.json version ($pkg) and the top CHANGELOG.md entry ($log) must match. Update both in the branch, then open the PR." >&2
exit 2

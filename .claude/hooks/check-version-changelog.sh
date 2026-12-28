#!/usr/bin/env bash
# PreToolUse (Bash, PowerShell): before `gh pr create`, keeps package.json "version" and the
# top entry of CHANGELOG.md in sync (the release rule in CLAUDE.md).
# Looks at the branch as a whole (HEAD vs. its merge-base with the PR target), so commits
# made along the way are never blocked: only the PR.
# Reads the hook JSON from stdin. Exit 2 = block (message goes back to Claude).
input=$(cat)

. "$(dirname "${BASH_SOURCE[0]}")/lib-pr-create.sh"
is_pr_create || exit 0

cd "${CLAUDE_PROJECT_DIR:-.}" 2>/dev/null || exit 0

mb=$(pr_merge_base) || exit 0
[ -z "$mb" ] && exit 0

# Only check when the branch touches package.json or CHANGELOG.md.
git diff --name-only "$mb" HEAD 2>/dev/null | grep -qxE 'package\.json|CHANGELOG\.md' || exit 0

pkg=$(git show HEAD:package.json 2>/dev/null | grep -m1 '"version"' | sed -E 's/.*"version"[[:space:]]*:[[:space:]]*"([^"]+)".*/\1/')
log=$(git show HEAD:CHANGELOG.md 2>/dev/null | grep -m1 -E '^##[[:space:]]*\[' | sed -E 's/^##[[:space:]]*\[([^]]+)\].*/\1/')

[ -z "$pkg" ] || [ -z "$log" ] && exit 0
[ "$pkg" = "$log" ] && exit 0
[ "$(echo "$log" | tr '[:upper:]' '[:lower:]')" = "unreleased" ] && exit 0

echo "Blocked: before opening the PR, package.json version ($pkg) and the top CHANGELOG.md entry ($log) must match. Update both in the branch, then open the PR." >&2
exit 2

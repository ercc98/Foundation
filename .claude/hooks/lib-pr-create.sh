#!/usr/bin/env bash
# Shared by the `gh pr create` hooks (Bash and PowerShell tools). Source it after
# reading the hook JSON into $input. Defines:
#   is_pr_create  succeeds when the command really runs `gh pr create`
#   pr_merge_base prints the merge-base of HEAD with the branch the PR targets

# Only a real `gh pr create` command counts, not text that merely mentions it
# (commit message, grep, echo). Needs jq; without it, fall back to a substring match.
have_jq=0
if command -v jq >/dev/null 2>&1; then
  have_jq=1
  raw=$(echo "$input" | jq -r '.tool_input.command // empty' 2>/dev/null)
  # Keep a quoted branch name: --base "main" becomes --base main.
  raw=$(echo "$raw" | sed -E "s/(--base|-B)([[:space:]=]+)[\"']([^\"'[:space:]]+)[\"']/\1\2\3/g")
  # Quoted text is ignored, except the script of `bash -c '...'` / `sh -c "..."`.
  inner=$(echo "$raw" | grep -oE "(bash|sh|zsh)[[:space:]]+-c[[:space:]]+(\"[^\"]*\"|'[^']*')" | sed -E 's/^[a-z]+[[:space:]]+-c[[:space:]]+.//; s/.$//')
  cmd=$(echo "$raw" | sed -E "s/\"[^\"]*\"//g; s/'[^']*'//g"; echo "$inner")
else
  cmd=""
fi

is_pr_create() {
  if [ "$have_jq" = 0 ]; then
    echo "$input" | grep -qE 'gh(\.exe)?[[:space:]]+pr[[:space:]]+create'
    return
  fi
  # `=` and `{` cover PowerShell: `$url = gh pr create`, `if ($?) { gh pr create }`.
  # Global gh flags (`-R owner/repo`, `--repo x`) may sit between `gh` and `pr`.
  echo "$cmd" | grep -qE '(^|[;&|(`={])[[:space:]]*(env[[:space:]]+)?gh(\.exe)?[[:space:]]+(-[^[:space:]]+[[:space:]]+([^-[:space:]][^[:space:]]*[[:space:]]+)?)*pr[[:space:]]+create([[:space:]]|$)'
}

# The PR targets `--base`/`-B` when given (a release goes to main), otherwise develop.
pr_merge_base() {
  local target ref
  target=$(echo "$cmd" | grep -oE '(^|[[:space:]])(--base|-B)[[:space:]=]+[^[:space:];|&)}]+' | head -n1 | sed -E 's/^[[:space:]]*(--base|-B)[[:space:]=]+//')
  for ref in ${target:+"origin/$target" "$target"} origin/develop develop origin/main main; do
    git rev-parse --verify -q "$ref" >/dev/null 2>&1 && { git merge-base HEAD "$ref" 2>/dev/null; return; }
  done
  return 1
}

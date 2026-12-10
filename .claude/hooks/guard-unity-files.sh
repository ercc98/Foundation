#!/usr/bin/env bash
# PreToolUse (Bash): keeps shell commands from orphaning or rewriting Unity GUIDs.
# Blocks rm/mv/del (and git mv/rm, PowerShell equivalents) on .cs/.meta files,
# and writes to .meta files through redirects, tee, sed -i or Set-Content.
# Reads the hook JSON from stdin. Exit 2 = block (message goes back to Claude).
input=$(cat)

block() {
  echo "Blocked: $1. Moving or deleting .cs/.meta files from the shell can orphan Unity GUIDs and break references. Do it from the Unity Editor, or ask the user." >&2
  exit 2
}

echo "$input" | grep -qiE '(^|[^[:alnum:]_.-])(rm|mv|del|git[[:space:]]+mv|git[[:space:]]+rm|remove-item|move-item|rename-item)[[:space:]][^|;&]*\.(cs|meta)([^[:alnum:]_]|$)' \
  && block "a shell move/delete of a .cs or .meta file"

echo "$input" | grep -qiE '(>|tee|sed[[:space:]]+-i|set-content|out-file|add-content)[^|;&]*\.meta([^[:alnum:]_]|$)' \
  && block "a shell write to a .meta file"

exit 0

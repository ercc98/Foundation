#!/usr/bin/env bash
# PreToolUse (Bash, PowerShell): keeps shell commands from orphaning or rewriting Unity GUIDs.
# Blocks rm/mv/del (and git mv/rm, PowerShell equivalents) on .cs/.meta files,
# and writes to .meta files through redirects, tee, sed -i or Set-Content.
# Reads the hook JSON from stdin. Exit 2 = block (message goes back to Claude).
input=$(cat)

block() {
  echo "Blocked: $1. Moving or deleting .cs/.meta files from the shell can orphan Unity GUIDs and break references. Do it from the Unity Editor, or ask the user." >&2
  exit 2
}

# The JSON is matched as is, so a line break inside the command reads as \n.
start='(^|[^[:alnum:]_.-]|\\[nrt])'
ext='\.(cs|meta)([^[:alnum:]_]|$)'
remove='(rm|mv|del|erase|ren|ri|mi|rni|git[[:space:]]+mv|git[[:space:]]+rm|remove-item|move-item|rename-item)'

echo "$input" | grep -qiE "$start$remove[[:space:]][^|;&]*$ext" \
  && block "a shell move/delete of a .cs or .meta file"

# PowerShell pipes the files in: Get-ChildItem *.cs | Remove-Item
echo "$input" | grep -qiE "$ext[^;&]*\|[[:space:]]*(%[[:space:]]*\{[[:space:]]*|foreach-object[[:space:]]*\{[[:space:]]*)?$remove([^[:alnum:]_-]|$)" \
  && block "a shell move/delete of a .cs or .meta file"

# `move` is also a common word in descriptions, so it only counts as a command.
echo "$input" | grep -qiE "(\"command\"[[:space:]]*:[[:space:]]*\"|[;&|{(]|\\\\n)[[:space:]]*move[[:space:]][^|;&]*$ext" \
  && block "a shell move/delete of a .cs or .meta file"

echo "$input" | grep -qiE "(>|tee|sed[[:space:]]+-i|set-content|out-file|add-content|clear-content)[^|;&]*\.meta([^[:alnum:]_]|$)" \
  && block "a shell write to a .meta file"

exit 0

#!/usr/bin/env bash
# PreToolUse (Bash, PowerShell): blocks destructive git commands that can lose work.
# Reads the hook JSON from stdin. Exit 2 = block (message goes back to Claude).
input=$(cat)

# `git`, `git.exe` or a quoted path to it (`& "C:\\...\\git.exe" push`), then a space.
g='git(\.exe)?(\\?["'"'"'])?[[:space:]]+'

block() {
  echo "Blocked: $1 can lose work that git cannot recover. If you really want it, ask the user to run it in their own terminal." >&2
  exit 2
}

echo "$input" | grep -qE "$g"'push[^|;&]*[[:space:]](--force|-f)([^[:alnum:]-]|$)'      && block "git push --force (use --force-with-lease)"
echo "$input" | grep -qE "$g"'reset[^|;&]*[[:space:]]--hard([^[:alnum:]-]|$)'          && block "git reset --hard"
echo "$input" | grep -qE "$g"'clean[^|;&]*[[:space:]](--force|-[a-zA-Z]*f)'            && block "git clean -f"
echo "$input" | grep -qE "$g"'branch[^|;&]*[[:space:]]-D([^[:alnum:]-]|$)'             && block "git branch -D"
echo "$input" | grep -qE "$g"'(checkout|switch)[^|;&]*[[:space:]](--force|--discard-changes|-[a-zA-Z]*f[a-zA-Z]*)([^[:alnum:]-]|$)' && block "a forced git checkout/switch"

exit 0

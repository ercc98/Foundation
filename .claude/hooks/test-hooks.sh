#!/usr/bin/env bash
# Checks the PreToolUse hooks with sample commands. Run: bash .claude/hooks/test-hooks.sh
# Needs jq. The PR hooks run against a throwaway repository, never this one.
here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
fails=0

# check <expected exit code> <hook> <tool> <command>
check() {
  jq -n --arg t "$3" --arg c "$4" '{tool_name: $t, tool_input: {command: $c, description: "Move Foo.cs"}}' \
    | bash "$here/$2" >/dev/null 2>&1
  local got=$?
  [ "$got" = "$1" ] || { fails=$((fails + 1)); echo "FAIL $2 [$3] expected $1, got $got: $4"; }
}

g=guard-git.sh
check 2 $g Bash       'git push --force origin x'
check 2 $g PowerShell 'git push -f; if ($?) { git status }'
check 2 $g PowerShell '& "C:\Program Files\Git\cmd\git.exe" reset --hard HEAD~1'
check 2 $g PowerShell 'git.exe clean -fd'
check 2 $g PowerShell 'git branch -D old'
check 0 $g PowerShell 'git push --force-with-lease'
check 0 $g PowerShell 'git status'

u=guard-unity-files.sh
check 2 $u Bash       'rm Runtime/Foo.cs'
check 2 $u Bash       $'cd Runtime\nrm Foo.cs'
check 2 $u PowerShell 'Remove-Item Runtime\Foo.cs'
check 2 $u PowerShell $'Set-Location Runtime\nri Foo.cs.meta'
check 2 $u PowerShell 'move Foo.cs Bar.cs'
check 2 $u PowerShell 'Get-ChildItem *.cs -Recurse | Remove-Item -Force'
check 2 $u PowerShell 'gci *.meta | % { Remove-Item $_ }'
check 2 $u PowerShell '"x" | Set-Content Foo.cs.meta'
check 0 $u PowerShell 'Get-Content Runtime\Foo.cs'
check 0 $u PowerShell 'Get-ChildItem *.cs | Select-Object Name'
check 0 $u PowerShell 'Remove-Item notes.txt'

# main <- develop (C# and version change, changelog behind) <- feature (docs only)
repo=$(mktemp -d); trap 'rm -rf "$repo"' EXIT
export CLAUDE_PROJECT_DIR="$repo"
G() { git -C "$repo" -c user.name=t -c user.email=t@t -c core.autocrlf=false "$@" >/dev/null 2>&1; }
commit() { G add -A; G commit -m "$1"; }
G init -b main
echo '"version": "1.0.0"' > "$repo/package.json"; echo '## [1.0.0]' > "$repo/CHANGELOG.md"; commit base
G switch -c develop
echo '"version": "1.1.0"' > "$repo/package.json"; echo 'class A {}' > "$repo/A.cs"; commit develop
G switch -c feature
echo doc > "$repo/doc.md"; commit docs

v=check-version-changelog.sh; t=verify-before-pr.sh
check 0 $v PowerShell 'gh pr create --title x'                 # develop's own changes do not count
check 0 $t PowerShell 'gh pr create --title x'
check 2 $v PowerShell '$url = gh pr create --base "main"'      # but they do in a PR to main
check 2 $v Bash       'gh pr create -B main'
check 0 $v PowerShell 'git commit -m "gh pr create --base main"'
echo 'class B {}' > "$repo/B.cs"; commit code
check 2 $t PowerShell 'git push; if ($?) { gh pr create }'     # blocks once per commit
check 0 $t PowerShell 'gh pr create'

[ "$fails" = 0 ] && echo "All hook checks passed" || { echo "$fails failed"; exit 1; }

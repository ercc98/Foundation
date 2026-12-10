---
name: release
description: Prepare a Foundation release - bump package.json version and write the matching CHANGELOG.md entry. Only runs when the user types /release. Also available as /lanzamiento.
---

# Release

1. Find the baseline of the last release and list commits since it. The released state is `origin/main` (run `git fetch origin main` first; use local `main` only if there is no remote). Read its `version` with `git show origin/main:package.json`, not the one in the working tree, which may already hold an unreleased bump. Then take the first that applies:
   - a tag named after that version (`git rev-parse -q --verify refs/tags/<version>`);
   - otherwise the last commit on that base that changed the version line (`git log -1 --format=%H -G'"version"' origin/main -- package.json`);
   - otherwise no baseline: say so and ask the user which commit or date to start from. Never fall back to the full history.
   Tags may be missing or stale (the newest tag can be older than `package.json`), so never trust `git tag` alone.
   Show the baseline (short hash, date, subject) and the commit count, and let the user correct it before going on. List commits with `git log <baseline>..HEAD`.
2. Propose the next version (patch = fixes, minor = new compatible features; a breaking change is only allowed for 2.0 - flag it and ask). Wait for the user to confirm.
3. Write the new top entry in `CHANGELOG.md`, matching the existing format exactly: `## [x.y.z] - DD Month YYYY`, then one tab-indented line per change, in English.
4. Set the same version in `package.json`.
5. Show the diff of both files and STOP. Do not commit, tag or push; the user asks for that separately.
6. Never edit `.meta` files.

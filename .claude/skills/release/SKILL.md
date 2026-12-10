---
name: release
description: Prepare a Foundation release - bump package.json version and write the matching CHANGELOG.md entry. Only runs when the user types /release. Also available as /lanzamiento.
disable-model-invocation: true
---

# Release

1. Find the last version tag (`git tag --sort=-v:refname`) and list commits since it.
2. Propose the next version (patch = fixes, minor = new compatible features; a breaking change is only allowed for 2.0 - flag it and ask). Wait for the user to confirm.
3. Write the new top entry in `CHANGELOG.md`, matching the existing format exactly: `## [x.y.z] - DD Month YYYY`, then one tab-indented line per change, in English.
4. Set the same version in `package.json`.
5. Show the diff of both files and STOP. Do not commit, tag or push; the user asks for that separately.
6. Never edit `.meta` files.

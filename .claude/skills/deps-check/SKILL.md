---
name: deps-check
description: Check the dependencies declared in package.json against what the code actually uses and the versions in the project. Read-only; returns a short report. Also available as /revisar-dependencias.
context: fork
agent: Explore
---

# Dependency check (read-only)

Never edit files. Report only.

1. Read `package.json`: list every entry in `dependencies` with its version, and the declared Unity version.
2. Read the asmdef files (`Runtime` and `Tests`) and list the assembly references.
3. Flag mismatches: a referenced assembly whose package is not declared in `package.json`, or a declared dependency no asmdef or script uses.
4. Look in the parent Unity project's `Packages/manifest.json` and `Packages/packages-lock.json` (if reachable from the package folder) and compare the resolved versions with the declared ones. If they are not reachable, say so.
5. Note dependencies whose API changes a lot between major versions (for example Cinemachine 2 vs 3) so the caller knows to check the docs for that version.

Output, and nothing else: one table with columns Dependency | Declared | Resolved | Used by (asmdef) | Issue, then a short list of recommended actions. Keep it under 30 lines.

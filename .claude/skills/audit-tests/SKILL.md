---
name: audit-tests
description: Audit which Foundation modules lack PlayMode tests and propose test cases. Read-only; returns a short table. Use when asked about test coverage of the package. Also available as /auditar-tests.
context: fork
agent: Explore
---

# Audit PlayMode test coverage (read-only)

Never edit files. Report only.

1. List the module folders under `Runtime/` (including sub-modules such as `Core/Pause`, `Input/Gamepad`).
2. List the test files under `Tests/PlayMode/` and map each to a module by folder name.
3. For every module with no test file, or a test file that covers only part of its public contract, read the module's public types (interfaces and `*Base` classes) and note which public behaviors are untested.
4. Skip modules that are pure data/config (ScriptableObjects without logic) and say so.
5. Propose 3 behavior-level test cases for each gap (what should happen, not internal details). Use `Tests/PlayMode/Input/` as the style model.

Output, and nothing else: one table with columns Module | Status (covered / partial / none / exempt) | Untested behaviors | Proposed cases. Keep it under 40 lines.

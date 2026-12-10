---
name: new-module
description: Scaffold a new Foundation module (IThing + ThingBase + optional SO + PlayMode test) following the package conventions. Use when adding a new reusable module to Runtime/. Also available as /nuevo-modulo.
argument-hint: <ModuleName> <what it does>
---

# New Foundation module

Request: $ARGUMENTS

Ask for (only what the request above does not already say): module name, folder under `Runtime/`, and whether it needs a ScriptableObject config or a static facade. Ask once, then proceed.

## Before writing
- Read `CLAUDE.md` and one comparable module as the style model (`Runtime/Core/Notifications/` for interface + base + static facade, `Runtime/Audio/` for base + SO config).
- Check the module does not already exist or overlap another one. If it does, say so and stop.
- Folder: `Runtime/Core/<Module>/` for cross-game systems; a top-level `Runtime/<Module>/` only for a clearly separate area.

## Steps
1. Create `IThing` (small, focused contract) in the module folder. Split by concern if it serves several roles.
2. Create `ThingBase : MonoBehaviour, IThing` (abstract; `virtual`/`abstract` extension points).
3. If configurable, create a ScriptableObject config with `[CreateAssetMenu]`.
4. If it needs a global entry point, add a static facade over a swappable service (see `SaveService`): `Default`, `SetDefault(...)`, and a null-object default so calls are safe before a manager exists.
5. Namespace = `ErccDev.Foundation.<Module path>`.
6. Match the existing style: terse code, aligned assignments, region banners, short XML summaries, `?.`/null-guard early returns. Do not rewrite into textbook style.
7. Add a PlayMode test under `Tests/PlayMode/<Module>/`, modeled on `Tests/PlayMode/Input/`. Cover the public contract and the null-object default.
8. Never create or edit `.meta` files; Unity generates them.
9. Run the tests with `unity command test run --mode playmode --async-tests true`, then `unity command test status`, and report the real result. If the Editor is closed or you could not run them, say so plainly.

## Rules
- Additive only: never change existing public API (compatibility is required until 2.0).
- Keep dependencies on other modules minimal; no game-specific logic.
- All code, comments and docs in English.
- Do not bump `package.json` or edit `CHANGELOG.md` unless the user asks for a release; remind them an entry is needed.
- Do not commit, and do not work on `main`/`develop`/`development`: if on one, tell the user before changing anything.

## Report
List the files created, the public API in two or three lines, and any decision the user may want to change.

---
name: handoff
description: Write a short handoff file so a new session can continue this work without inheriting the whole conversation. Only runs when the user types /handoff. Also available as /traspaso.
argument-hint: [output path]
disable-model-invocation: true
---

Write a handoff note for the current work, so a fresh session can continue from it.

Output path: $ARGUMENTS
If no path was given, use `HANDOFF.md` at the repository root and remind the user not to commit it.

Rules:
- Maximum 30 lines. If it needs more, it is a chat summary, not a handoff: cut.
- Facts only. No narration of the conversation, no apologies, no praise.
- Overwrite any previous handoff at that path; an old one misleads.

Use exactly these sections:

## Goal
One or two lines: what we are trying to achieve.

## Done
Files created or changed (paths) and what each change is.

## Decisions
Each decision and the reason, one line each. Only choices a new session could undo by mistake.

## Pending
What is left, in order. Mark anything blocked and by what.

## Verify
The exact command or check that proves the work is done (for example the PlayMode tests to run).

## Rules to keep
Only project rules that matter for the pending work (no commits unless asked, never on main/develop, small explained changes, project text in English).

After writing it, do not continue the task. Reply with the path and one line saying how to resume:
"Start a new session and say: read <path> and continue with Pending."

---
name: resume-handoff
description: Resume work in a new session from a handoff file written by /handoff or /traspaso. Only runs when the user types /resume-handoff. Also available as /retomar.
argument-hint: [handoff path]
disable-model-invocation: true
---

Resume the work described in a handoff note.

Handoff path: $ARGUMENTS
If no path was given, use `HANDOFF.md` at the repository root. If the file does not exist, say so and stop; do not guess what the work was.

Do this, in order:

1. Read the handoff file completely.
2. Check that it is still true before relying on it:
   - run `git status --short` and confirm the files listed under Done exist and match the description,
   - if something differs (missing file, extra changes), report the difference instead of silently trusting the note.
3. Reply in at most 8 lines, in the user's language: the Goal, what is already Done, and the first item of Pending as the proposed next step.
4. Respect the "Rules to keep" section and the project memory (no commits unless asked, never on main/develop, small explained changes, project text in English).
5. Do not start the Pending work until the user confirms, unless they already said to continue.
6. Never delete or edit the handoff file; the user decides when it is obsolete.

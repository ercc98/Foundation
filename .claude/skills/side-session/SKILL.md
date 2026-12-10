---
name: side-session
description: Start a separate Claude Code session for a task, with a short self-contained brief. Only runs when the user types /side-session <task>. Also available as /nueva-sesion.
argument-hint: <task for the new session> [fork]
disable-model-invocation: true
---

The user wants the task below handled in its own session, without carrying this conversation's weight.

Task: $ARGUMENTS

Do this, in order:

1. Load the tool first if it is deferred: `ToolSearch` with query `select:mcp__ccd_session__start_session`, alone in its message.
2. Write a short, self-contained brief with only what the new session needs:
   - the goal and what "done" looks like,
   - the exact files or folders involved (paths),
   - decisions already made that it must respect,
   - project rules that matter here (no commits unless asked, never on main/develop, small explained changes, project text in English).
   Do not retell the conversation. Do not include anything the new session can find in `CLAUDE.md` or the memory.
3. Call `mcp__ccd_session__start_session` with `initiation: "user_asked"`, a clear `title`, and `context: "fresh"`.
   Use `context: "fork"` only if the arguments contain the word `fork`.
4. Right before the call, write a bold title line and one sentence saying what the session will do.
5. After it starts, reply with one line linking the session. Do not continue the task here.

If the task is a quick thing (a question, one small edit), say so and ask whether to do it here instead.

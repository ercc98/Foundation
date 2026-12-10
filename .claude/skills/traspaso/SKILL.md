---
name: traspaso
description: Spanish alias of /handoff. Write a handoff file so a new session can continue the work. Only runs when the user types /traspaso.
argument-hint: [output path]
disable-model-invocation: true
---

Run the `handoff` skill (use the Skill tool with `skill: "handoff"`) and pass it these arguments unchanged: $ARGUMENTS

Do not duplicate its steps here. Follow the `handoff` skill exactly. The handoff file stays in English; the chat reply is in the user's language, and the resume hint may name `/retomar`.

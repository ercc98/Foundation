---
name: solid-review
description: Review the current changes against Foundation's SOLID principles and conventions using the solid-reviewer subagent. Only runs when the user types /solid-review. Also available as /revisar-solid.
argument-hint: [branch, path or focus]
disable-model-invocation: true
---

Review the current changes with the `solid-reviewer` subagent.

Focus (optional): $ARGUMENTS

Do this:

1. Use the Agent tool with `subagent_type: "solid-reviewer"`. In the prompt, say what to review: the uncommitted changes (`git diff`) and, if the branch is not main, the branch diff against main. If a focus was given above, restrict the review to it.
2. Do not edit any file and do not commit.
3. Show the agent's findings table as returned, then add at most two lines: how many high/medium/low findings, and the one fix you would do first.
4. If there is nothing to review (no diff), say so and stop.

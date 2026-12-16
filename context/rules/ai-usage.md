# AI usage rules

The team's rules for AI (source of truth; `docs/team-rules.md` links here).
The team must understand everything an agent produces.

## Humans own these, agents only critique

- `docs/contract.md`, ADRs in `docs/adr/`: written by hand. Agents never write or edit
  them unless asked; they answer "what's contradictory or missing?". An ADR an agent
  drafts must be understood and agreed on by the team.
- PR titles and descriptions: written by a human. Do not draft them unless asked.
- Learning code stays human: Godot and C# fundamentals are written by the team.
  AI is for boring or verifiable work: boilerplate, test scaffolding, benchmark scripts.
- User stories: follow [user-stories.md](user-stories.md).

## Keep output small

- One AI answer: max 30 lines, no filler. One `context/` file: about 80 lines, one topic.
  Never split a file on your own; a human asks for splits.
- Docs: short, plain English. No duplicated decisions. Small PRs, no giant diffs.
- Anything AI-generated that goes into the repo gets a pair review before merge.

## Explain-it-back

- Nobody merges what they can't explain in one sentence: write so a teammate can.
- When grilled, the human restates the question; push back when something
  contradicts the contract or the code.

## Scope

v1 is `docs/game-v1.md`; `docs/ideas/` is parked. The team often decides things outside
v1 without Claude. A task outside v1: build it, then ask once "This is outside v1, should
I record the decision?" Touch docs only on yes.

## When to edit `context/`

Only when one of these happens:

1. The user says a decision was made, or asks for a doc update.
2. A human-owned `docs/` file changed (branch or `main`): sync the `context/` file that repeats it.
3. A top-level folder is added, removed or renamed: update `context/map.md`.

Moving, renaming or adding code inside a folder never triggers a doc edit: find code with `rg`.
A doc edit goes in its own `docs:` commit, in the same PR as the code.

## Docs and code disagree

- Human-owned `docs/` file is stale: tell the user, never edit it.
- Docs and code disagree: tell the user right away, both claims with `file:line` and which
  wins. Never silently pick one or record it in a new file. Suggest `/docs-coherence`
  for a full audit (`~/.claude/skills/docs-coherence/SKILL.md` explains the method).

---
name: create-feature
description: Implement one GitHub issue from the DuskTillDawn board, following the repo's rules, v1 scope and architecture. Stops and asks when the issue is out of scope or contradicts itself, the code or the docs.
disable-model-invocation: true
---

# create-feature

Usage: `/create-feature <issue number>`. No number → ask for it. Repo `jobtrek/DuskTillDawn`, board = project 115 (owner `jobtrek`).

## 1. Load the issue

```bash
gh issue view <N> --json number,title,body,labels,state,projectItems,comments
```

- Status on the "DuskTillDawn" project item is not `Ready` → refuse and stop. Say its current status.
- Read every issue it names (`Depends on #N`, links): `gh issue view <M> --json state,title`.

## 2. Read the yardstick

Read `CLAUDE.md` (its "Read before these tasks" table picks the files), `agent_context/README.md`, `docs/game-v1.md`, `docs/contract.md`, and the `architecture/` file for the area touched. Open the code the issue touches.

## 3. Check, then ask

Collect every problem first, then ask them all in one AskUserQuestion call (one question per problem, quote the issue line and the `file:line` it clashes with). Hard stops:

- **Out of scope**: not in `docs/game-v1.md` / `docs/contract.md`, or listed in `docs/ideas/` or game-v1 "Parked ideas". Options: update game-v1, or stop.
- **Contradicts code or docs**: the issue disagrees with the code or `agent_context/`. Options: follow the issue (and fix the doc), follow the doc, or stop.
- **Contradicts itself**: e.g. title says one feature, body another. Options: which one is meant, offer to fix the issue text, or stop.

"Update game-v1" → draft the exact lines and show them; the user pastes or approves. Edit `docs/game-v1.md` yourself only if the user says so (`agent_context/rules/ai-usage.md`).

The issue says "validate with the team" → wait for the user to confirm it was validated, unless they told you to proceed.

The user picks stop → stop. No code.

## 4. Plan, then wait

Show a few phrases on what you will do (logic in `game-core`, what the nodes show), then a list of the files you will create or change, docs included. Add a warning line for soft issues: an open `Depends on` issue, or no "Done when" (then state the done check you will use). Wait for approval.

## 5. Start

1. `git switch main && git pull`, then `git switch -c feat/<slug>` (`fix/<slug>` for a bug).
2. Move the card to In progress:

```bash
ITEM=$(gh project item-list 115 --owner jobtrek --format json -L 1000 -q '.items[]|select(.content.number==<N>)|.id')
gh project item-edit --project-id PVT_kwDOBPiTl84BqICI --id $ITEM --field-id PVTSSF_lADOBPiTl84BqICIzhoggfQ --single-select-option-id 47fc9ee4
```

## 6. Implement

Follow `agent_context/rules/code.md` and the plan. Route sub-tasks through the `CLAUDE.md` table (UI → `create-ui`, Elements → `agent_context/assets/README.md`). Library or engine API → `find-docs` first. Tests only if the issue asks, written first. Never commit.

## 7. Done check

All must hold:

- `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes` pass.
- Every "To do" and "Done when" line of the issue is met, with evidence (`file:line` or command output).
- Every map naming a new or moved thing is updated (`ai-usage.md` "Keep docs in sync"); no `agent_context/` file over 40 lines.

## 8. Report

Checklist from step 7 (ticked), changed files, and what the player can now do. No commit, no PR: the real review happens on the PR with `/game-pr-review`.

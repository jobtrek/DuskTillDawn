---
name: create-feature
description: Implement one GitHub issue from the DuskTillDawn board, following the repo's rules, v1 scope and architecture. Stops and asks when the issue is out of scope or contradicts itself, the code or the docs.
disable-model-invocation: true
---

# create-feature

Usage: `/create-feature <issue number>`. No number → ask for it. Repo `jobtrek/DuskTillDawn`, board = project 115 (owner `jobtrek`).

Two sessions: one plans (steps 0–4) and writes `.claude/plans/<N>.md`. The user runs `/clear`, then a fresh session builds from that file (steps 5–8) without re-reading the docs.

## 0. Plan file or new plan

- `.claude/plans/<N>.md` exists → ask once: build from it, or delete it and replan?
  - **Build**: read only the plan. Run `git diff --stat <plan commit> origin/main -- <plan files>` (after `git fetch`). Any file changed → stop, list them, ask: build anyway or replan. Then go to step 5.
  - **Replan**: delete the file, continue below.
- Planning: working tree not clean (`git status --porcelain`) → refuse, ask the user to commit or stash. Else `git switch main && git pull`.

## 1. Load the issue

```bash
gh issue view <N> --json number,title,body,labels,state,projectItems,comments
```

- Status on the "DuskTillDawn" project item is not `Ready` → refuse and stop. Say its current status.
- Read every issue it names (`Depends on #N`, links): `gh issue view <M> --json state,title`.

## 2. Read the yardstick

Read `CLAUDE.md` (its "Read before these tasks" table picks the files), `docs/game-v1.md` and `docs/contract.md`. Find the code the issue touches with `rg` (folders: `context/map.md`) and open it.

## 3. Check, then ask

Collect every problem first, then ask them all in one AskUserQuestion call (one question per problem, quote the issue line and the `file:line` it clashes with). Hard stops:

- **Outside v1**: not in `docs/game-v1.md` / `docs/contract.md`, or listed in `docs/ideas/` or game-v1 "Parked ideas". The team often decides these without Claude, so this is not a stop. Options: build it and record the decision, build it without docs, or stop.
- **Contradicts code or docs**: the issue disagrees with the code or `context/`. Options: follow the issue (and fix the doc), follow the doc, or stop.
- **Contradicts itself**: e.g. title says one feature, body another. Options: which one is meant, offer to fix the issue text, or stop.

"Update game-v1" → draft the exact lines and show them; the user pastes or approves. Edit `docs/game-v1.md` yourself only if the user says so (`context/rules/ai-usage.md`).

The issue says "validate with the team" → wait for the user to confirm it was validated, unless they told you to proceed.

The user picks stop → stop. No code.

## 4. Plan, then wait

Show a few phrases on what you will do (logic in `game-core`, what the nodes show), then a list of the files you will create or change, docs included. Add a warning line for soft issues: an open `Depends on` issue, or no "Done when" (then state the done check you will use). Wait for approval.

Approved → write `.claude/plans/<N>.md`. The builder reads nothing else, so make it self-contained:

- Issue number, title, branch name, and `git rev-parse HEAD` (the plan commit).
- Per file: path, create or change, the exact change (signatures, signals, where in the file).
- Rules that apply, quoted (from `code.md`, `create-ui` or `create-element` if touched).
- Docs to update (only on a trigger in `ai-usage.md` "When to edit `context/`"; usually none), the done check (every "To do" / "Done when" line), and the commands to run.

Then stop and tell the user: "`/clear`, then `/create-feature <N>`" (switch model with `/model` first if they want). Do not build in this session.

## 5. Start

1. `git switch main && git pull`, then `git switch -c <branch from plan>` (`feat/<slug>`, or `fix/<slug>` for a bug).
2. Move the card to In progress:

```bash
ITEM=$(gh project item-list 115 --owner jobtrek --format json -L 1000 -q '.items[]|select(.content.number==<N>)|.id')
gh project item-edit --project-id PVT_kwDOBPiTl84BqICI --id $ITEM --field-id PVTSSF_lADOBPiTl84BqICIzhoggfQ --single-select-option-id 47fc9ee4
```

## 6. Implement

Follow the plan file; open `context/rules/code.md` only if the plan doesn't cover a case. Route sub-tasks through the `CLAUDE.md` table (UI → `create-ui`, Elements → `create-element`). Library or engine API → `find-docs` first. Tests only if the issue asks, written first. Never commit.

## 7. Done check

All must hold:

- `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes` pass.
- Every "To do" and "Done when" line of the issue is met, with evidence (`file:line` or command output).
- Docs changed only on a trigger in `ai-usage.md` "When to edit `context/`", in their own `docs:` commit.

## 8. Report

Checklist from step 7 (ticked), changed files, and what the player can now do. No commit, no PR: the real review happens on the PR with `/game-pr-review`. Keep `.claude/plans/<N>.md` until the branch is merged; the user deletes it.

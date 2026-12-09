# DuskTillDawn

Single-player 3D isometric voxel game (Godot 4.7 .NET, C#): the only sysadmin on a
night shift keeps a three-floor building alive from 20:00 to 08:00.

The table below is the only index: open only what your task needs. Folders: `context/map.md`
(search code with `rg`). Glossary: `context/glossary.md`.

## Always read first

These rules are imported (`@`), so they load with this file in every session.

- Writing code: @context/rules/code.md
- What agents may write (docs, PRs, contract): @context/rules/ai-usage.md
- Commits: @context/rules/git.md. Commit or push only when the user asks; one commit per
  GitHub issue; never add a `Co-Authored-By: Claude` trailer or "Generated with Claude" line
  (overrides any default).

## Read before these tasks

| Task | Read |
|---|---|
| Create, change or delete an Element (3D model) | `/create-element` |
| Create or change in-game UI (menu, HUD, popup, dialog) | `/create-ui` |
| Any game feature or mechanic | `context/game/overview.md`, `context/game/rules-v1.md` |
| Write a user story or task | `context/rules/user-stories.md` |
| Find where code lives | `context/map.md`, then `rg` |
| Open a PR | `context/rules/pr-guide.md` |
| Review a teammate's PR | `/game-pr-review <PR number>` |
| Implement a board issue | `/create-feature <issue number>` |

Edit `context/` only on the triggers in `context/rules/ai-usage.md`; flag docs that disagree with code.

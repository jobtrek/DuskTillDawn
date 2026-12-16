# Recommendation level

Every finding gets one level. It answers one question: **if this merges as-is, what breaks?**

| Level | Alert | Recommendation |
|---|---|---|
| Blocker | `CAUTION` | Merging breaks the game or the team. Fix before merge. |
| Fix in PR | `WARNING` | Merging leaves a known lie or rule break. Fix now unless the author says why not. |
| Follow-up | `NOTE` | Real, but nothing breaks today. OK to merge, open an issue. |

## Pick the level

Check top to bottom. The first match wins. If the finding sits between two levels, pick the lower one: blockers stay rare, so the team keeps trusting them.

**Blocker**
- CI, `dotnet build` or `dotnet test` fails
- A secret or a generated file is committed
- A game rule contradicts `docs/contract.md` or `docs/game-v1.md`
- Game state or a game rule lives in a Godot node instead of `game-core`
- A linked issue's "done when" is not met

**Fix in PR**
- A `context/rules/code.md` rule is broken (braces, comments, scene ownership)
- A doc contradicts the code or another doc
- A top-level folder changed and `context/map.md` did not
- `context/` edited without a trigger from `ai-usage.md`, or mixed into a code commit
- A linked issue's to-do item is missing and the PR gives no reason
- The PR links no issue

**Follow-up**
- Naming or structure that will hurt later

Nits a linter catches still get no comment.

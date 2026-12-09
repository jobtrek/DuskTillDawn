# game-core refactor: 4 issue drafts

Post them in this order. Each one is a single PR, and the next one starts when it merges.
None of them changes how the game plays.

---

## 1. Rename Challenge to Incident in code

**Goal**
The glossary (`CONTEXT.md`) calls it an Incident and says to avoid "challenge", but the code still says `Challenge`. Rename it so code and glossary use the same word.

**To do**
- Rename `Challenge` → `Incident`, `ChallengeState` → `IncidentState`, `ChallengeSpawner` → `IncidentSpawner`
- Rename the events (`ChallengeLaunched/Succeeded/Failed` → `IncidentLaunched/Succeeded/Failed`) and the `Challenges` property → `Incidents`
- Rename `StoreInstancesOfIncidents` → `IncidentPool`
- Update every usage in `dusk-till-dawn/` (Main, Hud, Dashboard, AdminController…) and `game-core.tests/`
- Rename the test files to match (`ChallengeTests.cs` → `IncidentTests.cs`…)
- Leave `ChallengeLadder` and `DuoGame` alone: issue 2 deletes them

**Docs (agent)**
- Have an agent run a search for `Challenge` / `challenge` in `agent_context/`, `CONTEXT.md` and `.claude/skills/`, and replace it with the new names
- In `agent_context/architecture/game-core.md`, remove the "(legacy name…)" note on the Incident line
- List the human-owned `docs/` files that still say Challenge, so a human can fix them. The agent must not edit those files

**Done when**
`grep -rn "Challenge" game-core dusk-till-dawn --include=*.cs` only finds `ChallengeLadder` and `DuoGame`, and `dotnet build`/`dotnet test` pass.

---

## 2. Delete DuoGame and the Demo run

Depends on #195.

**Goal**
v1 has one player and no Demo run (`docs/game-v1.md`, `docs/contract.md`), and nothing in Godot uses either class. Delete them so there are fewer files to keep track of. Git history still has them.

**To do**
- Delete `game-core/DuoGame.cs` and `game-core.tests/DuoGameTests.cs`
- Delete `game-core/ChallengeLadder.cs` and any tests that cover it

**Docs (agent)**
- Remove the "Demo run" entry from `CONTEXT.md`
- Remove the `DuoGame.cs` and `ChallengeLadder.cs` rows from `agent_context/architecture/game-core.md`
- Search `agent_context/` and `.claude/skills/` for "Duo", "Ladder" and "Demo run", and remove anything that is now stale
- Tell the user that `docs/player-flow/test.md` still mentions the Demo run. The agent must not edit it

**Done when**
Neither class exists anywhere in the repo, and build and tests pass.

---

## 3. Merge SoloGame into Game

Depends on #196.

**Goal**
Once Duo is gone, `SoloGame` is the only kind of `Game`. Merge them into one concrete `Game` class, so there is one less class to understand.

**To do**
- Move `SoloGame`'s rules (`MaxFailures`, lost after 3 failures) into `Game`, and make `Game` non-abstract
- Delete `SoloGame.cs` and move `SoloGameTests.cs` into `GameTests.cs`
- Change `SoloGame` to `Game` in `Main.cs`, `Hud.cs`, `Dashboard.cs` and `AdminController.cs`
- Split the work between the two roots and keep them separate: `GameState` = the night (clock, SLA, world, mail); `Game` = the Incident referee (launch, repair, fail)

**Docs (agent)**
- `agent_context/architecture/game-core.md`: delete the `SoloGame.cs` row. In the `Game.cs` row, say it's the only game mode and is lost after 3 failures. Add one line on the `GameState` / `Game` split
- `agent_context/architecture/where-to-change.md` and `godot-project.md`: change `SoloGame` to `Game`

**Done when**
`SoloGame` no longer exists, the game still ends after 3 missed Incidents, and build and tests pass.

---

## 4. Move game-core files into domain folders

Depends on #197.

**Goal**
39 files sit flat in `game-core/`. Group them by what they are about, so you find a file by its topic. Only the files move: the namespace stays `DuskTillDawn.Core`, so no code changes.

**To do**
- Move the files with `git mv` (it keeps their history):
```
game-core/
├─ GameState.cs, Game.cs     (stay at the root)
├─ Incidents/                Incident + the 9 kinds (Fire, BrokenDisk, PhishingEmail…)
│  └─ Sources/               IncidentSpawner, IncidentPool, ElectricalFaultRisk, LightningDamage, PhishingIncidents
├─ Night/                    NightPlan, NightReport, NightLog, ValueHistory
├─ Tutorial/                 Tutorial, GuidedOverheating
├─ Mail/                     Inbox, Mail
├─ Player/                   PlayerProfile, HeldItem, PointsRule
└─ World/
   ├─ Servers/               Server, ServerHealth, ServerRack, ServerRoom, Certificate
   ├─ Roof/                  SolarArray, SolarPanel, DirtPatch, PanelPiece
   └─ Sky/                   Weather, WeatherSystem, SunPosition, MoonPosition
```
- Mirror the same folders in `game-core.tests/`
- No namespace, class or logic changes in this PR

**Docs (agent)**
- `agent_context/architecture/game-core.md` and `game-core-world.md`: write each file's path with its new folder, and add the folder tree. Split a file if it would go over 40 lines
- `agent_context/architecture/where-to-change.md` and `overview.md`: update every `game-core/` path
- `game-core.md` lists Pending → Running → Succeeded/Failed, but the code also has `Recovering`. Add it
- Run a search for old paths (`game-core/Fire.cs`…) in `agent_context/` and `.claude/skills/`, and fix every match

**Done when**
`game-core/` has only `GameState.cs` and `Game.cs` at its root, the tests are in the same folders, and build, tests and `dotnet format --verify-no-changes` pass.

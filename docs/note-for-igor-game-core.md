# game-core: new architecture (note for Igor)

Hi Igor, while you're away we're reorganising `game-core/`. **Nothing about the gameplay changes.** Only names, files and folders change. Here's what will look different when you're back.

## Why

- 39 files sat flat in `game-core/`, which made it hard to find anything.
- The code said `Challenge`, but the glossary (`context/glossary.md`) says **Incident**.
- Some classes were never used in v1 (`DuoGame`, the Demo run `ChallengeLadder`).

## The 4 changes (one PR each, merged in this order)

1. **Rename to Incident.** `Challenge` becomes `Incident`, `ChallengeState` becomes `IncidentState`, `ChallengeSpawner` becomes `IncidentSpawner` and `StoreInstancesOfIncidents` becomes `IncidentPool`. The events become `IncidentLaunched` / `IncidentSucceeded` / `IncidentFailed`.
2. **Unused code deleted.** `DuoGame` and `ChallengeLadder` are gone: v1 has one player and no Demo run. Git history still has them.
3. **One Game class.** `SoloGame` is merged into `Game`, which is no longer abstract. In Godot scripts, write `Game` wherever you wrote `SoloGame`.
4. **Domain folders.** The files are grouped by what they are about (tree below).

## Where things live now

```
game-core/
├─ GameState.cs   the night: clock, SLA, world, mail
├─ Game.cs        the Incident referee: launch, repair, fail (lost after 3)
├─ Incidents/     Incident + the 9 kinds (Fire, BrokenDisk, PhishingEmail…)
│  └─ Sources/    what launches them: IncidentSpawner, IncidentPool,
│                 ElectricalFaultRisk, LightningDamage, PhishingIncidents
├─ Night/         NightPlan, NightReport, NightLog, ValueHistory
├─ Tutorial/      Tutorial, GuidedOverheating
├─ Mail/          Inbox, Mail
├─ Player/        PlayerProfile, HeldItem, PointsRule
└─ World/
   ├─ Servers/    Server, ServerRack, ServerRoom, Certificate…
   ├─ Roof/       SolarArray, SolarPanel, DirtPatch, PanelPiece
   └─ Sky/        Weather, WeatherSystem, SunPosition, MoonPosition
```

Each domain folder has its own `Tests/` folder (`Incidents/Tests/IncidentTests.cs`). Top-level `Tests/` also holds the test project.

## Rules to remember

- **The namespace doesn't change.** Everything is still in `DuskTillDawn.Core`, so you don't need new `using` lines.
- **There are two roots.** `GameState` = the night and the world. `Game` = the Incidents. Put new state in the one it belongs to.
- **A new Incident** goes in `Incidents/`. The thing that launches it goes in `Incidents/Sources/`.
- **Say "Incident" in code, issues and PRs.** Don't say "challenge".

## If you have a branch open

Rebase it onto `main` after each PR merges. Git follows the moved files (`git mv`). The renames will cause conflicts: fix them by changing the old names to the new ones in the list above.

The agent docs (`agent_context/architecture/game-core.md`, `where-to-change.md`) are updated in the same PR as each change, so they match the code.

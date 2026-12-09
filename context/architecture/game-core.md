# Game core (`game-core/`)

Plain C# class library, namespace `DuskTillDawn.Core`. No Godot types. Holds the
game state and rules so they run and test without the engine.
Two roots, kept apart: `GameState` = the night (clock, SLA, world, mail); `Game` = the Incident referee (launch, repair, fail).
Servers, roof panels, server room, weather and sky: [game-core-world.md](game-core-world.md).
Incidents, spawner, lightning: [game-core-incidents.md](game-core-incidents.md).
Night, player, mail, tutorial: [game-core-night.md](game-core-night.md).

```
game-core/
├─ GameState.cs, Game.cs
├─ Incidents/ (+ Sources/)   Night/   Tutorial/   Mail/   Player/
└─ World/ (Servers/, Roof/, Sky/)
```

| File | Role |
|---|---|
| `GameState.cs` | The single game state: clock, SLA, Heat, Traffic, Disk, Power, Points, `NightStatus`. `Tick(realSeconds)` advances time; `DrainSlaOverTime` turns a per-minute SLA loss into real seconds; the night bonus is paid once at 08:00 |
| `Game.cs` | The only game mode: one player, incidents, failures, solved; lost (and finished) after `MaxFailures` (3) failed incidents. `Tick` moves the players' busy time and the incidents; `Repair` returns whether it fixed something, refuses a busy player, and makes the player busy for `WrongActionBusySeconds` (5 s) when it fixes nothing while an incident runs; `RenewCertificate` is the certificate fix's first step: refused while busy, never a wrong action; `SlaDrainPerMinute` = distinct Clients on broken Servers × `SlaDrainPerClient` (each Client once), plus the flat drain of running ones with no Targets; sets each target's `Server.Status` to Down while it runs, Ok once it is fixed or failed; raises `IncidentLaunched` (Main sends it to `GameState.ReceiveWarning`) |

Built vs v1 ([game/rules-v1.md](../game/rules-v1.md)): 9 incidents, Pending → Running → (Recovering) → Succeeded/Failed; `Main` plays night 1 (`NightPlan`) plus `ElectricalFaultRisk` faults.

## Rules for changes

- New game state or rules go here, never in a Godot node.
- State is changed through methods (`DrainSla`, `LosePoints`, `Tick`), not public setters.
- Godot reads it through `Main.State`.

## Tests

- xUnit tests live in a `Tests/` folder inside each domain folder (`Incidents/Tests/IncidentTests.cs`).
  `GameCore.csproj` skips `**/Tests/**`; `Tests/GameCore.Tests.csproj` builds them. CI runs `dotnet test`.
- Agents do not add tests unless asked ([rules/code.md](../rules/code.md)).
  Existing tests must keep passing.

# Game core (`game-core/`, `game-core.tests/`)

Plain C# class library, namespace `DuskTillDawn.Core`. No Godot types. Holds the
game state and rules so they run and test without the engine.
Servers, roof panels, server room, weather and sky: [game-core-world.md](game-core-world.md).

| File | Role |
|---|---|
| `GameState.cs` | The single game state: clock, SLA, Heat, Traffic, Disk, Power, Points, `NightStatus`. `Tick(realSeconds)` advances time (graphs sample on real time); while `Tutorial.IsRunning` the clock, weather, dust, Mails and `DrainSlaOverTime` (per-minute SLA loss in real seconds) wait; the night bonus is paid once at 08:00 |
| `Challenge.cs` | Abstract Incident (legacy name; the domain term is Incident): alert, `Room`, points, duration (`HasTimeLimit`: false never fails, for the tutorial), Pending → Running → Succeeded/Failed; `SlaDrainPerMinute` (0.2 by default, virtual) is the SLA lost while it runs when it hits no Server; `Hit(servers)` sets its `Targets` |
| `SecurityAttack.cs`, `BrokenDisk.cs`, `OverheatingServer.cs`, `Fire.cs`, `UnpluggedCable.cs`, `PhishingEmail.cs`, `ElectricalFault.cs`, `DamagedSolarPanel.cs`, `ExpiredCertificate.cs` | The nine challenges: each one sets its alert, room, points and the `PlayerAction` that fixes it; `BrokenDisk(rack)` hits one random Server of the `ServerRack`; `ExpiredCertificate(certificate)` expires the `Certificate` and is fixed by `ReloadWebServer` only once it is renewed |
| `ElectricalFaultRisk.cs` | Random Electrical faults, likelier under high power draw; a failed fault launches a Fire |
| `NightLog.cs` | Samples every 30 in-game min and the night result, as CSV |
| `ValueHistory.cs` | The last samples of one value, oldest first; `GameState` keeps one per Monitoring value (`PowerHistory`…`SlaHistory`), sampled every 5 in-game min, 2 in-game hours kept |
| `ChallengeSpawner.cs` | Launches a challenge every interval (default 20 s), kinds in turn, driven by `Tick`; skips a kind still running or that ended less than one interval ago (a Recovering one counts as ended, so new Incidents keep coming); stops when the game is finished. `Main` passes one random-pick kind, so one spawned incident runs at a time (plus at most one Fake e-mail) |
| `ChallengeLadder.cs` | Demo run: Ladder steps from Easy to Hard (`Demo`: Fire 90 s, `SecurityAttack` 75 s, Phishing mail 60 s). Listens to `Game` events: fixed → `StepWon` (UI calls `Continue`), failed → `Lost` (`Start` again). Not wired in Godot yet |
| `NightPlan.cs` | Per night (1 to 5): which challenges can spawn, the spawn interval (180 s down to 75 s) and how many Phishing mails become Fake e-mails; table in `docs/player-flow/challenges.md` §4 |
| `StoreInstancesOfIncidents.cs` | Holds the incident factories and picks one at random (`PickRandom`); optional `Random` for a fixed seed |
| `PlayerProfile.cs` | Name, points (never below 0), held item, busy time after a wrong action (`MakeBusy`, `IsBusy`, `BusySecondsLeft`, `Tick`) |
| `PointsRule.cs` | Points for a challenge: +50 % for a fast repair, −50 % for every player on a failure; `NightBonus` gives +200 plus 1 per SLA % for a won night |
| `Game.cs` | Abstract game: players, challenges, failures, solved. `Tick` moves the players' busy time and the challenges; `Repair` returns whether it fixed something, refuses a busy player, and makes the player busy for `WrongActionBusySeconds` (5 s) when it fixes nothing while a challenge runs; `RenewCertificate` is the certificate fix's first step: refused while busy, never a wrong action; `SlaDrainPerMinute` = distinct Clients on broken Servers × `SlaDrainPerClient` (each Client once), plus the flat drain of running ones with no Targets; sets each target's `Server.Status` to Down while it runs, Ok once it is fixed or failed; raises `ChallengeLaunched` (Main sends it to `GameState.ReceiveWarning`); each mode says when it is lost or finished |
| `SoloGame.cs` | One player; lost after 3 failed challenges |
| `DuoGame.cs` | Two-player race: ends after `ChallengeCount` challenges, `Winner` has the most points (null on a tie). Parked (contract: 1 player), not wired in Godot |
| `Inbox.cs`, `Mail.cs` | News and Phishing schedule (`emails.json`), arrival, read and phishing-report state; `GameState.ReceiveWarning` adds an Incident's Warning mail (`Challenge.Warning`, linked by `Mail.ChallengeId`) |
| `PhishingIncidents.cs` | An arriving Phishing mail launches a `PhishingEmail` (one at a time, `NightPlan.FakeEmails` per night); `Report(mailId)` repairs it and returns the points (Warning → Active after 1/5 of its time → Escalated after 4/5: 24 s and 96 s of the usual 2 min); `SendNow` makes one arrive at once for the Demo run |
| `HeldItem.cs` | What the player carries (one item at a time) |
| `Tutorial.cs`, `GuidedOverheating.cs` | Night 1 guided steps (`TutorialStep`: `Intro` → `GoToComputer` → `GuidedIncident` → `PointsExplained` → `Done`); owned by `GameState.Tutorial` (`playTutorial: true` from `Main`, else it starts at `Done`), a fresh one each night; `CloseIntro`, `OpenComputer` and `ClosePointsPopup` move on only from their own step and raise `StepChanged`; `OpenComputer(game, room)` launches an `OverheatingServer` with no time limit and wraps it in `Guided`, whose `Step` (`CheckMonitoring` → `RestartCooling` → `WaitForCooling` → `RebootServers` → `Done`) comes from the Incident and the room |

Built vs v1 ([game/rules-v1.md](../game/rules-v1.md)): 9 challenges, Pending → Running → Succeeded/Failed; `Main` plays night 1 (`NightPlan`) plus `ElectricalFaultRisk` faults.

## Rules for changes

- New game state or rules go here, never in a Godot node.
- State is changed through methods (`DrainSla`, `LosePoints`, `Tick`), not public setters.
- Godot reads it through `Main.State`.

## Tests

- `game-core.tests/` (xUnit), run by CI with `dotnet test`.
- Agents do not add tests unless asked ([rules/code.md](../rules/code.md)).
  Existing tests must keep passing.

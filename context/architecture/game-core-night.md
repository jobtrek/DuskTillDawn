# Game core: night, player, mail, tutorial (`game-core/`)

The night's plan and record, the player, the inbox and the night 1 tutorial.
Same rules as [game-core.md](game-core.md): no Godot types.

| File | Role |
|---|---|
| `Night/NightLog.cs` | Samples every 30 in-game min and the night result, as CSV |
| `Night/ValueHistory.cs` | The last samples of one value, oldest first; `GameState` keeps one per Monitoring value (`PowerHistory`…`SlaHistory`), sampled every 5 in-game min, 2 in-game hours kept |
| `Night/NightPlan.cs` | Per night (1 to 5): which incidents can spawn, the spawn interval (180 s down to 75 s) and how many Phishing mails become Fake e-mails; table in `docs/player-flow/challenges.md` §4 |
| `Night/NightReport.cs` | The night result shown in the 08:00 report |
| `Player/PlayerProfile.cs` | Name, points (never below 0), held item, busy time after a wrong action (`MakeBusy`, `IsBusy`, `BusySecondsLeft`, `Tick`) |
| `Player/PointsRule.cs` | Points for an incident: +50 % for a fast repair, −50 % for every player on a failure; `NightBonus` gives +200 plus 1 per SLA % for a won night |
| `Player/HeldItem.cs` | What the player carries (one item at a time) |
| `Mail/Inbox.cs`, `Mail/Mail.cs` | News and Phishing schedule (`emails.json`), arrival, read and phishing-report state; `GameState.ReceiveWarning` adds an Incident's Warning mail (`Incident.Warning`, linked by `Mail.IncidentId`) |
| `Tutorial/Tutorial.cs`, `Tutorial/GuidedOverheating.cs` | Night 1 guided steps (`TutorialStep`: `Intro` → `GoToComputer` → `GuidedIncident` → `PointsExplained` → `Done`); owned by `GameState.Tutorial`, a fresh one each night; `CloseIntro`, `OpenComputer` and `ClosePointsPopup` move on only from their own step and raise `StepChanged`; `OpenComputer(game, room)` launches an `OverheatingServer` with no time limit and wraps it in `Guided`, whose `Step` (`CheckMonitoring` → `RestartCooling` → `WaitForCooling` → `RebootServers` → `Done`) comes from the Incident and the room |

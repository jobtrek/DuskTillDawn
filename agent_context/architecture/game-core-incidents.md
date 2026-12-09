# Game core: incidents (`game-core/Incidents/`)

What goes wrong and when it starts. Same rules as [game-core.md](game-core.md): no Godot types.
`Incidents/` = the kinds; `Incidents/Sources/` = what launches them.

| File | Role |
|---|---|
| `Incidents/Incident.cs` | Abstract Incident: alert, `Room`, points, duration (`HasTimeLimit`: false never fails, for the tutorial), Pending → Running → (Recovering) → Succeeded/Failed (Recovering = fixed, waiting for the room to recover, e.g. Overheating); `SlaDrainPerMinute` (0.2 by default, virtual) is the SLA lost while it runs when it hits no Server; `Hit(servers)` sets its `Targets` |
| `Incidents/SecurityAttack.cs`, `BrokenDisk.cs`, `OverheatingServer.cs`, `Fire.cs`, `UnpluggedCable.cs`, `PhishingEmail.cs`, `ElectricalFault.cs`, `DamagedSolarPanel.cs`, `ExpiredCertificate.cs` | The nine incidents: each one sets its alert, room, points and the `PlayerAction` that fixes it; `BrokenDisk(rack)` hits one random Server of the `ServerRack`; `ExpiredCertificate(certificate)` expires the `Certificate` and is fixed by `ReloadWebServer` only once it is renewed |
| `Incidents/Sources/ElectricalFaultRisk.cs` | Random Electrical faults, likelier under high power draw; a failed fault launches a Fire |
| `Incidents/Sources/IncidentSpawner.cs` | Launches an incident every interval (default 20 s), kinds in turn, driven by `Tick`; skips a kind still running or that ended less than one interval ago (a Recovering one counts as ended, so new Incidents keep coming); stops when the game is finished. `Main` passes one random-pick kind, so one spawned incident runs at a time (plus at most one Fake e-mail) |
| `Incidents/Sources/IncidentPool.cs` | Holds the incident factories and picks one at random (`PickRandom`); optional `Random` for a fixed seed |
| `Incidents/Sources/PhishingIncidents.cs` | An arriving Phishing mail launches a `PhishingEmail` (one at a time, `NightPlan.FakeEmails` per night); `Report(mailId)` repairs it and returns the points (Warning → Active after 1/5 of its time → Escalated after 4/5: 24 s and 96 s of the usual 2 min) |
| `Incidents/Sources/LightningDamage.cs` | A strike has a 35 % chance to launch a `DamagedSolarPanel` on a random intact `SolarPanel` (its `Target`), even while other incidents run. A `DamagedSolarPanel` burns (`IsBurning`) and holds 2–4 `PanelPiece`s (`SolarPanels/PanelPiece.cs`: shape, hole spot); `Game.PutOutPanel` (needs the extinguisher held), `Game.PlacePiece` (wrong piece: no penalty), the last piece calls `Game.RepairPanel`. |

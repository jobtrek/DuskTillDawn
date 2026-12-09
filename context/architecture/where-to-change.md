# Where do I change X?

Paths from the repo root. `dtd/` = `dusk-till-dawn/`. Open these first, search only if they miss.

| To change… | Go to |
|---|---|
| Game state, SLA, Disk, points | `game-core/GameState.cs` |
| Heat, battery, Traffic, UPS, Auto-shutdown, Eco Mode (numbers at the top) / Electrical fault chance, fault → Fire | `game-core/World/Servers/ServerRoom.cs` / `game-core/Incidents/Sources/ElectricalFaultRisk.cs` |
| Clock, night/day hours, time speed | `game-core/GameState.cs` (constants at top); debug speed: `scripts/run-fast.sh`; balancing log (`user://night_logs/*.csv`): `game-core/Night/NightLog.cs` |
| Incidents | `game-core/Incidents/Incident.cs`, one file per incident (`Fire.cs`, …); rules in `docs/player-flow/challenges.md`; Servers and Clients they hit: `game-core/World/Servers/` |
| Incident spawn rate / which incident spawns (random order) / per night | `game-core/Incidents/Sources/IncidentSpawner.cs` / `IncidentPool.cs` / `game-core/Night/NightPlan.cs`; current night in `dtd/main/Main.cs` |
| Cooling failure steps (when it counts as fixed: below 32 °C, servers running) | `game-core/Incidents/OverheatingServer.cs` (`IsRecovered`); Recovering state: `game-core/Incidents/Incident.cs`; the tutorial's guided steps: `game-core/Tutorial/GuidedOverheating.cs`; rule in `docs/player-flow/challenges.md` |
| Player name, points, held item, busy time | `game-core/Player/PlayerProfile.cs` |
| Points rule (fast bonus, failure penalty) | `game-core/Player/PointsRule.cs`; rule in `docs/player-flow/challenges.md` |
| Wrong repair action: busy time (5 s), which repairs a busy player cannot do | `game-core/Game.cs` (`WrongActionBusySeconds`, `Repair`, `RenewCertificate`) |
| End of game (lost after 3 failed incidents) | `game-core/Game.cs` (`MaxFailures`) |
| Weather kinds, chances, rain strength, strike rate | `game-core/World/Sky/Weather.cs`, `WeatherSystem.cs`; strike hits a panel: `game-core/Incidents/Sources/LightningDamage.cs` |
| Rain look, light dim, rain sound, lightning flash + thunder | `dtd/main/weather/Rain.cs`, `RainLook.cs` (Inspector values), `RainSound.cs`, `Lightning.cs`, `LightningBolt.cs` (bolt onto the hit panel); sounds in `weather/sounds/` (thunder clips: `thunder_sounds.tres`; sources: `CREDITS.md`) |
| Sun, moon, sky colours | `game-core/World/Sky/SunPosition.cs`, `MoonPosition.cs`; visuals in `dtd/main/Main.cs`, `dtd/main/sky/sky.gdshader` |
| Mail content (schedule, kinds) / inbox rules / Phishing mail → Fake e-mail incident | `dtd/main/mail_ui/emails.json` / `game-core/Mail/Inbox.cs`, `Mail.cs` / `game-core/Incidents/Sources/PhishingIncidents.cs`, `Incidents/PhishingEmail.cs` |
| Any UI: desk computer, Apps, HUD, Dashboard, UI motion | [where-to-change-ui.md](where-to-change-ui.md) |
| Server room rack, E key opens the choice (replace disk, restart cooling, reboot servers) / what each choice does | `dtd/main/rack_choice_ui/` / `dtd/main/disk_repair/DiskRepairSpot.cs`; prompt: `dtd/main/prompt_ui/` |
| Roof solar panels, E key: put out a burning panel, open the Panel view (pieces on a broken panel, dirt on a dirty one) / dust rate, dirt patches, rub time, power cut / broken panel: timer, piece count, hole spots | `dtd/main/solar_repair/PanelRepairSpot.cs` (prompts, soot on the broken panel, dust look), `PanelDamage.cs`, `panel_damage.tscn` (flames, smoke, sparks) / `game-core/World/Roof/SolarPanel.cs`, `DirtPatch.cs` / `game-core/Incidents/DamagedSolarPanel.cs`, `World/Roof/PanelPiece.cs`; slot order = `game-core/World/Roof/SolarArray.cs`, set on `PanelRepairSpot` in `main.tscn` |
| Fire in the server room (flames, smoke) | `dtd/main/fire/FireEffect.cs`, `fire_effect.tscn`; flame positions: `Company/Flame*` in `main.tscn` |
| Pick up / put back the extinguisher (E, Q), put out the fire | `dtd/main/fire/ExtinguisherSpot.cs`, `extinguisher_spot.tscn`; model: `Company/Extinguisher` in `main.tscn`; held item: `game-core/Player/PlayerProfile.cs` |
| Where held items sit on screen | `Player/Camera3D/RightHand` in `dtd/main/main.tscn` |
| Player movement, camera | `dtd/player/Player.cs` |
| Scene tree, what's in the world | `dtd/main/main.tscn` (one owner per scene) |
| Basement / roof geometry, lights | `dtd/levels/basement/`, `dtd/levels/roof/` (`.blend` + scripts) |
| A 3D model (Element) | `game-assets/<tier>/<id>-<Name>/` → read [../assets/README.md](../assets/README.md) |
| Voxel SDK checks and build | `game-assets/sdk/src/voxel_sdk/` |
| CI | `.github/workflows/ci.yml` |
| Words and their meaning | `context/glossary.md` |
| v1 numbers (rates, prices, nights) | `docs/game-v1.md` (human-owned) |

Not found here? Add the row after you find it.

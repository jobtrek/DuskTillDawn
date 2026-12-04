# Game core: world (`game-core/`)

The places and conditions incidents happen in: servers, roof panels, server room, weather, sky.
Same rules as [game-core.md](game-core.md): no Godot types, seeded by `GameState(seed)` where random.

| File | Role |
|---|---|
| `Certificate.cs` | The website's TLS certificate (`GameState.Certificate`): days left, `Expire()` by the Incident, `Renew()` from Admin → Certificates |
| `ServerRoom.cs` | Heat (18–55 °C, zones), battery, Traffic, UPS, Auto-shutdown, Eco Mode; ticked by `Main` during the night |
| `Servers/` | Servers and their Clients: `Server` (name, Client names, load, status), `ServerHealth` (Ok / Warn / Down), `ServerRack` (8 fixed Servers set in code, `PickRandom`; optional `Random`, seeded by `GameState(seed)`) |
| `SolarPanels/` | Roof solar panels: `SolarPanel` (name, `Cleanliness`: `GatherDust` all night at its own rate, dirty below 70 %, then 3–5 `DirtPatch`es; `Rub` wipes one in 0.5 s, clean again only when all are gone; `Output`), `SolarArray` (9 panels PANEL-01..09, `PickRandom`, `PickRandomExcept(broken)`, `GatherDust`, `Output(broken)` = share of the full roof's power, fed to `ServerRoom.Tick`; seeded by `GameState(seed)`), owned by `GameState.SolarPanels`; `Game.RubPanel` rubs one patch (not while Busy or broken), `MakeOneDirty` is the debug dirt (F2), `Game.BrokenPanels` lists the struck ones |
| `SunPosition.cs`, `MoonPosition.cs` | Sky positions from the hour of day |
| `Weather.cs`, `WeatherSystem.cs` | Weather kinds (Clear, Cloudy, Rainy, Storm) and their rain; `GameState.Weather` changes every 120 s by weighted chance, rain blends in slowly; `SkipToNext` is the debug skip (F4). In a Storm, `LightningStruck` fires about every 15 s; `ForceStrike` is the debug strike (F3). `LightningDamage.cs`: a strike has a 35 % chance to launch a `DamagedSolarPanel` on a random intact `SolarPanel` (its `Target`), even while other incidents run. A `DamagedSolarPanel` burns (`IsBurning`) and holds 2–4 `PanelPiece`s (`SolarPanels/PanelPiece.cs`: shape, hole spot); `Game.PutOutPanel` (needs the extinguisher held), `Game.PlacePiece` (wrong piece: no penalty), the last piece calls `Game.RepairPanel`. Storms and lightning are v1; snow, floods and animals are parked to M2 (`docs/game-v1.md`) |

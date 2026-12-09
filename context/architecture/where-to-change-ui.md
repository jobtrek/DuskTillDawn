# Where do I change X? (UI)

Part of [where-to-change.md](where-to-change.md). Paths from the repo root. `dtd/` = `dusk-till-dawn/`.

| To change… | Go to |
|---|---|
| Main menu (Start button) / what Start does; start scene in `dtd/project.godot` | `dtd/main/main_menu_ui/MainMenuApp.cs`, `main_menu.tscn` / `MainMenuController.cs` |
| Night 1 tutorial popup (text, look) / when it shows and closes | `dtd/main/night_intro_ui/night_intro.tscn` (text also in `docs/player-flow/night-1-popup.md`), `NightIntroApp.cs` / `NightIntroController.cs`, `game-core/Tutorial/Tutorial.cs` |
| Tutorial points popup (text, look) / when it shows and closes | `dtd/main/points_popup_ui/points_popup.tscn`, `PointsPopupApp.cs` / `PointsPopupController.cs`, `game-core/Tutorial/Tutorial.cs` |
| Tutorial marker to the computer, the Monitoring icon, the rack and its buttons (look, edge margin, bob) / where it points and its label at each step | `dtd/main/computer_marker_ui/ComputerMarkerApp.cs`, `computer_marker.tscn` / `ComputerMarkerController.cs` |
| Mail window (view) / its logic | `dtd/main/mail_ui/MailApp.cs` / `MailController.cs` |
| Monitoring window (Metrics and Servers tabs, history graph: `HistoryGraph.cs`) / its logic; how much history | `dtd/main/monitor_ui/MonitorApp.cs` / `MonitoringController.cs`; `game-core/GameState.cs` (`SampleEveryInGameMinutes`, `HistoryInGameHours`) |
| Admin window (Certificates: Renew, Reload web server; traffic filter, Power: faulty circuit, Eco Mode, Graceful shutdown, busy countdown after a wrong action) / what each does | `dtd/main/admin_ui/AdminApp.cs` / `AdminController.cs` |
| Desk computer menu, app icons, signals; block reveal | `dtd/main/computer_ui/ComputerMenu.cs`, `computer_menu.tscn`; `BlockReveal.cs` |
| Shared UI motion (hover, App window open, lift-the-map open, Esc close, HUD pop and slide-in, loss/gain tints) | `dtd/main/UiMotion.cs` |
| Rack choice popup (3 buttons, Esc to cancel) | `dtd/main/rack_choice_ui/rack_choice.tscn`, `RackChoice.cs`; shown by `dtd/main/disk_repair/DiskRepairSpot.cs` |
| Panel view (roof panel close-up: sponge, foam/crumb/sparkle effects; piece tray, drag, insert pop, wrong-piece shake; Esc to close) | `dtd/main/panel_view_ui/panel_view.tscn`, `PanelView.cs`, piece and hole shapes: `PieceShape.cs`; textures: `scripts/gen_panel_view_textures.py`; shown by `dtd/main/solar_repair/PanelRepairSpot.cs` |
| "Wrong action: busy N s" wording (admin console, rack, roof panel, extinguisher prompts) | `dtd/main/BusyText.cs` |
| When the computer opens (player nearby, E; emits `ComputerOpened`) | `dtd/main/DetectPlayerNearComputer.cs` |
| Dashboard (HUD panel: points, failures, running and Recovering incidents) | `dtd/main/dashboard_ui/Dashboard.cs`, `dashboard.tscn` |
| HUD: clock, SLA bar, points, banner / night report at 08:00 | `dtd/main/hud_ui/Hud.cs`, `SlaBar.cs`, `hud.tscn` / `dtd/main/night_report_ui/`, `game-core/Night/NightReport.cs`, when: `Main.cs` |
| UI pixel textures | `scripts/gen_computer_ui_textures.py` → `dtd/main/computer_ui/textures/` (HUD: `dtd/main/hud_ui/textures/`; marker arrow: `scripts/gen_marker_texture.py`) |

How to build or review UI: [../gui/README.md](../gui/README.md). Not found here? Add the row after you find it.

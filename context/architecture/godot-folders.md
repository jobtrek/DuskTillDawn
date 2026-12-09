# Godot project folders (`dusk-till-dawn/`)

Runtime flow and the App + Controller pattern: [godot-project.md](godot-project.md).

| Folder | Holds |
|---|---|
| `main/` | `Main.cs`, `main.tscn`, sky shader, `weather/` (rain nodes), UI folders `*_ui/`, shared UI helpers (`UiMotion.cs`, `BusyText.cs`) |
| `main/main_menu_ui/` | Main menu, the start scene (`MainMenuApp`, `MainMenuController`) |
| `main/computer_marker_ui/` | Tutorial waypoint marker: the desk computer, then for the guided Overheating the Monitoring icon, the rack and its buttons (`ComputerMarkerApp`, `ComputerMarkerController`), arrow texture |
| `main/night_intro_ui/` | Night 1 tutorial popup (`NightIntroApp`, `NightIntroController`) |
| `main/points_popup_ui/` | Tutorial points popup after the guided fix (`PointsPopupApp`, `PointsPopupController`) |
| `main/rack_choice_ui/` | Server room rack choice popup (`RackChoice`) |
| `main/panel_view_ui/` | Panel view: rub a dirty roof panel clean or put a broken one's pieces back (`PanelView`, `PieceShape`), glass, dirt, sponge, bubble and sparkle textures |
| `main/computer_ui/` | Desk OS menu, `BlockReveal`, pixel textures |
| `player/` | Player body and camera |
| `levels/<floor>/` | Floor `.blend` files + per-level scripts |
| `assets/` | Building `.blend` files |

UI style rules: [../gui/README.md](../gui/README.md).

# Example: the desk computer

Part of the [GUI guide](README.md).

`dusk-till-dawn/main/computer_ui/` applies the style as a diegetic OS desktop (sunset hills, top bar with live clock, app icons with labels). The desktop theme belongs only to the computer. Other components take the style from it, not the desktop.

| File | Role |
|---|---|
| `computer_menu.tscn` | Backdrop, framed screen, desktop, seven app icons |
| `ComputerMenu.cs` | Clock, open animation and hover (via `UiMotion`), `MailPressed` / `MonitoringPressed` / `HelpPressed` / `AdminPressed` / `ShopPressed` / `TerminalPressed` / `BlackjackPressed` signals |
| `BlockReveal.cs` | Block reveal |
| `../DetectPlayerNearComputer.cs` | Trigger: shows "press E" when the player is in range, opens on E, hides on exit |

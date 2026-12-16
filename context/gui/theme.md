# Lamplight theme

Part of the [GUI guide](README.md). Every 2D UI gets its look from one project theme,
`main/theme/lamplight.tres` (set in `project.godot`): wooden planks, warm paper, dark ink, amber buttons.
Calm by default; only an urgent Incident is loud.

## Use it

Add plain nodes; they are already styled. Never put a colour, font or `StyleBox` in a scene or script:
pick a variation (`theme_type_variation`) or add one to the generator.

| Node | Variations |
|---|---|
| `PanelContainer` | none (small framed panel), `Card`, `AlertRow`, `AlertRowUrgent`, `Sticker`, `Bench` (behind a 3D device), `KeyCap`, `Badge` |
| `Panel` | `BigFrame` (full panels), `Backdrop`, `Sunset`, `Divider`, `Tray`, `AppWindow`, `TitleBar`, `TopBar`, `IconPlate` |
| `Label` | none (20), `SoftLabel` (18), `ValueLabel` (24), `UrgentValueLabel`, `TitleLabel` (36), `GoodLabel`, `BadLabel`, `GoodTitle`, `BadTitle`, `WorldLabel` (straight on the 3D world) |
| `Button` | none, `HeldButton`, `TabButton`, `TabButtonSelected`, `CloseButton`, `MailRow`, `MailRowSelected` |
| Blackjack only | `Felt` (table), `FeltLabel`, `PlayingCard`, `PlayingCardRed`, `PlayingCardBack` |
| Terminal only | `Terminal...`: the one App that stays dark, with a monospace font |

A script that draws by itself reads `UiTheme.Color("good")` (bars, graphs, tints) or
`UiTheme.TerminalColor("host")`. The names are in `lookups()` and `terminal` in the generator.

## Change it

`lamplight.tres` and `main/theme/textures/` are generated, never edited by hand:

1. Edit the palette or a variation in `scripts/gen_ui_theme.py`.
2. Run `python3 scripts/gen_ui_theme.py` from the repo root.
3. Check it in the game.

Text keeps at least 4.5:1 contrast with what is behind it. Bars use `good` / `warn` / `bad`;
text uses the darker `good_ink` / `warn_ink` / `bad_ink`.

## Font

Jersey 15 (SIL Open Font License, `main/theme/fonts/`). Its letters are small for their number:
20 looks like 14 in most fonts. Never go below 16; timers are 20 or more. It has no `●` or `✓`.

## Sky

`Main` (Inspector: Night, Dusk & Dawn) blends the sky and the ambient light: orange dusk at 20:00,
indigo around midnight, pink dawn before 08:00. The sky shows how much of the shift is left.

## First open after a pull

Godot can log `Error loading custom project theme` once, because it loads the theme before it has
imported the new textures. Reopen the project.

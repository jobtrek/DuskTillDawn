# Structure: node tree, anchors, input, signals

Part of the [GUI guide](README.md).

## Standard panel structure

Any full panel (menu, dialog, window, inventory):

```
<Component> (Control, full rect, texture_filter = Nearest)
├── Backdrop (Panel, variation Backdrop)     only for full-screen UI
└── Panel (Control, anchored in % of screen) animated as one piece
    ├── Frame (Panel, variation BigFrame)
    ├── Content (Control, clip_contents, inset 16px or more)
    │   └── ...your component's content...
    └── BlockReveal (mouse_filter = Ignore, last child = on top)
```

- Full-screen UI dims the 3D world with the 60% `Backdrop`. The Panel is the one node the open animation moves.

## Small elements

Interaction prompts ("press E"), toasts and HUD counters:

- No backdrop, no reveal. Keep the text sizes, and the plain `PanelContainer` of the theme.
- Let it fit its content: anchor one corner and set the grow direction, like the HUD and the Dashboard.

## Responsive by anchors

- Place panels with anchors, in percent of the screen. Full panels are sized that way too.
- Pixel offsets only for fixed inner details: an icon size, a bar height.
- The project stretches with `canvas_items` + `expand`.

## Decor ignores input

Overlays drawn on top (reveal blocks, glows, vignettes) set `mouse_filter = Ignore`, so clicks reach the buttons below.

## UI emits, the game decides

- A component exposes a C# `[Signal]` for each action (`MailPressed`, `ClosePressed`...). It never acts on the game world itself.
- Other scripts connect to those signals. The trigger owns showing and hiding (e.g. a zone script like `DetectPlayerNearComputer.cs`), not the UI.

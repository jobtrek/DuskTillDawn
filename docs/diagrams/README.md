# Diagrams

Render with `d2 <file>.d2 out.svg` (or the D2 VS Code extension).

| File | Shows |
|---|---|
| `architecture.d2` | The whole system: asset pipeline, Godot project (Main, spots, UI App + Controller), `game-core` (state, game, spawning, incidents, world), tests. Read it top to bottom. |
| `classes.d2` | The `game-core` classes: `GameState`, `Game`, `Challenge` and its 9 Incidents, spawning, world objects, and how they link. |

Rule of thumb: Godot nodes only show state and forward actions; every rule lives in `game-core`.

Update both files when a class, folder or system is added or moved.

# Map

Top-level folders only. To find a file, class or signal, search with `rg`
(e.g. `rg -l "class MailApp"`, `rg --files -g '*Controller.cs'`), never `grep`.

```
dusk-till-dawn/   Godot 4.7 .NET project: scenes, nodes, UI. Start scene: main/main_menu_ui/
game-core/        Plain C# library: GameState, Game, rules. Tests in each domain's Tests/
game-assets/      Voxel Elements (spec.md + layout.toml) and the voxel SDK (assets/)
scripts/          Dev scripts (run-fast.sh: launch with a sped-up clock)
docs/             Human-owned: contract, game-v1, ADRs, specs. docs/ideas/ is parked
context/          Rules and task guides for agents (this folder)
.claude/skills/   Project skills: create-ui, create-feature, create-element, game-pr-review
.github/          CI (build, test, format on PRs to main), issue templates
```

Update this file only when a top-level folder is added, removed or renamed.

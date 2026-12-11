---
name: create-element
description: Create, change, delete or rename a DuskTillDawn voxel Element (3D model in game-assets/). Use for any task that touches an Element's spec.md, layout.toml or build.py.
---

# create-element

Everything this task needs is in `context/assets/`.

1. Read `context/assets/README.md` (five rules, commands, task table).
2. Open only the file its table names for this task.
3. Run `uv run voxel-sdk check <dir>` (from `game-assets/sdk/`) before `build`; exit 1 means fix first.
4. Building the model in Blender → `/blender-voxel-py`.
5. Done when `check` exits 0 and, if the Element list changed, `uv run voxel-sdk index --check` passes.

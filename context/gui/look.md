# Look: textures and frame

Part of the [GUI guide](README.md).

## Pixel art, always crisp

- Draw textures tiny and scale them up: 16×16 icons, 48×48 frames, ~160×90 backgrounds.
- Set `texture_filter = 1` (Nearest) on the root Control. Children inherit it.
- Every texture is pixel art. Smooth, high-res or vector art breaks the look.
- New textures go in the component's own `textures/` folder.

## Voxel-world material

Panels look like physical blocky objects:

- A frame around a calm fill, both drawn by the [theme](theme.md): a plain `PanelContainer` for small elements, a `Panel` with the `BigFrame` variation for full panels.
- Blocks are lit from the top left: light top and left edges, dark bottom and right edges, notched corners.
- Other materials (metal, stone) are fine when drawn in the same tiny pixel style.

## Colours and text

All of them come from the theme, the backdrop and the reveal blocks included: see [theme.md](theme.md).

---
name: ACFanBlades
id: t2-40
tier: T2
room: Basement
priority: V1
size_cm: 23.44x4.69x23.44
voxels: 15x3x15
grid: S
grain: 0
collider: false
states: one
---

# ACFanBlades

The part of the fan that spins. The game turns it around the y axis through the exact middle of the model (x = 0, half height).
It must look balanced: the same shape after every quarter turn. Four wide blades in a pinwheel, with clear gaps between
them where `FanDebris` gets stuck. One blade has a yellow tip, so the player can see the spin. Round shapes are stepped boxes.

## Parts (tier; cm size + colour key)

- [1] hub: 7.81 x 4.69 x 7.81 cm, chassis
- [1] blades: 7.81 x 1.56 x 7.81 cm, 4 copies, paint_wall
- [2] blade edges: 7.81 x 1.56 x 1.56 cm, 4 copies, trim
- [2] blade roots: 3.12 x 3.12 x 3.12 cm, 4 copies, metal_dark
- [3] hub cap: 4.69 x 1.56 x 4.69 cm, label
- [3] hub bolt: 1.56 x 1.56 x 1.56 cm, chassis_dark
- [3] tip mark: 4.69 x 1.56 x 3.12 cm, warning_yellow

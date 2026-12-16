---
name: ACBreaker
id: t2-42
tier: T2
room: Basement
priority: V1
size_cm: 15.62x32.81x32.81
voxels: 10x21x21
grid: S
grain: 0
collider: false
states:
  On: cover open, lever up, green LED
  Tripped: cover open, lever down with its red flag showing, red LED
  Closed: cover shut over the front, lever hidden, red LED
---

# ACBreaker

The AC's own breaker box. Sits right of the fan in `ACUnit_Open`, front facing -y. The box stays in the same place in all
three States, so the game can swap them. The cover is hinged on the right (+x): open, it sticks out 9 voxels towards the
viewer along that side and never hides the lever. The lever is the thing to click: big, and clearly up or clearly down.
In Closed, the cover lies flat on the front instead: 10 x 1 x 21 voxels, window facing -y.

## Parts (tier; cm size + colour key)

- [1] box: 15.62 x 18.75 x 32.81 cm, chassis
- [1] cover: 1.56 x 14.06 x 32.81 cm, trim
- [2] switch plate: 12.5 x 1.56 x 23.44 cm, chassis_dark
- [2] lever: 6.25 x 3.12 x 7.81 cm, plastic_white
- [2] lever slot: 6.25 x 1.56 x 17.19 cm, rubber
- [2] cover window: 1.56 x 7.81 x 12.5 cm, glass
- [3] hinges: 1.56 x 1.56 x 4.69 cm, 2 copies, metal_dark
- [3] status LED: 3.12 x 1.56 x 3.12 cm, led_green
- [3] tripped flag: 6.25 x 1.56 x 3.12 cm, warning_red
- [3] warning label: 6.25 x 1.56 x 3.12 cm, warning_yellow

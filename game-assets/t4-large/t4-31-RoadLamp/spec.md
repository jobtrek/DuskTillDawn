---
name: RoadLamp
id: t4-31
tier: T4
room: Road
priority: V1
size_cm: 37.5x150x600
voxels: 24x96x384
grid: S
grain: 0
collider: false
states:
  On: lens lit, lamp_warm
  Off: lens unlit, lamp_dark
---

# RoadLamp

A 6 m street lamp, centred on its pole. The arm reaches over the road towards -y. The warm light itself is a Godot light, weaker than the building lights.

## Parts (tier; cm size + colour key)

- [1] concrete base: 37.5 x 37.5 x 18.75 cm, concrete
- [2] base plate: 28.12 x 28.12 x 3.12 cm, trim
- [3] base bolts: 3.12 x 3.12 x 4.69 cm, 4 copies, metal_dark
- [1] lower pole: 15.62 x 15.62 x 281.25 cm, metal_dark
- [2] pole collar: 21.88 x 21.88 x 6.25 cm, trim
- [1] upper pole: 9.38 x 9.38 x 284.38 cm, metal
- [1] arm: 6.25 x 125 x 9.38 cm, metal_dark
- [3] pole cap: 12.5 x 12.5 x 12.5 cm, plastic_black
- [2] lamp head: 25 x 56.25 x 12.5 cm, chassis_dark
- [2] lens: 18.75 x 43.75 x 3.12 cm, lamp_warm
- [3] light sensor: 6.25 x 6.25 x 6.25 cm, glass
- [2] service door: 9.38 x 3.12 x 37.5 cm, chassis
- [3] door lock: 3.12 x 3.12 x 3.12 cm, led_yellow
- [3] number plate: 12.5 x 3.12 x 15.62 cm, label
- [3] number mark: 6.25 x 3.12 x 6.25 cm, label_text

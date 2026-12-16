---
name: NetworkSwitch
id: t2-36
tier: T2
room: Basement
priority: V1
size_cm: 48.4x29.7x4.7
voxels: 62x38x6
grid: F
grain: 0
collider: false
states:
  On: status LEDs green, link LEDs lit
  Off: all LEDs in `led_off`
  Failed: system LED `led_red`, link LEDs off
---
# NetworkSwitch
## Parts (tier; cm size + colour key to fill before first build)
- [1] chassis: 43.8 x 28.9 x 4.7 cm, chassis
- [1] faceplate: 43.8 x 0.8 x 4.7 cm, chassis_dark
- [2] rack ear left: 2.3 x 1.6 x 4.7 cm, metal
- [2] rack ear right: 2.3 x 1.6 x 4.7 cm, metal
- [2] rj45 ports: 1.6 x 1.6 x 1.6 cm, 24 copies, seam
- [2] sfp cages: 2.3 x 1.6 x 2.3 cm, 2 copies, metal
- [3] link leds: 1.6 x 0.8 x 0.8 cm, 12 copies, led_green
- [3] status leds: 1.6 x 0.8 x 0.8 cm, 2 copies, led_green
- [3] ear slots: 0.8 x 0.8 x 1.6 cm, 2 copies, seam
- [3] top vents: 0.8 x 11.7 x 0.8 cm, 16 copies, seam
- [3] label: 9.4 x 5.5 x 0.8 cm, label
- [3] rear fan grilles: 3.9 x 0.8 x 3.9 cm, 3 copies, seam
- [3] rear inlet: 4.7 x 0.8 x 3.1 cm, plastic_black

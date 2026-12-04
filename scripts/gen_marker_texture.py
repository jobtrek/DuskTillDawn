"""Generate the pixel-art arrow for the tutorial waypoint marker (no dependencies).

Run from the repo root:  python3 scripts/gen_marker_texture.py
Writes arrow.png into dusk-till-dawn/main/computer_marker_ui/textures/.
The arrow points up; the marker rotates it in Godot.
"""

from pathlib import Path

from gen_computer_ui_textures import hex_rgba, write_png

OUT = Path(__file__).resolve().parent.parent / "dusk-till-dawn/main/computer_marker_ui/textures"

ARROW = [
    "................",
    ".......##.......",
    "......#yy#......",
    ".....#yyyy#.....",
    "....#yyyyyy#....",
    "...#yyyyyyyy#...",
    "..#yyyyyyyyyy#..",
    ".#yyyyyyyyyyyy#.",
    ".######yy######.",
    "......#yy#......",
    "......#yy#......",
    "......#yy#......",
    "......#yy#......",
    "......#yy#......",
    "......####......",
    "................",
]


def main() -> None:
    colours = {
        ".": (0, 0, 0, 0),
        "#": hex_rgba("0f0f14"),
        "y": hex_rgba("f2c14e"),
    }
    OUT.mkdir(parents=True, exist_ok=True)
    write_png(OUT / "arrow.png", [[colours[c] for c in row] for row in ARROW])


if __name__ == "__main__":
    main()

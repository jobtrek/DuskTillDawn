"""Generate the pixel-art textures of the Panel view (no dependencies).

Run from the repo root:  python3 scripts/gen_panel_view_textures.py
Writes glass.png, dirt.png, sponge.png, bubble.png and sparkle.png into
dusk-till-dawn/main/panel_view_ui/textures/. Godot scales them up with nearest filtering.
"""

from pathlib import Path

from gen_computer_ui_textures import hex_rgba, write_png

OUT = Path(__file__).resolve().parent.parent / "dusk-till-dawn/main/panel_view_ui/textures"

DIRT = [
    "................",
    ".....aaaa.......",
    "...aabbbbaa.....",
    "..abbbcbbbba....",
    "..abbccbbbbaa...",
    ".abbbbbbbcbbba..",
    ".abcbbbbbbbbba..",
    ".abbbbbbccbbbba.",
    "..abbbcbbbbbbba.",
    "..abbbbbbbbcba..",
    "...abbbbcbbbba..",
    "....abbbbbbaa...",
    ".....aabbbba....",
    ".......aaaa.....",
    "................",
    "................",
]

SPONGE = [
    "..##################..",
    ".#GGGGGGGGGGGGGGGGGG#.",
    "#GgGggGgGGgGggGgGGgGd#",
    "#gggggggggggggggggggd#",
    "######################",
    "#llllllllllllllllllly#",
    "#lyyhyyyyyyhyyyyyyyyy#",
    "#yyyyyyhyyyyyyyhhyyyy#",
    "#yhhyyyyyyyyyyyyyyhyo#",
    "#yyyyyyyyyhhyyyyyyyyo#",
    "#yyyyhyyyyyyyyyhyyyyo#",
    "#yyyyyyyyyyyyyyyyyyyo#",
    "#hyyyyyyhyyyyhyyyyhyo#",
    "#oooooooooooooooooooo#",
    ".####################.",
]

BUBBLE = [
    "--###--",
    "-#.ww#-",
    "#...w.#",
    "#.....#",
    "#.....#",
    "-#...#-",
    "--###--",
]

SPARKLE = [
    "...w...",
    "...w...",
    "..www..",
    "wwwyyww",
    "..www..",
    "...w...",
    "...w...",
]


def glass() -> list[list[tuple[int, int, int, int]]]:
    """A 48x32 panel: dark blue cells split by thin grey lines, with a light shine stripe."""
    line = hex_rgba("8a94a6")
    cell = hex_rgba("1d3a6b")
    cell_light = hex_rgba("27508f")
    width, height = 48, 32
    pixels = []
    for y in range(height):
        row = []
        for x in range(width):
            if x % 8 == 0 or y % 8 == 0 or x == width - 1 or y == height - 1:
                row.append(line)
            elif (x + y) % 23 in (0, 1):
                row.append(cell_light)
            else:
                row.append(cell)
        pixels.append(row)
    return pixels


def paint(art: list[str], colours: dict[str, tuple[int, int, int, int]]) -> list[list[tuple[int, int, int, int]]]:
    return [[colours[c] for c in row] for row in art]


def main() -> None:
    dirt_colours = {
        ".": (0, 0, 0, 0),
        "a": hex_rgba("5c4a33", 200),
        "b": hex_rgba("6b5638"),
        "c": hex_rgba("4a3b28"),
    }
    sponge_colours = {
        ".": (0, 0, 0, 0),
        "#": hex_rgba("0f0f14"),
        "l": hex_rgba("ffe08a"),
        "y": hex_rgba("f2c14e"),
        "h": hex_rgba("b8862a"),
        "o": hex_rgba("d39a32"),
        "G": hex_rgba("5fb86a"),
        "g": hex_rgba("3f8f4a"),
        "d": hex_rgba("2c6634"),
    }
    bubble_colours = {
        "-": (0, 0, 0, 0),
        ".": hex_rgba("dff4ff", 90),
        "#": hex_rgba("dff4ff", 230),
        "w": hex_rgba("ffffff"),
    }
    sparkle_colours = {
        ".": (0, 0, 0, 0),
        "w": hex_rgba("ffffff"),
        "y": hex_rgba("fff2a8"),
    }
    OUT.mkdir(parents=True, exist_ok=True)
    write_png(OUT / "glass.png", glass())
    write_png(OUT / "dirt.png", paint(DIRT, dirt_colours))
    write_png(OUT / "sponge.png", paint(SPONGE, sponge_colours))
    write_png(OUT / "bubble.png", paint(BUBBLE, bubble_colours))
    write_png(OUT / "sparkle.png", paint(SPARKLE, sparkle_colours))


if __name__ == "__main__":
    main()

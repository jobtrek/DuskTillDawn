"""Generate the pixel-art textures for the desk computer UI and its playing cards (no dependencies).

Run from the repo root:  python3 scripts/gen_computer_ui_textures.py
Writes PNGs into dusk-till-dawn/main/computer_ui/textures/ and main/blackjack_ui/textures/.
Godot shows them with nearest filtering, so every texel stays a crisp block.
"""

import struct
import zlib
from pathlib import Path

OUT = Path(__file__).resolve().parent.parent / "dusk-till-dawn/main/computer_ui/textures"
CARDS = OUT.parent.parent / "blackjack_ui/textures"


def hex_rgba(h: str, a: int = 255) -> tuple[int, int, int, int]:
    h = h.lstrip("#")
    return int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a


def write_png(path: Path, pixels: list[list[tuple[int, int, int, int]]]) -> None:
    h, w = len(pixels), len(pixels[0])
    raw = b"".join(b"\x00" + b"".join(struct.pack("4B", *p) for p in row) for row in pixels)

    def chunk(tag: bytes, data: bytes) -> bytes:
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))

    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw, 9))
    png += chunk(b"IEND", b"")
    path.write_bytes(png)


def from_ascii(art: str, palette: dict[str, tuple[int, int, int, int]]) -> list[list[tuple[int, int, int, int]]]:
    rows = [r for r in art.strip("\n").split("\n")]
    assert len(rows) == 16 and all(len(r) == 16 for r in rows), "icons must be 16x16"
    return [[palette[c] for c in r] for r in rows]


def upscale(pixels, k: int):
    return [[p for p in row for _ in range(k)] for row in pixels for _ in range(k)]


CLEAR = (0, 0, 0, 0)
INK = hex_rgba("1b1b2a")

MAIL = """
................
................
.............rr.
kkkkkkkkkkkkkrrk
kwgwwwwwwwwwwgwk
kgwgwwwwwwwwgwgk
kwwwgwwwwwwgwwwk
kwwwwgwwwwgwwwwk
kwwwwwgwwgwwwwwk
kwwwwwwggwwwwwwk
kwwwwwwwwwwwwwwk
kwwwwwwwwwwwwwwk
kggggggggggggggk
kkkkkkkkkkkkkkkk
................
................
"""

MONITORING = """
................
.kkkkkkkkkkkkkk.
.kddddddddddddk.
.kddddddddddGdk.
.kdddddddddGddk.
.kddGdddddGdddk.
.kdGdGdddGddddk.
.kGdddGdGdddddk.
.kddddddGdddddk.
.kddddddddddddk.
.kkkkkkkkkkkkkk.
......kssk......
......kssk......
....kkkkkkkk....
................
................
"""

CHAT = """
................
..kkkkkkkkkkkk..
.kttttttttttttk.
.kttttttwtttttk.
.ktttttwwwttttk.
.kttttwwwwwtttk.
.ktttttwwwttttk.
.kttttttwtttttk.
.kttttttttttttk.
..kkkkttkkkkkk..
.....ktk........
.....kk.........
................
................
................
................
"""

ADMIN = """
................
.kkkkkkkkkkkkkk.
.kbbbbbbbbbbbbk.
.kbbbbbbbbbbbbk.
.kkkkkkkkkkkkkk.
.krrrkrrrrkrrrk.
.krrrkrrrrkrrrk.
.kkkkkkkkkkkkkk.
.krrkrrrrkrrrrk.
.krrkrrrrkrrrrk.
.kkkkkkkkkkkkkk.
.krrrkrrrrkrrrk.
.krrrkrrrrkrrrk.
.kkkkkkkkkkkkkk.
................
................
"""


BLACKJACK = """
................
..kkkkkkkkk.....
..kwwwwwwwk.....
..kwrwwwwwkkkkk.
..kwwwwwwwkbbbk.
..kwwrwrwwkbwbk.
..kwrrrrrwkbbbk.
..kwrrrrrwkbwbk.
..kwwrrrwwkbbbk.
..kwwwrwwwkbwbk.
..kwwwwwwwkbbbk.
..kwwwwwrwkbwbk.
..kwwwwwwwkbbbk.
..kkkkkkkkkbbbk.
..........kkkkk.
................
"""


RED, BLACK = hex_rgba("a8321f"), hex_rgba("4a2f1d")
SUITS = {
    "hearts": (RED, ["..##.##..", ".#######.", "#########", "#########", ".#######.", "..#####..", "...###...", "....#...."]),
    "diamonds": (RED, ["....#....", "...###...", "..#####..", ".#######.", ".#######.", "..#####..", "...###...", "....#...."]),
    "spades": (BLACK, ["....#....", "...###...", "..#####..", ".#######.", "#########", "#########", "..#.#.#..", "...###..."]),
    "clubs": (BLACK, ["...###...", "...###...", "...###...", ".###.###.", "#########", ".###.###.", "....#....", "...###..."]),
}


def suits() -> None:
    for name, (color, rows) in SUITS.items():
        write_png(CARDS / f"suit_{name}.png", [[color if c == "#" else CLEAR for c in row] for row in rows])


def icons() -> None:
    base = {".": CLEAR, "k": INK}
    write_png(OUT / "icon_mail.png", from_ascii(MAIL, {
        **base, "w": hex_rgba("f4f1e8"), "g": hex_rgba("b9b4c7"), "r": hex_rgba("e0304a"),
    }))
    write_png(OUT / "icon_monitoring.png", from_ascii(MONITORING, {
        **base, "d": hex_rgba("0d1f14"), "G": hex_rgba("3cff6e"), "s": hex_rgba("8a8f9c"),
    }))
    write_png(OUT / "icon_chat.png", from_ascii(CHAT, {
        **base, "t": hex_rgba("10a37f"), "w": hex_rgba("ffffff"),
    }))
    write_png(OUT / "icon_admin.png", from_ascii(ADMIN, {
        **base, "b": hex_rgba("5278bf"), "r": hex_rgba("c4553a"),
    }))
    write_png(OUT / "icon_blackjack.png", from_ascii(BLACKJACK, {
        **base, "w": hex_rgba("f4f1e8"), "r": hex_rgba("e0304a"), "b": hex_rgba("2f6b3f"),
    }))


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    CARDS.mkdir(parents=True, exist_ok=True)
    icons()
    suits()
    print(f"wrote textures to {OUT} and {CARDS}")

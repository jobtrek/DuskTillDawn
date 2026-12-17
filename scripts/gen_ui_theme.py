"""Generate the Lamplight UI theme: the .tres and its pixel-art textures (no dependencies).

Run from the repo root:  python3 scripts/gen_ui_theme.py
Writes lamplight.tres and textures/ into dusk-till-dawn/main/theme/.
How to use it and what each variation is for: context/gui/theme.md.
"""

from pathlib import Path

from gen_computer_ui_textures import CLEAR, hex_rgba, upscale, write_png

OUT = Path(__file__).resolve().parent.parent / "dusk-till-dawn/main/theme"
TILE = 12
MONO = '"JetBrainsMono Nerd Font Mono", "JetBrains Mono", "Menlo", "Consolas", "DejaVu Sans Mono", "monospace"'

# A frame is a list of rings from the outside in, each lit from the top left: (light side, dark side).
LAMPLIGHT = {
    "ink": "4a2f1d", "soft": "7a5233", "paper": "f6e3bd", "row": "fff3d6", "shade": "dcbf8c",
    "edge": "3b2413", "accent": "f2b04a", "accent_hi": "ffd27f", "accent_lo": "c98227", "on_accent": "3b2413",
    "good": "5c8529", "warn": "e0902a", "bad": "c23f28", "bar_empty": "dcbf8c",
    "good_ink": "4b6b22", "warn_ink": "8a4f0c", "bad_ink": "a8321f",
    "urgent": "f2a08a", "urgent_edge": "a8321f", "urgent_ink": "7d1d10", "urgent_shade": (1, 0.84, 0.8),
    # Multiplied with the dark ink, so it needs values above 1 to turn it red or green.
    "loss_tint": (2.3, 1.05, 1.05), "gain_tint": (1, 2.3, 1.15),
    "felt": "4a6338", "felt_edge": "35492a", "card_back": "a9683a",
    "reveal": "7a4526", "backdrop": ("3b2413", 0.6), "bench": "6b4329", "tray": "ead6ab",
    "frame": [("3b2413", "3b2413"), ("cf8d54", "7a4526"), ("a9683a", "a9683a"), ("7a4526", "7a4526"), ("fff6df", "dcbf8c")],
    "sky": ["f7a65a", "f9c27a", "fbdc9d"], "sun": "fff1c2", "hills": ["c9734a", "97503c", "643430"],
    "terminal": {
        "base": "2a1a10", "bar": "1c110a", "border": "a9683a", "selection": "5a3c26", "caret": "ffd27f",
        "text": "f3dfbd", "muted": "ad9373", "good": "b5cc6a", "bad": "f58f70",
        "host": "f2b04a", "option": "8fc7a8", "argument": "e8c39e", "path": "ffd27f",
    },
}

HILLS = [
    [58, 56, 53, 50, 52, 55, 58, 60, 57, 54, 51, 53, 56, 59, 57, 55],
    [66, 63, 61, 63, 66, 69, 71, 69, 66, 63, 61, 60, 62, 65, 68, 70],
    [78, 76, 75, 77, 79, 80, 78, 76, 74, 73, 75, 77, 79, 78, 76, 75],
]


def block(rings, fill, texel):
    """A square voxel block with notched corners, used as a nine-patch."""
    last = TILE - 1
    px = [[hex_rgba(fill)] * TILE for _ in range(TILE)]
    for y in range(TILE):
        for x in range(TILE):
            ring = min(x, y, last - x, last - y)
            if ring < len(rings):
                px[y][x] = hex_rgba(rings[ring][0 if min(x, y) == ring else 1])
    for x, y in ((0, 0), (last, 0), (0, last), (last, last)):
        px[y][x] = CLEAR
    return upscale(px, texel)


def sunset(p):
    """160x90 voxel hills under a low sun: the desktop wallpaper and the main menu background."""
    width, height = 160, 90
    px = []
    for y in range(height):
        band = 0 if y < 26 else 1 if y < 46 else 2
        px.append([hex_rgba(p["sky"][band])] * width)
    for y in range(34, 62):
        for x in range(98, 126):
            from_side, from_top = min(x - 98, 125 - x), min(y - 34, 61 - y)
            if from_side + from_top >= 6:
                px[y][x] = hex_rgba(p["sun"])
    for colour, tops in zip(p["hills"], HILLS):
        for x in range(width):
            for y in range(tops[x // 10], height):
                px[y][x] = hex_rgba(colour)
    return px


def color(value, alpha=1.0):
    if isinstance(value, str):
        value = tuple(int(value[i:i + 2], 16) / 255 for i in (0, 2, 4))
    return "Color(" + ", ".join(f"{c:.3f}" for c in value) + f", {alpha:g})"


class Theme:
    """Collects resources and items, then prints them in Godot's .tres order."""

    def __init__(self, p):
        self.p = p
        self.ext, self.sub, self.items = [], [], {}

    def texture(self, name, pixels):
        path = f"{name}.png"
        write_png(OUT / "textures" / path, pixels)
        self.ext.append(f'[ext_resource type="Texture2D" path="res://main/theme/textures/{path}" id="{name}"]')
        return name

    def style(self, kind, name, **props):
        lines = "\n".join(f"{k} = {v}" for k, v in props.items())
        self.sub.append(f'[sub_resource type="{kind}" id="{name}"]\n{lines}'.rstrip())
        return f'SubResource("{name}")'

    @staticmethod
    def margins(prefix, left, top, right, bottom):
        return {f"{prefix}_margin_{side}": f"{v}.0"
                for side, v in (("left", left), ("top", top), ("right", right), ("bottom", bottom))}

    def nine_patch(self, name, texture, border, margin, **extra):
        return self.style("StyleBoxTexture", name, **self.margins("content", *margin),
                          texture=f'ExtResource("{texture}")', **self.margins("texture", *[border] * 4), **extra)

    def flat(self, name, bg, margin=(0, 0, 0, 0), alpha=1.0, **extra):
        return self.style("StyleBoxFlat", name, **self.margins("content", *margin),
                          bg_color=color(bg, alpha), anti_aliasing="false", **extra)

    def empty(self, name, margin=(0, 0, 0, 0)):
        return self.style("StyleBoxEmpty", name, **self.margins("content", *margin))

    def set(self, type_name, base=None, **items):
        if base:
            self.items[f"{type_name}/base_type"] = f'&"{base}"'
        for key, value in items.items():
            group, item = key.split("__")
            self.items[f"{type_name}/{group}/{item}"] = value

    def label(self, name, size, ink, **extra):
        self.set(name, "Label", colors__font_color=color(ink), font_sizes__font_size=size, **extra)

    def button(self, name, base, ink, normal, pressed=None, disabled=None, size=None, hover=None):
        items = {f"colors__font_{s}color": color(ink) for s in ("", "focus_", "hover_", "hover_pressed_", "pressed_")}
        items["colors__font_disabled_color"] = color(ink, 0.5)
        if size:
            items["font_sizes__font_size"] = size
        self.set(name, base, **items, styles__normal=normal, styles__hover=hover or normal,
                 styles__pressed=pressed or normal, styles__disabled=disabled or normal, styles__focus=self.none)

    def build(self):
        p = self.p
        self.none = self.empty("none")
        self.frames()
        self.text()
        self.buttons()
        self.computer()
        self.blackjack()
        self.terminal()
        self.lookups()
        return self.print()

    def frames(self):
        p = self.p
        small, big = 2, 3
        self.texture("frame", block(p["frame"], p["paper"], small))
        self.texture("big_frame", block(p["frame"], p["paper"], big))
        border = len(p["frame"]) * small
        frame = self.nine_patch("frame", "frame", border, (border + 10, border + 4, border + 10, border + 4))
        self.set("PanelContainer", styles__panel=frame)
        self.set("BigFrame", "Panel", styles__panel=self.nine_patch("big_frame", "big_frame", len(p["frame"]) * big, (0, 0, 0, 0)))
        self.set("Backdrop", "Panel", styles__panel=self.flat("backdrop", p["backdrop"][0], alpha=p["backdrop"][1]))
        self.set("Bench", "PanelContainer", styles__panel=self.flat("bench", p["bench"]))
        self.set("Tray", "Panel", styles__panel=self.flat("tray", p["tray"]))
        self.set("Sticker", "PanelContainer", styles__panel=self.flat(
            "sticker", p["row"], (12, 10, 12, 10), border_width_left=3, border_width_top=3, border_width_right=3,
            border_width_bottom=3, border_color=color(p["accent"])))

        self.set("Divider", "Panel", styles__panel=self.flat("line", p["shade"]))
        for name, fill, edge in (("Card", "row", "shade"), ("AlertRow", "row", "shade"), ("AlertRowUrgent", "urgent", "urgent_edge")):
            self.set(name, "PanelContainer", styles__panel=self.flat(
                name, p[fill], (12, 5, 12, 8), border_width_bottom=3, border_color=color(p[edge])))

        self.texture("sunset", sunset(p))
        self.set("Sunset", "Panel", styles__panel=self.style("StyleBoxTexture", "sunset", texture='ExtResource("sunset")'))

    def text(self):
        p = self.p
        self.set("Label", colors__font_color=color(p["ink"]))
        self.label("SoftLabel", 18, p["soft"])
        self.label("ValueLabel", 24, p["ink"])
        self.label("UrgentValueLabel", 24, p["urgent_ink"])
        self.label("TitleLabel", 36, p["ink"])
        self.label("GoodLabel", 20, p["good_ink"])
        self.label("BadLabel", 20, p["bad_ink"])
        self.label("GoodTitle", 32, p["good_ink"])
        self.label("BadTitle", 32, p["bad_ink"])
        # Straight on the 3D world, so it brings its own shadow and stays light.
        self.label("WorldLabel", 20, "fff3d6", colors__font_shadow_color=color("000000", 0.85),
                   constants__shadow_offset_x=2, constants__shadow_offset_y=2)

    def buttons(self):
        p = self.p
        raised = [(p["edge"], p["edge"]), (p["accent_hi"], p["accent_lo"])]
        sunk = [raised[0], raised[1][::-1]]
        self.texture("button", block(raised, p["accent"], 2))
        self.texture("button_pressed", block(sunk, p["accent_lo"], 2))
        normal = self.nine_patch("button", "button", 4, (18, 6, 18, 8))
        pressed = self.nine_patch("button_pressed", "button_pressed", 4, (18, 8, 18, 6))
        disabled = self.nine_patch("button_disabled", "button", 4, (18, 6, 18, 8),
                                   modulate_color="Color(1, 1, 1, 0.5)")
        self.button("Button", None, p["on_accent"], normal, pressed, disabled)
        self.button("HeldButton", "Button", p["on_accent"], pressed)
        self.set("KeyCap", "PanelContainer", styles__panel=self.nine_patch("key", "button", 4, (12, 1, 12, 3)))
        self.label("KeyLabel", 24, p["on_accent"])

    def computer(self):
        p = self.p
        self.texture("window", block(p["frame"][:1] + p["frame"][-1:], p["paper"], 2))
        self.set("AppWindow", "Panel", styles__panel=self.nine_patch("window", "window", 4, (0, 0, 0, 0)))
        self.set("IconPlate", "Panel", styles__panel='SubResource("window")')
        self.set("TopBar", "Panel", styles__panel=self.flat("top_bar", p["paper"]))
        self.set("TitleBar", "Panel", styles__panel=self.flat("title_bar", p["accent"]))
        self.label("TitleBarLabel", 22, p["on_accent"])
        self.button("CloseButton", "Button", p["on_accent"], self.flat("close", p["accent_hi"]), size=20)
        self.label("IconLabel", 18, p["ink"], styles__normal=self.flat("icon_label", p["paper"], (6, 0, 6, 0)))
        self.label("SideTab", 20, p["ink"], styles__normal=self.flat("side_tab", p["row"], (12, 7, 12, 7)))
        self.button("TabButton", "Button", p["soft"], self.flat("tab", p["tray"], (14, 5, 14, 5)))
        self.button("TabButtonSelected", "Button", p["on_accent"], self.flat("tab_on", p["accent"], (14, 5, 14, 5)))
        line = {"border_width_bottom": 2, "border_color": color(p["shade"])}
        lit = self.flat("mail_hover", p["accent_hi"], **line)
        self.button("MailRow", "Button", p["ink"], self.flat("mail", p["paper"], **line), hover=lit)
        self.button("MailRowSelected", "Button", p["ink"], self.flat("mail_on", p["row"], **line), hover=lit)
        self.set("Badge", "PanelContainer", styles__panel=self.flat("badge", "b8331f", (6, 0, 6, 0)))
        self.label("BadgeLabel", 18, "ffffff")

    def blackjack(self):
        p = self.p
        self.set("Felt", "PanelContainer", styles__panel=self.flat(
            "felt", p["felt"], (16, 12, 16, 12), border_width_left=4, border_width_top=4, border_width_right=4,
            border_width_bottom=4, border_color=color(p["felt_edge"])))
        self.label("FeltLabel", 20, p["row"])
        # The rank sits at the top; the suit picture takes the room below it.
        self.texture("card", block(p["frame"][:1] + p["frame"][-1:], p["row"], 2))
        self.texture("card_back", block([p["frame"][0], p["frame"][1], (p["shade"], p["shade"])], p["card_back"], 2))
        face = self.nine_patch("card", "card", 4, (4, 8, 4, 4))
        self.label("PlayingCard", 28, p["ink"], styles__normal=face)
        self.label("PlayingCardRed", 28, p["bad_ink"], styles__normal=face)
        self.label("PlayingCardBack", 28, p["ink"], styles__normal=self.nine_patch("card_back", "card_back", 6, (4, 8, 4, 4)))

    def terminal(self):
        t = self.p["terminal"]
        mono = self.style("SystemFont", "mono", font_names=f"PackedStringArray({MONO})")
        bold = self.style("SystemFont", "mono_bold", font_names=f"PackedStringArray({MONO})", font_weight=700)
        self.set("TerminalWindow", "Panel", styles__panel=self.flat(
            "terminal", t["base"], border_width_left=3, border_width_top=3, border_width_right=3,
            border_width_bottom=3, border_color=color(t["border"])))
        self.set("TerminalBar", "Panel", styles__panel=self.flat("terminal_bar", t["bar"]))
        self.label("TerminalTab", 15, t["bar"], fonts__font=bold,
                   styles__normal=self.flat("terminal_tab", t["host"], (6, 0, 6, 0)))
        self.button("TerminalClose", "Button", t["bar"], self.flat("terminal_close", t["bad"]), size=20)
        self.label("TerminalSymbol", 16, t["good"], fonts__font=bold)
        self.label("TerminalSymbolFailed", 16, t["bad"], fonts__font=bold)
        self.label("TerminalBusy", 16, t["bad"], fonts__font=mono)
        self.set("TerminalText", "RichTextLabel", colors__default_color=color(t["text"]),
                 fonts__normal_font=mono, fonts__bold_font=bold,
                 font_sizes__normal_font_size=16, font_sizes__bold_font_size=16)
        self.set("TerminalInput", "TextEdit", colors__font_color=color(t["text"]),
                 colors__font_readonly_color=color(t["text"]), colors__caret_color=color(t["caret"]),
                 colors__selection_color=color(t["selection"]), constants__line_spacing=0, fonts__font=mono,
                 font_sizes__font_size=16, styles__normal=self.none, styles__focus=self.none, styles__read_only=self.none)
        self.set("Terminal", **{f"colors__{k}": color(v) for k, v in t.items()})

    def lookups(self):
        """Colours that scripts read through UiTheme.Color: bars, graphs, tints and the block reveal."""
        names = ["good", "warn", "bad", "good_ink", "warn_ink", "bad_ink", "ink", "soft", "bar_empty", "reveal",
                 "loss_tint", "gain_tint", "urgent_shade"]
        self.set("Ui", **{f"colors__{n}": color(self.p[n]) for n in names})

    def print(self):
        head = ['[gd_resource type="Theme" format=3]', "",
                '[ext_resource type="FontFile" path="res://main/theme/fonts/Jersey15-Regular.ttf" id="font"]', *self.ext]
        body = ["[resource]", 'default_font = ExtResource("font")', "default_font_size = 20"]
        body += [f"{k} = {v}" for k, v in sorted(self.items.items())]
        return "\n".join(head) + "\n\n" + "\n\n".join(self.sub) + "\n\n" + "\n".join(body) + "\n"


if __name__ == "__main__":
    (OUT / "textures").mkdir(parents=True, exist_ok=True)
    (OUT / "lamplight.tres").write_text(Theme(LAMPLIGHT).build())
    print(f"wrote the theme to {OUT}")

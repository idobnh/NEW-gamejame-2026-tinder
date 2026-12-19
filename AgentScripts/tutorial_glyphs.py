"""
The wordless tutorial's pictogram glyphs (Cupid's ladder): =, ≠, ≈ (some shapes in common), ✓, ✗,
a down arrow, a level-drop chevron, a little card (its frame, and its portrait window that takes the
card's colour: the colour swatch), a broken patience bar (a bad match's lost seconds) and a ring (the
ripple of a tap). Drawn as thick white strokes with the dark outline the
artists' art uses, so they tint in Unity (the white takes the tint, the outline stays dark) and read
as pictures, not letters. Run from the project root: python3 AgentScripts/tutorial_glyphs.py
Writes Assets/Art/Tutorial/Glyphs/*.png (256 px, drawn at 4x and scaled down for smooth edges).
"""
import math
import os

from PIL import Image, ImageDraw

OUT = "Assets/Art/Tutorial/Glyphs"
SIZE = 256
SS = 4  # supersampling
INK = (29, 27, 29, 255)  # the art's dark outline
WHITE = (255, 255, 255, 255)
STROKE = 34  # white stroke width at 256 px
OUTLINE = 9  # dark border round it


def canvas():
    return Image.new("RGBA", (SIZE * SS, SIZE * SS), (0, 0, 0, 0))


def s(v):
    return v * SS


def line(draw, points, width, colour):
    pts = [(s(x), s(y)) for x, y in points]
    draw.line(pts, fill=colour, width=s(width), joint="curve")
    r = s(width) / 2
    for x, y in pts:  # round caps and joints
        draw.ellipse((x - r, y - r, x + r, y + r), fill=colour)


def strokes(paths):
    """Every path outlined first, then filled, so crossings merge into one shape."""
    image = canvas()
    draw = ImageDraw.Draw(image)
    for path in paths:
        line(draw, path, STROKE + 2 * OUTLINE, INK)
    for path in paths:
        line(draw, path, STROKE, WHITE)
    return image


def polygon(points):
    image = canvas()
    draw = ImageDraw.Draw(image)
    pts = [(s(x), s(y)) for x, y in points]
    # Outline: the polygon drawn fat (its edges as thick lines), then the white inside.
    draw.polygon(pts, fill=INK)
    for a, b in zip(pts, pts[1:] + pts[:1]):
        draw.line([a, b], fill=INK, width=s(OUTLINE * 2))
        r = s(OUTLINE)
        draw.ellipse((a[0] - r, a[1] - r, a[0] + r, a[1] + r), fill=INK)
    inner = shrink(points, OUTLINE * 0.9)
    draw.polygon([(s(x), s(y)) for x, y in inner], fill=WHITE)
    return image


def shrink(points, by):
    cx = sum(p[0] for p in points) / len(points)
    cy = sum(p[1] for p in points) / len(points)
    out = []
    for x, y in points:
        dx, dy = x - cx, y - cy
        d = math.hypot(dx, dy)
        k = max(d - by * 1.6, 0) / d if d else 0
        out.append((cx + dx * k, cy + dy * k))
    return out


def outlined(shapes):
    """Filled polygons with the dark outline round them: every outline first, then every fill."""
    image = canvas()
    draw = ImageDraw.Draw(image)
    for points in shapes:
        pts = [(s(x), s(y)) for x, y in points]
        draw.polygon(pts, fill=INK)
        r = s(OUTLINE)
        for a, b in zip(pts, pts[1:] + pts[:1]):
            draw.line([a, b], fill=INK, width=s(OUTLINE * 2))
            draw.ellipse((a[0] - r, a[1] - r, a[0] + r, a[1] + r), fill=INK)
    for points in shapes:
        draw.polygon([(s(x), s(y)) for x, y in points], fill=WHITE)
    return image


def rounded(x0, y0, x1, y1, r, steps=10):
    """A rounded rectangle's outline as points."""
    pts = []
    for cx, cy, start in ((x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)):
        for i in range(steps + 1):
            a = math.radians(start + 90 * i / steps)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


# The little card: the same box as a card (portrait-shaped), its window where the portrait's
# coloured backdrop is. Both glyphs share the canvas, so drawn at one place and size they line up.
CARD = (52, 28, 204, 228)
WINDOW = (66, 42, 190, 170)


def card_frame():
    return outlined([rounded(*CARD, 20)])


def card_window():
    return outlined([rounded(*WINDOW, 12)])


def rotate(points, degrees, about):
    a = math.radians(degrees)
    cx, cy = about
    return [(cx + (x - cx) * math.cos(a) - (y - cy) * math.sin(a), cy + (x - cx) * math.sin(a) + (y - cy) * math.cos(a)) for x, y in points]


def broken_bar():
    """A patience bar with its right end broken off: the jagged piece has dropped and tilted."""
    top, bottom = 88, 136
    left_end = [(40 + 24 * math.cos(math.radians(a)), 112 + 24 * math.sin(math.radians(a))) for a in range(90, 271, 15)]
    jag = [(156, top), (146, 100), (160, 112), (148, 124), (158, bottom)]
    bar = left_end + jag
    chunk = [(156 + 18, top)] + [(216 + 24 * math.cos(math.radians(a)), 112 + 24 * math.sin(math.radians(a))) for a in range(-90, 91, 15)] \
        + [(158 + 18, bottom), (148 + 18, 124), (160 + 18, 112), (146 + 18, 100)]
    chunk = [(x, y + 52) for x, y in rotate(chunk, 16, (196, 112))]
    return outlined([bar, chunk])


def ring():
    steps = 48
    return strokes([[(128 + 92 * math.cos(2 * math.pi * i / steps), 128 + 92 * math.sin(2 * math.pi * i / steps)) for i in range(steps + 1)]])


def wave(y, x0=52, x1=204, amplitude=13, steps=40):
    """A wavy stroke, one full wave, for ≈."""
    return [(x0 + (x1 - x0) * i / steps, y - amplitude * math.sin(2 * math.pi * i / steps)) for i in range(steps + 1)]


def save(name, image):
    os.makedirs(OUT, exist_ok=True)
    image = image.resize((SIZE, SIZE), Image.LANCZOS)
    image.save(os.path.join(OUT, name + ".png"))


def main():
    save("Equals", strokes([[(52, 96), (204, 96)], [(52, 160), (204, 160)]]))
    save("Not Equal", strokes([[(52, 96), (204, 96)], [(52, 160), (204, 160)], [(164, 40), (92, 216)]]))
    save("Almost Equal", strokes([wave(98), wave(162)]))
    save("Check", strokes([[(44, 136), (104, 196), (212, 64)]]))
    save("Cross Mark", strokes([[(60, 60), (196, 196)], [(196, 60), (60, 196)]]))
    save("Arrow Down", strokes([[(128, 36), (128, 214)], [(56, 146), (128, 218), (200, 146)]]))
    save("Chevron Down", polygon([(40, 76), (216, 76), (128, 196)]))
    save("Card Frame", card_frame())
    save("Card Window", card_window())
    save("Broken Bar", broken_bar())
    save("Tap Ring", ring())


if __name__ == "__main__":
    main()

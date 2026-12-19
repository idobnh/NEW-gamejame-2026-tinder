"""
The wordless tutorial's pictogram glyphs (Cupid's ladder): =, ≠, ≈ (some shapes in common), ✓, ✗,
a down arrow, a level-drop chevron and a paint drop (the colour swatch). Drawn as thick white strokes with the dark outline the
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


def drop():
    """A paint drop: a point at the top, round at the bottom."""
    image = canvas()
    draw = ImageDraw.Draw(image)

    def shape(pad):
        cx, cy, r = 128, 160, 70 - pad
        tip = (128, 22 + pad * 1.4)
        pts = []
        # Tangent lines from the tip to the circle, then the circle's lower arc.
        d = cy - tip[1]
        a = math.asin(min(r / d, 1))
        start = -math.pi / 2 - (math.pi / 2 - a)
        end = -math.pi / 2 + (math.pi / 2 - a)
        pts.append(tip)
        steps = 64
        for i in range(steps + 1):
            t = end + (2 * math.pi - (end - start)) * i / steps
            pts.append((cx + r * math.cos(t), cy + r * math.sin(t)))
        return [(s(x), s(y)) for x, y in pts]

    draw.polygon(shape(0), fill=INK)
    draw.polygon(shape(OUTLINE), fill=WHITE)
    return image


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
    save("Paint Drop", drop())


if __name__ == "__main__":
    main()

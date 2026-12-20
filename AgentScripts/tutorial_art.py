"""
Mr. Love's tutorial art, into Assets/Art/Tutorial (see Docs ART-ASSETS, "Tutorial").

1. The artists' tutorial assets (titles, white panels, tiles, signs, outcomes), copied in under
   meaningful names at 47% of their drawn size: Unity shows them at 200 pixels a unit, half that
   again, so a tile is about 92 px wide on a 1920 x 1080 screen, as in the references, with a 2x
   margin for sharper screens. Only when the folder they came in is given:
       python3 AgentScripts/tutorial_art.py <folder with Asset_*.png>
2. What the artists didn't draw, in their style (white with the art's dark outline):
   - Arrow Down: the down arrow written after the star in "they leave ⭐⬇️";
   - Heart: the game's heart (Art/Generated/Heart.png), pink with the dark outline, for 💘;
   - Bar: a rounded bar with the dark outline, white so Unity tints it (the panels' patience bars).
   Always written. Run from the project root.
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

OUT = "Assets/Art/Tutorial"
SCALE = 0.47
INK = (29, 27, 29, 255)  # the art's dark outline
WHITE = (255, 255, 255, 255)
PINK = (255, 79, 160, 255)

# Asset in the artists' folder -> name here. Asset_89 ("★ rating") has empty space round it.
SOURCES = {
    "Asset_101.png": "Title Welcome",
    "Asset_110.png": "Title Match",
    "Asset_98.png": "Title Out Of Time",
    "Asset_99.png": "Title Partial Match",
    "Asset_97.png": "Title Patience",
    "Asset_111.png": "Panel Wide",
    "Asset_96.png": "Panel Tall",
    "Asset_95.png": "Panel Small",
    "Asset_94_(2).png": "Panel Medium",
    "Asset_100.png": "Panel Pill",
    "Asset_102.png": "Tile Yellow Bar",
    "Asset_103.png": "Tile Blue Bar",
    "Asset_108.png": "Tile Pink Circle",
    "Asset_109.png": "Tile Pink Diamond",
    "Asset_94.png": "Tile Blue Diamond",
    "Asset_107.png": "Tile Money",
    "Asset_88.png": "Tile Star Lost",
    "Asset_89.png": "Star Rating",
    "Asset_90.png": "Sign Equals",
    "Asset_91.png": "Sign Plus",
    "Asset_104.png": "Or Divider",
}


def import_assets(folder):
    for source, name in SOURCES.items():
        image = Image.open(os.path.join(folder, source)).convert("RGBA")
        image = image.crop(image.getbbox())
        size = (max(1, round(image.width * SCALE)), max(1, round(image.height * SCALE)))
        image.resize(size, Image.LANCZOS).save(os.path.join(OUT, name + ".png"))


SS = 4  # supersampling for what's drawn here


def arrow_down():
    """A thick white down arrow with the dark outline, 256 px."""
    size, stroke, outline = 256, 34, 9
    image = Image.new("RGBA", (size * SS, size * SS), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    paths = [[(128, 36), (128, 214)], [(56, 146), (128, 218), (200, 146)]]

    def line(points, width, colour):
        pts = [(x * SS, y * SS) for x, y in points]
        draw.line(pts, fill=colour, width=width * SS, joint="curve")
        r = width * SS / 2
        for x, y in pts:  # round caps and joints
            draw.ellipse((x - r, y - r, x + r, y + r), fill=colour)

    for path in paths:
        line(path, stroke + 2 * outline, INK)
    for path in paths:
        line(path, stroke, WHITE)
    return image.resize((size, size), Image.LANCZOS)


def heart():
    """The game's heart, pink, with the dark outline round it."""
    source = Image.open("Assets/Art/Generated/Heart.png").convert("RGBA")
    pad = 12
    big = source.resize((source.width * SS, source.height * SS), Image.LANCZOS)
    canvas = Image.new("RGBA", (big.width + 2 * pad * SS, big.height + 2 * pad * SS), (0, 0, 0, 0))
    alpha = Image.new("L", canvas.size, 0)
    alpha.paste(big.split()[3], (pad * SS, pad * SS))
    ring = alpha.filter(ImageFilter.MaxFilter(2 * 5 * SS + 1))
    canvas.paste(Image.new("RGBA", canvas.size, INK), (0, 0), ring)
    canvas.paste(Image.new("RGBA", canvas.size, PINK), (0, 0), alpha)
    return canvas.resize((canvas.width // SS, canvas.height // SS), Image.LANCZOS)


def bar():
    """A rounded bar, white inside a dark outline, at the size it is shown (x2): tinted, and cut short to fill, in Unity."""
    width, height, outline = 448, 52, 5
    image = Image.new("RGBA", (width * SS, height * SS), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    r = height * SS // 2
    draw.rounded_rectangle((0, 0, width * SS - 1, height * SS - 1), r, fill=INK)
    o = outline * SS
    draw.rounded_rectangle((o, o, width * SS - 1 - o, height * SS - 1 - o), r - o, fill=WHITE)
    return image.resize((width, height), Image.LANCZOS)


def main():
    os.makedirs(OUT, exist_ok=True)
    if len(sys.argv) > 1:
        import_assets(sys.argv[1])
    os.makedirs(os.path.join(OUT, "Glyphs"), exist_ok=True)
    arrow_down().save(os.path.join(OUT, "Glyphs", "Arrow Down.png"))
    heart().save(os.path.join(OUT, "Heart.png"))
    bar().save(os.path.join(OUT, "Bar.png"))


if __name__ == "__main__":
    main()

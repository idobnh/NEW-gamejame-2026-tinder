"""The tap burst's two shapes, white so the TapBurst can tint them: a ring and a stroke with round ends.
Drawn 4x and scaled down for smooth edges. Run from the project folder: python3 AgentScripts/tap_burst_art.py
"""
from PIL import Image, ImageDraw

S = 4  # supersampling


def ring(path, size=128, width=12):
    big = Image.new("L", (size * S, size * S), 0)
    d = ImageDraw.Draw(big)
    pad = width * S // 2 + S
    d.ellipse((pad, pad, size * S - pad, size * S - pad), outline=255, width=width * S)
    save(big.resize((size, size), Image.LANCZOS), path)


def stroke(path, width=24, length=96):
    big = Image.new("L", (width * S, length * S), 0)
    d = ImageDraw.Draw(big)
    r = width * S // 2
    d.rounded_rectangle((0, 0, width * S - 1, length * S - 1), radius=r, fill=255)
    save(big.resize((width, length), Image.LANCZOS), path)


def save(alpha, path):
    out = Image.new("RGBA", alpha.size, (255, 255, 255, 255))
    out.putalpha(alpha)
    out.save(path)
    print(path, out.size)


ring("Assets/Art/Effects/Tap Ring.png")
stroke("Assets/Art/Effects/Tap Stroke.png")

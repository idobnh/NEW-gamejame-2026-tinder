"""The tap's one shape, white so the TapBurst can tint it: a soft round spot, full in the middle and
fading to nothing at the edge. Used for the dent under the finger and for the dust specks.
Run from the project folder: python3 AgentScripts/tap_puff_art.py
"""
import math
from PIL import Image

SIZE = 64
out = Image.new("RGBA", (SIZE, SIZE), (255, 255, 255, 0))
pixels = out.load()
c = (SIZE - 1) / 2
for y in range(SIZE):
    for x in range(SIZE):
        r = math.hypot(x - c, y - c) / (SIZE / 2)
        # Smooth falloff: solid to 35% of the radius, gone at the edge.
        t = min(1.0, max(0.0, (r - 0.35) / 0.65))
        a = (1 - t) ** 2 * (1 + 2 * t)  # smoothstep, inverted
        pixels[x, y] = (255, 255, 255, round(255 * a))
out.save("Assets/Art/Effects/Tap Puff.png")
print("Assets/Art/Effects/Tap Puff.png", out.size)

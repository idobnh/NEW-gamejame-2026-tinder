# Artists' assets (Drive drop, 2026-12-09)

Copied unchanged from the shared Drive folder into `Assets/Incoming/`, keeping its folder and file
names: `assets/` (25 PNGs), `ref/` (3 screenshots of how the pieces go together), `fonts/` (2
fonts) and `SOUNDS/` (4 music tracks). Integration moves each file to its place in the project.

The PNGs have transparency (the artists re-exported them after the first upload was flattened onto
white): corners outside the rounded shapes, the space around icons and stars, and the board's
notches are see-through. The art is pixel-identical to the first upload.

## What each file is

| File | Size (px) | What it is |
|---|---|---|
| Asset 1–6 | 845×845 | Portraits with a rounded frame: red-haired person, turtle, monkey with a pipe, ostrich, rabbit, bull |
| Asset 7, 10, 13 | ~201×205 | Trait icon: ball (circle), in blue, dark green, pink |
| Asset 8, 11, 14 | ~168×202 | Trait icon: cocktail glass (square), in blue, dark green, pink |
| Asset 9, 12, 15 | ~233×202 | Trait icon: diamond (hexagon), in blue, dark green, pink |
| Asset 16, 17, 18 | ~239×357 | Patience bar colour swatches: green `#49c17a`, orange `#d15729`, red `#cc3932` (labelled) |
| Asset 19 | 700×52 | Patience bar frame (empty rounded bar) |
| Asset 20 | 931×1306 | Card frame (off-white rounded card) |
| Asset 21 | 7746×4201 | Board table, light pink, with notches top and bottom for the HUD pills |
| Asset 22 | 7998×4521 | Board surround, dark pink |
| Asset 23 | 1658×296 | HUD pill (white rounded box for the stars and the money) |
| Asset 24 | 1143×209 | Five stars, off-white with a dark outline (reputation; tinted green in the reference) |
| Asset 25 | 7746×4208 | Board table like Asset 21, with scratch texture |

## How they go together (`ref/`)

- **Card** (`ref/…15.25.55.png`): the card frame (Asset 20) holds the portrait at the top in a
  rounded window, then a row of up to three trait icons, then the patience bar (Asset 19).
- **Patience colours** (`ref/…15.26.55.png`): green `#49c17a`, orange `#d15729`, red `#cc3932`,
  the same as Assets 16–18.
- **Board and HUD** (`ref/…15.28.26.png`): the light pink table (Asset 21 or 25) inside the dark
  pink surround (Asset 22). The reputation stars (Asset 24) sit in a pill (Asset 23) in the top
  notch, the money (`400$`) in a pill in the bottom notch. Filled stars are dark green, empty
  stars light green.

## Fonts (`fonts/`)

| File | Covers |
|---|---|
| `Kartiv-Black.otf` | Hebrew, Latin letters, digits, `$` |
| `Kartiv-Kerah.otf` | Hebrew, digits, `$`, punctuation. **No Latin letters**: English text in it shows missing glyphs. Probably the money font in the board reference (`400$`). |

Neither file names a licence or an author (the copyright line is blank). Confirm with the artists
that the fonts may be shipped in a public build before they go into one.

## Music (`SOUNDS/`)

44.1 kHz stereo WAV: `Dating Start opening` (11.1 s), `Dating Start main (chill)` (48.0 s),
`Dating Start speedup` (3.2 s), `Dating Start Intense (fast)` (11.6 s). By their names: an intro,
the main loop, a transition and a faster loop for the late game.

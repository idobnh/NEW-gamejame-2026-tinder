# Artists' assets (Drive drop, 2026-12-09)

Copied unchanged (byte for byte) from the shared Drive folder: 25 PNGs, 3 reference screenshots, 2
fonts and 4 music tracks. Each file was moved to its place in the project and renamed for what it
is; the table below gives the artists' "Asset N" name for each, so new versions can be matched up.
To replace a piece, overwrite the file at its new path (keep the name): every prefab picks it up.

The PNGs have transparency (the artists re-exported them after the first upload was flattened onto
white): corners outside the rounded shapes, the space around icons and stars, and the board's
notches are see-through. The art is pixel-identical to the first upload.

## What each file is

| Artists' file | Size (px) | What it is | In the project | Used by |
|---|---|---|---|---|
| Asset 1–6 | 845×845 | Portraits with a rounded frame and a coloured background: red-haired person, turtle, monkey with a pipe, ostrich, rabbit, bull | `Assets/Art/Portraits/Colored Background/` | Not used (kept as an alternative). In use: the white-background versions with the same names directly in `Assets/Art/Portraits/`, which fill the portrait library automatically |
| Asset 7, 10, 13 | ~201×205 | Trait icon: ball, in blue, dark green, pink | `Assets/Art/Cards/Traits/Ball Blue, Ball Green, Ball Pink.png` | BoardConfig → Trait Icons → Circle |
| Asset 8, 11, 14 | ~168×202 | Trait icon: cocktail glass, in blue, dark green, pink | `…/Cocktail Blue, Green, Pink.png` | Trait Icons → Square |
| Asset 9, 12, 15 | ~233×202 | Trait icon: diamond in a hexagon, in blue, dark green, pink | `…/Diamond Blue, Green, Pink.png` | Trait Icons → Triangle |
| Asset 16, 17, 18 | ~239×357 | Patience colour swatches: green `#49c17a`, orange `#d15729`, red `#cc3932` (labelled) | `Assets/Art/Reference/Patience High, Mid, Low….png` | Reference only; the colours are on the Card prefab |
| Asset 19 | 700×52 | Patience bar frame | `Assets/Art/Cards/Patience Bar.png` | Card → Patience Bar → Frame |
| Asset 20 | 931×1306 | Card frame | `Assets/Art/Cards/Card Frame.png` | Card → Background and Shadow |
| Asset 21 | 7746×4201 | Board table, light pink, with notches for the HUD pills | `Assets/Art/Board/Table.png` | Not used: swap it onto Board → Table → Table Top for the clean table |
| Asset 22 | 7998×4521 | Board surround, dark pink | `Assets/Art/Board/Surround.png` | Board → Table → Surround (and the camera's background colour) |
| Asset 23 | 1658×296 | HUD pill | `Assets/Art/Hud/Pill.png` | TopBar → Stars Pill, Money Pill |
| Asset 24 | 1143×209 | Five stars, off-white with a dark outline | `Assets/Art/Hud/Stars.png` | TopBar → Stars Empty (light green tint), Stars Fill (dark green tint) |
| Asset 25 | 7746×4208 | Board table like Asset 21, with scratches (7 empty rows on top; its pivot is set so it lines up) | `Assets/Art/Board/Table Scratched.png` | Board → Table → Table Top |

Also added: `Assets/Art/Generated/Patience Bar Fill.png`, a white rounded strip the size of the bar
frame's inside, tinted with the patience colour. Not from the artists.

Import settings: card pieces share 653 pixels per unit and board pieces 724, so each set lines up as
the artists drew it. Card art and portraits have mipmaps (cards shrink as the board grows). The
board art is capped at 2048 px and the card frame at 1024 for the Web build.

## How they go together (`Assets/Art/Reference/`)

- **Card** (`Card layout.png`): the card frame (Asset 20) holds the portrait at the top in a
  rounded window, then a row of up to three trait icons, then the patience bar (Asset 19).
- **Patience colours** (`Patience colours.png`): green `#49c17a`, orange `#d15729`, red `#cc3932`,
  the same as Assets 16–18.
- **Board and HUD** (`Board layout.png`): the light pink table (Asset 21 or 25) inside the dark
  pink surround (Asset 22). The reputation stars (Asset 24) sit in a pill (Asset 23) in the top
  notch, the money (`400$`) in a pill in the bottom notch. Filled stars are dark green, empty
  stars light green.

## Fonts (`Assets/Fonts/`)

| File | Covers |
|---|---|
| `Kartiv-Black.otf` | Hebrew, Latin letters, digits, `$` |
| `Kartiv-Kerah.otf` | Hebrew, digits, `$`, punctuation. **No Latin letters**: English text in it shows missing glyphs. Probably the money font in the board reference (`400$`). |

Kartiv Black is used for the money (`Kartiv-Black SDF.asset`, with the `Kartiv-Black SDF Money`
material for the outline and shadow). Kerah is not used.

Neither file names a licence or an author (the copyright line is blank). Confirm with the artists
that the fonts may be shipped in a public build before they go into one.

## Music (`Assets/Audio/Music/`)

44.1 kHz stereo WAV: `Dating Start opening` (11.1 s), `Dating Start main (chill)` (48.0 s),
`Dating Start speedup` (3.2 s), `Dating Start Intense (fast)` (11.6 s). By their names: an intro,
the main loop, a transition and a faster loop for the late game. All four are on the Audio prefab;
see the Audio section of `DESIGN-DECISIONS.md` for when each plays.

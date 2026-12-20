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
| Asset 1–6 | 845×845 | Portraits with a rounded frame and a coloured background: red-haired person, turtle, monkey with a pipe, ostrich, rabbit, bull | `Assets/Art/Portraits/Colored Background/` | Not used (kept as an alternative) |
| "עידו 1" Asset 3–8 | 845×845 | The same portraits with a **transparent background** (second drop, 2026-12-10): 3 rabbit, 4 turtle, 5 red-haired person (now in a green hoodie), 6 ostrich, 7 bull, 8 monkey | `Assets/Art/Portraits/Rabbit, Turtle, Redhead, Ostrich, Bull, Monkey.png` | **In use**: the portrait library (automatic). A white-background set in between is kept in `Portraits/White Background/`, unused |
| Asset 7, 10, 13 | ~201×205 | Trait icon: ball, in blue, dark green, pink | `Assets/Art/Cards/Traits/Ball Blue, Ball Green, Ball Pink.png` | BoardConfig → Trait Icons → Circle |
| Asset 8, 11, 14 | ~168×202 | Trait icon: cocktail glass, in blue, dark green, pink | `…/Cocktail Blue, Green, Pink.png` | Trait Icons → Square |
| Asset 9, 12, 15 | ~233×202 | Trait icon: diamond in a hexagon, in blue, dark green, pink | `…/Diamond Blue, Green, Pink.png` | Trait Icons → Triangle |
| Asset 16, 17, 18 | ~239×357 | Patience colour swatches: green `#49c17a`, orange `#d15729`, red `#cc3932` (labelled) | `Assets/Art/Reference/Patience High, Mid, Low….png` | Reference only; the colours are on the Card prefab |
| Asset 19 | 700×52 | Patience bar frame | `Assets/Art/Cards/Patience Bar.png` | Card → Patience Bar → Frame |
| Asset 20 | 931×1306 | Card frame | `Assets/Art/Cards/Card Frame.png` | Card → Background and Shadow |
| Asset 21 | 7746×4201 | Board table, light pink, with notches for the HUD pills | `Assets/Art/Board/Table.png` | Not used: swap it onto Board → Table → Table Top for the clean table |
| Asset 22 | 7998×4521 | Board surround, dark pink | `Assets/Art/Board/Surround.png` (replaced 2026-12-16 by "כפתור עצירה" Asset 87, below) | Board → Table → Surround (and the camera's background colour) |
| Asset 23 | 1658×296 | HUD pill | `Assets/Art/Hud/Pill.png` | TopBar → Stars Pill, Money Pill |
| (made from Asset 23) | 1350×300 | The pill's inside, white, soft edge | `Assets/Art/Hud/Pill Fill.png` | TopBar → Money Pill → Money Fill (green) and Money Edge (dark line) |
| Asset 24 | 1143×209 | Five stars, off-white with a dark outline | `Assets/Art/Hud/Stars.png` | TopBar → Stars Empty (light green tint), Stars Fill (dark green tint) |
| Asset 25 | 7746×4208 | Board table like Asset 21, with scratches (7 empty rows on top; its pivot is set so it lines up) | `Assets/Art/Board/Table Scratched.png` | Board → Table → Table Top |

Also added: `Assets/Art/Generated/Portrait Backdrop.png`, the shape of the portraits' window (the
part all six white-background portraits share, 3 px inside the frame line), tinted with the card's
colour behind the portrait. And `Assets/Art/Generated/Patience Bar Fill.png`, a white rounded strip the size of the bar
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
| `BebasNeue-Regular.ttf` | **The game's text font since 2026-12-20.** Not from the artists: Bebas Neue by Dharma Type (Ryoichi Tsunekawa), tall condensed capitals (its lowercase letters are capitals too), from Google Fonts (github.com/google/fonts, `ofl/bebasneue`), under the SIL Open Font License 1.1 (`BebasNeue-OFL.txt`), so it may ship. Printable ASCII, ’ “ ” – — and …; no → (that one comes from Heros Bold, its fallback). `Bebas Neue SDF.asset` is a static SDF atlas (90 pt, 1024², every character above baked in, so it never changes in play), made by `AgentScripts/BuildGameFont.cs`; it is the TMP default font. Used for all the game's text: Mr. Love's lines, the intro's MONEY & RATINGS, the tutorial panels' captions and "Press anything to continue", the lose screen's words and buttons, the milestone screen's buttons, the pause screen's Tutorial label (and the unused `FloatingText` prefab). |
| `Kartiv-Black.otf` | Hebrew, Latin letters, digits, `$` |
| `Kartiv-Kerah.otf` | Hebrew, digits, `$`, punctuation. **No Latin letters**: English text in it shows missing glyphs. Probably the money font in the board reference (`400$`). |
| `TeXGyreHeros-Regular.otf` | The same family, regular weight (also from CTAN, same licence). Was the lose screen's text and the tutorial's panel captions and prompt until Bebas Neue replaced it on 2026-12-20; kept (`TeX Gyre Heros Regular SDF.asset`), no longer used by any text. |
| `TeXGyreHeros-Bold.otf` | Not from the artists: TeX Gyre Heros, a free font of Helvetica's design (GUST e-foundry, from CTAN), under the GUST Font License, a LaTeX Project Public License variant (`TeXGyreHeros-LICENSE.txt`), so it may ship. Was Mr. Love's lines until Bebas Neue replaced it on 2026-12-20; now Bebas Neue's fallback (`TeX Gyre Heros Bold SDF.asset`, dynamic), for any character Bebas lacks, such as the → in his out-of-time line. |
| `Chewy-Regular.ttf` | Latin only. Not from the artists: a playful font from Google Fonts (Font Diner), Apache License 2.0 (`Chewy-LICENSE.txt`). Used for Cupid's lines until 2026-12-10; no longer used. |

Kartiv Black is used for the money (`Kartiv-Black SDF.asset`, with the `Kartiv-Black SDF Money`
material for the outline and shadow). Kerah is not used.

The numbers stay in the artists' Almoni Tzar Light (the HUD's money pill and the lose screen's time
and score), as the reference screens and the Art Deco titles have them; the Debug overlay keeps
TMP's LiberationSans (developer-only). Words drawn into the art (the titles, "rating" on the
match panel's star tile, "YOU'VE MADE ME RICH") are pictures, not text.

Neither file names a licence or an author (the copyright line is blank). Confirm with the artists
that the fonts may be shipped in a public build before they go into one.

## Music (`Assets/Audio/Music/`)

44.1 kHz stereo WAV: `Dating Start opening` (11.1 s), `Dating Start main (chill)` (48.0 s),
`Dating Start speedup` (3.2 s), `Dating Start Intense (fast)` (11.6 s). By their names: an intro,
the main loop, a transition and a faster loop for the late game. All four are on the Audio prefab;
see the Audio section of `DESIGN-DECISIONS.md` for when each plays.

## Second drop (2026-12-10)

Copied unchanged from `Assets/Incoming/` (which stays as the artists sent it, not committed):

| Artists' file | What it is | In the project | Used by |
|---|---|---|---|
| "עידו 1" Asset 30 | Gold star | `Assets/Art/Effects/Star.png` | `Star Gain` prefab (perfect match) |
| "עידו 1" Asset 43 | Empty (white) star | `Assets/Art/Effects/Star Empty.png` | `Star Loss` prefab (a user leaves) |
| "דולרים" Asset 26 | Dollar bill | `Assets/Art/Effects/Money.png` | `Money Gain` prefab (partial match) |
| "עידו 1" Asset 47 | White speech bubble, tail bottom-left | `Assets/Art/Chat/Bubble White.png` | `Chat Bubble Left` prefab |
| "עידו 1" Asset 46 | Green speech bubble, tail bottom-right | `Assets/Art/Chat/Bubble Green.png` | `Chat Bubble Right` prefab |
| "עידו 1" Asset 45 | Cupid: a frog in a pink suit with a bow, and flying dollar bills | `Assets/Art/Tutorial/Cupid.png` | Tutorial prefab → Mr. Love (big in the introduction, small at the bottom left in the lessons); StartScreen prefab → Cupid (flying across) |
| (drawn to match, 2026-12-16) | 64×64 | White soft round spot, tinted by the code, for the dent and the dust (`AgentScripts/tap_puff_art.py`; replaced the 2026-12-15 ring and stroke) | `Assets/Art/Effects/Tap Puff.png` | Board → `TapBurst` (the knock on the empty board) |
| "עכבר" מצביע, פתוח, תופס (2026-12-15) | 64×64 each | Cupid's frog hand: pointing, open, grabbing | `Assets/Art/Cursor/Pointer.png`, `Open Hand.png`, `Grab.png` (imported as Cursor) | Board → `GameCursor` |
| play screen/Asset 62 (was "דולרים" Asset 27@3x) | The new plain dollar bill, scaled to 149 px tall | `Assets/Art/Tutorial/Dollar Bill.png` | Tutorial prefab: the bill that flies into the money pill and bursts there; packed into `Line Icons` (2026-12-20) as Mr. Love's `money` icon (it was there once before, 2026-12-10 to 2026-12-18) |
| (drawn to match, 2026-12-18; the others removed 2026-12-20) | 256 px white down arrow with the dark outline (`AgentScripts/tutorial_art.py`) | `Assets/Art/Tutorial/Glyphs/Arrow Down.png` | `Line Icons` → `down` (Mr. Love's "they leave ★↓"). Removed 2026-12-20 with the picture equations: Cupid Hand (the frog hand that pointed at the pills) and the glyphs Equals, Not Equal, Almost Equal, Check, Cross Mark, Chevron Down, Card Frame, Card Window and Broken Bar |
| "אימוגים קו עבה" Asset 41–51 (2026-12-15, replacing "אימוגים" Asset 29–38, 40) | The same 11 emoji with a thicker outline: 41 heart eyes, 42 tongue out, 43 thumbs up, 44 hands over face, 45 angry, 46 blank stare, 47 rainbow, 48 flower, 49 unimpressed, 50 poop, 51 skull | `Assets/Art/Chat/Emoji/` (same file names, so the prefabs keep them) | Both chat bubbles pick one at random (the list is on each prefab) |

The effect prefabs are in `Assets/Prefabs/Effects/`; the "+" and "−" signs are Kartiv Black with
the money material. Not used yet, probably for the start screen: black trait icons (ball, cocktail, and the diamond in a triangle
instead of a hexagon), hearts, the other bubbles and bars, a pink panel, the other dollar
bills, and a title-screen reference ("MISMATCH").

## Third drop (2026-12-10, "assets new")

The artists added references and art for a start screen, a win screen and a restyled play screen,
plus a colour palette, a numbers font, thick-outline emoji and sound effects. Downloaded into
`Assets/Incoming/` (not committed): `assets new/{start,win,play screen,colors,fonts}/`,
`assets/אימוגים קו עבה/` and `SOUNDS/FX/`.

In use so far, the start screen (`Assets/Art/Start/`, `StartScreen` prefab):

| Artists' file | What it is | In the project |
|---|---|---|
| start/Asset 1 | Red background with white scribbles (8015×4538) | `Start Background.png` (covers the screen at any shape) |
| start/Asset 2 | "MISMATCH" title, white | `Title.png` |
| start/Asset 3 | A guy in a green hoodie tapping his phone, cut at the bottom | `Start Character.png`. No longer used (2026-12-14): replaced by Asset 82 and 80 |
| start/Asset 82 | The same guy without his hand, the right arm drawn in (on the full 7999×4516 screen) | `Start Body.png` (cropped to the drawing, 3982×3581; stands on the screen's bottom edge) |
| start/Asset 80 | His hand with its sleeve, on its own | `Start Hand.png` (a child of the body, so he can swipe right on the click) |
| start/Asset 4 | "CLICK TO START", white | `Click To Start.png` |

In use since 2026-12-10, the restyled play screen (references `play screen/ref 2.png` for the board
and `ref 2 icon.png` for the card, the second added by hand from the team; set up by
`AgentScripts/BuildPlayScreen.cs`):

| Artists' file | What it is | In the project |
|---|---|---|
| play screen/Asset 56 | Red frame with an open middle and one top notch | `Board/Surround.png` (until 2026-12-16) |
| "כפתור עצירה" Asset 87 (2026-12-16) | The same frame, 8015×4538, with a second notch at the top-left corner, for the pause button | `Board/Surround.png` |
| "כפתור עצירה" Asset 86, 85 (2026-12-16) | Pause and play buttons: white circles, black outline, pink icon, 321×314 | `Hud/Pause Button.png`, `Hud/Play Button.png` (the pause toggle) |
| play screen/Asset 10 | Pink scratched table | Split for the parallax: `Board/Table Plain.png` (its pink, cut to the frame's opening) and `Board/Table Scratches.png` (the scratches alone, white on transparent, uncropped). `Board/Table Scratched.png` (the cut-out whole) is no longer used. |
| play screen/Asset 24 | White card | `Cards/Card Frame.png` |
| play screen/Asset 23 | Patience bar | `Cards/Patience Bar.png`, and its outline alone in `Patience Bar Outline.png` |
| play screen/Asset 26–28 | Diamond, rectangle and circle, black | `Cards/Traits/Diamond, Rectangle, Circle.png`, made white to take the card's colour |
| play screen/Asset 9 | Pill | `Hud/Pill.png` |
| play screen/Asset 5, 6 | Star, white and gold | `Hud/Stars Empty.png`, `Hud/Stars Gold.png` (five in a row; the empty row is also packed into the tutorial's `Line Icons` as `nostars`, for Mr. Love's "☆☆☆☆☆ = FIRED!") |
| play screen/Asset 58–60 | −star, +money, +star | `Effects/Star Loss.png`, `Money Gain.png`, `Star Gain.png` |
| play screen/Asset 67–71 | Five new characters | `Portraits/Curly, Giraffe, Beanie, Covered Ears, Glasses.png` |
| fonts/מספרים.otf | Almoni Tzar AAA Light, the numbers font | `Fonts/Almoni Tzar Light.otf` |
| הפסד/Asset 76 | The lose screen's white card | `Lose/Panel.png` (scaled to 2048 wide) |
| הפסד/Asset 79 | "FIRED!" | `Lose/Fired.png` (trimmed) |
| הפסד/screenshot | The lose screen reference | `Reference/Lose Screen.png` |
| win/Asset 43 | The milestone screen's white card | `Milestone/Panel.png` (scaled to 2048 wide) |
| win/Asset 42 | "AWESOME" | `Milestone/Awesome.png` (trimmed, 2048 wide) |
| win/Asset 41 | "YOU'VE MADE ME RICH" | `Milestone/Made Me Rich.png` (trimmed) |
| win/Asset 39, 40 | Pink and white pill buttons | `Milestone/Button Pink.png`, `Button White.png` (1024 wide) |
| win/ref.png | The milestone screen reference | `Reference/Milestone Screen.png` |

Drawn to match: `Lose/Button.png` (the lose screen's pill buttons, white with a black outline, tinted pink for Play Again), `Cards/Portrait Window.png` and `Portrait Frame.png` (the portrait window and its
outline, as in the framed portraits Asset 12–17) and `Cards/Patience Bar Inner.png` (the inside of
the bar). The palette (`colors/`) is in use as described in DESIGN-DECISIONS (cards, patience bar,
frame, busy tint).

Not used yet:
- **start/:** three dollar bills (Asset 20–22) and the frog Cupid, with and without bills (33, 34).
- **win/:** Asset 36, the Cupids and stars as one strip (the screen uses the Cupid and star art
  separately, so each can move).
- **play screen/:** the framed portraits (Asset 12–17; the frame is drawn in the game instead, so
  all eleven characters match), the composed board (Asset 11), the star rows (Asset 7, 8) and the
  −money popup (Asset 57: money is never lost).
- **colors/:** the new palette: green `#00bc78`, dark green `#006143`, light blue `#5cc9ff`,
  yellow `#fcce08`, pink `#ff49a9`, orange `#ff9d00` and red `#ff0046`, an overlay of `#60001b`
  at 50%, and light green `#83ff9a`.
- **fonts/:** the numbers font `מספרים.otf`.
- **emoji:** 11 thick-outline emoji (Asset 41–51).
- **SOUNDS/FX:** card click, empty click, new user, about to leave, user left, and perfect,
  imperfect and bad match.

## Tutorial drop (2026-12-20, Drive "tutorial" folder)

Mr. Love's tutorial pages: 24 PNGs and 5 reference screenshots (the screenshots are not in the
project). `AgentScripts/tutorial_art.py <folder>` imports them: each is trimmed to what it draws
and scaled to 47% (the pages were drawn at about 2× a 1080p screen; imported at 200 pixels per
unit), into `Assets/Art/Tutorial/`. `AgentScripts/BuildTutorial.cs` sets their import (sprite,
mipmaps, panel borders so the corners stay crisp when a panel is stretched) and builds the pages.

| Artists' file | What it is | In the project | Used by |
|---|---|---|---|
| Asset 101 | "WELCOME" | `Title Welcome.png` | Introduction page |
| Asset 110 | "MATCH" | `Title Match.png` | Perfect match page |
| Asset 98 | "OUT OF TIME" | `Title Out Of Time.png` | Out of time page |
| Asset 99 | "PARTIAL MATCH" | `Title Partial Match.png` | Partial match page |
| Asset 97 | "PATIENCE" | `Title Patience.png` | Patience page |
| Asset 111 | White panel, wide (one row) | `Panel Wide.png` | Perfect match page |
| Asset 96 | White panel, tall (two rows and the "or") | `Panel Tall.png` | Partial match page |
| Asset 95 | White panel, small | `Panel Small.png` | Out of time page |
| Asset 94 (2) | White panel, medium | `Panel Medium.png` | Patience page |
| Asset 100 | White pill | `Panel Pill.png` | Introduction: the "MONEY & RATINGS" punchline |
| Asset 94 | Tile: blue, diamond | `Tile Blue Diamond.png` | Perfect match page (twice) |
| Asset 109, 108 | Tile: pink, diamond; pink, circle | `Tile Pink Diamond.png`, `Tile Pink Circle.png` | Partial match page, "same color" row |
| Asset 103, 102 | Tile: blue, bar; yellow, bar | `Tile Blue Bar.png`, `Tile Yellow Bar.png` | Partial match page, "same shape" row |
| Asset 107 | Tile: a dollar bill | `Tile Money.png` | Partial match page (twice); the first one flies to the money pill |
| Asset 88 | Tile: red, a star with a speed line (a lost star) | `Tile Star Lost.png` | Out of time page |
| Asset 89 | "★ rating" | `Star Rating.png` | Perfect match page; its star flies to the stars pill |
| Asset 90, 91 | "=" and "+" | `Sign Equals.png`, `Sign Plus.png` | Every page's equations |
| Asset 104 | The thin divider line | `Or Divider.png` | Partial match page, either side of "or" |

Drawn to match (`tutorial_art.py`): `Bar.png`, a white rounded bar with the dark outline (the
pages' patience bars, tinted green, orange and red); `Heart.png`, a pink heart with the dark
outline (Mr. Love's 💘 in his first line). `Line Icons.png` / `.asset` is the TMP sprite asset of
Mr. Love's inline icons, packed by `BuildTutorial.cs`: `star` (`Effects/Star.png`), `money`
(`Dollar Bill.png`), `down` (`Glyphs/Arrow Down.png`), `heart` and `nostars` (`Hud/Stars Empty.png`).

Not used: Asset 92 (a second blue diamond tile, the size of Asset 94 with slightly different
pixels), Asset 105 and 106 (a second "=" and "+", likewise beside 90 and 91), and
`assets_sheet.png` (all of them on one sheet).
The page text the references write in Helvetica was live TMP text in TeX Gyre Heros; since
2026-12-20 it is Bebas Neue, the game's text font.

# Designer guide

For editing Heroes in the Unity Editor without reading code. Everything below is a menu click or an Inspector field.
Unity is 6000.3.6f1. Open `Assets/Heroes/Scenes/Main.unity`.

## Run it

- **Heroes > Play > Play from Main** opens Main and presses Play from any scene. Press it again to stop.
- **Heroes > Play > Game view 1080 x 2400** adds and selects the phone-sized Game view. If Unity changes its internals this
  can fail; the Console then says how to add the size by hand.
- **Heroes > Fight Launcher** skips the boss select screen. Pick a boss (or the run of three), one hero per colour, a seed,
  level, rank, mode and Lab switches, then press Play. It does not touch the saved team, boss or settings.
- **Heroes > Data > Validate catalog** checks every hero and boss name and rules word. Run it after editing. No problems
  means it is safe to play.

## Heroes

Select an asset in `Assets/Heroes/Data/Heroes`. Hover any field for help.

- Health, attack (`atk`), bar size (`need`), rarity (which sets the team cost), accent colour, idle bob and breathing.
- **Ability**: its text, power, hit, heal. The text may use `#hit` and `#pow`, which the game fills with the numbers.
- Never rename `heroName`. It is how the asset finds its rules entry. An asset whose name matches nothing is ignored.
- **Heroes > Data > Reset to code defaults** puts every hero, boss and settings asset back to the code values in
  `Logic/Data.cs` (the 15 Dec balance pass, no longer the HTML game's).

## Bosses

Select an asset in `Assets/Heroes/Data/Bosses`.

- Health, moves before the first attack (`first`), moves between attacks (`turns`), damage growth, par.
- Damage per attack kind: strike, sweep, frost, slash, drain and the others. Solo (single fight) numbers are separate.
- **Pattern** is the list of attacks the boss cycles through. **Mega** has a name, kind, damage multiplier, charge moves, ice
  and hush. `megaBreak` is the share of health you must deal to break it.
- **Pieces** are what the boss places on the board, `pieceAt` is where in the pattern it does so. The piece takes that
  attack's place, so keep `pieceAt` off the boss's main board attack.
- **Board actions** (0 is off): `rootShells` (each strike and slash puts shells in the struck hero's column, with Boss pieces on;
  Hollow Colossus), `chillThaw` (a move with no attack ices one gem for that many moves; Rime Warden), `veilSwaps` (the
  `veil` attack stops the colour of the fullest bar falling for that many swaps; Veil Tyrant), `embers` and `emberBurn`
  (with Boss pieces on, a sweep lights embers that burn their column's hero after 2 moves; Cinder Swarm).
- The `traits` lines are the boss card. When you change `turns`, `ice`, `thaw`, `slashThaw`, `drainAll`, the pattern or a
  board action, rewrite the line that names it, or the card lies.
- **Heroes > Balance > Write balance report** runs the bot over every boss and a spread of teams with the shipped assets
  and writes win rate, moves and damage per hero to `_run/balance.md`. Run it before and after a change.
- Colours: body, accent and core change the boss look. Rim is stored but no boss view reads it yet, so it shows nothing.
  Outline is set only in `HeroesPalette`.
- Never rename `bossName`. A Console warning appears if you do.

## Rule words

These fields are dropdowns. A word the rules do not know shows red as "(unknown)" and Validate catalog lists it. To type a
new word you must change the rules code, which is a programmer job.

| Field | Valid words |
|---|---|
| Ability kind | burn, nuke, revive, siphon, healx, nukex, rally, shield, convert, stun, frenzy, forge, selfshield, hex, ban, lastx, stash |
| Passive | empty, guard |
| Want | empty, big, hurt, column, chain, special, ability |
| Boss pattern | strike, sweep, frost, slash, silence, drain, veil |
| Mega kind | strike, sweep |
| Pieces | spike, shell, eye, lock (ember is placed only by the embers board action) |
| Boss rule | empty, topdmg |

The dropdowns read the live lists from the rules, so if this table and the dropdown disagree, trust the dropdown.

## Rules tuning

`Assets/Heroes/Resources/RulesTuning` holds the text and numbers that are not hero or boss fields: boost names and text,
spell shapes, wants text, rarity names and costs, team-up numbers, the health points where boosts are offered, and the
special step (seconds between stacked specials going off one at a time), and the hero piece numbers (Hero pieces switch).
Entries are
matched by `key`; do not change a key. **Heroes > Data > Reset to code defaults** restores it. **Build assets from code
defaults** keeps an existing asset, so new code entries only arrive after a reset.

## Locked values

These come from the rules code and have no field, on purpose. Unity leads the rules (the owner decided on 15 Dec), so
they can change, but only as a rules change in code: one change per commit, with a test, and the parity hashes
re-recorded. The parity tests replay fingerprint fights recorded from Unity's own bot and fail when any of these changes:

team budget 12, run of three, mega every 4 moves, break fraction and break moves, revive need, piece fuse and piece max,
shell hits, gem colours (5), contract limit (2), score base, and the base cutscene length and hit time. Heroes and bosses
numbers, texts and the rules tuning above are fine to edit. The parity tests run on the code defaults and once more with
the shipped catalog applied, so a tuned asset that differs from the code fails that second check: either put the same
number in `Logic/Data.cs` too, or re-record the hashes with **Heroes > Balance > Print fingerprint hashes** and paste
them into `FingerprintHashes` in `Tests/EditMode/ParityTests.cs`.

## Settings

`Assets/Heroes/Resources/HeroesSettings` (or **Heroes > Settings > Open settings asset**). Each setting has a label, help
text, default and group: Main, Settings (the short panel), Lab or Debug (hidden). Tick favourite to show it in the short
panel. **Sync favourites from code** overwrites your ticks, and asks first.

**Saved choices beat asset defaults.** A player's choices live in PlayerPrefs under keys like `heroes.lab` and
`heroes.gate`. If you change a default and nothing happens, a saved value is hiding it. **Heroes > Settings > Clear saved
player settings** wipes them on this PC.

## Poses of the hero row

- `Resources/Poses/<hero>/`: the poses of a hero in the row (base, windup, strike, follow, hurt, down, cheer, idle-b when it swaps with the base without a jump, and strike2, the arm come through right after the hit, when it is painted), 768 x 896 with the hips at 384, 728 in every one, and `points.json` (head and prop tip of every pose, place on the old figure). To add a hero: `python Tools/pose-art/import_poses.py <name>` for the folder `heroes-art-raw/anim-<name>`, open Unity once so it writes the `.meta` files, and look at its cast. Nothing in code. A pose that looks too small, a wide strike or another smear is a line in `Tools/pose-art/heroes.json`, then the same command again. A hero without a whole folder keeps its single figure; what is missing is in the log as `[Poses]`.
- `Resources/Poses/<boss>/`: windup, strike, rage, hurt and fallen of a boss, with `points.json` (feet or core, eye, striking hand). The base is the figure the boss already has. `BossPoseTuning` holds size, place and timing. After a picture in heroes-art-raw changes, run `python Tools/pose-art/import_poses.py rime` (or colossus, cinder, veil, icons).

## Colours

- `Resources/HeroesPalette`: gem core, glow and shadow colours, rarity colours, and per-boss colours.
- `Resources/UiTheme`: menu colours, font sizes, spacing, button and panel sizes, the pause button, and the delay before
  results open.
- A boss asset's body, accent and core win over the palette entry for that boss.

Both assets are made by **Heroes > Data > Create colour assets** (also part of Build assets) and are never overwritten.
Run **Build assets from code defaults** once after pulling new code, then Validate catalog.

## Layout and timing

Most positions, sizes, timings, colours and counts you see in a fight now live in an asset in
`Assets/Heroes/Resources/Tuning/`, one per source file. Select one, change a field, and look. Hover a field for what it
changes and its unit. Positions are canvas pixels of the 1080 x 2400 design, measured from the bottom left, unless the
tooltip says otherwise.

| Asset | What it holds | Where you see it |
|---|---|---|
| `HeroesGameTuning` | Screen layout: boss panel, board backing, hero card places and sizes, message box, boost offer, end panel | The fight screen |
| `HeroesGameHudTuning` | Break meter, boost tick, caption pill and tags, cast note, next-attack line, strip row, rush border, next-gem preview, ice and piece overlays, hero card marks and states | The fight HUD |
| `UiKitTuning` | Button tints, backdrop dim, scroll feel, stepper and choice row widths | Every menu |
| `UiTheme` (in `Resources/`, not `Tuning/`) | Menu colours, font sizes, spacing, corners, modal and button sizes, pause button, results delay | Every menu |
| `BoardLookTuning` | Match, cascade, chain streak, blast and prism looks, board clear, spell shape traces, frost crystal | Board effects |
| `BoardLookGemsTuning` | Painted gem shading, seams, highlights, blast mark, prism pip and sparkle, ice colours | The gems themselves |
| `BoardFxTuning` | Gem motion, new gems, pop ghosts, fusion, shuffle and thaw, boss pieces (flight, dent, crack, clear, defuse), spike boom | Board motion and boss pieces |
| `DamageNumbersTuning` | Boss hit numbers big and small, multiplier chip, running total, card hits, heals, chain counter, stamps | Floating numbers |
| `HeroesFxTuning` | Card hits, boss hit orb, frost, card rings, hero down, ban lifted, rush band, next boss, loss drain, piece placement | General fight effects |
| `RareKitTuning` | Per Rare hero colours, ready glow, idle motes, cast and hit looks | Rare hero cards |
| `CutsceneTuning` | Dim, letterbox, speed lines, portrait band, name card, boss bar in the letterbox, stamps, camera | Every cutscene |
| `CutinBeatTuning` | The eyes close-up band, focus lines, frame, motes, eye glints | The opening beat of a painted cutscene |
| `KindsBKitTuning` | Shared plus glyph, pillar and card frame | Support cutscenes |
| `BossStageTuning` | Beat tails after a boss hit, target marker, kind chip, aim line | Boss attacks |
| `ColossusTuning`, `RimeWardenTuning`, `VeilTyrantTuning`, `CinderSwarmTuning` | Painted figure size and placement, landmarks, glows, backdrop tint and crop, cutin band, break pose timing | That boss's fight view |

One asset per ability cutscene, named after the ability file:

| Asset | Hero | Asset | Hero |
|---|---|---|---|
| `BanTuning` | Wren Gloamweaver | `NukeTuning` | Vessa Coalheart |
| `BurnTuning` | Pyra Flint | `NukexTuning` | Oska Deepfang |
| `ConvertTuning` | Lio Briarshot | `RallyTuning` | Moss Tender |
| `ForgeTuning` | Garro Sunhammer | `ReviveTuning` | Brann Ashward |
| `FrenzyTuning` | Sola Brightstep | `SelfShieldTuning` | Orrin Stonevow |
| `HealXTuning` | Mirel Tidecall | `ShieldTuning` | Thorne Mossback |
| `HexTuning` | Vey Duskling | `SiphonTuning` | Pell Shoreling |
| `LastxTuning` | Ione Duskward | `StashTuning` | Quill Marrow |
| | | `StunTuning` | Dawn Kestrel |

**When a change shows.** Most effect values apply the next time the effect plays. Layout is built when a fight starts, so
restart the fight. Gems are painted once per Play, so gem looks need the next Play. Edits made during Play stay, because
you are editing the asset on disk.

**Reset.** Right click a tuning asset's Inspector header, or use its gear menu, and pick **Reset to code defaults**. It asks
first, and Undo brings your values back. **Heroes > Data > Reset to code defaults** does not touch tuning assets.
`UiTheme` has no such item; Unity's own **Reset** in its gear menu puts the code values back.

**The asset beats the code.** Once an asset exists on disk, the game reads it, and the default written in the code no
longer reaches that value. If a programmer changes a default in code, you only see it after resetting that asset. A
missing asset is made from the code defaults by **Heroes > Data > Create tuning assets** or **Build assets from code
defaults**; neither overwrites an asset that exists.

What stays in code on purpose: the shapes of code-drawn bodies, anchors, maths constants, the menu screens' own layout
beyond `UiTheme` and `UiKitTuning`, the fight flow and input files, the effect kit in `VFX/` (its feel is in `FxFeel`),
and every rules number.

## Art

**Inbox.** Name the PNG after the hero or boss (lower case, hyphens, no leading "The") plus a slot, and drop it in
`Assets/Heroes/Art/Inbox/`, then run **Heroes > Setup > Process Art Inbox** (it also runs on import).

- Hero slots: `bg`, `char`, `fx`, `figure`, `cutin`, `splash`. A plain name, such as `mirel-tidecall.png`, is the card bust.
- Boss slots: `bg`, `figure`, `break`, `cutin`, `fx`, `splash`. `hollow-colossus.png` is the bust.
- `char`, `fx`, `figure` and busts need a transparent background. `bg`, `cutin` and `splash` are opaque.
- A file already in the slot moves to `Art/Inbox/Replaced/`. Names that match nothing stay in the inbox with a warning.

**Library inspector.** Select `Resources/HeroArtLibrary`. Every hero and boss is listed with its slot count; empty slots show
a red "empty". Use "Show only empty slots" to find gaps, "Add entry" for a hero with no art yet, or drag a sprite straight
into a slot. **Heroes > Setup > Rebuild Art Library (merge, keeps hand-set sprites)** re-scans the art folders and keeps
sprites you set by hand. **Import Art (one-off copy from lane-game-vfx)** is the first-time import only.

**Boss paintings.** The four painted boss views (Colossus, Rime Warden, Veil Tyrant, Cinder Swarm) use `figure`, `break`,
`bg` and `cutin`; Colossus also shows its `fx` image over a mega. A boss with no figure falls back to the code-drawn body. Where the eyes, feet, halo and core sit on a
painting is in that boss's tuning asset, so new art for one of these four needs no programmer: drop it in the inbox, then
move the landmarks until the glows sit on the painting. Mind the units, they differ per boss:

- `ColossusTuning`, `RimeWardenTuning`, `CinderSwarmTuning`: u from the left and v from the bottom, 0 to 1.
- `VeilTyrantTuning`: pixels of the source image, counted from the top left.

A fifth boss still needs a programmer, since each boss has its own view code.

**Art for a hero.** 11 of 17 heroes still show an initial instead of a bust. The prompts are in
`docs/hero-art-chatgpt-messages.md`, with the full steps under "Art session steps":

1. One ChatGPT chat per hero. Send message 1 for that hero and get three or four variants.
2. Save each into `C:\Users\pvpro\Documents\heroes-art-raw\<slug>\` as `<slug>-v1.png`, `<slug>-v2.png` and so on.
3. Make a contact sheet with `heroes-art-raw/_tools/sheet.py` and pick one per hero. Check it still reads at card size.
4. Write the picks into a JSON file (slug, slot, source path) and run `python Tools/hero-art/copy_picks.py <picks.json>
   --dry-run`, then again without `--dry-run`. It checks shape and transparency and copies the passing files into
   `Art/Inbox/` with the right names.
5. Back in Unity the inbox routes them. Run **Process Art Inbox** if Unity was already open.

A hero with only a bust keeps the code-drawn cutscene. The doc has bust prompts only for these 11 heroes. The other slots
(splash, cutin, char, fx, bg, figure) need new messages written on the model of Orrin's chat in that doc or
`docs/rare-heroes-chatgpt-messages.md`; then the same steps apply.

## Effect feel

- `Resources/HeroesFxAssets` points at `Presentation`/`VFX/FxFeel`: shake, punch zoom, bloom, chroma, vignette, flash
  limits, particle counts and reduced motion.
- `Presentation/HeroesFeel`: flash and banner times, hurt flash length, floating number size and speed, big hit scale and
  drag distance.
- Players can switch Fast effects and Reduced motion in the Lab panel.

## Try things in a fight

The Lab panel (**Lab and advanced**, on boss select, in Settings and from the pause menu) ends with preview buttons:
Cutscene preview for each ability kind, **Play every cutscene**, **Preview finisher**, and boss attack previews (strike,
sweep, open, piece). Mid-fight they play on the running fight. From boss select a quiet stand-in fight starts behind the
panel with the default boss and team; nothing saved is touched. When the preview ends, or you press pause, you are back
on boss select with the Lab open. Closing the Lab ends the stand-in fight.

## After any data change

1. **Heroes > Data > Validate catalog**.
2. Play a fight, or use the Fight Launcher.
3. Run the EditMode tests (Window > General > Test Runner). If only the parity tests fail, the change reached the
   rules: that is expected for a balance change. Check it with **Heroes > Balance > Write balance report** (before and
   after), then re-record the hashes as described under Locked values.

## When something looks wrong

- **A new default does nothing.** A saved player choice hides it. **Heroes > Settings > Clear saved player settings**.
- **A code change does nothing.** The tuning asset on disk wins. Use **Reset to code defaults** on that asset.
- **A hero or boss acts oddly, or a word shows red.** Run **Heroes > Data > Validate catalog** and fix what it lists.
- **The parity tests fail.** A hero, boss or `RulesTuning` change reached the rules (the look tuning assets cannot).
  If you meant it, re-record the hashes (see Locked values). If not, undo it in that asset. **Heroes > Data > Reset to
  code defaults** puts back every hero, boss and settings asset at once.
- **A glow sits off a boss painting.** Move the landmarks in that boss's tuning asset (see Boss paintings above).

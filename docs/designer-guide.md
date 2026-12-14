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
- **Heroes > Data > Reset to code defaults** puts every asset back to the HTML game's values.

## Bosses

Select an asset in `Assets/Heroes/Data/Bosses`.

- Health, moves before the first attack (`first`), moves between attacks (`turns`), damage growth, par.
- Damage per attack kind: strike, sweep, frost, slash, drain and the others. Solo (single fight) numbers are separate.
- **Pattern** is the list of attacks the boss cycles through. **Mega** has a name, kind, damage multiplier, charge moves, ice
  and hush. `megaBreak` is the share of health you must deal to break it.
- **Pieces** are what the boss places on the board, `pieceAt` is where in the pattern it does so.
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
| Boss pattern | strike, sweep, frost, slash, silence, drain |
| Mega kind | strike, sweep |
| Pieces | spike, shell, eye, lock |
| Boss rule | empty, topdmg |

The dropdowns read the live lists from the rules, so if this table and the dropdown disagree, trust the dropdown.

## Rules tuning

`Assets/Heroes/Resources/RulesTuning` holds the text and numbers that are not hero or boss fields: boost names and text,
spell shapes, wants text, rarity names and costs, team-up numbers and the health points where boosts are offered. Entries are
matched by `key`; do not change a key. **Heroes > Data > Reset to code defaults** restores it. A normal build keeps an
existing asset, so new code entries only arrive after a reset.

## Locked values

These come from the rules code and have no field, on purpose. The parity tests replay recorded HTML games and fail if any
of them changes, because the Unity game would then no longer play like the HTML game:

team budget 12, run of three, mega every 4 moves, break fraction and break moves, revive need, piece fuse and piece max,
shell hits, gem colours (5), contract limit (2), score base, and the base cutscene length and hit time. Changing one needs the HTML game
changed first and the recordings redone. Heroes and bosses numbers, texts and the rules tuning above are fine to edit: the
parity tests also run with the tuning applied and must stay green.

## Settings

`Assets/Heroes/Resources/HeroesSettings` (or **Heroes > Settings > Open settings asset**). Each setting has a label, help
text, default and group: Main, Settings (the short panel), Lab or Debug (hidden). Tick favourite to show it in the short
panel. **Sync favourites from code** overwrites your ticks, and asks first.

**Saved choices beat asset defaults.** A player's choices live in PlayerPrefs under keys like `heroes.lab` and
`heroes.gate`. If you change a default and nothing happens, a saved value is hiding it. **Heroes > Settings > Clear saved
player settings** wipes them on this PC.

## Colours

- `Resources/HeroesPalette`: gem core, glow and shadow colours, rarity colours, and per-boss colours.
- `Resources/UiTheme`: menu and HUD colours and timings, such as the delay before results open.
- A boss asset's body, accent, core and rim win over the palette entry for that boss.

Both assets are made by **Heroes > Data > Create colour assets** (also part of Build assets) and are never overwritten.
Run **Build assets from code defaults** once after pulling new code, then Validate catalog.

## Art

**Inbox.** Name the PNG after the hero or boss (lower case, hyphens, no leading "The") plus a slot, and drop it in
`Assets/Heroes/Art/Inbox/`, then run **Heroes > Setup > Process Art Inbox** (it also runs on import).

- Hero slots: `bg`, `char`, `fx`, `figure`, `cutin`, `splash`. A plain name, such as `mirel-tidecall.png`, is the card bust.
- Boss slots: `bg`, `figure`, `break`, `cutin`, `fx`, `splash`. `hollow-colossus.png` is the bust.
- `char`, `fx`, `figure` and busts need a transparent background. `bg`, `cutin` and `splash` are opaque.
- A file already in the slot moves to `Art/Inbox/Replaced/`. Names that match nothing stay in the inbox with a warning.

**Library inspector.** Select `Resources/HeroArtLibrary`. Every hero and boss is listed with its slot count; empty slots show
a red "empty". Use "Show only empty slots" to find gaps, "Add entry" for a hero with no art yet, or drag a sprite straight
into a slot. **Heroes > Setup > Rebuild Art Library** re-scans the art folders and keeps sprites you set by hand.
**Import Art (one-off copy from lane-game-vfx)** is the first-time import only.

Painted boss views (Colossus, Rime Warden, Veil Tyrant, Cinder Swarm) use `figure`, `break`, `bg`, `cutin` and `fx`. A boss
with no figure falls back to the code-drawn body. Where the eyes, feet and halo sit on a new painting is set in that
boss's view file, so new boss art needs a programmer to place its landmarks.

## Effect feel

- `Resources/HeroesFxAssets` points at `Presentation`/`VFX/FxFeel`: shake, punch zoom, bloom, chroma, vignette, flash
  limits, particle counts and reduced motion.
- `Presentation/HeroesFeel`: flash and banner times, hurt flash length, floating number size and speed, big hit scale and
  drag distance.
- Players can switch Fast effects and Reduced motion in the Lab panel.

## Try things in a fight

The Lab panel has Cutscene preview buttons for each ability kind, **Play every cutscene**, **Preview
finisher** and boss attack previews (strike, sweep, open, piece). They only work in a running fight: open the Lab from the
pause menu, not from boss select.

## After any data change

1. **Heroes > Data > Validate catalog**.
2. Play a fight, or use the Fight Launcher.
3. Run the EditMode tests (Window > General > Test Runner). The parity tests must pass. If they fail, the change reached
   the rules in a way the HTML game would not play.

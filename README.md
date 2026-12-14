# Heroes (Unity)

A match-3 boss fight. You pick a team of five heroes, one per gem colour, and match gems to fill their bars and fire
their abilities while a boss counts down to its next attack. This project is the Unity 6 port of the HTML prototype in
`lane-game-vfx` (branch `heroes-vfx`, file `heroes.html`). The rules are a line-by-line port and tests prove they play
the same as the HTML game.

## Open and play

1. Install Unity **6000.3.6f1** through Unity Hub (Windows build support is enough; Android is not set up).
2. Add this folder in Unity Hub and open it. The first import takes a few minutes.
3. Open `Assets/Heroes/Scenes/Main.unity` and press Play. You land on the boss select screen.

Portrait 1080 x 2400 is the design size. Set the Game view to that aspect to see it as intended.

If the scene is ever broken, rebuild it: menu **Heroes > Setup > Create Main Scene**, then **Heroes > Scene > Add app to
Main scene**.

## Where things are

| Folder | What lives there |
|---|---|
| `Assets/Heroes/Logic/` | The rules: board, heroes, bosses, abilities, Lab switches. Plain C#, no Unity types. **Do not edit by hand**: it is the parity-proven port, and the EditMode parity tests compare it against recorded HTML games. Change numbers through the data assets instead. |
| `Assets/Heroes/Data/Heroes/`, `Data/Bosses/` | One ScriptableObject per hero and boss. Edit numbers, text and ability values in the Inspector. |
| `Assets/Heroes/Resources/` | `HeroesCatalog` (lists the hero and boss assets), `HeroesSettings` (every player setting), `HeroArtLibrary` (art per hero and boss), `HeroesFxAssets` (effect feel). |
| `Assets/Heroes/Presentation/` | What you see: `HeroesGame*.cs` (the fight screen, split into Flow, Hud and Input parts), `Screens/` (menus), `Settings/`, `Data/` (the asset classes), `HeroesFx.cs` (effects director), `Abilities/` (one cutscene per ability kind), `Boss/` (the four boss views: painted from the art library, with a code-drawn fallback). |
| `Assets/Heroes/VFX/` | The effect kit: shader, particles, rings, flashes, screen shake, hit-stop. |
| `Assets/Heroes/Art/` | Painted art. Drop new files in `Art/Inbox/` (see below). |
| `Assets/Heroes/Editor/` | Menu commands under **Heroes** in the menu bar. |
| `Assets/Heroes/Tests/` | EditMode (rules, settings, data) and PlayMode (fight, menus, effect screenshots). |
| `docs/` | Parity checklist against the HTML game, art inventory, ChatGPT art prompts. |
| `Tools/` | `fxcheck/check.sh` (compile check without Unity), `boss-art/copy_picks.py`. |

## Common changes

The full walkthrough for editing in the Editor is in [docs/designer-guide.md](docs/designer-guide.md).

**Change a hero or boss.** Select its asset in `Assets/Heroes/Data/Heroes` or `Data/Bosses` and edit it in the
Inspector. Hover a field for what it does. The catalog writes your values into the rules when Play starts. Leave the
name field alone: it is how the asset finds its rules entry. **Heroes > Data > Reset to code defaults** puts an asset
back to the HTML values.

**Change an ability.** Its numbers (power, hit, heal, bar size) are on the hero asset under Ability. The `kind` picks
which rule runs it (nuke, burn, heal, shield and so on) and which cutscene plays; a new kind needs code in the rules,
so that is a programmer change. Cutscenes are in `Presentation/Abilities/<Kind>.cs`.

**Change a setting.** Select `Assets/Heroes/Resources/HeroesSettings` (or **Heroes > Settings > Open settings asset**).
Each setting has a label, help text, default and a group: Main (boss and team screens), Settings (the short panel),
Lab (the experiments list) or Debug (hidden). Tick **favourite** to show a setting in the short Settings panel whatever
its group. Players' choices are saved in PlayerPrefs under the same keys the HTML game used (`heroes.lab`,
`heroes.gate`, ...). **Heroes > Settings > Clear saved player settings** wipes them on this PC.

**Add art.** Name the PNG after the hero or boss and drop it in `Assets/Heroes/Art/Inbox/`:

- `mirel-tidecall.png` is the card bust; `mirel-tidecall-splash.png` is a cutscene slot. Hero slots: `bg`, `char`,
  `fx`, `figure`, `cutin`, `splash`.
- `hollow-colossus.png` is a boss bust; boss slots: `bg`, `figure`, `break`, `cutin`, `fx`, `splash`.
- The name is the hero or boss name in lower case with hyphens, without a leading "The".

The file moves to its slot, gets sprite import settings, and the art library updates. A file already in that slot is
moved to `Art/Inbox/Replaced/`, never thrown away. Names that match nothing stay in the inbox with a warning in the
Console. `-char`, `-fx`, `-figure` and busts need a transparent background; `-bg`, `-cutin` and `-splash` are opaque.
Heroes without art show a coloured placeholder.

The menu commands for art are under **Heroes > Setup**: **Process Art Inbox** (runs the inbox by hand), **Rebuild Art
Library (merge, keeps hand-set sprites)** (rescans `Art/` and keeps sprites you set by hand) and **Import Art (one-off
copy from lane-game-vfx)** (the first copy from the HTML project; not needed again). Any PNG under `Art/` also gets
sprite import settings on import.

**Start a chosen fight.** **Heroes > Fight Launcher** picks boss, team, seed, Lab switches, level, rank and mode, then
enters Play mode on that fight. **Heroes > Play > Play from Main** opens `Main.unity` and presses Play. **Heroes >
Data > Validate catalog** reports typos in rule words and names on the hero and boss assets.

**Tune the effects.** `Assets/Heroes/Resources/HeroesFxAssets` points at the `FxFeel` asset: shake strength, hit-stop
length, bloom and flash caps, reduced motion.

## Tests

In Unity: **Window > General > Test Runner**, then run EditMode and PlayMode. From a shell (Unity must be closed,
one instance per project):

```
"C:/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults _run/edit.xml -logFile _run/edit.log
```

Use `-testPlatform PlayMode` for the fight and menus. `-testCategory Menus` takes menu screenshots and
`-testCategory Showcase` takes effect screenshots, both into `_run/fx/`. The parity tests in
`Tests/EditMode/ParityTests.cs` must always pass; if they fail after a data change, the change reached the rules
in a way the HTML game would not play.

`sh Tools/fxcheck/check.sh` compiles the presentation code in about a second without opening Unity (it needs a
`Library/` folder from one earlier Unity import).

## Working with AI agents

`AGENTS.md` has the house rules for coding agents, and `State.md` says what is done, what is open and what is next.

# Heroes (Unity)

A match-3 boss fight. You pick a team of five heroes, one per gem colour, and match gems to fill their bars and fire
their abilities while a boss counts down to its next attack. This project is the Unity 6 port of the HTML prototype
`heroes.html` in `lane-game-vfx` (the `heroes-vfx` branch of `lane-game`). The rules are a line-by-line port, and tests
prove they play the same as the HTML game. The game runs in the Unity Editor's Play mode; that is the only target.

## Open and play

1. Install Unity **6000.3.6f1** through Unity Hub.
2. Add this folder in Unity Hub and open it. The first import takes a few minutes.
3. Press **Heroes > Play > Play from Main** (or open `Assets/Heroes/Scenes/Main.unity` and press Play). You land on the
   boss select screen.

Portrait 1080 x 2400 is the design size. **Heroes > Play > Game view 1080 x 2400** sets the Game view to it.
**Heroes > Fight Launcher** starts a chosen fight straight away.

If the scene is ever broken, rebuild it: **Heroes > Setup > Create Main Scene**, then **Heroes > Scene > Add app to Main
scene**. After pulling new code, run **Heroes > Data > Build assets from code defaults** once, then **Heroes > Data >
Validate catalog**.

## Changing the game

[docs/designer-guide.md](docs/designer-guide.md) is the full guide for editing in the Editor without code: heroes and
bosses, rules text, settings, colours, layout and timing, art, effect feel, the Lab previews, and what to do when
something looks wrong. [State.md](State.md) says what is done, what is open and what is next. Plans, the parity checklist and art prompts are in
[docs/](docs/).

## Where things are

| Folder | What lives there |
|---|---|
| `Assets/Heroes/Logic/` | The rules: board, heroes, bosses, abilities, Lab switches. Plain C#, no Unity types. Unity leads the rules; see [AGENTS.md](AGENTS.md) before changing them. The EditMode parity tests compare bot fights with recordings made in Unity. Change plain numbers through the data assets. |
| `Assets/Heroes/Data/Heroes/`, `Data/Bosses/` | One asset per hero (17) and boss (4). Numbers, text and ability values. |
| `Assets/Heroes/Resources/` | `HeroesCatalog` (lists the hero and boss assets), `HeroesSettings` (every player setting), `RulesTuning` (boost, spell and wants text, team-up numbers), `UiTheme` (menu colours, fonts, sizes), `HeroesPalette` (gem, rarity and boss colours), `HeroArtLibrary` (art per hero and boss), `HeroesFxAssets` (effect feel). |
| `Assets/Heroes/Resources/Tuning/` | One tuning asset per source file: fight layout, HUD, board effects, damage numbers, every cutscene, painted boss placement. The table is in the designer guide. |
| `Assets/Heroes/Presentation/` | What you see: `HeroesGame*.cs` (the fight screen: Flow, Hud and Input parts), `Screens/` (menus), `Settings/`, `Data/` (the asset classes), `HeroesFx.cs` (effects director), `Abilities/` (one cutscene per ability kind), `Boss/` (the four boss views, painted from the art library with a code-drawn fallback), `Tuning/` (the tuning classes). |
| `Assets/Heroes/VFX/` | The effect kit: shader, particles, rings, flashes, screen shake, hit-stop. |
| `Assets/Heroes/Art/` | Painted art. Drop new files in `Art/Inbox/`. |
| `Assets/Heroes/Editor/` | Menu commands under **Heroes** in the menu bar, the Fight Launcher, the art inbox. |
| `Assets/Heroes/Tests/` | EditMode (rules, parity, settings, data, tuning) and PlayMode (fight, menus, effect screenshots). |
| `docs/` | Designer guide, parity checklist against the HTML game, art inventory, ChatGPT art prompts (`hero-art-chatgpt-messages.md`), part plans and notes. |
| `Tools/` | `fxcheck/check.sh` (compile check without Unity), `hero-art/copy_picks.py` and `boss-art/copy_picks.py` (check picked art and copy it into the inbox). |

## Tests

In Unity: **Window > General > Test Runner**, then run EditMode and PlayMode. From a shell (Unity must be closed, one
instance per project):

```
"C:/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults _run/edit.xml -logFile _run/edit.log
```

Use `-testPlatform PlayMode` for the fight and menus. `-testCategory Menus` takes menu screenshots and
`-testCategory Showcase` takes effect screenshots, both into `_run/fx/`. `-testCategory Clips` writes ten short motion
clips as numbered frames at 30 fps into `_run/clips/<name>/`; a run without a filter skips them. The parity tests in
`Tests/EditMode/ParityTests.cs` must always pass; if they fail, the rules play
differently than before. If that was the plan, record them again (see `Tools/parity/README.md`). Grep the log for `error CS`: a batchmode run can exit 0 with compile errors.

`sh Tools/fxcheck/check.sh` compiles the presentation code in about a second without opening Unity (it needs a
`Library/` folder from one earlier Unity import).

## Working with AI agents

`AGENTS.md` has the house rules for coding agents. `State.md` is where they, and you, see what is open.

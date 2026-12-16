# Four hit feel tests, for ChatGPT to build

Read `AGENTS.md` first; its rules hold here. This is the owner's own game. The ideas come from the owner's research file
"Hero Game Match VFX Research" (numbers 02, 12, 13, 38 and 44). Build all four as tests the owner can switch on and off.

## Where to work

- Make your own worktree and branch from `origin/main`: `git fetch origin`, then
  `git worktree add ../heroes-unity-hitfeel -b chatgpt/hit-feel origin/main`. Do not work in `Documents/heroes-unity`
  itself: the owner plays there and other workers use it.
- Commit on your branch, one commit per test. Do not push or merge into main. Stage files by path, never `git add -A`.
- Do not touch: `Assets/Heroes/Logic/` (the rules), `Presentation/Poses/`, `Resources/Poses/`, `Cutscene.cs`,
  `CutinBeat.cs`, `HeroBand.cs`, `Tools/pose-art/`. Another worker is changing those now.
- Never write `.meta` files by hand, never use `Time.timeScale`, and never hold the rules.

## The switches

Four toggles in the Lab, all off by default, so the game plays exactly as now until one is switched on. They are look
settings, so add them in `HeroesSettings.BuildCodeInfos()` beside `FastFx` (group Lab, not favourites) with plain labels
and help in `SettingText`. Do not add them to `Data.LabSwitches`, which is for rules. Each must work alone and with the
other three. Changing one takes effect at the next fight at the latest. Put every number in a new tuning asset class,
`HitFeelTuning`, with code defaults.

### 1. Boss bends during the freeze (`hitbend`)

Now a heavy hit stops the whole picture. With this on, the boss keeps moving through the stop and the rest holds.

- On a hero ability hit that calls hit-stop: the boss bends away along the line from the hero to the hit point, reaching
  about 25 to 40 px and 2 to 4 degrees, and shakes a little, fading over the stop. Then it springs back over about
  0.2 s, slower back than out.
- Only the boss figure moves: not the board, the health bar, the cards or the heroes.
- It adds to the boss's hurt pose (`BossPosePlayer`, `BossView.Flinch`) and does not replace it.
- Three to six sparks at the hit point may keep flying through the stop.
- Size follows damage. An ordinary match gets nothing new. Two hits close together use the stronger one; they never add up.
- The stop must not get longer.

Start from `FxClock.HitStop`, `FxStage.HitStop(tier)` and `HeroesFx.BossHit`. Effects marked `real` already run through a stop.

### 2. One bright centre in long chains (`onestar`)

The owner says that in long chains the animations pile up and can be too much.

- From chain link 3 on, only the newest blast has a bright white centre and full size. If two land together, the bigger has it.
- When a newer one starts, older rings, flashes and dust fade to about a third within 0.12 s and go behind the falling gems.
- The running chain count and the damage numbers stay easy to read.
- Chains must still feel bigger as they grow. Do not remove the climb in sound, ring size or count.

Start from `HeroesFx` (the `blast` event), `BoardFx.cs`, `BoardLook.cs` and the element blasts on the board.

### 3. A blast lights the next special (`lightnext`)

- When a blast reaches another blast gem or prism that then goes off, that gem's rim catches light in the colour of the
  first blast, the gem squeezes to about 85%, then goes off.
- Fit this into the time the game already waits between specials. Do not delay the rules.
- Show a link only when the events prove one blast's cells held the next special. If they cannot, show the rim and squeeze
  on the next special with no line between the two. Do not invent a link.
- If the events do not carry enough, write down what is missing. Do not change the rules.

### 4. Three different endings (`endings`)

The player should tell these apart with the sound off:

- **Stunned** (`BossView.OnBreak`): a stagger that sways and settles, about 0.6 s. The boss stays up.
- **Big attack cancelled** (`OnMegaBreak`): the gathered attack fails in its own material. Colossus: the raised arm loses
  its roots and drops in bark and dust. Rime Warden: the cold line along the lance cracks and falls. Veil Tyrant: the latch comes
  undone. Cinder Swarm: the moths scatter both ways. The attack's warning mark goes out on the same frame.
- **Defeated** (`BossView.Die`): the longest, about 1 to 1.4 s, echoing the element of the last hit.

Use the boss poses in `Resources/Poses/<boss>/` (read only), the sheets in `Resources/VFX/flip-*.png` (`flip-finisher`,
`flip-frost-burst` and `flip-shadow-burst` are free to use) and live particles. Do not use a still picture that only fades in and
out: the owner complained that effects looked like "2 pictures switched between each other".

## For all four

- **Reduced motion:** no bend, shake or squeeze. Use a steady rim or pose with the same meaning.
- **Fast effects:** the same meaning, shorter.
- No new full-screen white flashes. Stay under the cap of 48 particle systems (`WorstMoment` in `ClipShots.cs` checks it).
- No new pictures should be needed. If one is, list it instead of making it.
- Any graphic class made from `MaskableGraphic` needs `[RequireComponent(typeof(CanvasRenderer))]`, or it draws nothing in
  the Editor and gives no error.

## Done means

1. `sh Tools/fxcheck/check.sh` prints `fxcheck OK`. In a worktree, set `HEROES_SA` to the main folder's
   `Library/ScriptAssemblies`.
2. Tests: each switch is off by default, each starts its effect when on, and with all four off the old path runs.
   At least one test per switch compares pixels (see `FlipbookPlay.SheetsAndTrailsShowOnTheScreen`).
3. A clip for each switch, off and on, with the same seed, in `Tests/PlayMode/ClipShots.cs`: `feel-bend-off` and
   `feel-bend-on`, and so on.
4. If you can run Unity on your own worktree, run EditMode and the clips and look at the frames. If not, say so plainly.
5. A short report in `docs/hit-feel-report.md`: what is built, what is skipped, what nobody has seen moving yet.

Write in plain words with no em dashes.

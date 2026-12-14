# Part 9 plan: signature effects, boss attacks you can read, and juice

Written 14 Dec by the master session, from the user's goal: the game works with all features, every character has art,
one hero per element has nice effects, boss attacks are telegraphed and satisfying, the game feels good.

Script: `docs/part9/workflow.js`. One run: 12 build tracks in parallel worktrees (fxcheck only), a merge, one Unity
pass, then the master judges the pictures.

## 1. What the pictures show now

Looked at `_run/fx/` after the part 8 migrate (contact sheets of every Rare cutscene and every boss mega).

- The hero cut-in band (painted eyes, then the splash with the name card) is good. Keep it.
- What follows it is weak. Kiln Burst is one thin white streak, two plain rings and a number. Undertow, Bark Ward,
  Quickstep and Eclipse are white rings on the cards or the boss. Nothing says fire, water, bark, sun or dusk. The
  painted `-fx`, `-char` and `-bg` plates of each hero are barely seen.
- Boss megas: the cut-in band and the warning label are good. The hit is a thin white shard, a full-screen colour
  frame and a ring on the card. The boss figure does not wind up, and nothing travels that looks like the attack.
- Plain boss attacks and the board: correct, but small. Matches pop with a few sparks; chains and specials do not grow.

## 2. Rules for every track

- The fight rules and their timing do not change. `Assets/Heroes/Logic/` is never edited. Base cutscene length and hit
  time are locked by parity (`docs/designer-guide.md`, "Locked values"). Effects only change what is shown.
- Fast effects and Reduced motion must still work: every new effect goes through the existing kit so the feel settings,
  the flash cap and the pause freeze reach it. No full-screen flash outside `ImpactFrame`.
- Numbers go in the track's tuning class (`docs/part8/tuning-pattern.md`): new fields for new effects. An asset on disk
  beats a changed code default, so when you change an existing default, list the tuning class in your result
  (`resetTuning`). The Unity pass resets those assets to the code defaults. Never edit asset YAML.
- New shapes come from code (meshes, the kit's textures, the painted plates in the art library). No new image files.
- Each track adds `Assets/Heroes/Tests/PlayMode/Part9<Key>.cs` with `[Category("Part9")]` and 3 to 6 shots named
  `p9_<key>_...` that show the change at its best frames (pattern: `Part8W5.cs`, `FxCapture.cs`).
- Edit only your track's files. A kit primitive you need and do not have: build it as a private helper in your own
  file and name it in notes.

## 3. Tracks

`P` is `Assets/Heroes/Presentation`. HTML references: `heroes.html` on branch `heroes-vfx` of `lane-game`,
`lane-game-vfx/docs/vfx-spec.md` and `cutscene-storyboards.md`. The parity gaps are the `partial` and `missing` rows of
section 4 in `docs/parity-checklist.md`.

### Heroes: one per element (after the cut-in, the payoff)

Each hero track owns one ability file and its tuning class, and may add `P/Abilities/<Kind>Sig.cs`. Goal for each: a
player who sees one frame of the payoff can name the element and the hero. Use the hero's painted `-fx` plate (and
`-char` where it fits) from the art library, element coloured particles and shapes, a clear build, hit and settle, and a
reaction on what it touches (boss, cards or board). The shared hit strength (shake, hit-stop tiers) follows vfx-spec.

| Key | Hero, ability | Files | The picture to reach |
|---|---|---|---|
| H1 | Vessa Coalheart, Kiln Burst (nuke), Ember | `P/Abilities/Nuke.cs`, `P/Tuning/NukeTuning.cs` | A white-hot bolt with a fat ember trail from her card, the `-fx` fireburst plate slammed over the boss at the hit, a coal-orange shockwave, burning shards and embers that fall and cool, the boss lit orange for a moment. The storyboard for `nuke` is the reference. |
| H2 | Mirel Tidecall, Undertow (healx), Tide | `P/Abilities/HealX.cs`, `P/Tuning/HealXTuning.cs` | Every Tide gem on the board lifts a water droplet; the droplets stream in an arc to the hero cards; a wave washes across the card row left to right; each card gets a blue fill and bubbles, and the heal number rises on each card. The damage part hits the boss as a water crescent. |
| H3 | Thorne Mossback, Bark Ward (shield), Grove | `P/Abilities/Shield.cs`, `P/Tuning/ShieldTuning.cs` | Roots and bark plates grow up from under the card row and close over each card in a stagger, with leaves bursting at each close; the `-fx` shield ring plate pulses once over the team; the shield outline stays readable after. The small hit on the boss is a thrown bark slab. |
| H4 | Sola Brightstep, Quickstep (frenzy), Sun | `P/Abilities/Frenzy.cs`, `P/Tuning/FrenzyTuning.cs` | A burst of sun rays from her card, ribbon trails that sweep across the board, a gold rim and rising motes on the board for as long as Rush lasts, and a clear end beat when Rush runs out. |
| H5 | Wren Gloamweaver, Eclipse (ban), Dusk | `P/Abilities/Ban.cs`, `P/Tuning/BanTuning.cs` | A dark moon disc slides over the boss backdrop light, moths stream out, every gem of the banned colour on the board is veiled in violet and drained of colour, and the ban tag in the HUD is hit by a moth trail so the player sees where the rule lives. The hit on the boss is a crescent cut. |

### Bosses: wind-up, travel, impact, aftermath

Each boss attack gets four readable steps. Wind-up: the figure leans, glows or gathers at a named landmark, at the
moment the marker locks. Travel: a body in the boss's own material (bark, ice, chain and light, coal moths) that the eye
can follow to the target. Impact: sized by the attack's weight (vfx-spec shake and hit-stop tiers), on the card or
cells it hits. Aftermath: debris, frost, smoke or cinders that linger a moment. The mega is the biggest version and
uses the boss `-fx` image (unused today on Rime, Veil and Cinder: polish rows S14 to S16).

| Key | Files | Scope |
|---|---|---|
| B1 | `P/Boss/BossStage.cs`, `P/Boss/BossView.cs`, `P/Boss/BossPaint.cs`, `P/Boss/Colossus.cs`, `P/Tuning/BossStageTuning.cs`, `P/Tuning/ColossusTuning.cs` | Colossus attacks as above (bark fist strike, sweep, Hollow Crush). Shared telegraph: the marker and aim line pulse faster as the attack nears, the last move before a hit shows a clear "next" state. Parity gaps: guard chip and bend (Orrin), hex cracked-glass overlay on the boss, boss flash 0.3 s big and 0.08 s small. Add members only; rename nothing the other boss files use. |
| B2 | `P/Boss/RimeWarden.cs`, `P/Tuning/RimeWardenTuning.cs` | Rime Warden: strike (ice lance), frost, slash, sweep, Whiteout. Ice that forms on cells grows crystal by crystal. |
| B3 | `P/Boss/VeilTyrant.cs`, `P/Tuning/VeilTyrantTuning.cs` | Veil Tyrant: strike (chain), silence, drain, Veil mega. Silence and drain must show what they took and from whom. |
| B4 | `P/Boss/CinderSwarm.cs`, `P/Tuning/CinderSwarmTuning.cs` | Cinder Swarm: strike (coal moths), sweep, Wildfire. The swarm should move as a swarm. |

### Juice

| Key | Files | Scope |
|---|---|---|
| J1 | `P/BoardFx.cs`, `P/BoardLook.cs`, `P/BoardLookGems.cs` and their tuning classes | Match feedback that grows with size and chain (parity rows "Match feedback", "Born tween", "Specials and fusions"): gem pop shards by match size, light pulled into a new special before it slams in, bigger blasts and prism rays, board clear as the top tier. Gems squash on landing and settle. A swap that fails shakes back. |
| J2 | `P/HeroesFx.cs`, `P/DamageNumbers.cs`, `Assets/Heroes/VFX/*.cs`, `P/Tuning/HeroesFxTuning.cs`, `P/Tuning/DamageNumbersTuning.cs` | Director and numbers (parity rows "Shake tiers", "Hit reaction by weight", "Hero damage numbers", "Chain feedback", "Boss hit from a match", "Boss beat queue"): orbs from a match to the hero card and on to the boss, hero cards shove and tilt by hit weight, chain counter burst at chain 5 and up, the aimed shake lean. Keep every public member other files call. |
| J3 | `P/HeroesGame.cs`, `P/HeroesGame.Hud.cs`, `P/HeroesGame.Input.cs`, `P/HeroesGame.Flow.cs`, `P/HeroesFeel.cs`, `P/Screens/*.cs`, `P/Settings/*.cs` and their tuning classes | HUD and menus feel alive: buttons press and release, screens slide or fade in, hero cards pulse when their colour matches and glow when the ability is ready, hp bars lose health with a lagging pale bar, the boss hp bar shakes on big hits, results screen counts up and shows drawn stars (shapes from code, no font: polish row S18). Menus still reach the fight only through `IFightHost`. |

### Does it all work (priority 1)

| Key | Files | Scope |
|---|---|---|
| Q1 | new `Assets/Heroes/Tests/PlayMode/Part9Soak.cs`, `Assets/Heroes/Editor/TuningMenu.cs` | A soak test, category `Part9Soak`: a bot plays whole fights through the app (boss select, team pick, fight, results) for all four bosses, with teams that cover all 17 heroes and fire every ability, in single fight and daily mode, once with Fast effects on. It fails on any exception or error log, on a fight that does not end, and on a results screen that does not show. Report every failure with its log line; fix nothing outside your files. Also add `TuningMenu.ResetAllToCodeDefaults()` (public static, for `-executeMethod`): every asset in `Resources/Tuning` gets the values of a fresh instance of its class. |

## 4. After the run

The master reads the contact sheets in `_run/p9/sheets/`, does a fix round, commits metas by path, and updates
`State.md` and the handover. Art (hero busts) runs beside this in its own session and lands through `Art/Inbox/`.

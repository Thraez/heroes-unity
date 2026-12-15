# Effect and interface ideas 1: what to take from ChatGPT, and how to build it (15 Dec)

Sources, both in the ChatGPT project "Hero Game Match": the chat "Game Juice Ideas" with its research document (50 ideas),
and the chat "Install Unity Android Build Support" (phone build and frame rate). There is no separate chat about UI; the UI
ideas sit inside the 50. Nothing was downloaded, sent or approved there.

Checked against the code at 195311d and this evening's shots in `_run/fx`, with older ones in `_run/p6/shots` and `_run/m9/shots`. Costs, counts and
phone risks are estimates. Nothing here has been run or measured.

## The short version

The complaint is right, and the clock shows why. Fast effects ("Short cutscenes") is off by default, so the owner most
likely saw the full 2.4 second version:

| Seconds | On screen | Movement |
|---|---|---|
| 0 to 0.95 | Painted eyes | 7% zoom, a small drift, 18 dots, a glint |
| 0.86 to 1.16 | Band with the hero slides in | The slide |
| 1.16 to 1.48 | Hero settled in the band | 5% zoom. One burst of motes |
| 1.48 to 1.60 | Band wipes shut | |
| 1.52 to 1.80 | The attack leaves the hero's card, down in the row | Nothing ties it to the picture just shown |

So the hero picture is settled for a third of a second, it does not act, and the attack starts somewhere else. Three
changes fix most of it: make the figure move, keep real particles running across both pictures, and let the attack
start in the hero's hand and break out of the band. None needs a longer cutscene or new art.

One more find, worse than the complaint: 11 of the 17 heroes have no cutscene figure, so their band shows a giant initial on a
flat colour (`_run/fx/cutin_brann-ashward_t500.png` is a letter B). Only the five Rares in the plan and Orrin have the picture.
Every hero has a hips-up cut-out and a splash that can fill the gap today.

## Ideas worth doing, best first

Cost: S is under half a day, M about a day, L several days. "Flow side" means game flow owns the file (`AGENTS.md`).

| # | Idea | What the player sees | Where | Cost | Phone risk |
|---|---|---|---|---|---|
| 0 | A real hero in every band | Brann, Pyra, Oska and eight others appear instead of a letter | `Cutscene.BuildBand`: when `art.char` is missing use `art.figure`, with `art.splash` darkened behind it. Own size and position in `CutsceneTuning` | S | Low |
| 1 | Living figure | Cloak, hair and water sway; the hero leans back, then throws the weight forward | New grid mesh for `charImg` in `Cutscene.BuildBand` | M | Low: one picture, about 100 small quads |
| 2 | The attack starts in the hand | Fire, water, thread or ribbon leaves the prop, crosses the band edge and reaches the boss in one line | `Nuke`, `HealX`, `Shield`, `Frenzy`, `Banish` | M | Low |
| 3 | Moving emitters | A trail stays in the air behind whatever moves | `FxParticles.Build`, see step 0 | S | Low |
| 4 | One stream over both pictures | The same embers or drops drift over the eyes and on over the band, so it reads as one shot | `CutinBeat`, `Cutscene` | S | Low |
| 5 | More time for the hero, less for the eyes | Hero settled for about 0.6 s instead of 0.3, same total length | `CutinBeat` times, and the slide's end (a fixed 0.42) in `Cutscene.BuildBand` | S | None |
| 6 | Heavy and light debris | Coals, bark or drops fall fast while fine sparks or mist hang | Each `Impact` | S | Low if it replaces bursts |
| 7 | Contact shape on the boss | A small painted hook, wedge or arc where the blow lands | `Impact`, new art | S | Lower than a full-screen frame |
| 8 | Boss bends the way it was hit | Pushed along the blow, not to a random side | `BossView.Hit` | S | None |
| 9 | Vessa's fire stops hiding Vessa | Her face stays visible while the fire builds | `Cutscene.BuildBand`, `fxImg` | S | Lower |
| 10 | Thread through the real Dusk gems | A gold thread picks up each gem, pulls tight and snaps | `Banish.cs`, `ShatterSig.cs` | M | Low |
| 11 | Wave behind the faces | Undertow keeps its crest, heroes stay readable | `HealX.BuildWave` | S | Lower |
| 12 | A few sparks move during hit-stop | The hit holds, but the air does not freeze dead | `FxStage.Track` | S | None |

Evidence for 9: in `_run/fx/cutin_vessa-coalheart_t500` the fire plate covers half her face and the tongs. For 11: in
`a2_swell_1` the wave hides three heroes and ends in a hard diagonal edge, and in `_2` and `_3` the row is still washed blue.

## Already in the game

- Hit-stop, shake with lean, camera punch, two-tone impact frames, flash cap.
- Motes pulled into Vessa's kiln, a travelling bolt, and the number, hp and boss reaction on one beat (`TakesHit`).
- Boss recoil on ability hits. Only the direction is random.
- Waiting specials glow and flare when their turn comes (`BoardFx.primeMark`), so "light the next special" is done.
- Rising chimes, chain counter and stronger looks per chain step.
- Mega Break: the Colossus's arm goes limp, its light flickers and the trunk cracks. All four bosses have their own version.
- Frost cells shown before they freeze, moths before the Cinder strike, charge orbs, a charge sweep, the Rush rim.
- Results: stars stamp in, the score counts up, "new best" tags, damage per hero.
- A signature effect for every ability kind (the `Sig.cs` files), so the other 12 heroes need tuning, not new systems.

## Verdict on every idea in the chat

Numbers are ChatGPT's. "Smaller" says which version to build.

### Contact and motion

| # | Idea | Verdict |
|---|---|---|
| 1 | Painted contact shapes instead of one full-screen frame | Yes. Three grey shapes tinted per element |
| 2 | Uneven recoil, boss more than hero | Yes. Pass a direction to `BossView.Hit` |
| 3 | Weapon smear | Yes, as a strip mesh. `NukeSig.Ribbon` already does this |
| 4 | Carry the motion across the cut | Yes. The main fix |
| 5 | Bigger hits get bigger treatment | Yes. Mostly tuning: ticks get a nick, heavy casts the contact shape, kills and Mega Breaks the full frame |
| 6 | Hit a body part | Smaller: one or two contact points per boss. A hit on any part would need cut-up figures |
| 7 | Three sound layers | Smaller: one contact sound per element, made in code like the rest. Nobody has listened to the current mix yet |
| 8 | Dim the surroundings | Already in cutscenes. No for board play: another full-screen layer, and the player is reading the board |
| 9 | Reactions instead of idle bounce | Smaller: tilt, shift and glow on the one figure picture. New poses for 17 heroes is too much art. Flow side |
| 10 | One number per beat | Already for casts. No grouping in chains: it would hide who did what |

### Board

| # | Idea | Verdict |
|---|---|---|
| 11 | Crack, pop, settle | Already, after the feel pass. Try fewer rings, not more layers |
| 12 | Light the next special | Already in |
| 13 | One bright accent in a long chain | Yes. Fade older rings early when a new blast fires |
| 14 | Gather into the new special | Already: it pulls in light and slams. Tuning only |
| 15 | Different paths per blast | Smaller: the rows and columns sweep outward from the special. All needed cells are in the `blast` event |
| 16 | Thin outline for planned, paint for done | Already for frost. Use the same rule for any new board warning |
| 17 | Full clear ripples cell by cell | Yes, as a delay by distance. No full-screen plate |
| 18 | Charge lands with the orb, prop reacts | Yes. Landing exists; the prop glow is new and needs a point marked on each figure |
| 19 | Clear failed and held swaps | Yes. The failed swap is done. A held swap only shows one picked gem, so the player cannot tell it was accepted |
| 20 | Link between paired hero pieces | Not yet. Hero pieces are a Lab mode with unsettled rules, and `piece-link` is already on the art list |

### Heroes

| # | Hero | Verdict |
|---|---|---|
| 21 | Vessa, crescent from the tongs | Yes, in the plan |
| 22 | Wren, thread through the gems | Yes, in the plan |
| 23 | Mirel, conch and a thin waterline | Yes, in the plan |
| 24 | Thorne, bark ridges that chip | Smaller: ridges at the cast, and one chip burst when a shield absorbs a hit. Skip three painted wear states |
| 25 | Sola, ribbon as the Rush clock | Yes, on the current rim |
| 26 | Orrin, shield turns into the blow | Smaller: the hit line bends to him, with a gold contact arc. A turning shield needs a separate shield picture |
| 27 | Pyra, brand that spits sparks | Smaller: one spark burst per burn tick. Stoke has its fire |
| 28 | Brann, light drawn to the fallen | Smaller: an ember trail to each raised hero |
| 29 | Dawn, reflection moves a delay mark | Yes. The move dots in the attack box can slide |
| 30 | Garro, stamp each Sun gem | Yes, with Temper's cells and one hammer |
| 31 | Lio, vine ripens gems | Already close. Moving leaf trail only |
| 32 | Moss, drops to each bar | Already (`RallySig`) |
| 33 | Oska, wave grows per Tide gem | Yes, one foam crest per count. The count exists |
| 34 | Pell, out as a hit, back as a heal | Already close (`SiphonSig`). Check the return stream reads |
| 35 | Ione, thinner and longer cut | Yes, tuning of `LastxSig` |
| 36 | Vey, mark that snaps when used | Smaller: a small snap on boosted hits, at most one per 0.3 s |
| 37 | Quill, ink round the real gem | Already (`StashSig`) |

### Bosses and the end of the fight

| # | Idea | Verdict |
|---|---|---|
| 38 | Hollow Crush loses its support | Smaller: limp arm is in. Add falling root pieces and cut the attack warning on the same beat |
| 39 | Arm drags before the sweep | Smaller: a short pull back and bark chips from a moving emitter |
| 40 | Ice grows on the exact cells | Already |
| 41 | Whiteout has a hard front line | Smaller: sharpen the painted front. `rime-burst` is on the art list |
| 42 | Lock closes in two moves | Yes, small: needs body and shackle as two pictures |
| 43 | Moths form a wedge | Smaller: change where they gather. Swarm size stays the same |
| 44 | Daze, Mega Break and kill look different | Yes. Different length and one icon each |
| 45 | Finish in the element that killed | Smaller: tint the death sparks and light. No new death per element |
| 46 | Falling and rising mirror each other | Smaller: slide, tilt and dim the figure. Flow side |
| 47 | Results echo the fight | Yes, small |

### Quality

| # | Idea | Verdict |
|---|---|---|
| 48 | Fast and Reduced motion keep the meaning | Yes. Rules below |
| 49 | Air behind, action in the middle, few bits in front | Yes, with one limit: particles cannot go behind a figure inside the band, so the far layer stays UI images |
| 50 | Spend effects on what tells the player something | Yes. Measure on the phone first |

### From the Android chat and the first answer

| Idea | Verdict |
|---|---|
| Ask for 60 frames a second | Yes, first. No code sets `Application.targetFrameRate`, and Unity uses 30 on phones when it is unset. This is the likely reason the owner's phone felt rough, though nobody has measured it |
| Keep the HUD clear of camera hole and gesture bar | Yes. The project draws outside the safe area and no code reads `Screen.safeArea` |
| ASTC textures, smaller imports for small art | Yes, after reading a build report. The test build was about 201 MB |
| Boss remains drift behind the victory stars | Smaller: 12 dying embers as UI images |
| Three poses per hero | No for now. Redrawn poses rarely line up, and a mismatch makes the "two pictures" problem worse. Try Vessa alone, after the moving figure |

### ChatGPT's own art list

| Piece | Verdict |
|---|---|
| Three Vessa poses | No for now, see above |
| Flame arc and a separate hot core | Yes as one picture, `ember-arc`. Two separate paintings will not line up; cut the core from the bright part |
| Three contact frames | Yes: `fx-contact-hook`, `-wedge`, `-arc` |
| Thread, knot, snap, moth wings | Yes except the moths: `BanSig` already cuts one from Wren's plate |
| Hollow Crush broken parts | Later. `colossus-debris` and `grove-vine` cover the falling pieces for now |
| Board chips, blast edge, special ignition | No. `fx-gemshard` is already asked for and the primed glow exists |
| Recorded sounds | No. Sound is made in code; tune it after someone listens |
| A pain pose per boss | No. Every boss has a broken picture |
| Ice edge and corner pieces | No. `rime-cellframe` and `rime-bloom` cover it |
| Two-part Veil lock | Later, with idea 42 |
| Bark shield in three wear states | No. One chip burst: `grove-ward-chip` |
| Foam front | Already asked for as `tide-wash` |
| Prop motion pairs | No. Glow and tilt first |

## Skip, and why

- **A longer or held cutscene.** Casts repeat all fight, and it needs the rules hold.
- **More bloom, flash or shake.** The kit has plenty. Every "fair" in the polish reviews came from too much light.
- **Full-screen dim on board blasts.** Costs fill on the phone and hides the next move.
- **More than one full impact frame in a chain.** Unsafe for flash-sensitive players, and it stops meaning anything.
- **Poses or wear states for all 17 heroes.** The grid mesh gives most of the life with no new art.
- **Imitating a named game's look.** Take the timing lessons only.

## Build plan A: ability cutscenes with real particles

### Step 0: the kit (do this first)

The particle layer is Unity's ParticleSystem, built in code and drawn between canvas layers. Pictures, strips and meshes
are uGUI. These limits decide what can be built:

| Limit today | Change |
|---|---|
| Particles move with their emitter (local space), so nothing leaves a trail | `FxBurst.trail`: custom simulation space set to the layer. Check shake and zoom still carry it |
| Nothing follows a moving point | `s.Follow(ps, () => point)` moves the emitter each frame |
| Only a circle emits | `FxBurst.box` for drifting across the band or along the hero row |
| Hit-stop and the half-speed wind-up slow every system | `FxBurst.real` for the few that must keep moving. Still stops on pause |
| One system per gem or hero | `Fx.EmitAt(points, burst)`: one system, many places. Do this for `ShatterSig.Break`, which makes one per gem |
| 48 systems at most; the oldest one-shot is cut without a word | A cast may keep 10 alive. Use `rate` with a fixed `duration`, not repeated bursts |
| The band's mask does not cut particles | Use it. Particles on `CineMid` draw over the band and under the name, and spill past the frame on purpose |
| Particles are square | `ember-tongue`, `dusk-wisp`, `grove-thorn` and `fx-dust` stay as sprites |

Timing trap: particle lives run on the effect clock, which goes at half speed from story time 0.45 to 0.9. A 0.4 s life
then lasts 0.8 real seconds. Stretches of story time must use `s.Real(a, b)` and `real`.

Then three shared pieces:

1. **Living figure.** Draw `charImg` as an 8 x 12 grid. Feet, face and prop stay pinned; only the edges sway, up to 14 px.
   Lean, hop and scale go on the `charImg` transform, not the grid, because the kiln, acorn and rune effects find their
   place through that transform. `BuildBand` writes its scale every frame, so fold the new motion in there.
   `FrenzySig.PlateGfx` is a working example of a picture on a grid.
2. **Shorter eyes.** Eyes leave at story time 0.20 (was 0.30), glint at 0.11, band starts at 0.17 and its slide ends at 0.30
   (was 0.42, written as a number in `BuildBand`). Both ends must move, or the hero gains nothing. The band is then
   settled from 0.30 to 0.60. Do idea 0 first, or eleven heroes swap painted eyes for more of a letter. `In`, `Out`, `Glint` and `ShotStart` are constants used by every hero, so
   move them to `CutinBeatTuning` and look at all 17.
3. **Break-out.** At 0.58 an unmasked copy of the figure appears on `CineFront` over the closing band, grows to 1.12 and
   fades by 0.70, while the attack leaves from the same point.

New points to mark on the art, in tuning: tongs tip, conch mouth, both fists, wrists and ankle bells, shuttle and free hand.
`lantern`, `acorn` and the two runes exist. Place them by looking at the picture.

### Clock used below

Story time is what the code uses (0.9 is the hit). Fast effects plays it 1 to 1.

| Story | 0 | 0.17 | 0.30 | 0.50 | 0.58 | 0.62 | 0.76 | 0.90 | 1.05 | 1.20 |
|---|---|---|---|---|---|---|---|---|---|---|
| Full, seconds | 0 | 0.54 | 0.95 | 1.31 | 1.45 | 1.52 | 1.66 | 1.80 | 2.15 | 2.40 |

### Rules for every hero

- **Fast effects:** same story in 1.2 s. Drop the drift over the eyes and the break-out, use 60% of the counts, keep the
  source, the travel, the contact and the result.
- **Reduced motion:** no sway, lean, break-out, zoom, punch, shake or slow motion. The band fades in instead of sliding.
  Drift at half speed and 40% of the counts, no streaks. The contact shape fades in place. The attack's path shows as
  a line that brightens, not something flying.
- **Camera:** keep the current push and the cut to the boss at 0.62. From 0.50 to 0.62 the focus follows the prop.
- **Low setting later:** `FxFeel.particleScale` 0.5. `rate` and `count` already obey it.
- New bursts replace old ones; they do not stack on top.

### Vessa, Kiln Burst (`Nuke.cs`, `NukeSig.cs`)

| Story | Beat | Particles and pictures | Figure and camera |
|---|---|---|---|
| 0 to 0.20 | Heat over the eyes | `ember-coal` box, 14 a second, rising. Keeps running to 0.58 | Eyes as now |
| 0.17 to 0.30 | Band in | `fx-smoke` tinted dark, 4 large along the bottom | Coat and braid sway |
| 0.30 to 0.58 | Kiln breathes in | 24 `ember-coal` pulled to `lantern`, in place of the 24 dots. Fire plate held to 35% and behind her | Leans back 4 degrees |
| 0.58 to 0.62 | Swing | Fire strip from the tongs tip; moving sparks, 100 a second | Swings 7 degrees forward, 120 px toward the boss, breaks out |
| 0.62 to 0.90 | Flight | Current heat sleeve, but starting at the tongs tip and bending past her card. Coal trail, 60 a second | Focus to the boss |
| 0.90 | Hit | `ember-burst`, hook contact shape, 10 heavy coals (gravity 2200), 24 fine sparks rising | Boss pushed along the flight |
| 0.95 to 1.20 | After | 8 smoke puffs, 6 coals still falling | Settle |

- **Pay for it:** impact sparks 36 to 20, embers 40 to 16, the 20 late embers to 0, shake tier 6 to 4.
- **Peak:** 7 systems, about 130 particles.
- **Fast:** kiln pull is 14 coals; hit is 6 heavy and 14 fine.
- **Reduced:** the kiln brightens, a fire line fades in from tongs to boss, hook shape and number.

### Mirel, Undertow (`Swell.cs`, which plays `HealX.cs`)

| Story | Beat | Particles and pictures | Figure and camera |
|---|---|---|---|
| 0 to 0.20 | Water over the eyes | `tide-drop` box, 10 a second, rising slowly | Eyes as now |
| 0.12 to 0.50 | Conch breathes in | Drops lift off the Tide gems as now; 22 `tide-drop` swirl into the conch mouth | Robes sway most of the five; she rises 20 px |
| 0.50 to 0.62 | She blows | `tide-foam` fan from the mouth, 16, 60 degrees wide. `tide-wave` crosses the band and wipes it shut | Leans 5 degrees into it, breaks out |
| 0.62 to 0.88 | Streams | Current drops to each card. One moving trail behind the blade, `tide-drop`, 50 a second | Focus on the row, as now |
| 0.90 | Hit | One `tide-splash`, 12 heavy drops, 8 foam. No ring | Small push along the blade |
| 0.88 to 1.14 | Wave heals | Body behind the figures, a thin crest in front at chest height. One emitter rides the crest: foam 40 a second, drops 30 | Each hero lifts 8 px as it passes |
| After | Calm | 10 bubbles along the ledge, one system. Blue tint gone by 0.5 s | |

- **Pay for it:** one crest emitter replaces the five spray bursts.
- **Peak:** 6 systems, about 120 particles.
- **No Tide gems:** conch, blade and hit only.
- **Fast:** no bubbles; conch pull is 12.
- **Reduced:** a still waterline fades in low across the row, each heal number lands on it in turn.

### Thorne, Bark Ward (`Shield.cs`, `ShieldSig.cs`)

| Story | Beat | Particles and pictures | Figure and camera |
|---|---|---|---|
| 0 to 0.20 | Pollen over the eyes | `fx-glow` tinted sap, 10 a second, and 4 `grove-leaf` | Eyes as now |
| 0.16 to 0.50 | Runes wake | 18 `grove-leaf` spiral into `acorn`, in place of the drawn leaves. Rune glows as now | Very little sway; he sinks 30 px |
| 0.58 to 0.62 | Fists down | Two `fx-dust` sprites at the fists, 12 bark pieces jump | Drops 60 px in two frames, band jolts |
| 0.62 to 0.86 | Roots run out | Current roots and frames. Dirt follows the root front along the ledge, 40 a second | Shake tier 1, as now |
| 0.64 to 0.90 | Slab flies | Current slab with a real leaf trail, 40 a second, in place of six copies | Focus on the row, as now |
| 0.90 | Hit | Wedge contact shape, 12 heavy bark pieces, 8 slow leaves | Boss pushed back, slow return |
| 0.90 to 0.96 | Wards lock | One `EmitAt` over the standing heroes: 4 chips and 2 leaves each | Each figure dips 6 px as its ward locks |
| 1.05 to 1.20 | After | 10 leaves settle on the ledge | |

- **Art:** `colossus-debris` works for bark now. It matches the Colossus too closely, so `grove-ward-chip` is listed below.
- **Peak:** 7 systems, about 120 particles.
- **Fast:** fists, slab, hit and locks. No pollen or settling leaves.
- **Reduced:** runes brighten, ward frames fade in from Thorne outward, wedge and "+65".

### Sola, Quickstep (`Frenzy.cs`, `FrenzySig.cs`)

| Story | Beat | Particles and pictures | Figure and camera |
|---|---|---|---|
| 0 to 0.20 | Gold dust over the eyes | `sun-glint` box, 10 a second, drifting sideways | Eyes as now |
| 0.17 to 0.50 | She dances | Trails from wrist and ankle bells, 2 systems, 20 a second each | Sways from -6 to 8 degrees in two steps with a 50 px hop. Ribbons and skirt sway fast |
| 0.50 to 0.62 | Faster | Two gold silhouettes of her, 60 and 120 ms behind | Colour drains, as now; she leaps out of the band |
| 0.62 to 0.88 | Ribbons run | Current three ribbons, each head trailing `sun-glint`, 25 a second. The hard ray star goes; one soft `sun-flare` in its place | Focus to the board |
| 0.90 | Time stops | 24 glints hang still for 0.12 s, then fall. Clock plate as now | No push: the boss freezes, it is not struck |
| Rush | Ribbon runs the rim | One glint trail at the leading end, 10 a second, until Rush ends. It stops when the clock waits | None |

- **Peak:** 6 systems, about 110 particles, then one during Rush.
- **Note:** one picture cannot spin. The sway, hop and silhouettes suggest it; do not flip the art.
- **Fast:** one trail, no silhouettes.
- **Reduced:** still figure, clock fades in, rim shows time as a plain shrinking line.

### Wren, Eclipse (`Banish.cs`, `ShatterSig.cs`)

The default is `banish`. The moon and moths in `Ban.cs` and the `p9_h5` shots belong to the old version.

| Story | Beat | Particles and pictures | Figure and camera |
|---|---|---|---|
| 0 to 0.20 | Dust over the eyes | `fx-glow` tinted violet, 10 a second, with 4 gold glints | Eyes as now |
| 0.17 to 0.50 | Thread drawn | Gold strip between shuttle and free hand. 16 violet motes swirl in | Cloak sways slowly; thread hums 3 px |
| 0.50 to 0.62 | Thread thrown | Thread end leaves the band toward the board, trail of `sun-glint`, 40 a second | Leans 6 degrees, breaks out |
| 0.62 to 0.86 | Gems caught | Thread runs left to right through every Dusk gem in step with the current shadow sweep. A knot on each; shells as now | Focus to the board |
| 0.86 to 0.90 | Pulls tight | Slack goes to nothing, gems shrink 6% | Two frames of stillness |
| 0.90 | Snap | Thread parts in the middle, ends whip back. 12 glints. `dusk-slash` and 10 `dusk-shard` on the boss | Light push |
| Break | Gems burst | One `EmitAt` for all gems: 3 shards each, at most 30. Smoke puffs as now, at most 8 | Shake as now |
| After | The rule stays | One loose end flies to the ban tag and ties a knot there. 3 moths follow, cut from her plate as in `BanSig` | None |

- **Path:** sort the cells by x, then y, so it never doubles back. One gem: thread goes straight to it. No Dusk gems: the
  thread snaps in her hands and the boss hit plays.
- **Peak:** 6 systems, about 90 particles.
- **Fast:** no moths; thread is drawn through the gems in 0.2 s.
- **Reduced:** thread fades in over the gems with its knots, then fades as they break. No whip.

### Phone cost

Counts this size are rarely the problem. Large see-through pictures are: the two dims, the wash, the band's stacked
layers and big glows can paint the screen several times a frame, and bloom runs on top at full resolution. Before
adding anything, set 60 fps and profile Kiln Burst, a Swell cast and a long chain on the phone. If it drops frames, cut
in this order: full-screen layers, bloom, big glows, then counts.

### Order and proof

1. Step 0, with tests for trail space, `Follow`, `EmitAt`, the real clock and pause.
2. A real hero in every band, then the living figure and shorter eyes. Show the owner a clip now; this may settle half the complaint.
3. Vessa. Compare old and new on one seed, then five casts in a row.
4. Wren, then Mirel, Thorne, Sola.
5. Shots at story 0.10, 0.25, 0.45, 0.60, 0.75, 0.90, 1.05 for full, Fast and Reduced. Run `fxcheck` after each hero.

Done when the owner can say, with the sound off, where the attack started and what it hit.

## Build plan B: interface

The current look is good and should stay: dark panels, gold trim, painted figures. These are fixes and feedback, not a redesign.

| Order | Change | What the player gets | Where | Cost | Phone risk |
|---|---|---|---|---|---|
| 1 | 60 frames a second | Smoother swipes and falls. Keep a 30 option for battery | `HeroesApp` start, a Lab setting. Flow side | S | More heat; test for 15 minutes |
| 2 | Safe area | Boss name, pause button and bottom row clear of the camera hole and gesture bar. Backgrounds still fill the screen | Play rect fit in `HeroesGame`, frame in `HeroesApp.BuildFrame`. Flow side | M | None |
| 3 | Readable name card | Hero name and rarity no longer lost on bright art | `Cutscene.BuildNameCard`, `cardPos` | S | None |
| 4 | Running count readable | Undertow's small blue count gets a dark pill; now it is thin text lost on the boss's head | `BossPlate` status row | S | None |
| 5 | Held swap shown | Both gems get a linked outline when the game has taken the swap and is waiting | `HeroesGame.Input` (`heldA`, `heldB`), board overlay. Flow side | S | None |
| 6 | Ban tag with a picture | A crossed-out Dusk gem and the swaps left, with Wren's knot | `BossPlate` status row | S | None |
| 7 | One accent in long chains | Old rings fade as the next blast fires; counter gets one strong stamp at the end | `BoardLook`, chain event in `HeroesFx` | S | Lower |
| 8 | Prop glow when ready | Kiln, conch, acorn, bells or shuttle flares as the bar fills | `HeroStage`, one point per figure. Flow side | S for five, M for all | Low |
| 9 | Daze, Mega Break and kill told apart | One icon and one rhythm each: short wobble, sudden collapse, long fall | `BossStage`, `BossPlate` | M | Low |
| 10 | Move dots slide on delay | When Dawn stalls the boss, the added dots slide in | `BossPlate` attack box | S | None |
| 11 | Results echo the fight | Longest chain counts up fast with one stamp if it is a record; 12 embers in the boss's colour drift behind the stars | `ResultsScreen` ticker. Flow side | S | None: UI images |
| 12 | Fallen and wounded figures | A hero under 25% tilts 3 degrees and dims a little; a fallen one slides down behind the ledge | `HeroStage`. Flow side | M | None |

Evidence for 3: in all five `cutin_*_t500` shots the name, rarity and half the ability name sit on the lower edge of the
band's art. The band's lower edge reaches about canvas y 740 on the left and the card's top is near 1040, so it has to
drop about 300 px to clear it. If that puts it too far from the art, move it less and put `ui-name-brush` under it.
Evidence for 4: `_run/fx/a2_swell_1` and `_2`.

Reduced motion: 8 is a steady glow, 10 and 11 appear at once, 12 keeps the dim without the tilt. Fast effects only
changes 3. Items 1, 2 and 5 have no Reduced version because they carry information or comfort, not show.

Do 1 and 2 before the next phone build. Check 2 in the Device Simulator with one hole-punch and one tall phone.

Outdated rule: `AGENTS.md` says not to install the Android module. The owner has installed it and made a build, so that line
should change.

## Images the chat already holds

Five drawings. They are only in the chat, so the owner has to save them. No prototype folder or handover from ChatGPT was found
in this repo or in Documents. The chat is paused on a permission question (`node_repl`), so its Unity prototype looks unfinished.

| Image | Use | Verdict |
|---|---|---|
| Flame crescent, hooked tip | Vessa's swing, drawn along the strip | Use. It covers `ember-arc` below |
| Gold braided knot with a loose end | Wren's knots, the snap, the ban tag | Use for the tag and one large knot. Too detailed at gem size |
| Moss and bark ridge with gold trim | Thorne's ward on the ledge in front of each hero | Use, if it stays under the faces and clear of the strips |
| Wren pulling a thread tight, hips up | Her figure in the band at 0.50 | Try. The thread and shuttle match the plan exactly, but the crop differs from her current full-body cut-out |
| Vessa with tongs raised, hips up | Her contact pose at 0.58, swapped under the fire strip | Try second. Same crop problem, and the tongs are raised where her current picture holds them low |

They were judged on screen, not at full size. Check edges and transparency first.

## New images to make

**After cutting:** BLACK items are additive, CUTOUT items are alpha. WHITE ONLY items take the element tint; all others are drawn
white. Items 5, 6 and 7 are sheets of 4 square cells; the rest are single pictures. Add each effect piece to the lists in
`FxArt.cs` (`sheets`, `additive`, `grey`) and to `jobs.py`. A BLACK piece left out of `additive` shows as a black box. The
`icon-` and `ui-` pieces go to `Resources/UI` and load through `UiArt`; turn black into transparency for those.

Every plan above works without these; the code shape or a current painting stands in. Paste the STYLE, COLOURS,
BACKGROUND RULES and FRAMING paragraphs from `docs/art-requests-1.md` first, then these lines. Save as `<id>.png` in
`C:\Users\pvpro\Documents\heroes-art-raw\requests-2\`.

### For plan A

1. ember-arc. One crescent of flame like the path of a swung weapon, thin at the lower left, widening, and ending in a hooked bright tip at the upper right. Coral red and ember orange body with a yellow-white core line, ragged flame edge on the outer curve. Wide 3:2. BLACK. Skip it if the owner saves the chat's version.
2. fx-contact-hook. One hooked slash mark, a short curved stroke that ends in a sharp splintered burst at the right, with open space above it. Square 1:1. BLACK, WHITE ONLY.
3. fx-contact-wedge. One blunt impact mark: a thick flattened wedge pushed in from the left, with short broken chunks of light thrown to the right. Square 1:1. BLACK, WHITE ONLY.
4. fx-contact-arc. One broken shield arc: a thick curved band bulging to the right, cracked in three places, with small shards leaving the cracks. Square 1:1. BLACK, WHITE ONLY.
5. ember-coal-heavy. Four lumps of burning coal in a row with clear gaps, each a different drawing: black cracked rock with glowing orange seams and a short flame on top. Solid and heavy, not sparks. Wide 3:2. CUTOUT.
6. tide-bubble. Four round water bubbles in a row with clear gaps, each a different drawing: thin glacier blue rim, small ice white highlight, almost empty inside. Wide 3:2. BLACK.
7. grove-ward-chip. Four curved chips of brown bark in a row with clear gaps, each a different drawing: moss on the outer side, a thin worn gold edge, pale wood where it broke. Wide 3:2. CUTOUT.
8. sun-ribbon-tip. The leading end of a silk dance ribbon flying to the right: a small loose knot with a gold bell at the right and two ribbon tails, coral and gold, trailing left. Wide 3:2. CUTOUT.
9. dusk-thread. One straight tight strand of twisted gold thread running across the exact middle and off both the left and the right edge, the same thickness all the way, with tiny violet glints. The top and bottom thirds stay empty. Wide 3:2. BLACK.
10. dusk-knot-small. One very simple tight knot of gold thread, bold and round, readable when tiny, with two short thread ends pointing left and right. Square 1:1. CUTOUT.
11. dusk-snap. A gold thread at the instant it snaps: two frayed ends curling away from each other, left and right, with a small star of gold light between them and a few loose fibres. Square 1:1. BLACK.

### For plan B

12. icon-ban-dusk. One bold flat icon with a soft bevel: a tall six-sided gem outline with a thread spindle laid diagonally across it like a bar. Readable at 40 pixels. Square 1:1. BLACK, WHITE ONLY.
13. icon-dazed. One bold flat icon with a soft bevel: a cracked eye with a small spiral in place of the pupil. Square 1:1. BLACK, WHITE ONLY.
14. icon-mega-broken. One bold flat icon with a soft bevel: a raised fist split in two by a jagged crack, the halves shifted apart. Square 1:1. BLACK, WHITE ONLY.
15. icon-boss-down. One bold flat icon with a soft bevel: a toppled crown with one broken point, lying on its side. Square 1:1. BLACK, WHITE ONLY.
16. ui-name-brush. One wide horizontal stroke of near-black plum paint, solid in the middle, with dry ragged brush ends at the left and right and a hint of thin warm gold along the lower edge. Nothing on it. Wide 3:2. CUTOUT.
17. ui-chain-burst. A wide flat burst of light to sit behind a counter: uneven painted rays thrown left and right, short at top and bottom, with a calm dim centre where a number will go. Wide 3:2. BLACK, WHITE ONLY.
18. ui-record-laurel. Two small laurel branches of worn gold curving up from a tiny rose gem at the bottom centre, open at the top, with the middle empty. Square 1:1. CUTOUT.

Already asked for in `art-requests-1.md`, so not repeated: `fx-spark`, `fx-crack`, `fx-groundglow`, `tide-wash`, `tide-ring`,
`tide-crescent`, `grove-ward-ground`, `fx-gemshard`, `sun-dome`. Of those, plan A gains most from `tide-wash` (Mirel's low wave
front), `tide-crescent` (her blade) and `grove-ward-ground` (under Thorne's roots).

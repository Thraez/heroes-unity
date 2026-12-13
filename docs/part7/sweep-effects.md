# Parity sweep: effects, cutscenes, boss behaviour

Reference: `heroes.html` copy in the scratchpad (line numbers below are that copy). Unity paths are under
`C:\Users\pvpro\Documents\heroes-unity\Assets\Heroes\`. Status: done / partial / missing. Read only; nothing else was written.

## 0. Things the brief had wrong or that change the picture

| Item | Finding | Evidence |
|---|---|---|
| Boss art | All four bosses now have 7 painted slots (bg, figure, break, cutin, fx, splash, bust) imported and in the art library. Only `Boss/Colossus.cs` reads them. State.md and the brief are stale. | git `a1af7ae`; `Resources/HeroArtLibrary.asset` lists 4 bosses; `Presentation/Boss/Colossus.cs:66` is the only `BossArt(` call in boss code |
| Finisher | The HTML has no finisher either. `fin_start` and `fin_draw` are left undefined on purpose, so `CD.F.hold` is always 0 and `cdExt()` adds nothing. The "finisher" preview just plays a nuke. Not a Unity gap. | heroes.html:3513-3514, 1247, 1226 |
| Storyboards in the HTML | Only `nuke` (Kiln Burst, also re-wrapped at 4179) and `shield` (Bark Ward, 3862, 4195) have real storyboards. Every other kind uses `CINE_SB.generic`. Unity has a dedicated storyboard for all 17 hero kinds, so it is ahead of the HTML here. | heroes.html:1422, 1463, 3709, 3862; blocks 3486-3505 are empty stubs |
| Storyboard doc vs code | `Abilities/*.cs` are written to the doc's FAST column and stretched to 2.4 s in full mode (`Cutscene.cs:213-223`, `ToStory`). Shake and hit-stop tiers are mostly lower than the doc (doc says S6 for most; Unity uses S2 to S5). | `docs/cutscene-storyboards.md` section 4 to 7 vs `Abilities/*.cs` Impact() |

## 1. Ability kinds (17 with heroes, 4 stand-ins)

Beats checked per kind: wind-up, release, impact (impact frame, shake, hit-stop), result. Shared layers (dim, letterbox, name card,
slanted portrait band, camera push, hold A 0.9 s and hold B 0.3 s) are built once in `Cutscene.cs:397-556`. All 17 have a Unity file
and the director finds it by reflection (`Cutscene.cs:236-262`). "Persists" = readout stays after the shot ends.

| Kind (hero) | Unity file | HTML | Wind | Rel | Imp (IF / shake / stop) | Result | Persists | Status and gap |
|---|---|---|---|---|---|---|---|---|
| nuke (Vessa) | Abilities/Nuke.cs:45-72 | real, 1463 and 3709 | yes | yes | IF2, S6, H3 | smoke, number | n/a | done, matches the doc bar |
| nukex (Oska) | Nukex.cs:73-138 | generic | yes, per-gem flares | yes, tooth stream | IF1-2, S4-6, H2-3 by n | foam, heal glow | n/a | done |
| lastx (Ione) | Lastx.cs:76-146 | generic | yes, dark by miss | yes, hairline then crescent | IF2-3, S4-6, H2-3 | seam, bonus chip | n/a | done |
| burn (Pyra) | Burn.cs:58-106 | generic | yes | yes | IF1, S5, H2 | sigil with 4 notches | no (shot only; HUD tag "Burning" in `HeroesGame.Hud.cs:358`) | partial: no notch counter that burns down per move on the boss. Fix in `Abilities/Burn.cs` plus a boss overlay in `Boss/BossStage.cs` |
| siphon (Pell) | Siphon.cs:57-100 | generic | yes | yes | IF1, S5, H2 | threads to cards, heal motes | n/a | done |
| hex (Vey) | Hex.cs:47-140 | generic | yes | yes | IF1, S4, H2 | brand and "x1.5" chip | no (HUD tag "Marked n moves") | partial: brand vanishes with the shot; doc wants it on the boss body with moves-left. Fix in `Boss/BossStage.cs` |
| stun (Dawn) | Stun.cs:63-161 | generic | yes | yes, beam | IF2, S4, H2 | sun pips, "+N MOVES" | no | done (boss line shows the new timer) |
| ban (Wren) | Ban.cs:56-103 | generic | yes | eclipse | IF1, S4, H2 | thread ribbon on board top | no | partial: ribbon is not kept with 8 notches. Fix in `Abilities/Ban.cs` plus board overlay in `BoardFx.cs`. `unban` event also has no message |
| convert (Lio) | Convert.cs:63-115 | generic | yes | yes | IF1, S4, H2 | board wave, badge | board is the result | done |
| stash (Quill) | Stash.cs:43-124 | generic | yes | yes | IF1, S3, H1 | ghost gem into card, "STASHED" | HUD stash slot | done |
| healx (Mirel) | HealX.cs:52-100 | generic | yes | yes | IF1, S2, H1 | plus glyphs, pillar | n/a | done |
| shield (Thorne) | Shield.cs:64-128 | real, 3862 | yes | yes | IF1, S3, H1 | bark plates, lock | HUD shield outline | done |
| selfshield (Orrin) | SelfShield.cs:76-109 | generic | yes | yes | IF1, S0, H1 | slab on card | HUD shield outline | done (no shake, doc says S4) |
| rally (Moss) | Rally.cs:61-98 | generic | yes | yes | IF1, S2, H1 | bar flare, ready ring | n/a | done |
| revive (Brann) | Revive.cs:63-130 | generic | yes, 2x motes | yes | IF1, S3, H1 | pillars, wings, rings | n/a | partial: doc's 600 ms hold for Rekindle not present. Fix in `Abilities/Revive.cs` |
| frenzy (Sola) | Frenzy.cs:62-128 | generic | yes | yes | IF1, S2, H1 | clock ring, afterimages | rush border in HUD (`Hud.cs:232`) | done |
| forge (Garro) | Forge.cs:78-116 | generic | yes | yes | IF2, S6, H3 | anvil rim, card frames | no (rim does not cool for 6 s) | partial: rim is shot-only. Fix in `Abilities/Forge.cs` plus a HUD rim in `HeroesGame.Hud.cs` |
| strike, sweep, open, piece (no hero) | none; `GenericAbility` at `Cutscene.cs:96` | generic | n/a | n/a | n/a | n/a | n/a | same as HTML (generic). Doc says do not ship open and piece. Not previewable (`LabPanel.cs:58` lists hero kinds only) |

Shared director features:

| Feature | HTML | Unity | Status |
|---|---|---|---|
| Hold A lead-in 0.9 s, hold B 0.3 s, off in Fast effects | 1185-1190, 1266-1288 | `Cutscene.cs:140-211`, `HeroesGame.cs:112-123` | done |
| Wait for a boss beat before the lead-in (max 2.5 s), 12 s failsafe | 1186, 1281 | `Cutscene.cs:146, 192`, `HeroesFx.cs:285` | done |
| Ability's own hit swallowed (number, bar) | 1255, 1250 | `Cutscene.cs:352-364` | done |
| Name card: portrait, hero, ability name, rarity | 1371-1388 | `Cutscene.cs:514-535` | done |
| Name card effect line (`CINE_CAP`, e.g. "A sharp single hit") | 1194-1199, 1396-1401 | absent | missing. Fix in `Cutscene.cs` BuildNameCard; text can come from `Sp.Text` or a CAP table |
| Camera zoom 1.14 full, 1.06 fast, punch at impact | 1185-1186, 1331-1338 | `Cutscene.cs:546-548` push is 0.06 in both modes | partial: full mode should reach 1.14. Fix in `Cutscene.cs` TickShared |
| Letterbox about 8.5 percent, dim to 35 percent | 1344-1348 | `Cutscene.cs:408-427` (9.6 percent, 62 percent black) | done |
| Caster card lifts and grows | 1339-1343 | HeroesFx CardGlow only | missing (small). `HeroesFx.cs` CardOffset |
| Preview buttons for each kind | 1403-1407, 1226 | `LabPanel.cs:66-77`, `Cutscene.cs:283-300` | done, but 17 kinds only (no strike/sweep/open/piece/finisher) |
| Previews lock input | `cdLock` 1202 | `InputOpen` reads `g.cine` only (`HeroesGame.Input.cs:164`); `CutsceneDirector.Holding` is never read | missing, confirmed. Fix in `HeroesGame.Input.cs` (add `Director.Cine.Holding`) |
| Team-up banner | 1666 legacy: flash, gold ring per member, text | `Cutscene.cs:366-372` text, ring on finisher only | partial: no per-member rings or flash |
| Reduced motion in cutscene (no zoom, no tilt) | 1332 | `FxStage.cs:148-170` zeroes shake, punch, hold zoom | done for the setting |

## 2. Bosses

Four beats = target (marker), warning (Lock plus wind-up), shot (travel), impact (landing). Marker, line and tiers are shared code in
`Boss/BossStage.cs`. Tier facts: HTML `FX_T` 789-799; Unity `BossView.Land` `BossView.cs:141-145` gives normal S2 H2, mega S5 H4.

| Boss | Pattern (HTML 128-135) | Unity | Target | Warning | Shot | Impact | Status and gap |
|---|---|---|---|---|---|---|---|
| Hollow Colossus | strike | `Colossus.cs:590` | marker plus knot swivel (`:445`) | Lock plus arm lift, root crack (`:445-490`) | fist drops | Land S2 H2, crater, no impact frame (`:669`) | partial: HTML strike has 2 impact frames (FX_T 790). Fix: `Colossus.cs` strike landing |
| | sweep | `Colossus.cs:702` | row marker | arm draws back, sweep line (`:490-512`) | arm swings flat | stagger S3 plus H1 on first card (`:772`) | done |
| | mega Hollow Crush (strike x3) | `Colossus.cs:590` mega branch | marker | cutin band at charge (`:517`), dim ring | fist 1.5 cards | IF3 inverse, S5, H4 (`:676`) | done. No background dim to 60 percent (HTML 2885); fix in `Colossus.cs` |
| | pieces spike, shell | `BossStage.cs:83`, `BoardFx.cs:244` | n/a | none | generic pose only | ring per op; boom glow plus S3 | partial: no boss-style mote to the cell, no spear up the column, no boom impact frame, no dent/crack/clear art per op (HTML 2552-2573, 2801-2822). Fix in `Boss/Colossus.cs` plus `BoardFx.Piece` |
| Rime Warden | strike (lance) | `RimeWarden.cs:344` | marker, head turn (`:252`) | Lock, head turn | thrown icicle | Land S2 H2 (`:363`) | partial: no strike impact frame |
| | frost | `:FrostCast` (332) | board | blade raised | cast burst, crystals via `BoardLook.Frost` | S3 at `:392`, no H1 | partial: missing hit-stop H1; the per-cell crystal timing is done (`HeroesFx.cs:181-187`) |
| | slash | `:Slash` (333, 433-452) | marker | blade arc overhead | diagonal cut | IF2, S4, H3 (`:451-452`) | done; column band reads through ice cells |
| | sweep (sleet) | `:Sleet` (334) | row marker | no wind-up key beyond lean | sleet wall | S3 plus H1 (`:509`) | done |
| | mega Whiteout (strike x3, ice 4) | `:Whiteout` | marker | blizzard dim (`:526`), cutin none | giant lance | IF3 inverse, S5, H4 (`:556-558`); ice via `frost` event | done |
| | pieces lock, shell, spike | as above | | | | | partial, same as Colossus |
| Veil Tyrant | strike (judgment ray) | `VeilTyrant.cs:346` Judgment | marker, eye narrows (`:284`) | Lock | gold ray | Land S2 H2 (`:397`) | partial: no strike impact frame |
| | silence | `:Silence` (353) | marker | eyes narrow | veil tendril (`:443`) | Land plus ring plus "SILENCED" (`BossStage.cs:89`) | done. No padlock-spring on `unhush` (HTML 2574) |
| | drain | `:Drain` (354) | whole row marker | corona inhales | threads to every card, bolts back (`BossStage.cs:99`) | S1 only (`:487-488`) | done; hurt weight is 1, HTML is light 0 (`HeroesFx.cs:177`) |
| | mega Void Verdict (strike x3 plus hush) | `:Verdict` | marker | third eye, void corona, dim (`:502`) | verdict beam | IF3 inverse, S5, H4 (`:519-521`) | done |
| | pieces spike, eye | as above | | | | | partial, same |
| Cinder Swarm | strike | `CinderSwarm.cs:332-370` | marker, lean (`:267`) | moths lean at card | three moths dive | Land S2 H2 | partial: no strike impact frame. Moths 30 to 46 px (`:63`), small |
| | sweep | `:Sweep` | row marker | sheet | band of moths, card per 45 ms | S3 plus H1 (`:405`) | done |
| | mega Wildfire (sweep x3) | `:Wildfire` | row marker | moths crush into sun (`MegaCharge :275`) | all dive | IF3 inverse, S5, H4 (`:446-447`) | done. No background dim; fix in `CinderSwarm.cs` |
| | pieces spike, eye | as above | | | | | partial, same |

Boss-level behaviour shared by all four:

| Feature | HTML | Unity | Status |
|---|---|---|---|
| Marker Watch and Lock brackets, kind label, mega count | 1114-1141 | `BossStage.cs:164-190`, `:215-233` | partial |
| Marker Fire state (white core, snaps in) | 1118 | none: marker keeps showing the next plan during the beat | missing. Fix in `BossStage.cs` (hold the beat's kind and target from `bossatk`) |
| Aim line boss to card at Lock, retarget slide plus ghost, unknown-target chip "?" | 1127-1136 | lerp only (`:172`) | missing. `BossStage.cs` |
| Kind icon in the chip (colour-blind cue) | 1086-1096 | text only | missing. `BossStage.cs` BuildMarker |
| Boss line names the attack in flight ("Strike on Mira!") | `fxBossLine` 1080 | `HeroesGame.Hud.cs:366-400` shows the next plan; blank during a cutscene | missing. Fix in `HeroesGame.Hud.cs` |
| Mega warning stamp, charge ring, dots, break progress | 2535-2542 | `BossStage.cs:192-233` | done |
| Mega broken: ring shards, BROKEN stamp, IF2, H3, S4 | 2527-2534, 957 | `BossStage.cs:105-113` | done |
| Fizzle puff plus tag | 2610 | `BossStage.cs:115` | done |
| Boss death then entrance, name stamp | legacy 1649 plus cd | `BossStage.cs:63-78`, `HeroesFx.cs:307-320` | done |
| Hurt weights (light drain 0, normal, heavy slash and boom) | FX_T `w` | `HeroesFx.cs:177` only mega and slash = 2 | partial |
| Hero card down: H4, S4, IF1, grey tilt | 946 | `HeroesFx.cs:194-199` smoke and ring only | missing. Fix in `HeroesFx.cs` case "down" |
| Shield break adds one hit-stop tier | 946 | none | missing (small) |
| Boss attack queue (beats one after another, boss-side events held behind a beat) | 848-909 | none: each event plays at once, `attackLand` tracks the last beat | partial by design. Overlaps are possible when two attacks land close together |
| Beat gate for input | 963 | `HeroesGame.Input.cs:16-60` | done (setting-controlled) |

### Painted art, what the other three need once they use it (read from `Colossus.cs`)

The art is already imported for all four. `Colossus.cs` does this and the other three views would copy it:

| Step | Colossus code | Needed in |
|---|---|---|
| Read the entry, `painted = figure != null`, `UseArt` flag for tests | `:64-67` | RimeWarden, VeilTyrant, CinderSwarm `Build()` |
| Constants: art size 400 x 600, feet row, landmark UVs read off the PNG (eye, hollow, shoulder, crown) | `:36-45`, `ArtAt :147` | per boss: Rime (visor, chest seam, blade shoulder, crown), Veil (mask eyes, third eye, halo, sceptre grip), Cinder (core centre) |
| One holder object so every painted part leans together | `:83-90` | all three |
| Figure image, silhouette flash copy (`FxMat.Silhouette`), break pose image | `:92-100` | all three; each boss's `*Flash` parts must switch to the painted sprite |
| Hide the code body when painted, keep its effect parts (cracks, lights) re-anchored to the landmarks | `ShowCodeBody :241`, `PartP :160` | all three |
| `-bg` cropped by `uvRect`, tinted, behind the boss | `BuildBg :166-181`, `BgTint` | all three (choose crop rows per image) |
| `SetBroken` swaps to the `-break` pose, updates `Targets` so the impact frame silhouettes the right sprite, and moves landmarks; called before `base.OnMegaBreak()` and in `Die()` | `:184-196`, `:543`, `:559` | all three |
| `-cutin` band when a mega starts charging (0.6 s, cropped around the eye) | `PlayCutin :200-235`, trigger `:517` | all three |
| `-fx` and `-splash` | not read by any boss code | either use `-fx` in the mega charge or drop it |

## 3. Events the rules emit (grep `ev(g, {t:` in the HTML)

Unity handlers: `HeroesFx.PlayInner` (`HeroesFx.cs:144-213`), HUD toasts `HeroesGame.Hud.cs:156-196` (HudSee), input `HeroesGame.Input.cs:51-66`.
Dispatch is by `GameEvent.T` string, so a missing case is silently ignored.

| Event | HTML source | HTML look (legacy 1591-1675 unless noted) | Unity | Status |
|---|---|---|---|---|
| match | 705 | `fxC_match` 3330: pops, orbs, pulse, S1 plus H1 at 5+, tags `x2`, `+15%`, `revive`, `down` | `BoardFx.Match`, `BoardLook.cs:25-70` | partial: S1 on 5+ but no H1; multiplier and revive/down tags absent |
| spell | 711 | `fxC_spell` 3345: outline, shape name, heal ring, shield rings, S1 | `BoardLook.cs:266` | done (heal bolt, ring) |
| chain | 735 | `fxC_chain` 3356: S1 or S2, H1 at 4+, burst at 5 | `DamageNumbers.Chain` only | partial: no shake or hit-stop. `HeroesFx.cs` case "chain" |
| blast | 699 | `fxC_blast` 3375: kinds S2H1, S3H2, S4H2+IF1, S5H4+IF2; name stamps | `BoardLook.cs:142-205`: S2H1, S2H1, S3H2, S4H2; no IF; no stamps | partial: tiers one lower for prism, wide blast, board clear; no "Blast!" "Wide blast!" "Prism!" "Board clear!" text. Fix in `BoardLook.Blast` |
| fusion | 689 | `fxC_fusion` 3362: pull, flare, text, then blasts 120 ms later | `BoardFx.Fusion :174`, banner in Hud | done |
| born | 734 | `fxC_born` 3408: light pulls in, slam, ring, S1 or S2 | `BoardFx.Born :99` ring and glint | partial: no pull-in, no S2 for prism |
| fall | 637 | gem fall | `BoardFx.Fall :84` | done |
| swap | 599 | swap tween | `BoardFx.Swap` | done |
| shuffle | 587 | toast | `Board.Shuffle`, Hud toast | done |
| places | 625 | white ring on both cards plus toast | Hud toast only | partial: rings missing |
| stash | 607 | no visual in HTML | none | n/a (parity) |
| special | 421 | Part C ability hit; note | `Cine.Special` | done |
| cine | 413, 496 | cutscene | `Rares.Cast`, `Cine.Begin` | done |
| teamup | 461 | flash, gold ring per member, text | `Cine.Teamup` text plus finisher ring | partial |
| bosshit | 383 | orb from match, number, stack, total, "x1.5" chip | `HeroesFx.cs:216-245`, `DamageNumbers.cs:65-112` | partial: multiplier chip (hex, vulnerable) missing |
| break | 374 | legacy flash plus text | `BossStage.Break` stamp "STAGGER" plus view reaction | done |
| megabreak | 385 | IF2, H3, S4, shards, stamp | `BossStage.cs:105` | done |
| megafizz | 313 | puff plus tag | `BossStage.Fizz` | done |
| bossatk | 310, 317 | beat per kind with T table | `HeroesFx.cs:171-180` -> `BossView.Attack` | partial, see section 2 |
| piece place | 283 | mote in boss style, outline settles 140 to 100 percent, burst | `HeroesFx.cs:209`: ring after 0.22 s | partial |
| piece boom | 292 | spear up column, S3 H2 IF1 | `BoardFx.Piece :249`: glow plus S3 | partial |
| piece dent, crack, clear (eye, lock, other), defuse | 299-304, 731 | per-op art, charge motes to card | `BoardFx.Piece :250`: one ring for all | partial |
| piece free | 583 | rings on shells and locks | the event has no `j`, so `Int("j")` is 0 and a stray ring plays on cell 0 (`BoardFx.cs:246-250`) | wrong: should ring every shell and lock cell. `BoardFx.Piece` |
| frost | 322, 328, 332 | crystal per cell, timed | `HeroesFx.cs:181-187`, `BoardLook.Frost` | done |
| thaw | 517, 582 | facets fly off | `Board.Thaw` | done |
| hush | 323, 340 | padlock snaps, bar drains 300 ms | `Boss.Hush` ring plus "SILENCED"; padlock in HUD | partial |
| unhush | 515 | padlock springs open, ring | none | missing. `HeroesFx.cs` |
| drainall | 336 | gold threads, ghost bars | `Boss.DrainAll` bolts | done |
| guard | 350 | shield hex at guard card | `HeroesFx.cs:167` | done |
| hurt | 357 | shove, tilt, white, tint, shards, hp ghost | `HeroesFx.cs:247-266`, `CardHit :60` | done (shield-break and crack art in `RareKit`/HUD only) |
| down | 360 | H4, S4, IF1 | smoke plus ring | partial |
| revive | 237 | ember line, stand-up | ring and embers (`:200-205`) | done |
| ready | 396, 400 | ring | `HeroesFx.cs:193` | done |
| boost | 469 | toast | Hud `:176` | done |
| offer | 480 | boost modal | state-driven panel (`HeroesGame.cs:190-198`) | done |
| nextboss | 251 | flash, name text, green ring per card, held to cutscene end | not an event case: state change drives `Boss.BeginTransition` after `!Cine.Active` (`HeroesFx.cs:314`); name stamp | partial: deferral works, flash and per-card rings absent |
| over | 390 | killing cast defers it; loss drain 600 ms grey | `HeroesGame.Input.cs:65` and `FightHostAdapter.cs:48`; win plays `Boss.Die` after the cutscene (`:319`) | partial: no loss drain; see section 4 |
| rushhit | 502 | sweep band plus S3 | none | missing. `HeroesFx.cs` |
| rushend | 503 | toast | Hud `:180` | done |
| unban | 584, 598, 606 | toast "X gems fall again" | none | missing. Hud `HudSee` |

## 4. Claims in State.md: confirmed or refuted

| Claim | Verdict | Evidence |
|---|---|---|
| No finisher hold | Confirmed, but not a gap: the HTML ships none (`fin_start` undefined) | heroes.html:3513-3514; Unity has no `F.hold` equivalent; `Cutscene.cs` has no finisher |
| `nextboss`/`over` not deferred to the cutscene end | Half refuted. Boss swap and death do wait for the cutscene by state, not by event: `if (now >= shown.bossHold && !Cine.Active) Boss.BeginTransition()` and `!Cine.Active` before `Boss.Die()` (`HeroesFx.cs:314, 319`). The results screen is not gated: `FightOver` fires on `g.over` and shows 1.1 s later (`FightHostAdapter.cs:48`, `HeroesApp.cs:250-252`, `UiTheme.cs:70`). The cutscene tail after a killing hit is about 0.6 s, so in practice results open after it. A cast that is longer than 1.1 s after the hit would be cut off. No loss drain at all | heroes.html:957-958 (`cdDefer`), 1256-1258, 1143-1147 |
| Previews do not lock input | Confirmed | `HeroesGame.Input.cs:164`, `Cutscene.cs:154` (`Holding` unused) |
| Impact-frame strokes faint | Not confirmed. Code: 10 to 16 additive wedges, 500 to 1500 by 26 to 54 px at 3x HDR over a 0.95 fill (`FxGfx.cs:158-190`). They last 2 to 3 frames. No capture in `_run/fx` shows the frame itself (nuke_t933 is already after it). Needs a 1-frame capture at the impact. Also missing against the HTML: merge of overlapping frames, 3 Hz limit between frames, low-mode version, reduced-motion local flash (`fxImpactFrame` 1000-1016) | `FxGfx.cs:158`, `FxStage.cs:205-214` |
| Cinder moths small | Confirmed: 30 to 46 px on a 1080 canvas, darts 46 to 60 px | `CinderSwarm.cs:63`, `:359-392` |
| Colossus `-fx` image unused | Confirmed (and `-splash`): boss code reads bg, figure, broken, cutin only | `Colossus.cs:72, 93-96, 203`; no `art.fx` or `art.splash` in `Boss/` |
| `BossAsset` colours unread | Confirmed. `body`, `rim`, `accent`, `core` are only written by `FillFromCode`; views use `HeroesPalette.Boss` | `Data/BossAsset.cs:81-84`, `BossView.cs:46`, `HeroesPalette.cs:29-34` |
| `?fxslow`, `?fxdebug` absent | Confirmed. No `FxSlow` or debug overlay anywhere in `Presentation` or `VFX` | heroes.html:776, 778, 1148 |

## 5. FX core items not listed above

| Item | HTML | Unity | Status |
|---|---|---|---|
| Shake tiers S0 to S6 | 779 (0,3,5,9,12,16,18 px) | `FxFeel.cs:12` (0,9,14,26,35,46,52), about 2.9x | done |
| Hit-stop H0 to H5 | 780 | `FxFeel.cs:17`, same ms | done |
| Flash cap 3 per second | 781, 996 | `FxStage.cs:205` | done |
| Particle caps and adaptive low mode (22 ms average on, 14 ms off) | 781, 969-975 | only `maxSystems` 48 (`FxFeel.cs:40`); no auto low mode | partial. `FxStage.cs` |
| Shake never adds; shove leans 2 frames | 985-994 | `FxStage.cs:194-203, 148-156` | done |
| Hit-stop never stacks, effect clock only | 989 | `FxKit.cs:24-31` | done |
| Fast effects switch | 1183 | `HeroesGame.FastFx`, `Cutscene.cs:139` | done |
| Reduced motion (setting) | 777 | `FxStage.cs:148-170`, `RareKit.cs:76` | partial: setting works; impact frames do not become local flashes; OS preference not read |
| Displayed-state holds | 822-843 | `Shown` (`HeroesFx.cs:338-377`): boss, hero, ice, piece holds, ghost bars | done |
| Held cards stay put until a killing cast ends (`CD.killed`) | 829 | boss bar yes; hero heal between bosses not specifically held | unverified |
| Loss drain (grey, 600 ms after the killing beat) | 1143-1147 | none | missing. `HeroesFx.cs` plus `FxStage.cs` saturation |
| Mega release darkens background to 60 percent | 2885 | Rime and Veil only (`Fx.Dim`) | partial. Colossus and Cinder |
| Damage numbers: stack of 6, running total, big number | 3242-3280 | `DamageNumbers.cs:65-112` | done; multiplier chip missing |
| Chain counter | 3262-3268 | `DamageNumbers.Chain :129` | done (no glow at 5+) |
| Fall and born tweens | 637, 3408 | `BoardFx.cs:23-110` | done |

## Gaps (sorted by how much a player would notice)

1. Boss attack landings have no impact frame for plain strikes and slashes on Colossus, Rime, Veil and Cinder (HTML FX_T gives strike 2 frames), and a downed hero gets no H4, S4 or impact frame. Fix in `Boss/BossView.cs` `Land` and `HeroesFx.cs` case "down".
2. No loss drain: a defeat shows no grey fade (heroes.html:1143). `HeroesFx.cs` and `FxStage.cs`.
3. Three boss views are code-only although all four now have painted art. Copy the `Colossus.cs` steps listed in section 2 into `RimeWarden.cs`, `VeilTyrant.cs`, `CinderSwarm.cs`. State.md and the README art note are stale.
4. The marker never shows Fire, has no aim line, no icon, and the boss line names the next plan, not the attack in flight. `Boss/BossStage.cs`, `HeroesGame.Hud.cs`.
5. Boss pieces: placement, spike boom (spear plus impact frame), dent, crack, clear and defuse all share one ring. `BoardFx.Piece`, boss views.
6. Board specials: blasts are one tier lighter than the HTML with no impact frames and no name stamps; chain and 5-match lack hit-stop. `BoardLook.cs`, `HeroesFx.cs`.
7. Previews do not lock input (a swap during a preview changes the board). `HeroesGame.Input.cs`.
8. Name card has no effect line; full-mode camera push is 1.06 instead of 1.14. `Cutscene.cs`.
9. Persistent status readouts for hex, burn, ban and forge vanish with the shot (HUD tags carry hex and burn only). `Boss/BossStage.cs`, `Abilities/`.
10. Small missing event looks: `unhush`, `rushhit`, `unban`, `places` rings, `piece free`, team-up member rings, nextboss flash and card rings, damage multiplier chip.
11. Mega release background dim missing on Colossus and Cinder; frost has no hit-stop.
12. Reduced motion does not turn impact frames into local flashes and ignores the OS setting; no adaptive low mode; `?fxslow` and `?fxdebug` have no equivalent.
13. Impact-frame stroke strength is unproven either way: take a one-frame capture at the impact before changing it.

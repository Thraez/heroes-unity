# Owner feedback, 15 Dec (after part 10, sound and tutorial)

The owner's words, kept as written. This is the spec for the next rounds.

## Design feedback

> the UI UX down here looks meh, the colored bars feel cheap, the squares i dont know what means, the font feels off,
> the hp is hard to read, the charge counter also feels off with the numbers, maybe segments is better or a charge
>
> the name of the ability doesnt say much if it doesnt say what it does
>
> the cool abilities look pretty nice, some have worse quality than the rest and some might require more assets
>
> i think it does feel a bit off when some heroes do almost no damage, probably all should do decent damage because
> otherwise they might feel useless and the ability are the differentiators
>
> the way they are bobbing feel off
>
> maybe they should be above the merge board, no background color but rather have the UI below them and they tand as
> standring prites and the boss might be able to attack them, or maybe we can do some different wireframes to test how
> it should look
>
> the boss also looks of just statically standing there
>
> grove, boss 1 of 3, reads poorly font and color wise. Spike doesnt say much, it would be nice to know what it does
>
> the healthbar and crackbar looks cheap, the crack itself looks cheap too, maybe a daze or confusion is better
>
> maybe if lots of special gems are stacked they happen one at a time rather than all at once making some of them
> sometimes useless?
>
> Lio briarshoot ability feels pretty bad to make stuff green element but he is the only green element, unless he has
> high damage.
>
> the bosses should probably have more interactive stuff with the board, not to the point of feel bad but so you feel
> that they are doing stuff, maybe the boss should also act more often so you feel more pressure
>
> the yelloe element abilities that allow you to do free moves needs to be more visually clear what it does and how
> long it lasts, maybe it should also last a bit longer, and the timer for how long it lasts should pause during
> animations
>
> all hero abilities should be readable and understandable

## Bug hunt on the current main (b5d5877)

1. Menu music plays over the fight after Pause, Change team, Back to the fight. `Resume` (`HeroesApp.cs:235`) never
   asks for the fight track again.
2. Cinder Swarm guarded strike lands on the wrong card: moths, flare and scorch hit the original target while the hit
   goes to the guard (`CinderSwarm.Strike`, about line 674). Colossus handles this correctly.
3. Settings stepper uses an old value after Reset to defaults. Volume 10, reset (shows 8), press minus gives 9 instead
   of 7, and 9 is saved (`UiKit.cs:522`).
4. Screen shake keeps jittering behind the pause menu, because it never decays while paused (`FxStage.cs:163`).
5. Restarting mid-attack carries the old attack into the new fight. `HeroesFx.ResetFight` keeps `attackLand`, which
   delays the first cutscene. `BossStage.Reset` and `HeroesGame.StartWith` keep similar leftovers.
6. A Lab preview from boss select leaves the stand-in fight looking like a real one. Team pick then offers Restart and
   Back to the fight on it.
7. Fight Launcher fights write saved bests and feats, which the launcher's own comment says they should not.

Also: a burn number bug, a particle cap that can be exceeded within one frame, and ten low ones (full report not in
the repo). Lead 4 of the spec was wrong: `SwapFail` is called at `HeroesGame.Input.cs:100`. Lead 2 (`BossHit` sound)
was not checked. Thin coverage: `HeroesGame.Hud.cs`, `HeroesGame.cs`, `VeilTyrant.cs`, `NukeSig.cs`, tuning classes.

## Bug hunt on the older main (3d548d1), may be fixed since

1. High: settings stepper saves the wrong value after Reset to defaults (`UiKit.cs`, `StepperRow`). Same as 3 above.
2. Medium: Night Cut's bonus is too big with the bench contract on (`Rules.cs`, `DoSpecial`, lastx branch): the
   benched hero counts as lost health. This is in `Logic/`, so it needs the rules decision.
3. Low: health bar ghost drains 4 times too slowly (`HeroesFx.cs`): 1 s instead of the documented 0.25 s.
4. Low: a silenced hero shows the TAP ring when tap to fire is on, but tapping does nothing (`HeroesGame.Hud.cs`).
5. Low: the damage number total is not fully cleared between fights; the live particle cap is exceeded when several
   start in one frame; some Cinder Swarm moths are drawn twice during a sweep; a finishing hit number can lose its dark
   outline for good; the "safe to rerun" project setup overwrites `Main.unity`.

## Later the same night

> heroes on stage seems best. maybe we want to make only upper body images and display it differently though rather
> than full bodies like this

> please work on the UI UX of the game, feel free to remake visuals for heroes or bosses or for particles and
> abilities, the chatgpt app is open

> we should probably also re-brainstorm the effects and abilities the characters have
>
> I also though of another mode I want to try that should be toggleable off
>
> each hero will be in one of the elements on the board
>
> the piece they are have special effects, either when matched, or passive, like passive "the cube on my right is
> always water element" etc so you can do cool combos, or "when i match turn the adjacent ones into element x" etc

> the hero pieces would always be on board, and when matched they would be queued to spawn in again
>
> i would go for falling pieces frist but also cast by matching is cool, or cast by matching but their piece spawns
> after they use the ability or something
>
> hero side by side could do teamup
>
> for hero abilities we might wanna make new cool ideas, maybe a brainstorm abilities and develop abilities session
> could be worth it

> here are good upper body references maybe we can try it for the UI UX for the characters

(Seven images followed: character portraits and dialogue screens from another game, as examples of framing. What to
take from them, in our own style and with our own characters: figures cut at the hips with a strong pose and a prop
crossing the silhouette, a bold outline that reads small, and a talk-style panel where the speaking character stands
at the left, overlaps the panel edge, and has a name plate with a short title under the name. The art itself is not
to be copied.)

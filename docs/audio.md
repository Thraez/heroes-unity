# Sound

The game makes every sound in code at the start of Play mode. There are no audio files, so there are no assets or
`.meta` files to manage. The HTML game had no sound, so all of this is new design.

## Files

- `Assets/Heroes/Presentation/Audio/Synth.cs`: the synth. Pure functions that write 44.1 kHz mono float samples (sine,
  triangle, FM, bells, noise with a sweeping low-pass, crackle, pitch sweeps, envelopes, low-pass, high-pass, echo, a
  small reverb) plus loop versions that wrap round the end. `Finish` is the last step of every one-shot: it fades both
  ends to exactly 0 and scales the peak to at most 0.9.
- `Assets/Heroes/Presentation/Audio/SoundBank.cs`: the sound set. `SoundId`, `MusicId`, `SoundGroup`, the variant
  count of each id, and `Render` / `RenderMusic`. No UnityEngine, so it runs on a worker thread.
- `Assets/Heroes/Presentation/Audio/HeroesAudio.cs`: the director. The static API below.
- `Assets/Heroes/Presentation/Tuning/AudioTuning.cs`: group volumes, the chain scale, limits, ducking, music fades.
- `Assets/Heroes/Tests/EditMode/AudioTests.cs`: every clip renders clean (no NaN, peak at most 0.9, ends at zero, sane
  length), the music loops have no seam, the settings exist and save.

## The API (the contract for the hooks)

Everything is `Heroes.Presentation.Audio.HeroesAudio`, static, and safe to call at any time. In edit mode, in
batchmode (the tests) or with Sound off a call does nothing and throws nothing. The first call in Play mode creates the
director, so nothing needs to set it up.

| Call | When |
| --- | --- |
| `Play(SoundId id, float pitch = 1, float volume = 1, float pan = 0, int variant = -1)` | Any sound. variant -1 picks one at random where the id has timbre variants. |
| `Match(int size, int chain, float pan = 0)` | Each match group cleared. size = gems in the group (3, 4, 5+). chain = cascade level of the move, 1 for the first match. Chain 1 plays scale step 0, chain 8 and up the top step. |
| `Cast(int element, float pan = 0)` | An ability cast starts. element = `Data.Cols` index: 0 Ember, 1 Tide, 2 Grove, 3 Sun, 4 Dusk. |
| `BossHit(int weight, float pan = 0)` | A boss strike lands on the team. 0 light, 1 normal, 2 heavy. |
| `Telegraph(int tension)` | The telegraph locks a target or counts down. 0 calm to 3 about to strike. |
| `Star(int index)` | Each star appearing on the results screen: 0, 1, 2. |
| `UiClick()`, `UiBack()`, `ScreenOpen()` | Menu button, back or close, a screen or modal opening. |
| `PlayMusic(MusicId id)` | `Fight` when a fight starts, `Menu` on the menus, `Mega` while a boss mega charges (then back to `Fight`), `None` to fade out. Remembered while Music is off. |
| `IsPaused` (a `Func<bool>`) or `SetPaused(bool)` | Set once by the game: `HeroesAudio.IsPaused = () => game != null && game.Paused;` |
| `StopAll()` | Cut every sound, for example when a fight is torn down. Music keeps going. |
| `PanFor(float x01)` | Pan for an x from 0 (left) to 1 (right). Gentle: at most half left or right. |

The other ids go through `Play(SoundId.X)`:

| Id | Hook it belongs to |
| --- | --- |
| `GemSwap` | A swap the player makes. |
| `SwapFail` | A swap that makes no match and swaps back. |
| `GemLand` | Gems finishing their fall. Call once per settle or per column, not per gem; the gap limit drops extras anyway. |
| `SpecialBorn` | A special gem made (4 or 5 match). |
| `Blast` | A special gem going off. |
| `Prism` | A prism (colour clear) going off. |
| `BoardClear` | A whole board clear or reshuffle. |
| `OrbArrive` | A charge orb reaching a hero card. |
| `AbilityReady` | A hero's charge bar fills. |
| `MegaWarning` | A boss mega starts charging. |
| `MegaImpact` | A boss mega lands. |
| `HeroHurt` | A hero takes damage that gets through. |
| `ShieldBlock` | A shield takes a hit (all or part). |
| `HeroDown` | A hero is downed. |
| `Revive` | A hero comes back. |
| `Heal` | A heal lands. |
| `BossBreak` | The boss is broken (BROKEN stamp). |
| `BossDeath` | A boss dies. |
| `FathomBreak`, `FathomRise`, `FangBite` | Halda: the floor slams into the deep, the column hits the boss (a bit louder with each Tide gem), her eel bites. |
| `BloomBurst`, `BudOpen`, `PetalShield` | Linnea: the knot of petals bursts on the boss, one flower opens (a bud, a bloomed match, a sprouted seed), a flower stands in front of a hero. |
| `IronClap`, `FuseTick`, `FuseBurn`, `PowderBlast` | Tamsin: the bomb claps on, one more attack is counted into it, a Short Fuse burns down, the bomb goes off (louder and lower with the hit). |
| `Win`, `Loss` | The fight is won or lost (before the results screen). |

## How it behaves

- **Limits.** One sound id cannot play again within `minGap` seconds (`minGapBurst` for matches, gem lands and orbs);
  the extra call is dropped. At most `maxSame` copies of one id play at once (`maxSameMatch` for matches); the oldest
  copy gives way to the new one. So a big cascade climbs the scale cleanly instead of stacking.
- **Limiter.** The director adds up what is still to come from every playing voice and turns everything down when the
  sum passes `limiterThreshold`, then lets it back up over `limiterRelease` seconds.
- **Ducking.** Big sounds (mega warning and impact, board clear, boss break and death, win, loss) lower the music to
  `duckMusicTo` and other sounds to `duckSoundsTo` for `duckHold` seconds, then ease back.
- **Pause.** While `IsPaused` is true, fight sounds pause where they are and new fight sounds are dropped. UI and result
  sounds still play. Music drops to `pausedMusicLevel`.
- **Fast effects.** With Fast effects on, an ability's cast voice fades out after `fastCastSeconds`, to match the shorter
  cutscene.
- **Clips.** All one-shots are rendered on a worker thread at start and become AudioClips a few per frame. A sound asked
  for before its clip is ready is rendered on the spot. A music loop is rendered the first time it is wanted with Music
  on, so with Music off (the default) no music is ever built.
- **Listener.** The director adds an AudioListener to its own object when the scene has no other enabled one, and turns
  its own off when another appears.
- **Pitch.** Gem land, swap, orbs, blasts and hero hurt get a small random pitch spread (`pitchJitter`). Matches stay
  in tune: their pitch comes from the scale, built into the clip.

## The match chime

The scale is the major pentatonic over 8 steps from C5 (`matchBaseHz`, `matchScale`: 0 2 4 7 9 12 14 16 semitones), so
any two steps sound fine together. A 3-gem match is one glassy chime with a small pop. A 4-gem match adds the fifth just
after it. A 5-gem match adds the octave as a quick sparkle, a soft low note and a longer echo.

## Settings

Four settings in `HeroesSettings`, read through `SettingsStore.I` every frame, saved under `heroes.sound`,
`heroes.soundvolume`, `heroes.music`, `heroes.musicvolume`:

| Key | Default | |
| --- | --- | --- |
| `sound` | on | Sound effects. |
| `soundvolume` | 8 (0 to 10) | |
| `music` | off | The music loops. |
| `musicvolume` | 4 (0 to 10) | Below the sound volume, so music stays in the background. |

They are in the Lab group. The short Settings panel is pinned to the user's six picks and holds at most seven rows, so
they cannot go there without a decision from the user. The Lab panel files all four under their own "Sound" heading
(`LabPanel.SectionOf`). The pause panel also has a Sound on or off row, next to the gate and fast effects rows.

## Music

The music follows the screen. Any menu screen except pause plays `Menu` (`HeroesApp.ShowOnly`), so leaving a fight by
Change team or Restart to menu switches at once. A real fight starts `Fight` (`FightHostAdapter.StartFight`). The Lab's
stand-in fight never does: while it runs, `HeroesApp.Update` keeps asking for `Menu`, even when a boss preview asks for
the mega loop.

Three loops, each one slow pad progression with a soft bass under it, written so the end flows into the start (notes,
filter and echo all wrap round):

- `Fight`: 32 s, A minor (Am F C G Am F Dm E), sparse bells.
- `Menu`: 32 s, calmer (Cmaj7 Am7 Fmaj7 G6), fewer bells.
- `Mega`: 16 s, low D minor with a 2 Hz pulse, for a mega charge.

## Test and soak members of HeroesAudio

- `Requested` and `RequestedCount(SoundId)`: calls per id since the last reset, counted before any limit, setting or
  pause drops them and even with no director. `ResetCounters()` clears them and the peaks.
- `PeakVoices`, `PeakSame`, `VoiceLimit`: most voices at once, most copies of one id at once, and the pool size.
- `AllowInBatchmode`: a test sets it so the director runs in batchmode. Off in the game.
- `IsBackLabel(string)`: true for a button label starting Close, Back, Resume or Cancel, which gets `UiBack` instead of
  `UiClick` (used by `UiKit.Button`).
- `WinAfterDeath` (0.6 s): the gap between the boss death sound and the win fanfare.
- `WantedMusic`: the loop last asked for, whether or not Music is on.

`AudioSoak` (PlayMode category) plays one bot fight with these on. It holds the boss above 60 percent hp until a hero
was hurt or blocked, so the boss always strikes, then checks that match, cast, boss hit, hero hurt or shield block and
UI sounds were all asked for.

## How to judge it by ear

Turn Sound on and Music on in the Lab panel (Sound heading), then play one fight with headphones.

- Menu: calm pad music. Click a few buttons; clicks should be short and soft, Close or Back a little lower.
- Start a fight: the music changes to the darker fight loop, with no gap or pop.
- Swaps tick, gems land with a soft patter that does not turn into a roar. A cascade should climb the scale, one
  step per chain, never harsh.
- A 4 or 5 match should sound bigger than a 3 match, and a special gem should sound different when made and when it goes off.
- Each of the five elements has its own cast voice. Check that none is much louder than the others.
- Boss strikes: light, normal and heavy should differ in weight. Telegraph ticks rise in pitch as the strike nears.
  Shield hits sound different from a hero taking damage.
- Mega: a warning, the mega loop under it, then a heavy impact, then back to the fight loop.
- Big moments (boss break, boss death, win, loss) should dip the music for a moment and then bring it back.
- Win: the boss dies, the fanfare follows a beat later, then the menu music. Results stars chime one per star, each higher.
- Pause: fight sounds stop and the music drops. Change team from pause switches to the menu music.
- Lab preview of a cutscene or boss attack: the music stays on the menu loop.
- Nothing should clip, crackle or pile up into a loud wall during a long cascade.

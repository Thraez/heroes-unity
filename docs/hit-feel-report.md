# Hit feel Lab tests

All four switches start off. The Lab stores them as look settings. The rules, character art and source poses stay as they were. The effects use the code defaults in `HitFeelTuning`. Unity can generate an editable asset with **Heroes > Data > Create tuning assets**.

| Lab switch | What to look for |
| --- | --- |
| Boss bends on heavy hits | A boss recoils along the hero-to-hit line during the existing stop, then springs back. A harder hit wins over a nearby weaker one. An ordinary match keeps its old response. Reduced motion shows a steady rim. |
| One bright blast at a time | From link three, the newest blast gets the strong centre. If several arrive in one step, the one that clears more cells wins. Old effects dim toward a third over 0.12 seconds and move to the back layer. The counter, damage numbers and existing sounds keep their own timing. |
| Light the next special | The next primed gem gets a rim in the preceding blast's colour, follows the gem through gravity and squeezes to 85 percent before firing. Reduced motion holds the rim steady. |
| Distinct boss endings | A stun sways and settles in about 0.6 seconds. A cancelled big attack immediately loses its warning and sheds bark, ice, a latch, or moths depending on the boss. A defeat uses the fallen pose and an echo in the last damage colour, with 1.25 seconds at full speed. |

There is no connecting line on the next-special cue. The rules send a list of newly primed specials, the blast's cell list and the fall counts. They take newly primed cells out of the blast's cell list and do not say whether each special was caught by a blast, matched, cleared by an ability or primed by a fusion. The cue shows the next primed gem from the post-fall board. No new pictures were needed. The bend test leaves sparks to the existing ability effects.

The PlayMode tests compare pixels with each switch off and on, check the settings defaults and save/load, and exercise the switches together with Reduced motion. The `ClipShots` pairs are `feel-bend-off/on`, `feel-star-off/on`, `feel-next-off/on` and `feel-endings-off/on`. Each pair uses the same seed. The endings clip uses Colossus and the pixel test uses Veil Tyrant. `WorstMoment` runs with all four looks on and checks the particle system limit.

The Windows shell could not start Git's `sh` in this session. The matching Roslyn build passed for all six assemblies using the main checkout's package references. Unity batchmode stopped during startup while licensing was still uninitialized. EditMode, the PlayMode pixel tests, the particle load test and the clips did not run. Nobody has seen these changes moving yet. The fade behind the board cells and the timing of the Rime and Cinder cancellations still need a visual check.

The live checkout's Git directory was read-only, and the remote lookup failed from this session. The branch is in `C:/workspace/heroes-unity-hitfeel`, based on the live checkout's cached `origin/main` at `65f3a6a`.

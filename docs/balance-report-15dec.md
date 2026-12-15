# Balance report, 15 Dec (rules round 1)

Written by Heroes.Editor.BalanceMenu.WriteReport in Unity after the rules round 1 merge and a boss hp step. The single
boss rows use each boss's solo hp; the run of three uses the full hp of the first three bosses. Careful bot win rate per
fight: run of three 99%, Hollow Colossus 100%, Rime Warden 93%, Veil Tyrant 99%, Cinder Swarm 91%. Careless bot: 67%, 64%,
66%, 54%, 66%. No boss is unbeatable and no row is under 35%. Strongest hero by share of team damage is Ione Duskward
(32%, 56.3 per move); weakest are Orrin Stonevow and Sola Brightstep (15% each; Orrin is lowest per move at 22.5). The
average share is about 20%, so no hero is under half of it. Garro Sunhammer has only 40 fights, so his row is thin.

Boss hp step. The careful bot was over 95% on the run of three, the Colossus and the Veil Tyrant (it was 97 to 100% on
every boss before this round too). Three rounds of hp raises, through the code defaults and BuildAll:

- Round 1: Colossus hp 10500 to 12000, Veil Tyrant hp 16000 to 18400. This only moves the run of three (careful 100% to
  99%, careless 75% to 64%), since single fights use solo hp.
- Round 2: Colossus solo hp 7200 to 8300, Veil Tyrant solo hp 5800 to 6700, Rime Warden hp 15000 to 16500 (so all three
  run bosses rise by a similar share). Colossus careless 79% to 71%, Veil careless 70% to 54%; careful did not move.
- Round 3: Colossus solo hp 8300 to 9500. Careless 71% to 64%, careful still 100%, careful win now 47.5 moves against
  par 70 (it was 34.8).

The careful bot stays at 99 to 100% whatever the hp: each raise cost careless wins and left careful wins in place, so hp
alone cannot bring careful under 95% without making the careless player's fights much harder. The 95% line on the
careful bot needs a different lever (boss damage, attack rate, or a weaker careful bot as the measure). Rime and Cinder
solo hp, Solo.Dmg and every other number are unchanged.

For the record, the builder's measurement outside Unity before rules round 1 (careful win / careless win / moves in a
careful win): run of three 100% / 63% / 220, Colossus 100% / 59% / 56, Rime 99% / 43% / 44, Veil 97% / 57% / 44, Cinder
97% / 72% / 49. Right after the merge, before the hp step, Unity gave 100% / 75% / 171, 100% / 79% / 35, 93% / 66% / 41,
99% / 70% / 50 and 91% / 66% / 43.

Bot fights with the numbers live in the rules data. Lab: elements, break, teamup, pieces, fusion (free picks on only to allow the fourth Sun and Dusk heroes; with five colours it changes nothing else). Level 1, rank 0, no contracts.
19 teams, 4 seeds, careful and careless bot: 76 fights per bot per row. Locks: 0, unfinished: 0.

Teams (pick per colour Ember, Tide, Grove, Sun, Dusk): 11111 00000 21100 02210 12002 00111 00223 01100 01212 02032 02211 10033 10211 11031 11210 12100 20003 20133 21103

## Bosses

| Fight | Careful win | Careless win | Moves in a careful win | Boss health left in a loss | Damage per fight |
|---|---|---|---|---|---|
| Run of three | 99% | 67% | 201.0 | 22% | 46774 |
| The Hollow Colossus | 100% | 64% | 47.5 | 35% | 9075 |
| The Rime Warden | 93% | 66% | 41.1 | 31% | 6211 |
| The Veil Tyrant | 99% | 54% | 51.4 | 31% | 6391 |
| The Cinder Swarm | 91% | 66% | 42.5 | 54% | 6325 |

## Heroes

All fights above where the hero was on the team. Damage counts every hit on the boss credited to its slot; ability share is the part from big hits (abilities, team-ups, shapes); burn ticks count as plain hits.

| Hero | Fights | Damage per fight | Per move | Share of team damage | Ability share | Fires per fight | Downs per fight |
|---|---|---|---|---|---|---|---|
| Pyra Flint | 320 | 3019 | 32.8 | 20% | 15% | 1.59 | 0.52 |
| Vessa Coalheart | 280 | 3549 | 36.9 | 24% | 54% | 1.61 | 0.49 |
| Brann Ashward | 160 | 3370 | 28.6 | 22% | 35% | 2.03 | 0.18 |
| Pell Shoreling | 280 | 2756 | 27.1 | 19% | 45% | 2.25 | 0.36 |
| Mirel Tidecall | 280 | 2597 | 24.8 | 17% | 33% | 2.08 | 0.28 |
| Oska Deepfang | 200 | 3054 | 34.9 | 20% | 50% | 1.56 | 0.38 |
| Moss Tender | 240 | 2426 | 25.7 | 16% | 36% | 2.01 | 0.24 |
| Thorne Mossback | 280 | 2942 | 25.6 | 19% | 32% | 2.26 | 0.18 |
| Lio Briarshot | 240 | 3967 | 46.7 | 27% | 37% | 1.76 | 0.38 |
| Dawn Kestrel | 280 | 2472 | 23.4 | 17% | 40% | 2.12 | 0.41 |
| Sola Brightstep | 280 | 2293 | 25.3 | 15% | 31% | 1.64 | 0.33 |
| Garro Sunhammer | 40 | 2950 | 32.4 | 20% | 32% | 1.45 | 0.28 |
| Orrin Stonevow | 160 | 2337 | 22.5 | 15% | 36% | 2.09 | 0.21 |
| Vey Duskling | 240 | 3199 | 31.7 | 22% | 37% | 1.95 | 0.37 |
| Wren Gloamweaver | 200 | 3038 | 32.5 | 20% | 35% | 2.04 | 0.27 |
| Ione Duskward | 120 | 4837 | 56.3 | 32% | 59% | 1.58 | 0.28 |
| Quill Marrow | 200 | 3087 | 27.9 | 21% | 36% | 2.25 | 0.25 |

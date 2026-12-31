# Bosses that come back, and levels without a boss

31 December 2026. The owner said yes to all three directions: more bosses, bosses that come back changed, and levels without a boss.
**No minions**: the moth was mostly luck (`cinder-moth.md`), and a shield with health only makes a fight longer.

The journey had 33 levels and four bosses, each seen 9 to 11 times. That is what these are for.

## 1. More bosses

- **The Last Folio** works and is in Free play. It opens chapter 4.
- **The bell crab** (`heroes-art-raw/bell-keeper/`): the owner picked it. All pictures are there and good. It still needs a rule of its own. The light behind the crack shows its mood.

## 2. Bosses that come back changed

Same creature, new look, and **one** changed thing the player has to answer. One line before the fight says what it is. An "affix" here is always
that: a new question. "20% more health" is not one. The first try is the Colossus; the rest only if it feels good.

| Affix | What the player sees | What changes | First on |
|---|---|---|---|
| Burning | Charred bark, embers in the cracks | Its roots burn: a marked square you leave too long becomes an ember | Colossus |
| Blooming | The tree has healed: green, in flower | A blossom stands on the board. Every few moves it heals the boss, unless you clear it first | Colossus |
| Thawing | Cracked ice, water running off | The ice it lays moves one square down each move | Warden |
| Mourning | Veil torn, face half seen | It hides one hero a turn, and shows which one a move ahead | Tyrant |

Blooming must not turn into a longer fight: clear the blossom in time and it heals nothing. The bots check that first.

## 3. Levels without a boss

- **The Sealed Vault** (built, beside fight 3 of chapter 2, and a Lab switch for Free play). A 3x3 area is marked in gold. Clear all nine squares, in any
  order, and a lock on the door opens. Then the next area is marked. Five locks. An ability clears two gold squares, because there is nobody to hurt.
  The door has one clock, in moves: 6 at the start, and a lock adds 2.
- **Extenders** (the owner, 31 Dec: "break all these to extend it"). Three blue squares in a row or column stand outside the gold area. Clear all three and
  the door waits 3 moves more. Each move is then for the lock or for time. A begun one stays; the next lock brings a new one. The fire line can use them too.
- **The fire line / the frost line** (next to try). One side of the board burns or freezes, and a column more is lost every few moves. Matches beside
  the edge push it back. Reach a score before the board is gone.
- **No clock in seconds.** The owner on 31 Dec: "by timed levels i mean by moves". Every limit is counted in moves.

### Vault: aim or luck?

200 to 300 levels a row, commons and rares mixed, `Tools/vaulttest`. "Ignores" is the same bot playing as if the vault were not there.

| Rule | Goes for it | Ignores it | Gap |
|---|---|---|---|
| A lock a column, opened by its hero's colour at the foot or by the ability, 12 moves | 65% | 47% | 18 |
| The same, abilities open nothing | 43% | 14% | 29 |
| Three 3x3 areas (the owner's idea), 7 moves each | 78% | 43% | 35 |
| Five areas, 7 moves each | 68% | 36% | 32 |
| **Five areas, 7 moves each, an ability clears two squares (built)** | 83% | 53% | 30 |

Swaps at random never open it. A won level takes 11 to 17 moves, 14 in the middle. Boss counter's gap was 24. More rows make it easier (three areas: 72% on four rows, 82% on six).

### With the hourglass

The rows above had a clock that began anew with every lock. Now all moves add up in one clock (start 6, lock 2, hourglass 3), 300 levels a row:

| How the bot plays | Opens the vault | Hourglasses a game |
|---|---|---|
| **Goes for the lock, takes an hourglass when it is cheap** | 79% | 2.5 |
| Only the locks | 72% | 1.8 |
| Likes an hourglass as much as a lock | 70% | 2.7 |
| Ignores the vault | 49% | 1.7 |

So neither side is the whole answer, and the gap to playing blind is still 30. Without hourglasses and with 3 moves a lock it was 69% against 45%.

Stars: win, three hourglasses (71% of wins), 14 moves or fewer (48% of wins), all of it at once in 30%. The second and third star pull against each other.

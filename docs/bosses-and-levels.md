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

- **The Sealed Vault** (rules done, screen next). A 3x3 area is marked. Clear all nine squares, in any order, and a lock on the door opens. Then the next
  area is marked. Each gets 7 moves; run out once and the door shuts for good. Five locks. An ability clears two marked squares, because there is nobody to hurt.
- **The fire line / the frost line** (next to try). One side of the board burns or freezes, and a column more is lost every few moves. Matches beside
  the edge push it back. Reach a score before the board is gone.
- **Against the clock.** The same vault in seconds instead of moves. The game is about looking before you swap, so moves come first and the clock is a switch to try.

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

Open: the second star is "no hero at 0 health", which is free here. The vault needs another one.

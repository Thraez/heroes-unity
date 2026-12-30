# Should a hero at 0 health stay and fight on?

Measured 30 December 2026 with `Tools/woundtest`: the player bot, random teams, the same boards for every row. In Free play the four boss rules were on (roots, ice wall, lure,
curtains) with Boss counter. The bot looks one move ahead, so read the differences, not the levels.

**Answer: yes, play with Wounded heroes, in place of the Revive meter, and let the bosses hit about 20% harder with it.** It is as strong a safety net as the Revive meter, but no match is ever
wasted. The owner said yes on 30 December: it is on in every fight now.

## Fights won

| Fight | Fallen heroes are out | Revive meter | Wounded heroes | Fights each |
|---|---|---|---|---|
| Free play, one boss | 95.4% | 97.8% | 97.8% | 800 |
| the same, hits x1.25 | 87.5% | 94.5% | 94.3% | 400 |
| the same, hits x1.5 | 75.8% | 88.8% | 91.8% | 400 |
| the same, hits x2 | 55.3% | 74.8% | 75.3% | 400 |
| All four bosses in a row | 77% | 88% | 90% | 120 |
| All four in a row, hits x1.5 | 52% | 70% | 76% | 120 |
| Fight 10 of the journey, "Stone and Snow", with the owner's team | 76.7% | 91.1% | 92.8% | 1000 |

With 400 fights a difference under about 5 points can be chance, with 120 under about 10.

## What it changes

- **Matches that do nothing.** With a hero out, 4% of matches do nothing in a normal fight, 17% at hits x2 and 14% in fight 10. The Revive meter leaves 2%, 10% and 9%. Wounded heroes leaves none.
  That is the best reason for it: every swap still counts, and a way back is on the board.
- **Fight length** hardly changes: about one move shorter.
- **Stalling** still loses. A wounded hero does not get up once the boss is angry (35 moves). The Revive meter does bring heroes back then.
- **The price: the boss matters less.** In Free play, a bot that goes for the big attack wins 4.9 points more than one that ignores it. With Wounded heroes only 1.8 points more. So the net should come with
  harder hits, or a boss's question loses its weight.
- **6 matches or 9:** 9 wins about 1 to 4 points less in one-boss fights. Keep 6 and use the hits instead: 9 matches of one colour is long on this board.
- **Both at once** adds nothing but a way round the angry boss. Use one.

Hits that make it about as hard as today: x1.2 in one-boss fights, x1.2 in fight 10, up to x1.5 for four in a row.

## Fight 10

The owner lost it three times on 30 December and won on the fourth try. The bosses hit at 12 there and at 5.7 in the fight before, so a hero falls in nearly every fight, in the owner's on move 4 or 10. The bot wins 76.7%.
Hits at 9.6 give 91%, and so does Wounded heroes with the hits as they are (92.8%). One of the two, not both.

The owner's fight 10 kept its hits at 12 and has Wounded heroes.

## What was built, 30 December

- On from the first fight of the journey, in today's fight and in Free play. The Revive meter is off. Saves from before take both once.
- **Free play:** `RulesTuning.woundPay` (1.2) makes every boss hit 20% harder while the switch is on.
- **Journey:** hits set fight by fight (`docs/journey.md`). A flat 20% cost too many "no hero down" stars, so many fights got less, and the long ones of chapter 3 more.
- **Today's fight:** 20% harder hits. The bot wins 91% (89% before), with three stars in 50% of wins (69% before).
- The same day, on by default: Boss counter and the four boss rules, Special gems reach for each other, Long chains speed up.

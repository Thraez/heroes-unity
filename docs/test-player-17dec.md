# Test player results, 17 December 2026

**Play the six ideas first (`play-the-six-ideas.md`), then read this.** Damage is counted in "hero hits": one plain hit of an
average hero. Team: Vessa, Mirel, Thorne, Sola, Wren, single fights, all four bosses, the settings of today.

## The answer

**Yes, a player can make an exciting moment on purpose.** The planner, which looks three moves ahead, does 16% more damage over
3 moves than the player who always takes the most damage now, and 20% more over 10 moves. So
setting up pays. The chain hunter did worst of the four, but it is a crude one: it counts links and ignores damage, so it does not
show that going for chains is a bad way to play.

## a. How much the choice of move matters

343 boards, every legal move tried with 80 different sets of falling gems.

| Move | Damage | 3 links or more | 5 or more |
|---|---|---|---|
| Plain match of 3 | 3.4 | 9% | 2% |
| Match of 3 with a hero piece | 5.0 | 14% | 3% |
| Match of 4 | 6.8 | 12% | 3% |
| Match of 5 or more | 11.1 | 20% | 6% |
| Sets off a blast or a prism | 20.8 | 58% | 23% |
| Two blasts together | 40.7 | 80% | 51% |

- Chance of 3 links or more: 21% for an average match, 47% for the best pick on the board, 4% for the worst.
- When no second link can be seen: 9% on average, 18% for the best pick, 3% for the worst. So a chain can be made likelier
  without seeing it, but the player gets no hint which move does that.
- Matching low on the board does not help: 7% to 8% in every row. That common tip is not true here.

## b. Three ways to play

| | 3 moves | 10 moves | Wins | Moves to win |
|---|---|---|---|---|
| Takes the most damage now | 41.0 | 128.9 | 89% | 36 |
| Takes the longest chain now | 38.1 | 120.0 | 85% | 38 |
| Looks one move ahead, values blasts and health | 39.7 | 144.2 | 97% | 31 |
| Plans 3 moves | 47.6 | 154.1 | 98% | 30 |

600 boards for 3 moves, 300 for 10, and 1600 fights each for the wins. The planner gives up damage now on 50% of boards. On those it gives up 9.7
and is ahead by 7.2 after 3 moves. Checked with 60 new sets of gems, that was clearly better in 41% and clearly worse in 8%;
the rest is too close to call.

## c. What happens to a chance you leave for later

You have a chance, play the best other match that does not touch it, and look again (400 boards).

| Chance | Still there | Broken by the move you played | By the rest of the chain | By a cast | By the boss | No other match leaves it alone |
|---|---|---|---|---|---|---|
| A visible chain | 27% | 24%, and in another 21% only the second link is gone | 13% | 2% | 0% | 13% |
| Two blasts side by side | 38% | 5% | 43% | 9% | 2% | 2% |
| A match with a blast in it | 48% | 20% | 19% | 3% | 1% | 9% |

So over a wait of one move, casts and the boss are not what ruins plans. Falling gems are. The boss only acts every few moves, so
a longer wait would cost more. A visible chain is a "now or never" chance; a blast is the
thing you can really save.

## d. Carrying a blast with a hero piece

Possible on 18% of boards (600), free with Sola on 4%. Where it is
possible, the best carry is clearly better than the best other move 6% of the time and clearly worse 62% (so better on about 1 board
in 100). It costs a whole move, so it rarely pays. With Hero and blast combos on, the 6% becomes 11%.

## e. The Colossus's roots

It grows them about once a fight, with 5 moves to clear them.

| Player | Stopped it |
|---|---|
| Takes the most damage now, ignores roots | 46% |
| Looks one move ahead | 85% |
| Only chases roots | 84% |

So at most about 1 in 6 cannot be cleared in time. A better player might save some of those.

## The switches, 300 fights a boss

| On | Wins | Moves |
|---|---|---|
| None | 95% | 32 |
| Casts read the board | 95% | 31 |
| Hero and blast combos | 98% | 29 |
| Colossus roots | 95% | 32 |
| All three | 99% | 29 |

Combos make fights easier. If they stay, bosses need to hit harder. The three look-only switches change no numbers.
Whether casts and combos make planning pay more is not clear yet: 28% ahead over 10 moves against 20% without, but on only 150
boards, and the margins of error overlap.

## How far to trust this

- The planner is not a person. It tries moves hundreds of times, so it shows what the board allows, not what you will see.
- Good players of this game may plan better than it does, so 20% is not a ceiling.
- The planner looks for damage. It does not measure fun.

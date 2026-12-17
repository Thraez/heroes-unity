# Core loop, measured (17 December)

A test player that looks one move ahead played the owner's team (Vessa, Mirel, Thorne, Sola, Wren) against all four
bosses with today's default switches. It shows where the game offers little; it cannot say what feels fun.

## Where it is dull

A "dull" turn is a plain match of three with no chain, no special gem and no ability.

| moves | dull turns | turns with a cast | boss health per turn | hero pieces on the board |
|---|---|---|---|---|
| 1 to 5 | 38% | 0% | 0.8% | 0 |
| 6 to 15 | 35% | 12% | 1.6% | 0.3 |
| 16 to 30 | 29% | 27% | 2.6% | 2.8 |
| 31 on | 39% | 21% | 1.7% | 3.4 |

Over the whole fight 35% of turns are dull. The opening is weakest: the pieces only come after each hero's first cast, and the first cast of a fight typically comes at move 14. With "Pieces start on
the board" 28% of all turns are dull, 29% in the opening.

## What a match is worth

Counted in plain hits of one average hero, direct damage with everything that falls after it, first move only.

| move | damage now |
|---|---|
| match of 3 | 3 |
| match of 4 | 5.5 (and leaves a blast) |
| match of 5 | 7.5 (and leaves a prism) |
| match of 6 or 7 | the same as 5: the rules stop counting at 5 |
| match of 3 that sets off a blast or prism | 14 |
| chain of 2, 3, 4, 5 | 6, 11, 19, 28 |

So setting off specials and chains matter far more than match size, and nothing on screen says so before the move.

## Do hero pieces lead you wrong?

A match through a hero piece is on offer in about half of turns. Taking one is the best move 57% of the time.
It adds about 2 plain hits to the same match, while one more gem in the match is worth about 10. With the switch
"Pieces start on the board" the 57% is 65%. With that and a trial rule, "a match with a hero piece in it counts as one
gem bigger", it is 70%. The trial rule is not in the game.

## Do heroes change how you play?

In 16% of turns the best move would be another one without the heroes' powers: 5% from abilities, 13% from pieces.
With the pieces on the board from the start it is 27%. Strongest: Brann, Lio, Ione, Garro. Weakest: Thorne, Mirel, Pell,
Vey, Orrin. With pieces from the start the test player wins 98% in about 36 moves (today 82% in about 47), so bosses
need more health with it.

## What was built from this, 17 Dec evening

The owner turned down "a piece counts as one gem bigger": pieces are a bonus, chains pay most. Built instead: pieces on the
board from move 1, matches of 6 and 7 worth more than 5, a plate that shows what a held swap does, and harder boss hits with the
same health. The bot now finds 31% of moves dull (was 38%) and first casts at move 10 (was 14).

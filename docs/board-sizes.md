# Board sizes and special levels

31 December 2026. The owner asked: "we might wanna explore having special levels [...] and also try having different grid
sizes, so check how different level sizes affect the game, the feel, the difficulty".

## The short answer

Keep 5 by 5 as the normal board. Use the height as a dial for special levels: **four rows is a squeeze, six rows is a feast**.
Seven rows is out. Keep the width at five, because every hero stands over a column and several bosses use that.

Try both in Free play before any level uses them. The numbers say what changes, not whether it is fun.

## What a different size does (measured)

A test player that looks one move ahead fought all five bosses 60 times on each height with today's rules, so 300 fights a row.

Commons:

| rows | won | moves | choices a turn | turns with 3 choices or fewer | links a move | moves of 6+ links | seconds a move | plain damage from links after the first |
|---|---|---|---|---|---|---|---|---|
| 4 | 59% | 33 | 4.9 | 30% | 1.6 | 1.5% | 10 | 58% |
| **5** | 83% | 26 | 6.7 | 11% | 2.0 | 3.5% | 12 | 69% |
| 6 | 93% | 19 | 8.3 | 5% | 2.4 | 6.2% | 13 | 78% |
| 7 | 99% | 15 | 9.6 | 1% | 2.8 | 9.1% | 15 | 83% |

Rares:

| rows | won | moves | choices a turn | turns with 3 choices or fewer | links a move | moves of 6+ links | seconds a move | plain damage from links after the first |
|---|---|---|---|---|---|---|---|---|
| 4 | 58% | 35 | 4.1 | 44% | 1.8 | 3.6% | 11 | 64% |
| **5** | 90% | 24 | 5.7 | 21% | 2.6 | 8.0% | 15 | 75% |
| 6 | 97% | 17 | 7.2 | 8% | 3.2 | 13% | 17 | 81% |
| 7 | 99% | 13 | 8.5 | 3% | 3.7 | 18% | 18 | 85% |

What that means:

- **Four rows** is tight. There is little to choose from, chains are short, and the board gets stuck and reshuffles one to two
  times a fight (0.3 on five rows). Every swap matters, but nearly half the turns with Rares offer three choices or fewer. That
  is a puzzle for a short fight, not for a long one.
- **Six rows** removes most of the poor turns and makes chains about a fifth longer. Big moments come nearly twice as often. The
  price: more of the damage comes from gems nobody planned, and a move takes longer to watch.
- **Seven rows** plays itself. Rares wait 18 seconds a move, and 85% of the plain damage comes after the first match. It also
  does not fit the screen without small gems.

**Two effects are mixed in these tables.** Five hero pieces fill a quarter of a four-row board and a sixth of a six-row one, so
part of the change is crowding and not size. On bare boards without heroes, specials or a boss the pattern is the same but
weaker: 3.4, 4.5, 5.7 and 6.8 choices a turn on four to seven rows, and 1.36, 1.43, 1.49 and 1.54 links a move.

**Colours matter more than size.** A bare 5 by 5 board with four colours gives 7.2 choices a turn and 1.77 links, more than a
7 by 7 board with five colours gives in links (1.64). Wren's Eclipse already uses this for two swaps. A level where one hero is
missing and their colour does not fall would be a much stronger change than any size.

**Difficulty.** With the same boss, four rows costs 24 to 32 points of win rate, and six rows adds 7 to 10. A level on another
height needs its own numbers. Boss health times 0.65 on four rows gives a fight of the usual length, but still a harder one (78% to
79% won, against 83% to 90%). Our own rule says never to raise health to make a fight harder. So on six rows let the fight be short, or
let the boss ask more.

## Does it fit the screen?

| rows | height of a square | drawn size of a gem | note |
|---|---|---|---|
| 4 | 200 px, as now | 100% | the board ends higher, an empty strip under it |
| 5 | 200 px | 100% | |
| 6 | 169 px | 84% | uses the strip under the board, columns stay under their heroes |
| 7 | 151 px | 75% | gems too small next to wide gaps |

On a phone 68 mm wide, 169 px is about 10.6 mm, still comfortable for a thumb.

Six or more columns would break the link between a hero and a column (the ice column, the lure, the curtains, the embers, the
Living Wall) and would shrink the gems to 83%. That is a different game. Not now.

## Special levels

What makes a special level worth having here: **it asks for a different plan, and it says so in one line before the fight.**
A level that is only "the same with more health" does not go in. Every level below uses rules the game already has, so the
player learns nothing new except the twist.

In the order I would build them:

1. **The Narrow Pass (four rows, one boss, about 15 moves).** Few choices, so you look before you swap. Small boss health. The
   level teaches hero pieces: with five of them on 20 squares they are always in reach.
2. **The Flood (six rows, half as many moves, a big score line).** The feast. A short fight whose only question is how hard
   you can hit. A place for the owner's favourite moments, and the natural level after a hard boss.
3. **The Missing Friend (four colours).** One hero is held by the boss, and their colour does not fall. The board gets much
   livelier, but one ability is gone. Free the hero with a blast on their square and the fifth colour returns. This is the one I
   expect the most from: the change of the board and the story say the same thing.
4. **The Sealed Vault (goal instead of health).** The boss sleeps behind a door with five locks, one a column. A lock breaks
   when a match touches the bottom square of its column. You win when all five are open. No boss attack, a fixed number of moves.
   Our only level without a fight, so at most one a chapter.
5. **Two at once (two bosses take turns).** You pick which one your matches hit by where they land: left half or right half.
   Most work of the five, and it needs new screen space. Last.

Left out on purpose: boards with holes in them. Falling gems around holes are hard to read on so small a board, and reading
where gems land is our second pillar.

**Where they go.** One special level a chapter, off to the side of the path, never in the way of the next boss. It opens after the
second boss and gives a reward the path does not.

## Order of work

1. Heights four and six in Free play behind a switch, to feel them. (This round.)
2. The owner plays both. If six rows feels better than five, that is a much bigger question than a special level: then the
   normal board is on the table, with every boss number.
3. Build The Narrow Pass and The Flood. They need no new rules. **Done 31 December:** beside fight 6 of chapters 1 and 2 (`docs/journey.md`).
4. Try The Missing Friend as a Lab switch: a colour that does not fall until its hero is freed. **Done 31 December:** Lab switch `friend`, and the special
   level beside fight 5 of chapter 3. How it came out: one hero, picked by the board, starts shut in a cage in the middle of the board
   and their colour does not fall. A match beside the cage or a blast through it breaks one of five bars, one a chain link. The last
   one lets the hero out with full health and a full bar, so they attack after one
   second in which they step out. The bots open it on move 2 to 6 (half of the time by
   move 4) and win as often as without it, 84 to 87% on both teams (200 fights each).
5. Then decide about the vault. **Done 31 December,** with the owner's marked areas in place of a lock a column: `docs/bosses-and-levels.md`.

## How to measure again

```
sh Tools/boards/build.sh _run/bd
dotnet _run/bd/bd.dll plain 60000
dotnet _run/bd/bd.dll fights 60 4:1 5:1 6:1 7:1 4:0.65 6:1.4 7:1.75
```

The first number of a part is the height, the second multiplies the boss's health. Both take under a minute.

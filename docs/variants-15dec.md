# Variants to try against runaway chains (15 Dec)

The owner's first playtest found the game far too easy because chains run away (`State.md`, Open, first item). These
are rules variants to try in the game before deciding anything. Each is a Lab switch, off by default: with all of
them off, every fight plays as before and the five ParityTests hashes are unchanged.

Find them in Lab and advanced, section Rules. The Fight Launcher lists them too.

**Update, later on 15 Dec:** the seventh switch, `nospecialloop`, is now the plain rule and the switch is gone.
`hplate` is now how Hero pieces works by default, and the switch is turned round: `hpstart`, Pieces start on the board.
See `docs/balance-report-15dec-2.md`.

**Read this first: one of the causes is a bug.** A line of four or five waiting blasts of one colour never runs out
(see cause 1). It is the best fit for "blasts set each other off in chains" and "just win the game crazy", and it can
lock the game. The seventh switch stops it. It was not in the brief.

## The switches

| Name in the Lab | Key | What it does | What it is meant to test |
|---|---|---|---|
| Chain damage tapers | `chaintaper` | Links 1 to 3 of a chain grow as today (x1, x1.15, x1.3). Each later link is worth 70% of the one before (x0.91, x0.64, x0.45, x0.31), never under x0.25. Charge tapers with damage, since both use the same multiplier. | Whether long chains can stay on screen without deciding the fight. |
| Blasts do not chain | `noblastchain` | A blast or prism caught in another special's blast is cleared and paid like a plain gem. It does not go off. A special that is matched, made by a fusion or caught by an ability's clear still goes off. | How much of the runaway is blasts setting each other off. |
| Banish only blocks new gems | `banishkeep` | Wren's Eclipse breaks nothing. Dusk stops falling for the ban's 6 swaps, and the Dusk gems on the board stay until matched. | The owner's guess that four colours on a 5x5 board is the main cause. |
| Waiting blasts make no new blast | `nospecialloop` | A line of four or more that holds a special still waiting to go off leaves no new special behind. | Cause 1 below. Not in the brief; added because the measuring run hit a fight that never ended. |
| Pieces arrive after the first cast | `hplate` | With Hero pieces on: no piece starts on the board. A hero's piece drops in at the first rest after that hero has used its ability once, by the same path a cleared piece comes back. | Hero pieces as a reward for a cast, not a start bonus. |
| Pieces charge only when matched | `hpcharge` | With Hero pieces on: a match through a hero's own piece fills a fifth of its bar (an eighth until bars got smaller). Plain gems of its colour, matched or blasted, charge nothing. Team-ups, cracked shells, Watering, Rally and boosts charge as before. | Whether aiming at your own piece is a better game than matching your colour. |
| (Pieces start in the top row) | none | Not built. It is already the rule: `HeroPieces.cs:85-95` puts each piece in row 0 of its hero's column, and `ComeBack` (`HeroPieces.cs:279`) brings it back to the top row. Only a second hero of one colour (Free picks) starts in row 1, so the faces are never a match. | A different start would need a place to be named: bottom row, or scattered. |

Decisions taken while building:

- **Taper** counts links the way the rules already do. One special goes off per resolve step and each step is a link
  (`Rules.cs:952`), so blasts setting each other off are later links without any new code. The numbers are
  `Data.ChainTaperFrom`, `ChainTaperStep` and `ChainTaperFloor` (`Data.cs:284`).
- **Piece charge** is a share of the bar (`Data.PieceMatchCharge`, `Data.cs:152`), not a flat number, so a 14 bar
  and an 18 bar both take eight piece matches. Size and chain do not change it, and the Wants bonus on gem matches
  goes too. I picked an eighth from bot runs: it gives one cast (any hero) every 6 to 8 moves on three bosses, where
  play without hero pieces gives 7 to 10. A third of the bar, my first guess, gave a cast every 3 to 4 moves. The bot
  does not aim at its own pieces, so a player will cast a little more often than that.
- **Late pieces and piece charge together**: a hero whose piece has not arrived yet charges from plain gems. Otherwise
  nobody could ever cast and no piece would ever arrive.
- **Banish** with the switch on still sends `cells` on its `special` event, as an empty list.

## Why chains run away today

All line numbers are `Assets/Heroes/Logic/Rules.cs` unless another file is named.

1. **A line of waiting specials feeds itself. This is a bug.** Specials go off one per step and the rest wait,
   primed, on the board (1010-1012). Waiting specials still count as a match. So four or five of one colour in a line
   are a match of four or five on every step, and a match that size leaves a new special in a cleared cell (1026-1036).
   The only cleared cell is the one that just went off. The line is whole again and never runs out. Blast + prism
   makes the raw material: every gem of one colour becomes a blast (969). Measured on a row of five Ember blasts with
   the owner's team: 3,636 damage after 10 links, 12,060 after 20 with 8 casts on the way, 40,396 after 40. The
   Colossus has 9,500. It stops only when the boss dies, and if no hero of that colour stands it never stops. The test
   `ARowOfWaitingBlastsFeedsItselfUnlessTheSwitchIsOn` shows it.
2. **The chain multiplier has no top.** `ChainMul` (25-33) adds 15% a link (30% with Echo) for ever. It multiplies
   match damage (1049), blast-gem damage (1081) and spell-shape hits. Link 10 hits for x2.35, link 20 for x3.85.
3. **Cascades charge bars, and casts land inside the cascade.** A match adds size x chain to the bar (1054), so a
   match of five at link 5 adds 4.8 of a 16 bar; blast gems add a fifth of that each (1082). A full bar casts between
   two steps of the same cascade (688-700), and casts in one move hit 25% harder for each extra hero (643). That is why
   Vessa tops the damage table: every long Ember chain fires Kiln Burst (28x) several times.
4. **Colour count.** `GemKind` (741) draws evenly from five colours less the banned one. Wren's Eclipse clears all
   Dusk and bans it for 6 swaps (596-606), so the 5x5 board (`Data.cs:273`, `Game.cs:122`) refills from four colours.
5. **Refills are never checked.** `Gravity` (877-893) fills from `NextGem` (857) with no look at what the new gem
   lines up with. The start board is rerolled until it has no match (746); a refill is not. Each cleared cell is a new
   draw that can match.
6. **Blast pay.** A gem a blast takes pays half an attack times the chain multiplier (1081), so a row and column
   blast is worth up to 4 attacks. A match of 4 pays double and a match of 5 triple (21) and both leave a special,
   which is the next link.

## What the bot says

Careful bot, 40 seeds a boss, single fights, the owner's team (Vessa, Mirel, Thorne, Sola, Wren), favourites on
(elements, team-up, break, boss pieces, fusion). Moves to win:

| Switches | Colossus | Rime Warden | Veil Tyrant | Cinder Swarm |
|---|---|---|---|---|
| none | 52.7 | 45.2 | 48.4 | 43.5 |
| Chain damage tapers | 61.0 | 47.8 | 53.7 | 44.9 |
| Blasts do not chain | 53.5 | 46.7 | 51.0 | 45.5 |
| Banish only blocks new gems | 61.4 | 48.8 | 49.3 | 48.0 |
| Waiting blasts make no new blast | 53.1 | 45.3 | 49.0 | 43.4 |
| all four | 65.1 | 52.1 | 57.9 | 50.9 |
| Hero pieces | 18.9 | 17.4 | 17.8 | 17.0 |
| Hero pieces, arrive after the first cast | 48.7 | 39.3 | 48.6 | 43.5 |
| Hero pieces, charge only when matched | 26.5 | 21.7 | 24.1 | 23.4 |
| Hero pieces, both | 54.3 | 40.2 | 49.1 | 40.8 |

Do not trust these as sizes. The bot already takes 43 to 53 moves with no switch on, which is the owner's target,
while the owner needed 6 to 25. The bot seldom fuses specials and never plans a chain, so it rarely reaches the
things that make a person's fight short. It hit the self-feeding line in 1 of 160 plain fights (Colossus, seed
316760: the fight ended inside a 17-link chain). With taper on, the same line ran 99 and 148 links, because the
weaker links took longer to kill the boss. One fight with both hero piece switches never ended (Rime Warden, seed
39595). So read the table for direction only. Hero pieces are what the bot finds strong, and arriving late takes
nearly all of that away.

## What I would try first

1. **Waiting blasts make no new blast.** It removes a bug, not a feature, and nothing about a normal chain changes.
   I would make it the rule after one play session.
2. **Banish only blocks new gems.** It tests the owner's own guess directly, and in the bot it is the largest single
   change on the Colossus along with taper.
3. **Chain damage tapers**, together with 1. Alone it makes the self-feeding line longer, not shorter.

Blasts do not chain is the one I would not ship: it takes away the part the owner likes to watch, and the bot sees
almost no gain from it.

## Still to check in Unity

- The settings asset does not know the six new rows yet (run `HeroesDataMenu.BuildAll`), and EditMode has only been
  run outside Unity: 86 rules tests from `Abilities2Tests`, `ParityTests` and `HeroPieceTests`.
- Late pieces: the view draws a small face over the column for every queued piece, so all five will bob there from
  the start. `Rules.HeroPieceHeld(g, slot)` says which ones are held back, if they should look different.
- Banish with the switch on: the cast gets no cells, so no gem should crack, and the cast note will say 0 gems. The
  wind-up (`Banish.Begin`) marks every Dusk gem from the board before the event arrives, so it may show shells that
  never break.

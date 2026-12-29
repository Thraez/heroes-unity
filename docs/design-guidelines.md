# Design guidelines

Version 1.1, 17 December 2026. This is where the game should go, and how we decide what gets in. It is written so someone who
has never seen the game or its code can review it. Numbers marked "measured" come from a test player that looks one move
ahead; it can show where the game offers little, but not what feels fun.

## The game in a minute

A phone game, played in portrait. Five heroes stand above a board of 5 by 5 gems and fight one large boss. You swap two
neighbouring gems to make a line of three or more. Matches hurt the boss and fill the ability bars of the heroes of that
colour. The boss attacks after every few of your moves. A fight should take 35 to 50 moves.

Words used below:

- **Chain**: gems fall after a match and match again. Each further match is a **link**, and each link is worth more.
- **Blast**: made by a match of four. It clears its row and column. **Prism**: made by a match of five. It clears one colour.
- **Fusion**: swapping two of those together for something bigger.
- **Hero piece**: each hero is also one gem on the board, with their face on it and a small power of its own.
- **Ability** or **cast**: when a hero's bar is full the hero casts by themselves. The player does not press a button.
- **Mega**: every fourth boss attack. It charges for a few moves and can be stopped.
- **Combo meter**: a counter beside the boss. It adds up the plain damage of a move and multiplies it by the chain.

## The promise

> I saw the opportunity. I set it up. I pulled it off. And then it went even crazier than I expected.

Every part of the game serves that sentence. The first three parts are the player's. The last one is the game's gift.

**You build the chain, your heroes are the tools, and the boss messes with your plan.** Every new idea must help one of
those three. If it helps none of them, it does not go in, however good it is on its own.

## What must always hold

These come before every pillar. A feature that breaks one of them is not finished.

- The game answers a touch at once, and even a plain swap feels good.
- The board can be read at a glance, and it is clear what needs attention first.
- The player can tell what caused what.
- It is fair: a threat can be answered from the board it appears on, or it leaves time to get there.
- It does not waste the player's time.

## What makes a good move

A good move gives something now and opens something for later. It can deal damage, prepare a combination, improve the board,
protect a hero, raise the odds of a long chain or answer the boss. Now and then the strongest move right now should be
worth passing up. When something spectacular happens, the player should understand enough of it to want to do it again.

**A way back.** When the board is bad, the player should see something they can do about it, not wait for luck to fix it.

## The pillars

Listed in order. When two of them pull in different directions, the higher one wins. The boss and mastery are equal: when
those two clash, we decide case by case.

**1. The player did it (agency).** A good result should trace back to a choice. The best chains start with something the
player saw. Test: after a big move, can the player say what they were trying to do?

**2. You can read it before you move (anticipation).** The board shows what is coming: where gems will land, what a blast
will reach, when the boss hits and whom. It shows facts, never the answer. Test: did the player pause and plan at least
once between two boss attacks?

**3. The boss is a problem to solve (tension).** A boss is not a bag of health. It puts one clear problem on the board and
leaves time to solve it. Test: did the player make a different move because of the boss?

**3, equal. Things fit together (discovery and mastery).** Heroes, blasts and bosses combine in ways a player can find, remember
and use again. One rule with many results beats many rules. Test: did the player find something nobody told them about, and
then do it again on purpose?

**4. It goes further than you planned (surprise).** Some luck stays in. New gems fall at random and sometimes carry a chain
on. Luck adds to a good move; it should not replace one.

**5. The biggest moments feel biggest (juice).** Effects tell the player how much something mattered. If everything
explodes, nothing does.

## Who does what

**Chains have the highest ceiling for damage.** Making and extending them is the most rewarding way to hurt the boss. But
preparing a combination, protecting a hero or stopping the boss can be worth more than the biggest chain on offer.

There are three kinds of chain, and all three belong in the game. A **planned** chain was seen before the swap. An
**engineered** one was made likely on purpose, for example by clearing low on the board or removing a colour. An
**unexpected** one just happened. We want more of the first two and keep the third.

Today chains of three links or more are 21% of moves and 53% of match damage. About half of that damage comes from gems the
player could not see (measured). That number does not tell an engineered chain from a lucky one, so we need to measure that.

**Hero pieces are a bonus and a choice, never always right.** If matching through a hero piece is the best move nearly
every time, the piece has become an instruction. Today it is the best move about two times in three when it is on offer
(measured). Higher than that is a warning.

**Heroes change how you play, not only how hard you hit.** A good hero makes you want a different board. A cast should care
about the board: what is waiting on it, what sits where. Today heroes change the best move in about one turn in four
(measured). We want more than that, above all from the quiet heroes.

**Each boss asks its own question.** One board rule per boss, built round its character. It has a visible start, an action
that beats it, and a visible result when beaten. The player should be able to name a boss by what it did to the board.

## The board has a budget

The board has 25 squares. On an average turn about six already hold something special (measured), most of them hero pieces.
Boss pieces come on top. So:

- **One in, one out.** A new thing on the board replaces an old one.
- **One big threat at a time.** The boss can have one problem running. Everything else waits or is small.
- **A gem must still read as its colour** at a glance, whatever is drawn on it.
- **Two seconds.** A player looking up from the board and back should find the next danger in two seconds.

## Difficulty

- Not longer, more engaging. Never raise boss health to make a fight harder.
- Danger comes from what the boss does, how well you answer it, and from stalling. A fight that drags on gets deadlier.
- A loss should have a cause the player can name.
- Level, rank and rarity will set the numbers later. Until then, no design should depend on them.

## How loud things are

One ladder for shake, flash, pauses, sound and size. What a move achieved decides its step: a match of 3 that stops a mega
is as loud as stopping a mega. Quiet never means cheap. A plain match is small, crisp and pleasant.

| Moment | How loud |
|---|---|
| Picking a gem, a swap | Barely there |
| Match of 3 | Low |
| Match of 4, a blast is made | Medium |
| Match of 5, a prism is made, a blast goes off | High |
| Chain links | Each one a bit more than the last |
| Fusion, hero ability | Very high |
| Stopping a mega, the boss breaking | Exceptional |
| The last hit | The loudest thing in the game |

Most of the work here is turning the low steps down. Big moments also need a short quiet just before them. Repeats are
shorter: a hero's first cast in a fight plays in full, later ones are brisk. Nothing important may depend on shake or
flash alone, because players can turn those off.

## What we avoid

- Every move being explosive.
- More multipliers. There is one, on the combo meter.
- Telling the player the best move, or an exact damage number before the swap. The owner tried it and it looked strange.
- Bosses with more health, and several big threats at once.
- Long hero animations that stop play again and again.
- Balancing by win rate alone. A test player can win a boring fight.

Tried or weighed and turned down, so they need a new reason to come back: casting by hand, a preview of the next gems to
fall, "a hero piece counts as one gem bigger", wild gems, a boss counter that asks for one colour.

## How an idea gets in

1. Say in one sentence which of the three it helps: the chain, the heroes or the boss.
2. Say what it replaces, if it goes on the board.
3. Build it behind its own switch, off to begin with. With the switch off the game must be exactly as before.
4. Before testing, write down what should change, in which direction, and what result would make us reject it.
5. Play it alone for a few fights and answer the questions below, before reading any numbers.
6. Measure it: moves per fight, wins, chains the player could see, how often it changes the best move.
7. Keep it, change it or remove it. A switch is a test, not a home.

Questions after every session: **What were you trying to set up? Which hero changed how you played? What was the best moment?
What annoyed you? Would you play another fight right now?**

## Being tried now

Each one is a switch, off by default, under "Trying now" in the Lab.

No new mechanics until these are played and the next section has its answers.

| Switch | What it does | Serves | Keep it if |
|---|---|---|---|
| Landing preview | While you hold a swap, the gems already on the board show faintly where they will land. It does not point out a match. It also shows where a new blast or prism will appear. | Chain | You saw a second link coming and went for it |
| Casts read the board | Vessa hits harder for each blast on the board, Thorne shields more the lower his piece sits. Mirel stays out: her heal already counts Tide gems. | Heroes | You held back a blast, or moved a piece, for a cast |
| Hero and blast combos | A hero piece caught in a blast or prism does something extra of its own. | Heroes, chain | You aimed a blast at a hero on purpose |
| Colossus roots | The Hollow Colossus raises its arm and roots creep over the board. Clear them all and the arm drops. Replaces its spikes. | Boss | You changed your plan because of the roots |
| Lure the swarm | While Wildfire charges, the Cinder Swarm flies over the board and follows your swaps, one square each, and leaves fire behind. Lead it into the water and it drowns. Replaces its embers and its pieces. | Boss | You swapped somewhere because of where the swarm would go |
| Dark curtains | The Veil Tyrant hides. While he charges, two curtains fall over two columns and hide two or three heroes. Swap each one out sideways and he is dazed. Each hero still in the dark is hit and silenced. Replaces his pieces. | Boss, heroes | You looked for a match that also brings a hero out, and did not feel you were only fetching |
| Boss breaks at half health | One big break at half health, and the damage stays visible. | Boss, juice | You noticed it without being told |
| Loudness ladder | Puts every effect on the ladder above. | Juice | Big moments felt bigger, and nothing felt dead |
| Leftover specials go off | After the last boss falls, the blasts and prisms still on the board go off one by one. Looks and sound only. | Juice, the player did it | You felt the finish was yours, and did not look for more damage |

## The next thing to find out

**Can a player make an exciting moment on purpose on this board, or only wait for one?** The test player will answer its
part. Its results are kept apart from the play notes, so they do not colour how a switch feels.

- The same move with many different falling gems: how much does the choice of move change the chance of a long chain?
- Players that grab damage, hunt chains, or plan two or three moves ahead: how often does giving up damage now pay off over
  the next moves? If planning wins, setting up pays. If it loses, that may only mean the planner plays badly.
- How often is a prepared chance destroyed by a cast, a cascade or the boss before it can be used?
- A hero piece can already move a blast next to it without setting it off. How often is that possible, and worth it?

## Where this should lead

- **Next:** keep the two or three switches that pass and remove the rest. Then one board rule each for the other bosses: the
  Rime Warden freezes, the Veil Tyrant hides, the Cinder Swarm spreads.
- **After that:** a choice between two bosses, and small enemies, once one boss rule is proven fun.
- **Much later:** hundreds of levels. They only work if one fight is worth playing again, so the single fight comes first.

## Still open

1. Is planning the board enough control, or does a fight still need one decision about timing? Casting stays automatic for now.
2. Should a boss's rule grow harder at half health? First we see whether the break is fun as a look only. If it grows, it is
   the same rule under more pressure, not a new one.
3. How long may the player go without control, counting the chain, the casts and the boss together?
4. Why fight the same boss again tomorrow? Different teams should play differently enough to be a reason.
   Tried since 29 December with Today's fight: one boss and five given heroes a day.

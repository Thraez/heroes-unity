# Design guidelines

Version 1, 17 December 2026. This is where the game should go, and how we decide what gets in. It is written so someone who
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

## The pillars

Listed in order. When two of them pull in different directions, the higher one wins.

**1. The player did it (agency).** A good result should trace back to a choice. The best chains start with something the
player saw. Test: after a big move, can the player say what they were trying to do?

**2. You can read it before you move (anticipation).** The board shows what is coming: where gems will land, what a blast
will reach, when the boss hits and whom. It shows facts, never the answer. Test: did the player pause and plan at least
once between two boss attacks?

**3. The boss is a problem to solve (tension).** A boss is not a bag of health. It puts one clear problem on the board and
leaves time to solve it. Test: did the player make a different move because of the boss?

**4. Things fit together (discovery and mastery).** Heroes, blasts and bosses combine in ways a player can find, remember
and use again. One rule with many results beats many rules. Test: did the player find something nobody told them about?

**5. It goes further than you planned (surprise).** Some luck stays in. New gems fall at random and sometimes carry a chain
on. Luck adds to a good move; it should not replace one.

**6. The biggest moments feel biggest (juice).** Effects tell the player how much something mattered. If everything
explodes, nothing does.

## Who does what

**Chains are always the best reward.** Size of match, hero pieces and abilities all pay, but a planned chain pays most.
Today chains of three links or more are 21% of moves and 53% of match damage. About half of that damage comes from gems
the player could not see (measured). We want the part the player can see to grow.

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

One ladder for shake, flash, pauses, sound and size. Nothing may be louder than the step above it.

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
4. Measure it: moves per fight, wins, chains the player could see, how often it changes the best move.
5. Play it alone for a few fights, then answer its question below.
6. Keep it, change it or remove it. A switch is a test, not a home.

Two questions after every session: **What were you trying to set up? Which hero changed how you played?**

## Being tried now

Each one is a switch, off by default, under "Trying now" in the Lab.

| Switch | What it does | Serves | Keep it if |
|---|---|---|---|
| Landing preview | While you hold a swap, the gems already on the board show faintly where they will land. It does not point out a match. | Chain | You saw a second link coming and went for it |
| Casts read the board | Vessa hits harder for each blast on the board, Mirel heals more for each Tide gem, Thorne shields more the lower his piece sits. | Heroes | You held back a blast, or moved a piece, for a cast |
| Hero and blast combos | A hero piece caught in a blast or prism does something extra of its own. | Heroes, chain | You aimed a blast at a hero on purpose |
| Colossus roots | The Hollow Colossus raises its arm and roots creep over the board. Clear them all and the arm drops. Replaces its spikes. | Boss | You changed your plan because of the roots |
| Boss breaks at half health | One big break at half health, and the damage stays visible. | Boss, juice | You noticed it without being told |
| Loudness ladder | Puts every effect on the ladder above. | Juice | Big moments felt bigger, and nothing felt dead |

## Where this should lead

- **Next:** keep the two or three switches that pass and remove the rest. Then one board rule each for the other bosses: the
  Rime Warden freezes, the Veil Tyrant hides, the Cinder Swarm spreads.
- **After that:** a choice between two bosses, and small enemies, once one boss rule is proven fun.
- **Much later:** hundreds of levels. They only work if one fight is worth playing again, so the single fight comes first.

## Open questions for review

1. Is the order of the pillars right? Agency is above surprise today.
2. How much should the player see before a move? Where the gems land is a fact. Is a hint of the second match too much?
3. About half of chain damage is luck. What share is right?
4. Heroes cast by themselves. Is planning the board enough control, or does a fight still need one decision about timing?
5. Is one board rule per boss enough, or should a boss change its rule at half health?
6. How long should a chain run before it stops being exciting and starts being a wait?
7. What is missing?

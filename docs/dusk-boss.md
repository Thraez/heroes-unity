# The Dusk boss: The Last Folio

Written 30 December 2026. The bird is in the game as a fifth boss since that evening, in Free play only, behind the setting "The Last Folio" (`names`, off). The rule below is its own and needs no
switch. The owner has not played it or said yes to it yet. The owner picked the paper bird out of three ideas on 30 December and wants every boss to be a living creature.

**Who it is.** The keeper of a drowned archive folded the names of the missing into a paper bird and hid inside it. Now it is awake and hungry for names.

**How it feels next to the others.** The Colossus is heavy, the Warden cold, the Tyrant silent, the Swarm restless. This one is clever: it watches you, tilts its head, and takes something that is yours.

## The rule I would build: "Give back the names" (`names`)

> Its pages show three gems. Swap each gem onto its page before the bird closes its wings.

1. The big attack, **Final Page**, charges for five moves. Three torn pages land on three squares. Each shows the ink outline of one gem colour, and that colour is one of your heroes: the bird has taken that name.
2. Swap a gem of that colour onto the page. The page folds round the gem, flies up and tears a hole in the bird's wing. The hero's name lights up again.
3. All three back: the clasp on its breast tears, the bird is dazed.
4. Any page left when the wings close: that hero, and only that hero, is struck hard and silenced for three moves.

**Why this one**
- The action is new. The others ask you to clear squares (Colossus), swap across a line (Warden), lead with your swaps (Swarm) and move your heroes (Tyrant). Here you bring the right gem to the right place.
- You can read it before you move: what is wanted, where, and who gets hurt if you don't.
- It can always be answered. A page lands only where a gem of its colour is one or two steps away.
- Luck does not do it. Only a gem you swapped onto the page counts, never one that fell on it.
- The best moment is one swap that makes a match and gives back a name. With three pages at once the order matters, because every swap moves two gems and every match moves a column.

**On the board** the three pages lie behind the gems, so a gem still reads as its colour, and they take the place of the bird's own pieces and of Boss counter. One big threat at a time.

**The doubt.** It is close to the Tyrant's dark curtains: small steps that may not match anything. The owner has not played those yet. If fetching heroes out of the dark feels like a chore, this will too.

**What the bots must show before it is drawn,** 300 fights in each row. Going for the pages stops the big attack at least 75% of the time, ignoring them at most 40%, random swaps at most 10%. No more than half of the moves during the charge are steps without a match.

**What the bots showed, 30 December,** 300 fights in each row, today's default switches, `Tools/bossrules` (boss 2 then, the Tyrant as a stand-in; the bird is boss 4 now: `dotnet br.dll 300 4 names`):

| Rule | Goes for it | Ignores it | Random | Moves without a match, going for it | Of those, how many still start a chain |
|---|---|---|---|---|---|
| **Pages, a gem always one step away (built)** | 88% | 14% | 2% | 57% | 26% |
| Pages, one or two steps away | 71% | 8% | 1% | 49% | not counted |
| Pages, exactly two steps away | 48% | 4% | 1% | 40% | not counted |
| Dark curtains, for comparison | 89% | 35% | 3% | 53% | 3% |

- **It misses one of its own lines:** 57% of the moves have no match, and the limit was half. The version that keeps that line misses the other one (71%, not 75%). One step away stays, because then the board a page lands on always has an answer.
- **No rule so far has had less luck in it:** 14% when ignored, against 35% for the curtains.
- **Changed from the paper version:** the page takes its gem with it when it folds up, so the column falls. More than a quarter of the swaps without a match start a chain that way. About 42% of the moves do nothing on the board, against 51% with the curtains.
- Each page gets a column of its own, because folding one moves its column. The two rows below it were measured before that, when ignoring the pages stopped 10%.

**Keep it if** you once held back a match because the gem was wanted on a page. **Drop it if** you only looked for the nearest page and swapped.

## Two others, if that one fails

- **"Turn the page."** While it charges, every match you make with your own swap must lie lower on the board than the one before. Three in a row, each lower, turn the page and stop it. Good: no step without a match, and low matches start chains.
  Weak: on 5 by 5 the bottom comes fast, and the board does not always have a lower match.
- **"Shake it off."** The bird lands on the board and sits on four squares in the middle. Gems under it cannot be swapped. A blast or prism next to it scares it one step, and off the edge it is dazed. Good: it looks great and is easy to grasp.
  Weak: blasts go off all the time, so luck may do it, as it did with the hiding Tyrant.

## The ordinary attacks

Nothing new to learn, only its own mix of what the other bosses do: a **peck** at one hero, and a **wing beat** that hits everyone lightly. It attacks every two moves. Health, damage and par start as the Tyrant's and get one short bot check.

## Order of work

1. The owner plays the dark curtains and says whether steps without a match feel fine.
2. The rule behind a Lab switch, off, with the Tyrant's body as a stand-in, and the bot table above. **Done 30 December.** The pages are a plain drawing in code; their art is Job P in `docs/chatgpt-jobs-5.md`.
3. The bird itself. **Done 30 December,** with stand-ins that `docs/chatgpt-jobs-6.md` replaces: its rage and fallen poses are copies of strike and break, and the talon cuts, the gust and the scraps are plain shapes in code (`Boss/LastFolio.cs`, numbers in `LastFolioTuning`). A first check with the bots, 100 fights and a team of Commons: 42% won, against its own rule 94% stopped when going for it, 32% ignoring it.
4. A place in the journey. It should not go into the three chapters that are done: it is the natural last boss of a fourth.

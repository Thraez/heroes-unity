# Balance, 17 Dec

The owner said: "generally i never lose just play for longer", and that stalling for ever should end in a defeat.
The numbers below come from the player bot, with hero pieces on and free picks off, for the team Vessa, Mirel, Thorne,
Sola and Wren.

## What was wrong

Boss hits only grew 3% for each attack, and attacks could be put off almost for ever. Sola's bar filled during her own
Rush, so the next Rush was often ready as the last one ended. Against a boss that could not be beaten, the team was
still at full health after 250 moves, and the Colossus had attacked 12 times.

## What changed

- **Bosses get angry.** After 35 moves on one boss, its hits grow by 5% with every further move. Swaps made in a Rush
  count. The plate warns during the last five calm moves, then shows how much harder the boss hits. The count starts
  again with each boss. Numbers: `rageAfter` and `rageGrow` in `RulesTuning`.
- **A Rush no longer charges the hero who cast it.** The other four still charge.
- **Single fights are harder.** The run of three keeps its health and damage numbers.

| Boss | Health | Damage |
|---|---|---|
| Hollow Colossus | 10,800 to 12,800 | 2.4 to 2.6 |
| Rime Warden | 9,000 to 10,800 | 2.9, as before |
| Veil Tyrant | 9,500 to 11,600 | 1.95 to 2.7 |
| Cinder Swarm | 10,000 to 12,400 | 1.65 to 2 |

## What it does

| | Result now |
|---|---|
| Good player, single fight | 39 moves in the middle, 29 to 54 for most fights, 97% won |
| Same, hero pieces off | 46 moves, about 91% won |
| Run of three | 119 moves, 98% won (114 and 100% before) |
| Careful simple bot | about 92% won (99% before) |
| Careless bot | about 18% won (79% before) |
| A boss that cannot be beaten | the team falls around move 76, nearly always between 63 and 92 |

A good player still wins nearly always, and the weakest hero's health in a normal fight has not moved much. The danger
now comes from slow fights. If it still feels too easy, lower `rageAfter` first: it punishes stalling, not a fast win.

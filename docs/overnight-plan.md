# Overnight plan, 15 Dec

The owner sleeps for 6 to 7 hours. The master session runs this. Source of every item: `docs/feedback-15dec.md`.

## The owner's answers before sleeping

- **Push:** yes, one push of `main` to the public origin when the night's work has landed and the full test pass is
  green. Not before, and not if anything is red.
- **Abilities:** "switch whenever ready but keep the old ones in the game in case we wanna swap them, reuse them, etc".
- **If usage runs short:** fight screen and UI first, then rules and balance, hero-piece mode, new abilities, menus.
- **Hero-piece mode tonight:** a playable slice with the five default heroes behind a Lab switch, off by default.
- **Layout:** B, heroes on stage, as upper bodies ("maybe we want to make only upper body images").
- **Hero pieces:** always on the board, fall like gems, a matched piece is queued to spawn in again, falling pieces
  first, cast by matching as a second variant, two pieces side by side do a team-up.

## Running (started 03:15 to 03:40)

| Track | What | Lands as |
|---|---|---|
| A. Fight screen B | Hero upper bodies behind a ledge, bars and segments, ability bar, font, boss plate, daze, trait text, Rush box, boss idle; then judge and fix round | merges on `main`, shots in `_run/scrb/`, `_run/scrb2/` |
| B. Rules round 1 | Balance bot, hero and boss numbers, specials one at a time, Rush, a board action per boss, Night Cut fix, parity re-recorded | merge "Merge rules round 1", `docs/balance-report-15dec.md` |
| C. Hero upper bodies | 11 heroes, ChatGPT work mode | `heroes-art-raw/hero-picks-figures.json` |
| D. UI art kit | About 30 pieces of `docs/ui-art-list.md` | `heroes-art-raw/ui/` |
| E. Design docs | `docs/abilities-brainstorm.md`, `docs/hero-piece-mode.md` | files in the main checkout |
| F. Test audit (session) | Remove redundant tests, a Quick tier | branch `test-audit` |
| G. Abilities (session) | New abilities, first batch, heroes switched | branch `abilities` |

## Next, in this order, each started when what it needs has landed

1. **Land the art** (needs C, D; Unity free): copy upper bodies and UI kit in, import, commit, check on a shot.
2. **Hero-piece mode, first slice** (needs B, E): rules behind a Lab switch, hero face on a gem, respawn queue,
   side-by-side team-up, five default heroes, EditMode tests, capture shots.
3. **Menus in the new look** (needs A, D): boss select, team pick, results, pause, settings, tutorial overlay with the
   new font, panels and card frames; mock first, then build, judge, fix.
4. **Read and polish** (needs A, B): every ability and boss attack judged on the new screen for "can you tell what it
   does"; visuals and words for the new boss board actions and one-at-a-time specials; weak ones fixed.
   Painted effect textures come with this step: when the first of the two ChatGPT art agents finishes, a third paints
   a VFX set per element (flame, water, leaf, sun ray, dusk wisp, impact bursts, smoke, sparks, as sprite sheets) into
   `heroes-art-raw/vfx/`, and the fixers use them in the weak abilities and boss attacks. Owner, 15 Dec: "you can
   control chatgpt or claude in chrome in order to make images and new vfx etc".
5. **Merge the sessions** (needs F, G, and 2): test audit branch, abilities branch; Unity on each.
6. **Close**: full Unity pass, short bug review of the night's diff, State.md and designer guide, push if green.

## Rules for the night

- One Unity at a time: every land step waits for it to be free. Merges go in the order they finish; the later one
  resolves conflicts.
- If usage runs short, drop from the bottom: 4, then G, then 3, then 2.
- Morning report: what landed, what did not, what to look at first, with screenshots.

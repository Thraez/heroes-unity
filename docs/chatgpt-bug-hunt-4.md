# ChatGPT prompt: bug hunt 4, read only

Written 18 Dec 2026. Paste everything under the line into one new Work mode chat. Same rules as bug hunt 3: it reads
the code and reports, it changes nothing. When it stops, tell Claude "check the bug hunt".

---

# The job

Read the code of my own match-3 boss-fight game for phones (Unity, C#) and find bugs. This is a read-only review like
the one you did before: you write a report and change nothing else.

**Rules:** read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-bug-hunt-3.md` and follow its "Where", "Hard
rules", "Read first" and "Report" sections exactly. Two changes:
- Write the report to `C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-4/` (make the folder). If you cannot write
  there either, put the whole report in the chat.
- Your last hunt's findings are in `C:/Users/pvpro/Documents/heroes-chatgpt/bug-hunt-3/report.md`. Eleven are fixed,
  three were rules questions the owner answered. Do not report any of them again unless the fix itself is wrong.

**Scope:** what your last hunt did not reach, and what changed since.
1. **The fixes and new work since your last hunt:** `git diff --stat 017a53a HEAD -- Assets/Heroes`. Check each bug fix
   really fixes its bug and breaks nothing next to it. Includes the new effect sheets (`VFX/FxArt.cs`,
   `Presentation/Abilities/FlipLoader.cs`, `ElementFx.cs`, `Presentation/Boss/BossStage.cs`), the colour ban holding
   back hero pieces (`Logic/HeroPieces.cs`), and the Wounded heroes text.
2. **Every ability with its effect:** for each ability kind in `Logic/Data.cs` and the Lab ability sets in
   `Presentation/Data/AbilitySets.cs`, follow the cast from the rules event to the effect that plays. Look for a kind
   with no effect, an effect that waits for an event the rules never send, a hero whose sheet is not loaded by
   `FlipLoader` for that fight, and effects that assume a hero has painted art.
3. **Every boss with every Lab switch that touches bosses:** Boss counter, Colossus roots, Boss breaks at half
   health, the angry boss after 35 moves, Wounded heroes, Revive meter. Look for two of them fighting over the same
   moment (for example a mega that is both countered and broken at half health in the same move).
4. **Long sessions:** four bosses in a row, then Restart, then Change team, then four more. Anything that grows each
   fight and is never cleared (lists, events, textures, sheets kept loaded).

Ten real findings with exact lines beat fifty guesses. Say how sure you are of each. Work through all four without
stopping to ask; if you run out of room, finish the area you are in and write `summary.md` with what is left.

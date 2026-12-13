# State

What is done, what is open, what is next. Update it when a stage lands. Detail per HTML feature is in
`docs/parity-checklist.md`.

## Done

- **Rules port** (`Assets/Heroes/Logic/`): the whole HTML rules engine, proven by the EditMode parity tests (bot games
  fingerprinted against the HTML game).
- **Data**: one ScriptableObject per hero (17) and boss (4) in `Assets/Heroes/Data/`, applied to the rules at play
  start through `Resources/HeroesCatalog`. A test proves parity still holds after the catalog is applied.
- **Settings**: `Resources/HeroesSettings` (every setting with label, help, default and group) and `SettingsStore`
  (PlayerPrefs, same keys as the HTML game). The user's favourites (13 Dec) are on by default and are the only rows in
  the short Settings panel: wait for boss hits, elements, team-up, break meter, boss pieces, special fusion, next-gem
  preview. Everything else is off and sits in Lab and advanced; hero level, rank, mode and the timed button are in its
  Dev section.
- **Menus** (`Presentation/Screens/`): boss select, team pick, short settings, Lab and advanced, pause, boss info,
  results, daily fight. They reach the fight only through `IFightHost`.
- **Fight flow** (`HeroesGame.Flow.cs`): `StartWith(GameOptions)` carries seed, team (incl. free picks), boss, Lab,
  contracts, level, rank and mode; real pause; no bare fight under the menus; the app's results screen replaces the
  fight's own end panel; reduced motion reaches the effects live.
- **Fight HUD** (`HeroesGame.Hud.cs`): boss caption, element tag, status tags, break bar, boost tick, next-attack line
  with the HTML wording and mega numbers, strip row, card states (rarity, shape badge, down cross, revive bar, benched,
  silenced, shield outline, tap ring), dead-colour and gate dimming, rush border, preview row, ice counts, piece
  overlays, toasts.
- **Fight input** (`HeroesGame.Input.cs`): tap and swipe swaps (swipe at 0.45 of a cell like the HTML), the input gate
  with the 1.5 s held swap, blocked messages, tap to fire, swap places drag, stash drop.
- **Effects**: effect kit (`VFX/`), director (`HeroesFx.cs`), a cutscene for every ability kind (`Abilities/`), board
  gem tweens and looks, code-drawn views of all four bosses (`Boss/`), damage numbers.
- **Art**: Vessa Coalheart, Thorne Mossback, Mirel Tidecall and Sola Brightstep (all slots) imported; the drop folder
  `Art/Inbox/` routes new files (proven with Mirel and Sola)
  (`Editor/ArtInbox.cs`).
- **Docs**: README.md, AGENTS.md, this file, `docs/`.

## Open

Closed on 14 Dec (part 6): HUD status line, boost modal wording, reason and click guard, pause gate and Fast effects
switches, free-pick short names, preview row above the board (off by default, Lab only), fixed 1/60 rules loop, the
full-mode cutscene hold like the HTML (0.9 s lead-in, 0.3 s after the hit; Fast effects turns it off), fusion effect,
cutscene preview buttons, piece overlay reveal, painted Hollow Colossus in the fight (figure, break pose, dimmed
backdrop, mega cutin band). Windows playtest build: `-executeMethod Heroes.Editor.PlayerBuild.Windows` writes
`Builds/Windows/Heroes.exe`.

Still open against the HTML:
- **Hero busts**: 5 of 17 heroes have art (the five Rares); the rest show an initial. Art work, not code.
- **Boss art**: only The Hollow Colossus has painted art; Rime Warden, Veil Tyrant and Cinder Swarm are code-drawn
  until the ChatGPT art lands (`ArtImport.Rebuild` after copying into `Art/Bosses/<slug>/`).
- **Boss hp bar position**: in the boss panel, the HTML has it in the top row. Cosmetic.
- **OS reduced motion** is not read; the setting works.
- **Debug only**: `?fxslow`, `?fxdebug` have no Unity version.
- **Unread Inspector fields**: `BossAsset` colours; boss views use `HeroesPalette`.
- **Cutscene director gaps**: no finisher hold extension (Unity has no finisher beat), `nextboss`/`over` events are not
  deferred to the cutscene end, previews do not lock input.
- **Effects polish**: impact-frame strokes faint, Cinder moths small, the Colossus `-fx` image unused.

## Waiting on the user

- When the PC is free for the ChatGPT art sessions.
- Sola Brightstep over Orrin Stonevow as the Sun Rare (assumed yes; her art is in).

## Next

1. Screenshot review of the HUD, input and menus after stage 3; fix what the shots show.
2. Cutscene preview buttons once the hook exists.
3. Rare heroes and the Colossus to release quality, starting with whichever has art.

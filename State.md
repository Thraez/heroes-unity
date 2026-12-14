# State

What is done, what is open, what is next. Update it when a stage lands. Detail per HTML feature is in
`docs/parity-checklist.md`. Editor Play mode is the only target.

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
  fight's own end panel, shown once the cutscene has ended; reduced motion reaches the effects live. The app remembers
  team, boss, mode and contracts between launches (the HTML forgets them on reload; a deliberate difference).
- **Fight HUD** (`HeroesGame.Hud.cs`): hp bar in the top row, boss caption, element tag, status tags (plus ban and forge
  tags), break bar, boost tick, next-attack line with the HTML wording and mega numbers, strip row, card states, busts,
  dead-colour and gate dimming, rush border, preview row, ice counts, piece overlays, toasts, blocked-move banner, cast
  note under the boss.
- **Fight input** (`HeroesGame.Input.cs`): tap and swipe swaps, the input gate with the 1.5 s held swap, blocked
  messages, tap to fire, swap places drag, stash drop. Input is dropped during a cutscene or a Lab preview.
- **Effects**: effect kit (`VFX/`), director (`HeroesFx.cs`), a cutscene for every ability kind (`Abilities/`), board gem
  tweens and looks, piece effects, damage numbers, loss drain, effects frozen while paused, reduced motion.
- **Bosses** (`Boss/`): all four paint their fight (figure, break pose, backdrop, cutin band) from the art library, with
  the code body as the fallback. Boss stage has the strike impact frame, the Fire marker with aim line and kind icon.
- **Art**: 6 of 17 heroes have a bust and every cutscene slot (Vessa Coalheart, Thorne Mossback, Mirel Tidecall, Sola
  Brightstep, Orrin Stonevow, Wren Gloamweaver). The four bosses have their slots. The drop folder
  `Art/Inbox/` routes new files.
- **Editor tools**: Fight Launcher, art library inspector, `UiTheme` and `HeroesPalette`, rule-word dropdowns and
  **Validate catalog**, `RulesTuning` with a parity test, **Play from Main**, Lab previews that also work from boss select
  (a quiet stand-in fight).
- **Part 8 polish** (14 Dec, `docs/part8/polish-list.md`): every Must and Should row. Parity sections 1 to 3 re-audited.
- **Part 8 migrate** (14 Dec): the look and feel numbers of 34 source files moved into tuning assets, one class per file
  in `Presentation/Tuning/`, one asset each in `Resources/Tuning/`. That covers the fight screen and HUD, menu kit, board
  looks and effects, damage numbers, the effects director, the Rare kit, the shared cutscene layers and cutin beat, all
  17 ability cutscenes, the boss stage and the painted placement and landmarks of all four bosses. Defaults equal the old
  code values. `TuningTests` checks every class. Steps are in `docs/designer-guide.md`, "Layout and timing".
- **Verify after migrate**: EditMode 38/38 (`_run/p8-migrate-edit.xml`), PlayMode 87/87 (`_run/p8-migrate-play.xml`).
- **Docs**: README.md, AGENTS.md, this file, `docs/designer-guide.md` (final for part 8).

## Open

- **Screenshot diff after migrate** (`_run/p8/migrate-diff.md`): 553 shots compared, 62 changed. Three shots that are
  stable run to run changed slightly: `menu-1-boss-select`, `menu-2-team-pick` and `menu-2b-team-pick-inspect` (about
  0.15% of pixels, max difference 41 of 255). `menu-6-pause` (0.76%) and `menu-7-boss-info` (2.35%) changed too but are
  not on the stable list. The other 54 are effect shots that differ between runs anyway. Side by side sheets wait for the
  lead's eye in `_run/p8/migrate-sheets/`. Until judged, a tuning default may not equal the old value on those menus.
- **Uncommitted**: the 34 tuning assets in `Resources/Tuning/` and the `.meta` files of the tuning classes wait for the
  lead to commit them by path.
- **Hero busts**: 11 of 17 heroes have no bust (they show an initial). The user (14 Dec) wants the art we have for now;
  prompts and steps are in `docs/hero-art-chatgpt-messages.md` and the designer guide.
- **Still in code**: the menu screens' own layout beyond `UiTheme` and `UiKitTuning`, the fight flow and input files,
  the effect kit in `VFX/` (its feel is in `FxFeel`), and the code-drawn boss bodies.
- **Boss rim colour**: stored on each boss asset but no boss view reads it.
- **Polish rows tiered Later, not built**: the unused boss `-fx` images (S14 to S16) and real star glyphs on results
  (S18, needs a font in the Editor).
- **Debug only**: `?fxslow`, `?fxdebug` have no Unity version.
- **Decided, not gaps**: OS reduced motion is dropped (the in-game setting stays). The finisher hold is left undefined,
  as in the HTML.

## Waiting on the user

- When the PC is free for the ChatGPT art sessions.
- Sola Brightstep over Orrin Stonevow as the Sun Rare (assumed yes; her art is in).

## Next

The lead judges the migrate diff and commits the tuning assets. Then part 9 (`docs/part9-plan.md`): signature hero
effects, boss attacks you can read, and juice. It runs on the user's go.

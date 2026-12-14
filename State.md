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
  fight's own end panel, shown once the cutscene has ended; reduced motion reaches the effects live. The app remembers
  team, boss, mode and contracts between launches (the HTML forgets them on reload; a deliberate difference).
- **Fight HUD** (`HeroesGame.Hud.cs`): hp bar in the top row, boss caption, element tag, status tags (plus ban and forge
  tags), break bar, boost tick, next-attack line with the HTML wording and mega numbers (it names the attack while it
  is in flight), strip row, card states (rarity, shape badge, down cross, revive bar, benched, silenced, shield
  outline, tap ring), full-opacity busts, dead-colour and gate dimming, rush border, preview row, ice counts, piece
  overlays, toasts, a readable blocked-move banner and a cast note under the boss.
- **Fight input** (`HeroesGame.Input.cs`): tap and swipe swaps (swipe at 0.45 of a cell like the HTML), the input gate
  with the 1.5 s held swap, blocked messages, tap to fire, swap places drag, stash drop. Input is dropped during a
  cutscene or a Lab preview, and boss info stays shut during a cutscene or boost offer.
- **Effects**: effect kit (`VFX/`), director (`HeroesFx.cs`), a cutscene for every ability kind (`Abilities/`) with
  the effect line on the name card, board gem tweens and looks with heavier blasts and distinct piece effects,
  damage numbers, grey loss drain, a beat for a downed hero, effects frozen while paused, reduced motion turning
  impact frames into a local flash.
- **Bosses** (`Boss/`): all four paint their fight (figure, break pose, backdrop, cutin band) from the art library,
  with the code body as the fallback. Boss stage has the strike impact frame, the Fire marker with aim line and kind
  icon, and `PreviewAttack`. `BossAsset` colours now feed the boss colours.
- **Art**: 6 of 17 heroes have busts, five of them (with Orrin Stonevow) (Vessa Coalheart, Thorne Mossback, Mirel Tidecall, Sola Brightstep)
  with all slots, and the four bosses have their slots; the drop folder `Art/Inbox/` routes new files (`Editor/ArtInbox.cs`).
- **Editor tools**: Fight Launcher window, art library that merges instead of clearing (postprocessor and library
  inspector), `UiTheme` and `HeroesPalette` assets, rule-word dropdowns and **Validate catalog**, a `RulesTuning`
  asset with a parity test, **Play from Main**. Steps are in `docs/designer-guide.md`.
- **Docs**: README.md, AGENTS.md, this file, `docs/` (including `designer-guide.md`).

## Open

Closed in part 7 (15 Dec): painted fight views for Rime Warden, Veil Tyrant and Cinder Swarm; strike impact frame, Fire
marker and in-flight boss line; blocked-move banner; results after the cutscene; input lock; cast note; Settings on boss
select; full-opacity busts; hp bar on top; effects freeze on pause; Lab previews for every cutscene, the finisher and
boss attacks; the designer tools above. Not gaps: the finisher hold (the HTML leaves it undefined) and `nextboss`
deferral (already waits for the cutscene). Decisions taken: OS reduced motion is dropped (the in-game setting stays),
and Unity remembers team, boss, mode and contracts where the HTML forgets them.

Closed in part 8 polish (14 Dec, `docs/part8/polish-list.md`, all Must and Should rows except W3, which had none):
mega warning waits for the attack's beat, segmented mega ring in the boss colour with cracks, doubled mega brackets,
piece chip, marker drops on a break, Cinder's single aim line, smaller Rime frost and Cinder Wildfire glows, shorter
Hollow Crush overlay, cutscene focus on the cards for shields and heals, a boss bar inside the letterbox, name card
numbers, finisher-style big numbers, coloured small hits, total and chain moved off the boss line, thin big rings, short
impact frame wedges, blast plus, spike boom on the struck card, shell halves, piece place flight, gems clipped to the
board, sawtooth spike frame, a shorter boss HP bar clear of pause, a pill behind the boss line, and Lab previews from
boss select (a quiet stand-in fight). Parity sections 1 to 3 were re-audited.

Still open:
- **Hero busts**: 11 of 17 heroes have no bust (Orrin Stonevow got his full set on 14 Dec) (they show an initial). The user (14 Dec) wants the art we have for now;
  bust prompts are in `docs/hero-art-chatgpt-messages.md`.
- **Hard-coded numbers**: layout, cutscene and boss-view values are still in code. Part 8 `migrate` moves them into
  `Resources/Tuning/` assets (framework: `Presentation/Tuning/TuningAsset.cs`, `docs/part8/tuning-pattern.md`).
- **Polish rows tiered Later** (E17 to E19, S14 to S18): piece clear effects, team-up rings, pinned burn and hex marks,
  the unused `-fx` images, the doubled bust in boss info, and real star glyphs on results (needs a font in the Editor).
- **Debug only**: `?fxslow`, `?fxdebug` have no Unity version.

## Waiting on the user

- When the PC is free for the ChatGPT art sessions.
- Sola Brightstep over Orrin Stonevow as the Sun Rare (assumed yes; her art is in).

## Next

Part 8 `migrate`: numbers into tuning assets one file at a time, checked against the polish screenshots in
`_run/p8/polish/`, then the final designer guide and README. Runs on the user's go.

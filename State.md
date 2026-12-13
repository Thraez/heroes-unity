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
- **Art**: Vessa Coalheart and Thorne Mossback (all slots) imported; drop folder `Art/Inbox/` routes new files
  (`Editor/ArtInbox.cs`).
- **Docs**: README.md, AGENTS.md, this file, `docs/`.

## Open

- **Fast effects** does nothing yet: Unity only has the short 1.2 s cutscene. `HeroesGame.FastFx` is there for the
  cutscene director to read once a long version exists.
- **Cutscene preview buttons** for the Dev section: waiting on a preview hook in the cutscene director.
- **Piece overlays** show from the moment the rules place a piece, a little before the boss's placement beat lands
  (no reveal hook in `HeroesFx` yet).
- **Unread Inspector fields**: `BossAsset` colours (body, rim, accent, core) and `HeroAsset` accent and idle motion
  (bob, breathe) are not read by the game; boss views use `HeroesPalette`. Wire them or remove them.
- **Duplicate boss tap**: both `HeroesApp` (opens boss info) and `HeroesGame.Input` (`BossTapped`, unused) add a boss
  tap area. Keep one.
- **Overlaps to tidy**: the boss target marker ("STRIKE") sits on the next-gem preview pill of its slot; the boss
  line is drawn over the lower boss art. Seen in `_run/fx/menu-5-fight.png`.
- **Art inbox** compiles but has not had a real file dropped through it yet.
- **Free-pick name labels** on cards are not drawn (cards always show the full name).
- **Release-quality content**: one Rare hero per element and The Hollow Colossus finished with art, kit, cutscene,
  idle and hit/cast effects. Painted art for Mirel Tidecall, Sola Brightstep, Wren Gloamweaver and the bosses comes
  from ChatGPT (`docs/rare-heroes-chatgpt-messages.md`, `docs/boss-chatgpt-messages.md`).

## Waiting on the user

- When the PC is free for the ChatGPT art sessions.
- Sola Brightstep over Orrin Stonevow as the Sun Rare.

## Next

1. Screenshot review of the HUD, input and menus after stage 3; fix what the shots show.
2. Cutscene preview buttons once the hook exists.
3. Rare heroes and the Colossus to release quality, starting with whichever has art.

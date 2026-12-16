Effects built as code: particles, shaders and camera moves made in scripts. No hand-authored effect prefabs. Tuning values live in ScriptableObjects.

Moving pictures: `Fx.Flip` plays a flipbook (`flip-*` in Resources/VFX, listed in `FxArt`) as one big picture, `FxBurst.Flip` gives one to every particle, and `Fx.Trail` draws a painted ribbon behind a moving point. The sheets are made by the scripts in `Tools/flipbooks` (`sh Tools/flipbooks/all.sh`). Where they go: `docs/flipbook-plan.md`. A fight loads only the sheets its team and boss use (`Presentation/Abilities/FlipLoader.cs`); a new use by a boss belongs in its list.

Trails of particles: on a burst with `trail` set, `carry` gives each new particle a share of the point's speed, so it runs on behind it, and `swirl` (canvas pixels) turns the point round its path, so the trail winds. `FxStage.I.LiveSystems`, `LiveParticles` and `LiveFlips` and `FxArt.LoadedFlips(out bytes)` count what is on screen and in memory, for tests.

A hit in an element's colour is not built here but in `Presentation/Abilities/ElementFx.cs`: use `ElementFx.Hit(colour, point, size)`, `WaterAt` for water at several places, and `Body` for something that flies. Each hero's own hit is a line in `HeroHitTuning`, played by `HeroHits`.

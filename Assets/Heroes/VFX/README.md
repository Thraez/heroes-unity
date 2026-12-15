Effects built as code: particles, shaders and camera moves made in scripts. No hand-authored effect prefabs. Tuning values live in ScriptableObjects.

Moving pictures: `Fx.Flip` plays a flipbook (`flip-*` in Resources/VFX, listed in `FxArt`) as one big picture, `FxBurst.Flip` gives one to every particle, and `Fx.Trail` draws a painted ribbon behind a moving point. The sheets are made by the scripts in `Tools/flipbooks` (`sh Tools/flipbooks/all.sh`). Where they should go: `docs/flipbook-plan.md`.

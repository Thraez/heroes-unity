# Parity with the JS prototype (retired)

**Retired on 15 Dec.** The owner decided that Unity leads the rules (AGENTS.md). The C# rules have since changed on
purpose (hero and boss numbers, boss board actions, specials one at a time, Rush grace, the Night Cut bench fix), so they
no longer play like `heroes.html`. All nine configs below compare against the live JS bot and store no recording, so
they cannot be re-recorded from Unity. `run-parity.sh` now prints a note and exits unless `FORCE=1`.

What stays: `Assets/Heroes/Tests/EditMode/ParityTests.cs` checks five fingerprint hashes recorded from Unity's own bot.
After a rules change on purpose, run `Heroes.Editor.BalanceMenu.PrintFingerprints` (menu Heroes > Balance) and paste the
new strings into `FingerprintHashes` in that file. The rules below about random draws and floating point still matter:
they keep a seed giving the same fight on every machine.

The rest of this page describes the tool as it was.

The C# rules in `Assets/Heroes/Logic` are a port of `<script id="logic">` in `heroes.html`, and `Bots/HeroesBot.cs` is a port
of `heroes-bot.cjs`. The JS copy lives in `C:/Users/pvpro/Documents/lane-game-vfx` (branch `heroes-vfx`).

`sh Tools/parity/run-parity.sh [js dir]` builds the C# logic with Unity's bundled Roslyn (no .NET SDK needed) and runs it
next to the untouched JS bot for nine configs: the default run, each boss alone, and four Lab-switch and contract mixes.
For each it compares the `fp` output and a full trace of every event of every fight (`trace.cjs` hooks the JS
`step`; `ParityMain.cs` hooks the C# one). Whole numbers print as decimals and every other number as the hex of its 64
bits, so the traces match only if every value is bit for bit equal. Output goes to `_run/parity/` (not committed).

The Unity test runner checks the five fingerprint hashes on its own (`Assets/Heroes/Tests/EditMode/ParityTests.cs`),
now recorded from Unity.

Rules for keeping parity:
- Keep every random draw and every floating-point operation in the JS order. JS sorts are stable; use LINQ `OrderBy`
  or a first-of-the-best scan, never `List.Sort`. JS `Math.round` rounds halves up: use `JsMath.Round`.
- `Math.pow` is replaced by `JsMath.PowInt` (exactly rounded whole powers). .NET's `Math.Pow` differs from V8 in the last
  bit (first at 1.01^218), which can change a fight. V8 and `PowInt` agree for the boss growth factors up to 298
  attacks in one fight; past that V8 itself is off by one bit.
- IL2CPP on ARM64 may fuse `a * b + c` into one instruction, which rounds differently. Check a device build against
  these hashes before trusting phone replays (daily seeds, shared fights).

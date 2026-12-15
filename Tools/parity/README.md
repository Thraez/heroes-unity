# Keeping a seed the same on every machine

The C# rules began as a port of `heroes.html`. Unity has led the rules since 15 Dec, so the scripts that compared the two
games are gone (they are in git history before this commit).

What checks the rules now: `Assets/Heroes/Tests/EditMode/ParityTests.cs` plays bot fights and compares five fingerprint
hashes recorded from Unity. After a rules change on purpose, run `Heroes.Editor.BalanceMenu.PrintFingerprints` (menu Heroes >
Balance) and paste the new strings into `FingerprintHashes` in that file.

These rules keep a seed giving the same fight everywhere:
- Sort with LINQ `OrderBy` or a first-of-the-best scan, never `List.Sort`, which may reorder equal items. Round with
  `JsMath.Round` (halves go up).
- Use `JsMath.PowInt` for whole powers, not `Math.Pow`, whose last bit can differ between machines and change a fight.
- IL2CPP on ARM64 may fuse `a * b + c` into one instruction, which rounds differently. Check a device build against the
  hashes before trusting phone replays (daily seeds, shared fights).

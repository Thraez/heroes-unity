# Tuning pattern: moving look and feel numbers into assets

This is the recipe for the part 8 migrate workers. Each worker takes the numbers out of its own source files and puts
them in one tuning class per file, with the same values as defaults. Nothing on screen changes; the screenshot diff
checks that.

The framework is in place:

- `Assets/Heroes/Presentation/Tuning/TuningAsset.cs`: the base class `TuningAsset` and the accessor `Tuning<T>.I`. `I`
  loads `Resources/Tuning/<T name>` once. With no asset it builds one instance from the code defaults (never saved), so the
  game runs the same before and after the asset exists.
- `Assets/Heroes/Editor/TuningMenu.cs`: **Heroes > Data > Create tuning assets** writes
  `Assets/Heroes/Resources/Tuning/<T name>.asset` for every tuning class in the Presentation assembly, never overwriting
  one that exists. `HeroesDataMenu.BuildAll` runs the same step. Right click a tuning asset's Inspector header (or the
  gear) for **Reset to code defaults**; it asks first.
- `Assets/Heroes/Tests/EditMode/TuningTests.cs`: finds every tuning class by reflection and fails when a default has a
  null field. You do not edit it; a new class is picked up on its own.

Workers never write `.asset` or `.meta` files. The verify run after the merge runs BuildAll, which makes the assets.

## Why polish lands before migration

Once an asset exists on disk it wins over the code default. A value changed in code after that does nothing until
someone resets the asset. So every look change lands in the polish stage first, the migration copies the final values,
and from then on values change in the assets, not the code.

## What moves and what stays

A tunable is a value a designer would change to alter the look or feel without redrawing anything.

Moves:
- positions and sizes of HUD, menu and effect elements (canvas pixels of the 1080 x 2400 design)
- timings, delays, lives, fades
- colours and alphas, dim levels, tints
- scales, pop sizes, counts (most items on screen, particles per burst)
- painted-art landmarks (eyes, feet, halo, fist as UV points), figure scale and offset

Stays in code:
- vertices of code-drawn bodies and shapes
- anchors and pivots
- maths constants (`0.5f` for a half, `2 * Mathf.PI`, easing curve internals)
- anything `Logic/` owns: damage, multipliers, durations the rules count. These are rules numbers, not look numbers.
- `HeroesPalette` colours: they are already an asset and stay where they are.

When unsure, leave it in code and write it in your notes.

## Naming and files

- One class per source file: `DamageNumbers.cs` gets `DamageNumbersTuning`, in
  `Assets/Heroes/Presentation/Tuning/DamageNumbersTuning.cs`. No two workers share a file this way.
- The class name must equal the file name. Unity finds a ScriptableObject's script by file name, and an asset whose class
  does not match shows "missing script".
- Namespace `Heroes.Presentation`, `public sealed class <Source>Tuning : TuningAsset`.
- Field names are short camelCase words saying what the value is (`bigSize`, `stackGap`), not where it was (`line84`).
- W7 may put HUD and menu fields into `UiTheme` instead.

## Writing the class

- **Copy literals exactly as written.** `0.35f` stays `0.35f`, `870` stays `870`. The default must equal today's value
  or the screenshots change.
- **Keep the type the code uses.** `stack.Count >= 6` compares an int, so the field is `int`. A position built as
  `new Vector2(0, 175)` becomes a `Vector2` field with that initialiser.
- **Initialisers hold only literals and struct constructors** (`new Color(1f, 0.89f, 0.48f)`, `new Vector2(...)`). No
  calls to Unity, `HeroesPalette` or `Data`: field initialisers run while Unity loads the object, where Unity calls are
  not allowed and the palette may not be ready.
- `[Header("...")]` per group of fields, so the Inspector reads in sections.
- `[Tooltip("...")]` in plain words on anything whose meaning is not obvious from the name: what it changes and the unit
  ("Seconds the big number stays", "Canvas pixels above the boss centre").
- `[Range(a, b)]` only when the range is obvious: alphas and dims 0 to 1, a count that must stay positive. Do not guess
  ranges for positions.
- **Nested `[Serializable]` groups for repeated shapes.** When the same handful of values repeats (size, life, rise, pop
  for each kind of number), make one small class and one field per use. Every group field needs an initialiser
  (`= new PopLook()` or with values). A bare `public PopLook big;` is null on the code default, and `TuningTests` fails.
- Arrays and lists get an initialiser too, strings a literal (`""` if empty).
- Tuning is read only while the game runs. In the editor `Tuning<T>.I` can be the asset on disk, and Play mode must never
  change an asset (AGENTS.md).

## Reading a value in the source

Read `Tuning<T>.I` once into a local at the top of a method, then use the local:

```csharp
var k = Tuning<DamageNumbersTuning>.I;
```

Do not call `Tuning<T>.I` once per field. A method that runs every frame (a `Tick`, a boss view update) reads it once
into a local at its top, which is fine even per frame. In a tick lambda, use a local captured outside the lambda instead
of reading `I` inside it. One read per method keeps a method's values consistent.

Never store `I` in a field, a static or a field initialiser. Create tuning assets clears the caches and destroys the
in-memory default, so a stored reference goes stale. `Resources.Load` is also refused from a MonoBehaviour field
initialiser or constructor, so reading `I` there can fail.

Default parameter values (`float life = 0.9f` in `DamageNumbers.Pop`) are compile time constants and cannot read an
asset. Leave the signature as it is and pass tuned values from the call sites. If a default parameter itself is a look
number most callers rely on, write it in your notes instead of changing the signature.

## Commits

One commit per source file, message `Tuning: <file> numbers into <Class>`, staging the source file and its new tuning
class by path. Then run `sh Tools/fxcheck/check.sh`; in a worktree with no `Library`, run
`HEROES_SA=C:/Users/pvpro/Documents/heroes-unity/Library/ScriptAssemblies sh Tools/fxcheck/check.sh`.

## Worked example: `DamageNumbers.BossHit`

Before (`Assets/Heroes/Presentation/DamageNumbers.cs`, the big and stacked branches of `BossHit`):

```csharp
double mul = (fx.G.hex > 0 ? 1.5 : 1) * (fx.G.vuln > 0 ? Heroes.Logic.Data.BrkVuln : 1);
string chip = mul > 1 ? "x" + mul.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : null;
if (big)
{
    if (chip != null) Pop(chip, fx.BossCentre + new Vector2(0, 175), new Color(1f, 0.89f, 0.48f), 56, 1.1f, 150, 1.5f, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
    var it = Pop(s, fx.BossCentre + new Vector2(0, 40), col, 132, 1.1f, 150, 1.8f, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
    return;
}
stack.RemoveAll(x => !x.Alive);
while (stack.Count >= 6) { var old = stack[0]; stack.RemoveAt(0); if (old.Alive) old.age = Mathf.Max(old.age, old.life - 0.15f); }
// push the column up, newest at the bottom
foreach (var x in stack) x.a += new Vector2(0, 64);
var p = new Vector2(870 + Fx.Rand(-20, 20), fx.BossCentre.y - 80);
var n = Pop(s, p, col, 58, 0.9f, 70, 1.5f, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
if (n != null) stack.Add(n);
if (chip != null) Pop(chip, p + new Vector2(-125, 4), new Color(1f, 0.89f, 0.48f), 36, 0.9f, 70, 1.4f, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
```

What stays: `1.5` and `Data.BrkVuln` on the first line are rules numbers (the hex and break multipliers), so they stay.
`FxLayer.Numbers`, the `0` delay and `HeroesPalette.Shadow(c)` are not numbers to tune. The `"0.##"` format stays.

What moves: four pop shapes (position, size, life, rise, pop), the chip colour used twice, the stack limit, its fade, the
column step and the stack anchor.

The new class, `Assets/Heroes/Presentation/Tuning/DamageNumbersTuning.cs` (only the `BossHit` part shown):

```csharp
using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Look numbers of DamageNumbers.cs. Defaults are the values the code used before part 8.</summary>
    public sealed class DamageNumbersTuning : TuningAsset
    {
        /// <summary>One kind of popped number: where it sits, how big, how long, how far it rises, how big it starts.</summary>
        [Serializable]
        public sealed class PopLook
        {
            [Tooltip("Canvas pixels from the anchor (boss centre or stack spot).")] public Vector2 offset;
            [Tooltip("Font size in canvas pixels.")] public float size = 58;
            [Tooltip("Seconds on screen.")] public float life = 0.9f;
            [Tooltip("Canvas pixels it rises while fading out.")] public float rise = 70;
            [Tooltip("Starting scale of the pop (1.5 = 150%).")] public float popFrom = 1.5f;
        }

        [Header("Boss hits, big")]
        public PopLook bigNumber = new PopLook { offset = new Vector2(0, 40), size = 132, life = 1.1f, rise = 150, popFrom = 1.8f };
        public PopLook bigChip = new PopLook { offset = new Vector2(0, 175), size = 56, life = 1.1f, rise = 150, popFrom = 1.5f };

        [Header("Boss hits, small (stacked beside the boss)")]
        public PopLook smallNumber = new PopLook { size = 58, life = 0.9f, rise = 70, popFrom = 1.5f };
        public PopLook smallChip = new PopLook { offset = new Vector2(-125, 4), size = 36, life = 0.9f, rise = 70, popFrom = 1.4f };
        [Tooltip("Most small numbers in the column; the oldest fades out early past this.")] public int stackMax = 6;
        [Tooltip("Seconds left on a number pushed out of the column.")] public float stackFadeOut = 0.15f;
        [Tooltip("Canvas pixels each new number pushes the column up.")] public float stackStep = 64;
        [Tooltip("Canvas x of the column.")] public float stackX = 870;
        [Tooltip("Random spread of the column x, canvas pixels each way.")] public float stackJitter = 20;
        [Tooltip("Canvas pixels the column sits below the boss centre.")] public float stackBelow = 80;

        [Header("Multiplier chip")]
        [Tooltip("Colour of the x1.5 style chip next to a boss hit.")] public Color chipColour = new Color(1f, 0.89f, 0.48f);
    }
}
```

After, in `DamageNumbers.BossHit`:

```csharp
var k = Tuning<DamageNumbersTuning>.I;
double mul = (fx.G.hex > 0 ? 1.5 : 1) * (fx.G.vuln > 0 ? Heroes.Logic.Data.BrkVuln : 1);
string chip = mul > 1 ? "x" + mul.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : null;
if (big)
{
    var bc = k.bigChip; var bn = k.bigNumber;
    if (chip != null) Pop(chip, fx.BossCentre + bc.offset, k.chipColour, bc.size, bc.life, bc.rise, bc.popFrom, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
    var it = Pop(s, fx.BossCentre + bn.offset, col, bn.size, bn.life, bn.rise, bn.popFrom, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
    return;
}
stack.RemoveAll(x => !x.Alive);
while (stack.Count >= k.stackMax) { var old = stack[0]; stack.RemoveAt(0); if (old.Alive) old.age = Mathf.Max(old.age, old.life - k.stackFadeOut); }
// push the column up, newest at the bottom
foreach (var x in stack) x.a += new Vector2(0, k.stackStep);
var p = new Vector2(k.stackX + Fx.Rand(-k.stackJitter, k.stackJitter), fx.BossCentre.y - k.stackBelow);
var sn = k.smallNumber; var sc = k.smallChip;
var n = Pop(s, p + sn.offset, col, sn.size, sn.life, sn.rise, sn.popFrom, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
if (n != null) stack.Add(n);
if (chip != null) Pop(chip, p + sc.offset, k.chipColour, sc.size, sc.life, sc.rise, sc.popFrom, FxLayer.Numbers, 0, HeroesPalette.Shadow(c));
```

Points to notice:
- Every default equals the old literal, so the screenshots stay the same. `smallNumber.offset` defaults to zero because
  the old code put the number exactly at `p`.
- `Fx.Rand(-20, 20)` became `Fx.Rand(-k.stackJitter, k.stackJitter)`. `Fx.Rand` takes floats only, so the random
  sequence is the same. Where a method has both int and float overloads, keep the field the type the old literal picked.
- The chip colour was written twice; one field now serves both, which is the point of the migration.
- `k` is read once at the top. Nothing here runs per frame, but in `Pop`'s tick lambda the same rule would mean reading
  values into locals before the lambda.

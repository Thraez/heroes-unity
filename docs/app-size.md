# The size of the Android app

Measured on 30 December 2026. MB is a million bytes. The APK went from **173.8 MB to 126.1 MB**, 27% less. The goal of under 120 MB
is missed by 6 MB: everything left that would close the gap can be seen, or costs something the owner should decide
(last table).

## Before and after

Sizes inside the APK, packed. The pictures lie together in `data.unity3d`; the table takes them apart again.

| Part | Before | After | What changed |
|---|---|---|---|
| Hero and boss poses (182) | 19.5 | 18.2 | see-through parts emptied |
| Hero art: splash, figure, close-up, backdrop, char, fx (78) | 51.6 | 42.2 | see-through parts and unseen rows emptied |
| Hero portraits (20) | 7.0 | 3.9 | 1024 to 768 px, see-through parts emptied |
| Boss art (28) | 16.4 | 11.2 | the same, backdrops packed harder, portraits 1254 to 512 px |
| Effect sheets, `flip-*` (78) | 17.5 | 15.0 | see-through parts emptied, same packing |
| Effect pictures (76, was 83) | 8.1 | 4.9 | packed harder (5x5), 7 unused ones left out |
| Maps and menu background (4) | 6.8 | 1.8 | packed harder (8x8) |
| UI | 1.1 | 1.1 | |
| Fonts | 1.0 | 1.0 | |
| Film grain of the render pipeline | 1.7 | 0 | left out, nothing uses it |
| Other data: scenes, shaders, sprite outlines, tuning | 4.8 | 3.3 | physics outlines of the sprites left out |
| Our code and the .NET code (`libil2cpp`, metadata) | 23.8 | 11.5 | unused code stripped, shared generic code |
| Unity engine (`libunity`) | 9.4 | 8.9 | stripped with it |
| Java code | 2.4 | 0.4 | shrunk (R8) |
| Rest: engine resources, icons, small files | 2.7 | 2.7 | |

There was only one CPU type in the APK already (64-bit ARM), and the pictures had no mipmaps.

## What was done

- **See-through parts are emptied.** The import paints colour into the see-through area so that edges blend well. Nobody sees
  most of it, but it does not pack at all. On Android a block now goes black when it and all blocks around it are fully
  see-through (`ArtPostprocessor.EmptyUnseen`). The edge of a figure keeps its colour.
- **Close-ups keep the rows that show.** The band of a cutscene shows about half the height of a `-cutin` picture. The rows
  above and below go black on Android, with 3% to spare. `AppSizeTests.ACloseUpKeepsEveryRowItsBandShows` holds that
  against the tuning, and `MovedEyesRaiseTheImportVersion` against the eye places in `CutinBeat`. If you make a band taller
  or move an eye, one of them fails and says what to do (`KeptRows`, `GetVersion`).
- **Packing by kind** (ASTC; a bigger block is smaller and coarser): 6x6 for paintings, 8x8 for boss backdrops, maps and the
  menu background, 5x5 for effect pictures, 4x4 for UI. The effect sheets keep what `FxArt.PhoneBlock` says.
  The rules are in `ArtPostprocessor.Android`. After changing one, run Heroes > Art > Repack art for Android.
- **Sizes by use.** A hero portrait is at most 517 px wide on a phone 1440 wide, a boss portrait 176.
- **Left out:** seven effect pictures no code draws, moved to `Assets/Heroes/Art/Unused/` (`dusk-knot-large`, `fx-star`,
  `prop-can`, `prop-lantern`, `prop-mirror`, `prop-reed`, `veil-glare`). To use one again, move it and its .meta back to `Resources/VFX/`.
  The film grain pictures too: `Heroes_PostProcess.asset` is the pipeline's own list without them.
- **Code.** Managed stripping High, IL2CPP code generation "smaller builds", R8 for the Java code. The game finds abilities,
  bosses and tuning by looking through its own classes, which stripping can't see, so `Assets/Heroes/link.xml` keeps all of our code.
  R8 can't see what C# calls by name either: `consumer-rules.pro` in `HeroesShare.androidlib` keeps the one method
  "Share play logs" needs. **A new Java call from C# to anything outside Android itself needs a line there.**

The PC game keeps its pictures. It only loses the film grain, the physics outlines and the seven unused pictures.

## How it was checked

- Side by sides from the textures of the two real APKs, at phone size and at 2x. Undone because it showed at 2x: 8x8 on splash
  pictures, figures, close-ups and hero backdrops.
- An Intel build with the same code settings ran on an Android 11 emulator: first fight, chapter page, heroes, practice, Lab, all
  cutscene previews, the megas of all four bosses and "Share play logs". The close-ups of all 20 heroes and four bosses fill their
  band to the edge. No errors in the log. That run found the R8 trap above.
- **Not checked on a real phone.** The ARM build does not start on the emulator here, and neither did the old one.
  "Smaller builds" can make generic code a little slower, so look at the frame rate once on a phone.

## What could still go, and what it costs

| Step | Saves about | Price |
|---|---|---|
| Close-ups at 8x8 | 4.2 MB | fine speckle on bright hair in a still; they show for 0.2 s |
| Hero backdrops at 8x8 | 1.7 MB | Wren's threads and the starry sky break up at 2x |
| Splash pictures at 8x8 | 7 MB | dotted hair edges on the hero page, where players look longest |
| Figures and fx plates at 8x8 | 7 MB | jagged hair and cut edges |
| Poses at 8x8 | 8 MB | the same, in every fight |
| Full-rect sprite meshes | up to 1.4 MB | code reads the trimmed edges to place figures; each place must be checked |
| `flip-orb`, `flip-water-wave` | 0.4 MB | only film clips and tests use them |
| Unused engine modules in `Packages/manifest.json` | not measured | a change to the packages |
| Splash pictures loaded after install | 17 MB | a download, and a server or Play Asset Delivery |

The first two together land at about 120 MB.

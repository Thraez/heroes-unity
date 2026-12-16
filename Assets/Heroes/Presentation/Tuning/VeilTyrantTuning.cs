using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Look numbers of Boss/VeilTyrant.cs. The first groups are the painted path (figure, landmarks, parts, backdrop,
    /// cut-in band); the rest are the attacks (thrown gold chain, padlock seal, drain siphon, Void Verdict plate), which
    /// part 9 split into four readable steps (wind-up, travel, impact, aftermath). Positions and sizes are canvas or body
    /// pixels, times are seconds. Hit times and beat lengths are not here: the rules and BossStage own them. The
    /// code-drawn fallback body keeps its numbers in code.
    /// </summary>
    public sealed class VeilTyrantTuning : TuningAsset
    {
        [Header("Painted figure")]
        [Tooltip("Body pixels the painted figure and break pose are drawn at (width).")] public float artW = 440;
        [Tooltip("Body pixels the painted figure and break pose are drawn at (height).")] public float artH = 660;
        [Tooltip("Body pixels the whole painted figure is moved by, on top of the feet-on-floor placement.")] public Vector2 figureOffset = new Vector2(0, 0);

        [Header("Standing figure landmarks (source image pixels from the top left)")]
        [Tooltip("Width and height of the standing figure PNG.")] public Vector2 figImage = new Vector2(1168, 1752);
        [Tooltip("Pixel row of the lowest solid row, where the feet stand.")] public float figFeetRow = 1613;
        [Tooltip("Between the mask's eye slits.")] public Vector2 figEye = new Vector2(577, 385);
        [Tooltip("Centre of the bitten halo.")] public Vector2 figHalo = new Vector2(582, 348);
        [Tooltip("Tip of the tall crown spike.")] public Vector2 figCrown = new Vector2(585, 144);
        [Tooltip("The chain bar and big padlock.")] public Vector2 figHands = new Vector2(585, 640);

        [Header("Break pose landmarks (source image pixels from the top left)")]
        [Tooltip("Width and height of the kneeling break PNG.")] public Vector2 brkImage = new Vector2(1210, 1815);
        [Tooltip("Pixel row of the lowest solid row, where the knees rest.")] public float brkFeetRow = 1606;
        [Tooltip("The one lit eye in the cracked mask.")] public Vector2 brkEye = new Vector2(664, 686);
        public Vector2 brkHalo = new Vector2(620, 460);
        public Vector2 brkCrown = new Vector2(708, 240);
        public Vector2 brkHands = new Vector2(590, 1000);
        [Tooltip("Seconds the break pose stays after a mega break.")] public float breakHold = 1.6f;

        [Header("Painted parts")]
        [Tooltip("Half distance between the glowing eyes, body pixels.")] public float eyeDx = 10;
        [Tooltip("Size of each glowing eye, body pixels.")] public Vector2 eyeSize = new Vector2(30, 14);
        [Tooltip("Brow eye offset from the mask centre, body pixels.")] public Vector2 thirdEyeAt = new Vector2(0, 15);
        [Tooltip("Brow eye size, body pixels.")] public Vector2 thirdEyeSize = new Vector2(30, 20);
        [Tooltip("Corona glow size, body pixels.")] public float coronaSize = 520;
        [Tooltip("Halo sprite size (hidden) in body pixels.")] public float haloSize = 150;
        [Tooltip("Spinning halo rim size, body pixels.")] public float haloRimSize = 146;
        [Tooltip("Halo rim brightness when calm.")] public float haloRimCalm = 0.35f;
        [Tooltip("Halo rim brightness in the idle loop, before the mega glow adds to it.")] public float haloRimIdle = 0.12f;
        [Tooltip("Aura brightness behind the figure.")] public float auraAlpha = 0.45f;
        [Tooltip("Diameter of the black-gold void over the face, body pixels.")] public float voidSize = 190;
        [Tooltip("Most opaque the void gets over the painted face.")] [Range(0, 1)] public float voidAlpha = 0.6f;
        [Tooltip("Radius the gold dust drifts from, body pixels.")] public float dustRadius = 110;
        [Tooltip("How much of the glance moves the painted eyes (1 = the full glance).")] public float lookScale = 0.25f;
        [Tooltip("Body pixels above the crown landmark where the orb (judgment ray start) sits.")] public float orbRise = 8;

        [Header("Backdrop (-bg)")]
        [Tooltip("Multiply tint of the hall behind the boss: the dim level.")] public Color bgTint = new Color(0.5f, 0.42f, 0.5f, 1f);
        [Tooltip("Play pixels the backdrop is cropped to (width, height). 1140 tall and 103 down (was 1000 and 33): the backdrop reaches the ledge top at 1262 now that the hero row sits 140 px lower; the crop row moved 133 rows down with it, so the painting keeps its place behind the boss.")] public Vector2 bgSize = new Vector2(1080, 1140);
        [Tooltip("Play pixels from the boss centre.")] public Vector2 bgOffset = new Vector2(0, -103);
        [Tooltip("Source image row (from the top) of the bottom of the crop.")] public float bgBottomRow = 1468;
        [Tooltip("Rows in the source image.")] public float bgImageRows = 1536;

        [Header("Cut-in band (-cutin)")]
        [Tooltip("Seconds the band lasts.")] public float cutinLife = 0.6f;
        [Tooltip("Tallest the band opens, canvas pixels.")] public float cutinHeight = 300;
        [Tooltip("Width of the band, canvas pixels.")] public float cutinWidth = 1080;
        [Tooltip("Canvas pixels above the boss centre.")] public float cutinRise = 20;
        [Tooltip("Pixel row (from the top) of the bright eye in the cut-in image.")] public float cutinEyeRow = 271;
        [Tooltip("Rows in the cut-in image.")] public float cutinImageRows = 1024;
        [Tooltip("Seconds the band takes to snap open.")] public float cutinOpen = 0.08f;
        [Tooltip("Seconds the band takes to close.")] public float cutinClose = 0.12f;
        [Tooltip("Share of the image width shown.")] public float cutinCropW = 0.92f;
        [Tooltip("Start of the pan, as a share of the image width.")] public float cutinPanFrom = 0.08f;
        [Tooltip("How far the pan moves to the left over the band, as a share of the image width.")] public float cutinPanBy = 0.06f;
        [Tooltip("Thickness of the glowing edge lines, canvas pixels.")] public float cutinEdge = 6;
        [Tooltip("Brightness of the edge lines.")] public float cutinEdgeAlpha = 0.9f;
        [Tooltip("How far the edge colour leans from rose to white.")] public float cutinEdgeWhite = 0.3f;
        [Tooltip("Colour of the opening flash.")] public Color cutinFlash = new Color(1f, 0.9f, 1f);
        [Tooltip("Brightness of the opening flash.")] public float cutinFlashAlpha = 0.7f;
        [Tooltip("Seconds the opening flash fades over.")] public float cutinFlashFade = 0.12f;

        [Header("Chain body (strike, silence, code mega)")]
        [Tooltip("Size of one face-on chain link at chain scale 1 (x across the chain, y along it). Edge-on links are narrower.")]
        public Vector2 linkSize = new Vector2(46, 62);
        [Tooltip("Width of an edge-on link as a share of the face-on width.")]
        [Range(0.2f, 1f)] public float linkEdgeWidth = 0.42f;
        [Tooltip("Canvas pixels between links along the chain at scale 1.")]
        public float linkStep = 40;
        [Tooltip("A rose glow sits under every this many links, so the chain reads on the dark board.")]
        public int glowEvery = 2;
        [Tooltip("Size of the rose glow under the chain at scale 1.")]
        public float glowSize = 120;
        [Tooltip("Brightness of the rose glow under the chain (0 to 1).")]
        [Range(0, 1)] public float glowAlpha = 0.55f;
        [Tooltip("Size the hook sprite is drawn at, at chain scale 1. The painted J hook fills about 80% of it across and 93% of it down, so 176 x 220 shows a hook about 150 x 200.")]
        public Vector2 hookSize = new Vector2(176, 220);
        [Tooltip("Colour of the painted hook (painted once per run, so a change shows on the next run).")]
        public Color hookColour = new Color(0.910f, 0.690f, 0.251f, 1f);
        [Tooltip("Colour of the edge line around the painted hook.")]
        public Color hookEdge = new Color(0.816f, 0.341f, 0.498f, 1f);
        [Tooltip("Size of the bright flare on the hook while the chain flies.")]
        public float hookFlare = 160;
        [Tooltip("Canvas pixels the chain bends sideways on its way to the card.")]
        public float bend = 170;
        [Tooltip("Canvas pixels the chain sags as it goes slack and is pulled back.")]
        public float slack = 220;
        [Tooltip("Canvas pixels the chain whips sideways while it flies; it settles as it lands.")]
        public float whip = 26;
        [Tooltip("Half width of the boss warning label box (\"Strike on Mira!\"), canvas pixels from the screen centre. The label's height comes from the HUD tuning. Chain links inside it fade so the text stays readable.")]
        public float labelHalfWidth = 260;
        [Tooltip("Opacity a chain link keeps inside the warning label box (0 to 1).")]
        [Range(0, 1)] public float labelFade = 0.4f;
        [Tooltip("Canvas pixels outside the label box where the fade starts, and how many pixels it takes to reach full fade.")]
        public Vector2 labelFeather = new Vector2(20, 24);

        [Header("Strike (judgment chain)")]
        [Tooltip("Chain scale for a plain strike.")]
        public float strikeScale = 1f;
        [Tooltip("Size of the rose glow that gathers at the hands during the wind-up.")]
        public float gatherGlow = 260;
        [Tooltip("Seconds the hook stays bitten into the card before the chain is pulled back.")]
        public float strikeBite = 0.06f;
        [Tooltip("Seconds the chain takes to be pulled back to the boss.")]
        public float strikeRetract = 0.3f;
        [Tooltip("Number of broken gold links that fall off the card at the hit.")]
        public int strikeDebris = 10;
        [Tooltip("Size of the hero's gem the hook tears off (a strike drains part of the bar).")]
        public float strikeToken = 58;

        [Header("Silence (chain wrap and padlock)")]
        [Tooltip("Chain scale for silence.")]
        public float silenceScale = 0.85f;
        [Tooltip("Darkness of the plum band that trails under the silence chain (0 to 1).")]
        [Range(0, 1)] public float shroudAlpha = 0.8f;
        [Tooltip("Colour of the plum band under the silence chain. It must be lighter than the dark board or it does not show.")]
        public Color shroudColour = new Color(0.416f, 0.165f, 0.369f, 1f);
        [Tooltip("Plum laid over every silence link, so the silence chain reads plum and not like the gold strike chain. Alpha is the strength.")]
        public Color silenceLinkTint = new Color(0.690f, 0.353f, 0.604f, 0.55f);
        [Tooltip("Width of the plum band under the silence chain, canvas pixels.")]
        public float shroudWidth = 160;
        [Tooltip("Colour of the glow under the silence chain (strike uses rose), so silence reads plum.")]
        public Color silenceGlow = new Color(0.541f, 0.227f, 0.478f, 1f);
        [Tooltip("Links in each loop of chain that wraps the silenced card.")]
        public int wrapLinks = 14;
        [Tooltip("Half width and half height of the wrapping loop when it first closes.")]
        public Vector2 wrapFrom = new Vector2(165, 70);
        [Tooltip("Half width and half height of the wrapping loop once it has pulled tight.")]
        public Vector2 wrapTo = new Vector2(118, 46);
        [Tooltip("Opacity of the wrapping loops (0 to 1), kept below 1 so the padlock and the card read through them.")]
        [Range(0, 1)] public float wrapAlpha = 0.6f;
        [Tooltip("Seconds the wrapping loops stay around the card.")]
        public float wrapLife = 0.75f;
        [Tooltip("Size of the padlock body that seals the card.")]
        public Vector2 padlockSize = new Vector2(150, 132);
        [Tooltip("Canvas pixels from the card centre to the padlock.")]
        public Vector2 padlockOffset = new Vector2(0, -30);
        [Tooltip("Scale the padlock slams in from.")]
        public float padlockPop = 1.9f;
        [Tooltip("Size of the painted padlock (veil-lock, one piece), canvas px, and the scale punch it lands with.")] public Vector2 paintedLock = new Vector2(150, 1.2f);
        [Tooltip("Seconds after the hit when the shackle snaps shut.")]
        public float padlockClick = 0.12f;
        [Tooltip("Seconds after the hit when the padlock starts to fade (the HUD lock takes over).")]
        public float padlockHold = 0.6f;
        [Tooltip("Seconds the padlock takes to fade.")]
        public float padlockFade = 0.2f;
        [Tooltip("Seconds the chain stays on the card before it is pulled back carrying the hero's gem.")]
        public float silenceHold = 0.55f;
        [Tooltip("Seconds the silence chain takes to be pulled back.")]
        public float silenceRetract = 0.3f;
        [Tooltip("Unused since polish round 5: the word is the stage's SILENCED plate on the name strip (HeroesFx.StatusPlate).")]
        public Vector2 silencedAt = new Vector2(0, -150);
        [Tooltip("Unused since polish round 5 (the plate's font is HeroesFxTuning.statusPlateFont).")]
        public float silencedSize = 34;
        [Tooltip("Seconds the SILENCED plate lasts on the Veil's silence.")]
        public float silencedLife = 1.1f;
        [Tooltip("Colour of the SILENCED word and the plate's edge on the Veil's silence.")]
        public Color silencedColour = new Color(1f, 1f, 1f, 1f);
        [Tooltip("Unused since polish round 5 (HeroesFxTuning.statusPlateOutline).")]
        public Color silencedOutline = new Color(0.06f, 0.03f, 0.06f, 1f);
        [Tooltip("Unused since polish round 5.")]
        public float silencedOutlineWidth = 0.3f;
        [Tooltip("Seconds after the padlock has faded before the card's 'bar -N' line shows, so the card does not stack every label at once.")]
        public float barLostWait = 0.3f;
        [Tooltip("Size of the hero's gem torn out of the silenced card.")]
        public float silenceToken = 92;

        [Header("Stolen gem (silence, drain, strike, mega)")]
        [Tooltip("Canvas pixels from the hero's chest (FightLayout.Body, canvas 1562) to its charge segment row (canvas 1288), where the stolen gem comes from and the drain flash lands.")]
        public Vector2 barOffset = new Vector2(0, -274);
        [Tooltip("Canvas pixels from the hero's chest (HeroesFx.Card) to where the hook bites and the torn gem, the beads and the threads start: on the body, above the name strip, so nothing lies over a health number.")]
        public Vector2 grabOffset = new Vector2(0, -40);
        [Tooltip("Canvas pixels the gem torn out by silence and the mega rises above the bar, clear of the padlock, the SILENCED word and the damage number, before it is carried off.")]
        public float tokenLift = 330;
        [Tooltip("Canvas pixels the lifted gem moves sideways (negative is left), away from the damage number, which sits right of the card centre.")]
        public float tokenSide = -60;
        [Tooltip("Seconds the stolen gem takes to pop out of the bar.")]
        public float tokenPop = 0.08f;
        [Tooltip("Seconds the gem takes to sink into the boss after it arrives.")]
        public float tokenSink = 0.18f;
        [Tooltip("Size of the hero-coloured glow around a stolen gem, as a share of the gem size.")]
        public float tokenGlow = 2.2f;

        [Header("Drain (siphon)")]
        [Tooltip("Beads of the hero's colour that flow up each thread, fewest (empty bar) and most (full bar).")]
        public Vector2Int beads = new Vector2Int(3, 6);
        [Tooltip("Size of one small gem that flows up a ribbon, canvas px (the big one that follows is drainToken).")]
        public float beadSize = 46;
        [Tooltip("Share a bead shrinks by on its way up (0 keeps its size).")]
        [Range(0, 1)] public float beadShrink = 0.1f;
        [Tooltip("Size of the hero-coloured glow around each bead.")]
        public float beadGlow = 80;
        [Tooltip("Opacity of the glow around each bead (0 to 1).")]
        [Range(0, 1)] public float beadGlowAlpha = 0.3f;
        [Tooltip("Opacity of each siphon thread, drawn in its hero's colour (0 to 1).")]
        [Range(0, 1)] public float threadAlpha = 0.75f;
        [Tooltip("Width of the solid siphon thread in the hero's colour, canvas pixels.")]
        public float threadWidth = 10;
        [Tooltip("Width of the soft glow around each siphon thread, canvas pixels.")]
        public float threadGlowWidth = 40;
        [Tooltip("Opacity of the soft glow around each siphon thread (0 to 1).")]
        [Range(0, 1)] public float threadGlowAlpha = 0.35f;
        [Tooltip("Opacity the stage's shared pale gold drain bolts keep under the Veil's own siphon (0 to 1).")]
        [Range(0, 1)] public float drainBoltAlpha = 0f;
        [Tooltip("Size of the fill flash inside each drained ability bar (width, height).")]
        public Vector2 barFlashSize = new Vector2(180, 18);
        [Tooltip("Seconds the fill flash in the drained bar lasts.")]
        public float barFlashLife = 0.25f;
        [Tooltip("Strongest opacity of the fill flash (0 to 1).")]
        [Range(0, 1)] public float barFlashAlpha = 0.9f;
        [Tooltip("Seconds between beads on one thread.")]
        public float beadGap = 0.05f;
        [Tooltip("Seconds a bead takes from the bar to the corona.")]
        public float beadTravel = 0.3f;
        [Tooltip("Size of the hero's gem that leads each siphon.")]
        public float drainToken = 64;
        [Tooltip("Font size of the share taken, shown on each drained ability bar (-40%).")]
        public float drainLabel = 40;
        [Tooltip("Canvas pixels above the charge row where the share taken pops (130 is just above the ledge, clear of the hp numbers).")]
        public float drainLabelUp = 130;
        [Tooltip("Canvas pixels the share label rises over its life.")]
        public float drainLabelRise = 10;
        [Tooltip("Colour of the share label.")]
        public Color drainLabelColour = new Color(1f, 1f, 1f, 1f);
        [Tooltip("Outline colour of the share label.")]
        public Color drainLabelOutline = new Color(0.06f, 0.03f, 0.06f, 1f);
        [Tooltip("Size of the coloured flare at the corona as each hero's share arrives.")]
        public float coronaSip = 260;

        [Header("Void Verdict (mega)")]
        [Tooltip("Gold links that circle the corona and are swallowed by the void during the wind-up.")]
        public int orbitLinks = 12;
        [Tooltip("Radius the orbiting links start at.")]
        public float orbitFrom = 330;
        [Tooltip("Painted -fx plate: the hook tip, as a point of the image (u from the left, v from the bottom).")]
        public Vector2 plateTipUV = new Vector2(0.29f, 0.04f);
        [Tooltip("Painted -fx plate: where the chain leaves the top of the image (u, v).")]
        public Vector2 plateTopUV = new Vector2(0.98f, 1f);
        [Tooltip("Shortest and tallest the plate is drawn; it is sized so its chain reaches from the card back to the boss.")]
        public Vector2 plateHeight = new Vector2(1050, 1450);
        [Tooltip("Canvas pixels the plate slides along its chain while it is thrown.")]
        public float plateSlide = 760;
        [Tooltip("Strongest opacity of the plate (0 to 1).")]
        [Range(0, 1)] public float plateAlpha = 0.95f;
        [Tooltip("Seconds the plate stays at full strength after the hit.")]
        public float plateHold = 0.12f;
        [Tooltip("Seconds the plate takes to fade after the hold.")]
        public float plateFade = 0.3f;
        [Tooltip("Width of the thin core line of the verdict beam, canvas pixels.")]
        public float beamCoreWidth = 14;
        [Tooltip("Colour of the thin core line of the verdict beam.")]
        public Color beamCoreColour = new Color(1f, 0.478f, 0.690f, 1f);
        [Tooltip("Opacity of the thin core line of the verdict beam (0 to 1).")]
        [Range(0, 1)] public float beamCoreAlpha = 0.5f;
        [Tooltip("Glow strength of the core line (1 is plain, higher blooms toward white).")]
        public float beamCoreBright = 1.5f;
        [Tooltip("Chain scale for the code-drawn mega (no painted plate).")]
        public float megaScale = 1.6f;
        [Tooltip("Padlock scale for the mega seal.")]
        public float megaPadlock = 0.9f;
        [Tooltip("Gold coins that burst off the card at the mega hit.")]
        public int megaCoins = 18;
        [Tooltip("Half width the flat rose shockwave reaches across the card row.")]
        public float rowWave = 620;

        [Header("Painted beam, seal and ribbon (15 Dec art)")]
        [Tooltip("Height of the painted veil-beam in Void Verdict, canvas pixels. The bright band is a little under half of it.")] public float paintedBeamWidth = 300;
        [Tooltip("Light of the painted beam, and strip widths its light runs per second.")] public float paintedBeamBright = 1.3f, paintedBeamScroll = 1.8f;
        [Tooltip("Size of the closed chain ring (veil-seal) round a silenced hero, canvas pixels. Its open middle is about two thirds of it. The heroes stand about 210 apart, so a much larger ring lies on the neighbours.")] public float sealSize = 270;
        [Tooltip("The ring comes in at this many times its size and takes this many seconds to close.")] public float sealFrom = 1.9f, sealClose = 0.14f;
        [Tooltip("Canvas pixels from the middle of the hero's body to the middle of the ring.")] public Vector2 sealAt = new Vector2(0, 20);
        [Tooltip("Width of the drain ribbons, how far their ends hang from the top of the body, and the seconds they stay down.")] public float ribbonWidth = 62, ribbonDip = -40, ribbonHold = 0.5f;
        [Tooltip("Tint of the drain ribbons over their painted rose and gold, and their strength: dark silk, so the boss and the heroes' colours lead.")] public Color ribbonTint = new Color(0.62f, 0.38f, 0.48f, 0.9f);
        [Tooltip("Share of the painting's length spread down a ribbon (fewer folds), its width at the corona as a share of the full width, and how far it bows sideways, canvas px.")] public float ribbonShare = 0.4f, ribbonTop = 0.25f, ribbonBow = 60;
        [Tooltip("Height of the ripple that runs along a ribbon as it comes down, canvas px. It dies to a hum once the ribbon pulls taut. Off under Reduced motion.")] public float ribbonWave = 20;

        [Header("The veil: the silk that comes down over a hero")]
        [Tooltip("Width and height of the cloth on the hero, canvas px (the heroes stand about 210 apart), and how far over the middle of the head its top lies.")] public Vector2 shroudSize = new Vector2(270, 330);
        public float shroudTop = 100;
        [Tooltip("Tint of the silk over its painted rose and gold: dark plum, with its strength while it falls.")] public Color shroudTint = new Color(0.5f, 0.24f, 0.36f, 0.95f);
        [Tooltip("Share of that strength once it hangs, so the face shows through.")] [Range(0, 1)] public float shroudSheer = 0.6f;
        [Tooltip("Seconds it hangs, and seconds it takes to melt away.")] public float shroudHold = 0.7f, shroudMelt = 0.35f;
        [Tooltip("Share of the painting's length on the cloth.")] public float shroudShare = 0.28f;
        [Tooltip("Dusk the hero keeps under and after the cloth (held to HeroesFx.FigureCoverMax), and the seconds it stays after the cloth has gone.")] public Color shroudDusk = new Color(0.2f, 0.08f, 0.24f, 1f);
        public float shroudWear = 0.6f;

        [Header("Sweep (Lab only today): a blade of light with torn silk behind it")]
        [Tooltip("The blade (veil-beam stood on end): height on screen and depth, canvas px, and its strength over the figures.")] public Vector2 sweepBeam = new Vector2(540, 220);
        [Range(0, 1)] public float sweepBeamAlpha = 0.7f;
        [Tooltip("Silk ribbons behind the blade: how many, width and height of the first, and canvas px between them.")] public int sweepRibbons = 3;
        public Vector2 sweepRibbon = new Vector2(110, 500);
        public float sweepRibbonGap = 80;

        [Header("Moving sheets (flip-shadow-wisp, flip-light-flash)")]
        [Tooltip("Wisps of shadow round the void while the mega opens it. 0 turns them off.")] public int voidWisps = 7;
        [Tooltip("Size of one against the void, how far from its middle the foot stands against the void, brightness.")] public Vector3 voidWisp = new Vector3(1.25f, 0.36f, 1.1f);
        [Tooltip("The sheet is violet; this turns it toward his rose.")] public Color voidWispTint = new Color(1f, 0.62f, 0.72f, 0.8f);
        [Tooltip("Width of the flash behind the hero where the hook bites: the strike, the mega.")] public Vector2 biteFlash = new Vector2(400, 440);
        public Color biteTint = new Color(1f, 0.86f, 0.6f, 1f);
    }
}

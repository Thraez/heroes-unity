using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Tamsin's piece (Short Fuse): a ring of cord lies round the space she left (flip-bomb, the coil cells), lit at one end. It stays on the
    /// board space while the gems fall through it, so the gem inside keeps its colour. A thin line of light lies along its
    /// row and column, and at its upper left hangs a small iron dial, the same as on her big bomb, that says 1: one move left, the next swap sets it off. Every second a spark runs out along both, over the gems it will take. With the next swap the ring burns up in a blink and
    /// the rules' blast goes off there (blast, kind 1, at that space), with a puff of powder. Whether it still burns is read
    /// from the rules (<c>g.fuses</c>). Fast effects: it burns up faster. Reduced motion: no running sparks, the spark
    /// and the line stand still.
    /// </summary>
    public sealed class ShortFuse : MonoBehaviour
    {
        const string Sheet = "flip-bomb";
        /// <summary>Width of the cell (160 x 192) on the canvas: the ring in it then runs just outside a gem.</summary>
        const float Wide = 224;
        /// <summary>Lit end of the four coils in degrees, and the ring's radius as a share of the width (bomb.py prints them).</summary>
        static readonly float[] Ends = { 422, 340, 260, 180 }; const float Anchor = 100, Radius = 0.409f;
        const float Every = 1.35f, Run = 0.5f;   // seconds between two sparks along the lines, and how long one takes

        static readonly List<ShortFuse> live = new List<ShortFuse>();
        HeroesFx fx; int cell; RectTransform rt, spark; SheetCells coil, star, iron, heat; RectTransform dial; TextMeshProUGUI digit; bool lined; Image light, across, down; readonly Image[] runners = new Image[4]; readonly float[] reach = new float[4];
        float age, goAge = -1, goneAge = -1; static bool Calm => ElementFx.Calm;

        /// <summary>Lays the fuse on a space. False without the sheet, so the caller keeps its mark.</summary>
        public static bool Lay(HeroesFx fx, int j)
        {
            var S = FxStage.I; if (S == null || fx == null || fx.game == null || j < 0 || j >= FightLayout.Cells || !FxArt.Usable(Sheet)) return false;
            foreach (var x in live) if (x != null && x.cell == j && x.goAge < 0 && x.goneAge < 0) return true;
            var go = new GameObject("Short fuse", typeof(RectTransform)); var k = go.AddComponent<ShortFuse>(); k.fx = fx; k.cell = j; k.Build(S); live.Add(k); fx.game.Seen += k.Saw;
            if (!Calm)
            {
                var b = Fx.Sparks(Color.white, BombProp.Hot); b.count = ElementFx.Bits(18); b.angle = 90; b.arc = 360; b.speedMin = 140; b.speedMax = 520; b.gravity = 900; b.sizeMin = 9; b.sizeMax = 18; b.lifeMin = 0.25f; b.lifeMax = 0.5f; b.real = true; b.Settle(3); Fx.Emit(FxLayer.BoardFx, HeroesFx.Cell(j), b);
            }
            return true;
        }

        /// <summary>A fuse burns on this space now.</summary>
        public static bool On(int j) { foreach (var x in live) if (x != null && x.cell == j && x.goneAge < 0) return true; return false; }

        /// <summary>A new fight: the fuses of the old one are gone at once, without a burn.</summary>
        public static void Clear() { foreach (var x in live) if (x != null) { x.gameObject.SetActive(false); Destroy(x.gameObject); } live.Clear(); }

        void Build(FxStage S)
        {
            rt = (RectTransform)transform; rt.SetParent(S.Layer(FxLayer.BoardFx), false); rt.SetAsFirstSibling(); rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.one * 0.5f;
            var at = HeroesFx.Cell(cell); rt.anchoredPosition = at; rt.sizeDelta = new Vector2(Wide, Wide * 1.2f);
            int col = cell % 5, row = cell / 5; float l = HeroesFx.Cell(row * 5).x - 100, r = HeroesFx.Cell(row * 5 + 4).x + 100, t = HeroesFx.Cell(col).y + 100, b = HeroesFx.Cell(FightLayout.LowRow + col).y - 100;
            across = Pic(rt, FxShape.Streak, new Vector2((l + r) / 2 - at.x, 0), new Vector2((r - l) * 1.15f, 34), 0); down = Pic(rt, FxShape.Streak, new Vector2(0, (t + b) / 2 - at.y), new Vector2((t - b) * 1.15f, 34), 90);
            reach[0] = r - at.x; reach[1] = t - at.y; reach[2] = at.x - l; reach[3] = at.y - b;
            for (int i = 0; i < 4; i++) { runners[i] = Pic(rt, FxShape.Glow, Vector2.zero, new Vector2(150, 56), 90 * i); }
            coil = SheetCells.Make(rt, Sheet, false);
            var s = new GameObject("Spark", typeof(RectTransform)); spark = (RectTransform)s.transform; spark.SetParent(rt, false); spark.sizeDelta = new Vector2(104, 125);
            light = Pic(spark, FxShape.Glow, Vector2.zero, Vector2.one * 170, 0); star = SheetCells.Make(spark, Sheet, true);
            // the ball and its dial from the big bomb, no fuse on it: the ring is its fuse
            var d = new GameObject("Dial", typeof(RectTransform)); dial = (RectTransform)d.transform; dial.SetParent(rt, false); dial.pivot = new Vector2(0.5f, 0.318f); dial.sizeDelta = new Vector2(138, 165.6f); dial.anchoredPosition = new Vector2(-70, 64);
            iron = SheetCells.Make(dial, Sheet, false); heat = SheetCells.Make(dial, Sheet, true);
            var c = new GameObject("Count", typeof(RectTransform)); var cr = (RectTransform)c.transform; cr.SetParent(dial, false); cr.anchorMin = cr.anchorMax = dial.pivot; cr.sizeDelta = new Vector2(70, 60);
            digit = c.AddComponent<TextMeshProUGUI>(); digit.fontSize = 58; digit.fontStyle = FontStyles.Bold; digit.alignment = TextAlignmentOptions.Center; digit.raycastTarget = false; digit.textWrappingMode = TextWrappingModes.NoWrap; digit.overflowMode = TextOverflowModes.Overflow; digit.text = "1"; Draw();
        }

        static Image Pic(RectTransform parent, FxShape shape, Vector2 at, Vector2 size, float turn)
        {
            var go = new GameObject(shape.ToString(), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(parent, false);
            r.anchoredPosition = at; r.sizeDelta = size; r.localRotation = Quaternion.Euler(0, 0, turn); var i = go.GetComponent<Image>(); i.sprite = FxTex.Get(shape); i.material = FxMat.Add(1.1f); i.raycastTarget = false; i.color = Color.clear;
            return i;
        }

        void OnDestroy() { live.Remove(this); if (fx != null && fx.game != null) fx.game.Seen -= Saw; }

        void Saw(GameEvent e)
        {
            if (goneAge >= 0 || e.T != "blast" || e.Int("kind") != 1 || e.Int("at") != cell || (goAge < 0 && Burns)) return;
            goneAge = 0; float f = CutsceneDirector.FastMode ? 0.7f : 1; var at = HeroesFx.Cell(cell);
            // small and quick: the gems it takes must stay readable, so the powder stays on its own space
            Fx.Flip(FxLayer.BoardFx, "flip-powder", at, 320, 0.4f * f, null, 0, 1f, 0, true);
            if (Calm) return;
            var c = new FxBurst { count = ElementFx.Bits(10), lifeMin = 0.35f, lifeMax = 0.65f, speedMin = 240, speedMax = 760, sizeMin = 16, sizeMax = 32, angle = 90, arc = 260, gravity = 1500, real = true }.Cols(Color.white, BombProp.Hot).Art("ember-coal", 1.2f);
            Fx.Emit(FxLayer.BoardFx, at, c);
        }

        bool Burns => fx != null && fx.G != null && fx.G.fuses != null && fx.G.fuses.Contains(cell);

        void Update()
        {
            float dt = FxClock.RealDt; if (rt == null || FxStage.I == null) return; age += dt;
            if (goneAge >= 0) { goneAge += dt; if (goneAge > 0.1f) { Destroy(gameObject); return; } }
            else if (goAge >= 0) { goAge += dt; if (goAge > 1.5f) goneAge = 0; }   // the swap was taken back or the fight is over
            else if (fx != null && fx.G != null && fx.G.over && Burns) goneAge = 0;   // the fight ended before the next swap: it goes out unlit
            else if (!Burns) { if (fx == null || fx.G == null || fx.G.over) goneAge = 0; else { goAge = 0; digit.text = "0"; lined = false; HeroesAudio.Play(SoundId.FuseBurn, 1, 1, HeroesAudio.PanFor(cell % 5 / 4f)); } }
            Draw();
        }

        void Draw()
        {
            bool calm = Calm; float f = CutsceneDirector.FastMode ? 0.7f : 1, up = Mathf.Clamp01(age / 0.14f), off = goneAge < 0 ? 1 : 1 - Mathf.Clamp01(goneAge / 0.1f), q = goAge < 0 ? 0 : Mathf.Clamp01(goAge / (0.2f * f));
            int k = Mathf.Min(3, Mathf.FloorToInt(q * 4)); float end = Mathf.Lerp(Ends[0], Ends[3] - 30, q) * Mathf.Deg2Rad; var white = new Color(1, 1, 1, up * off);
            coil.Clear(); if (q < 1) coil.Add(12 + k, 1); coil.color = white; coil.Done(); coil.rectTransform.localScale = Vector3.one * (calm ? 1 : 1 + 0.35f * (1 - Ease.OutBack(up)));
            spark.anchoredPosition = new Vector2(Mathf.Cos(end), Mathf.Sin(end)) * Radius * Wide * (1 - 0.6f * Mathf.Clamp01(q * 1.2f - 0.6f)); int n = calm ? 0 : Mathf.FloorToInt(age * 17);
            spark.localScale = Vector3.one * (calm ? 1 : (0.9f + 0.12f * Mathf.Sin(age * 39)) * (1 + 0.8f * q)); star.rectTransform.localRotation = Quaternion.Euler(0, 0, n * 67); star.Clear(); star.Add(9 + n % 3, 1); star.color = white; star.Done();
            light.color = Fx.Hdr(BombProp.Hot, (0.30f + 0.3f * q) * up * off);
            float beat = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(age * 4.2f); across.color = down.color = Fx.Hdr(BombProp.Heat, (0.36f + 0.16f * beat + 0.5f * q) * up * off);
            iron.Clear(); iron.Add(0, 1); iron.color = white; iron.Done(); heat.Clear(); heat.Add(1, 0.25f + 0.35f * beat + 0.4f * q); heat.color = white; heat.Done(); dial.localScale = Vector3.one * (calm ? 1 : Ease.OutBack(up) * (1 + 0.05f * beat + 0.3f * q));
            if (!lined) lined = DamageNumbers.Outline(digit, 0.24f, new Color(0.30f, 0.05f, 0.01f)); digit.color = Color.Lerp(new Color(1f, 0.55f, 0.28f, up * off), new Color(1, 1, 1, up * off), Mathf.Max(0.45f * beat, q));
            float run = calm ? -1 : (age - 0.35f) % Every / Run;   // four sparks that leave together, each to its own edge
            for (int i = 0; i < 4; i++)
            {
                bool on = run >= 0 && run <= 1 && goAge < 0 && goneAge < 0 && reach[i] > 110; float d = Mathf.Lerp(90, Mathf.Max(reach[i], 90), Ease.OutQuad(Mathf.Clamp01(run) * 620 / Mathf.Max(200, reach[i])));
                runners[i].rectTransform.anchoredPosition = (Vector2)(Quaternion.Euler(0, 0, 90 * i) * new Vector2(d, 0));
                runners[i].color = Fx.Hdr(BombProp.Hot, on ? 0.75f * Mathf.Clamp01(run * 8) * Mathf.Clamp01((1 - run) * 3) : 0);
            }
        }
    }
}

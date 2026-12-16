using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Small shared pieces for the support storyboards (healx, shield, selfshield, rally, revive, frenzy, forge): who is
    /// standing, card geometry, a rising plus glyph, a light pillar, and child images for composed props.
    /// </summary>
    static class KindsBKit
    {
        /// <summary>The hero's body rect in play px (FightLayout.BodySize, 192 x 258), for anything that still needs a box.</summary>
        public static Vector2 CardSize => FightLayout.BodySize;
        /// <summary>Offsets from <see cref="HeroesFx.Card"/> (the chest) to the middle of the strip's charge segments and hp bar.</summary>
        public static Vector2 ChargeBar { get { var k = Tuning<HeroStageTuning>.I; return new Vector2(0, k.segRow.x + k.segRow.y * 0.5f - FightLayout.Body(0).y); } }
        public static Vector2 HpBar { get { var k = Tuning<HeroStageTuning>.I; return new Vector2(0, k.hpBar.x + k.hpBar.y * 0.5f - FightLayout.Body(0).y); } }

        public static bool Standing(Game g, int i) => i >= 0 && i < g.team.Length && !g.team[i].Bench && g.team[i].Hp > 0;
        public static bool Downed(Game g, int i) => i >= 0 && i < g.team.Length && !g.team[i].Bench && g.team[i].Hp <= 0;

        /// <summary>A child image under a group, centred, for props built from several sprites.</summary>
        public static Image Child(RectTransform parent, FxShape? shape, Vector2 pos, Vector2 size, Color col, Material mat, float rot = 0)
        {
            var go = new GameObject("part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size; rt.localRotation = Quaternion.Euler(0, 0, rot);
            var img = go.GetComponent<Image>(); img.sprite = shape.HasValue ? FxTex.Get(shape.Value) : null; img.color = col; img.material = mat; img.raycastTarget = false;
            return img;
        }

        /// <summary>A plus glyph that pops, drifts up and fades (heal read). Effect clock unless <paramref name="real"/>.</summary>
        public static FxItem Plus(Vector2 at, Color col, float size, float life = 0.45f, float rise = 90, float delay = 0, float intensity = 2.5f, bool real = false)
        {
            var S = FxStage.I; if (S == null) return null;
            var u = Tuning<KindsBKitTuning>.I;
            var g = S.Group(FxLayer.Impact, at, life, null, delay, real);
            var h = Child(g.rt, null, Vector2.zero, new Vector2(size, size * u.plusThickness), Fx.Hdr(col, 0), FxMat.Add(intensity));
            var v = Child(g.rt, null, Vector2.zero, new Vector2(size * u.plusThickness, size), Fx.Hdr(col, 0), FxMat.Add(intensity));
            g.tick = (it, p) =>
            {
                float pop = Ease.OutBack(Ease.Win(p, 0, 0.25f), 2.2f);
                it.rt.anchoredPosition = at + Vector2.up * rise * Ease.OutCubic(p);
                it.rt.localScale = Vector3.one * Mathf.Max(0.01f, pop);
                float a = 1 - Ease.InQuad(Ease.Win(p, 0.55f, 1));
                h.color = v.color = Fx.Hdr(col, a);
            };
            return g;
        }

        /// <summary>A vertical light pillar that shoots up from <paramref name="foot"/> and thins out.</summary>
        public static FxItem Pillar(Vector2 foot, Color col, float w, float h, float life = 0.4f, float intensity = 2.5f, float delay = 0, bool real = false)
        {
            var S = FxStage.I; if (S == null) return null;
            var u = Tuning<KindsBKitTuning>.I;
            return S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), foot, new Vector2(w, u.pillarStartHeight), Fx.Hdr(col, 0), FxMat.Add(intensity), life, (it, p) =>
            {
                float grow = Ease.OutCubic(Ease.Win(p, 0, 0.35f));
                float thin = 1 - u.pillarThin * Ease.InQuad(Ease.Win(p, 0.4f, 1));
                it.rt.sizeDelta = new Vector2(w * thin, h * grow);
                it.rt.anchoredPosition = foot + Vector2.up * h * grow * 0.5f;
                it.img.color = Fx.Hdr(col, col.a * (1 - Ease.InQuad(Ease.Win(p, 0.5f, 1))));
            }, delay, real);
        }

        /// <summary>Size of the soft oval that stands in for a card frame on the stage: the hero's upper body, not the old 192 x 470 card box.</summary>
        public static readonly Vector2 GlowSize = new Vector2(260, 340);

        /// <summary>
        /// A glow round the hero's own figure: a copy of its silhouette behind it, a touch larger (KindsBKitTuning.silhouetteScale), in <paramref name="col"/>,
        /// flaring then fading (additive at a gentle intensity). Falls back to a soft oval (260 x 340) when the stage has no
        /// figure. <paramref name="thick"/> is kept so the callers stay the same.
        /// </summary>
        public static FxItem CardFrame(int slot, Color col, float life = 0.45f, float intensity = 3f, float thick = 8, float delay = 0, bool real = true)
        {
            var S = FxStage.I; if (S == null) return null;
            var fx = HeroesFx.I;
            if (fx != null && fx.HeroFigure(slot) != null)
                return fx.FigureGlow(slot, col, life, p => 0.75f * Ease.Bump(p, 0.15f), Tuning<KindsBKitTuning>.I.silhouetteScale, true, true, Mathf.Clamp(intensity * 0.5f, 1f, 1.2f), delay, real);
            var u = Tuning<KindsBKitTuning>.I;
            var c = HeroesFx.Card(slot);
            var g = S.Group(FxLayer.Impact, c, life, null, delay, real);
            var oval = Child(g.rt, FxShape.Glow, Vector2.zero, GlowSize, Fx.Hdr(col, 0), FxMat.Add(intensity));
            g.tick = (it, p) =>
            {
                float a = Ease.Bump(p, 0.15f);
                it.rt.localScale = Vector3.one * (1 + u.frameFlare * (1 - Ease.OutCubic(p)));
                oval.color = Fx.Hdr(col, col.a * a);
            };
            return g;
        }

        // ------------------------------------------------------------------ cutscene beats (build plan A)

        /// <summary>A one-off burst from a tuning entry: its "a second" number is the count here. It runs on real time, since
        /// most of these fall in the half-speed wind-up, where a 0.4 s life would last 0.8.</summary>
        public static FxBurst Burst(HeroBandTuning.Motes m, float gravity = 0)
        {
            var b = HeroBand.Recipe(m);
            b.rate = 0; b.start = 0; b.fadeIn = 0; b.gravity = gravity; b.real = true;
            return b;
        }

        /// <summary>Reduced motion: an attack's path as a line that brightens from where it starts to what it hits, between two
        /// story times. Nothing flies.</summary>
        public static FxItem PathLine(CineShot s, Vector2 from, Vector2 to, Color col, float a, float b, float thick)
        {
            var d = to - from;
            var line = s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Streak), (from + to) / 2, new Vector2(d.magnitude, thick), Fx.Hdr(col, 0), FxMat.Add(1.5f), 9f, (it, p) =>
                it.img.color = Fx.Hdr(col, s.Win(a, b) * (1 - s.Win(b, b + 0.15f))), 0, true));
            line.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 180);   // the streak's fat end is at the target
            return line;
        }

        /// <summary>Reduced motion: a prop that brightens where the figure holds it while the power builds, then fades.</summary>
        public static FxItem PropGlow(CineShot s, string prop, Color col, float size, float a, float b) =>
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), s.Prop(prop), Vector2.one * size, Fx.Hdr(col, 0), FxMat.Add(2f), 9f, (it, p) =>
            {
                it.rt.anchoredPosition = s.Prop(prop);
                it.img.color = Fx.Hdr(col, Ease.OutCubic(s.Win(a, b)) * (1 - (s.posed ? s.Win(s.BandShut.x, s.BandShut.y) : s.Win(0.58f, 0.63f))));
            }, 0, true));

        /// <summary>
        /// The one mark of a hit on the boss: the painted piece <paramref name="art"/>, or, until that file exists, cell
        /// <paramref name="stand"/> of the grey fx-impact, or a drawn star. <paramref name="angle"/> is the way the blow
        /// came (the pieces are painted hitting to the right). <paramref name="size"/> is its long side; the picture keeps its
        /// own shape. It snaps open, stands at full strength for <paramref name="hold"/> seconds and fades; with Reduced
        /// motion it fades in place. Real time, and it outlives the shot.
        /// </summary>
        public static FxItem Contact(CineShot s, string art, int cell, int stand, Vector2 at, float angle, float size, Color col, float life, float bright = 1.3f, float hold = 0.18f)
        {
            var sp = FxArt.Pick(art, cell); bool own = sp != null, add = !own || FxArt.Additive(art);
            if (!own) sp = FxArt.Pick("fx-impact", stand);
            if (sp == null) sp = FxTex.Get(FxShape.Star);
            if (own && !FxArt.Tintable(art)) col = Color.white;
            bool calm = s.Calm; float wide = sp.rect.width / Mathf.Max(1f, sp.rect.height);
            Vector2 full = wide >= 1 ? new Vector2(size, size / wide) : new Vector2(size * wide, size);
            life = Mathf.Max(life, hold + 0.1f);
            var it0 = s.S.Sprite(FxLayer.Impact, sp, at, full, Fx.Hdr(col, 0), add ? FxMat.Add(bright) : FxMat.Alpha(bright), life, (it, p) =>
            {
                it.rt.sizeDelta = full * (calm ? 1 : 0.65f + 0.35f * Ease.OutCubic(Mathf.Clamp01(it.age / 0.1f)));
                it.img.color = Fx.Hdr(col, calm ? Ease.Bump(p, 0.35f) : 1 - Ease.InQuad(Ease.Win(it.age, hold, life)));
            }, 0, true);
            it0.rt.localRotation = Quaternion.Euler(0, 0, angle);
            return it0;
        }

        /// <summary>The boss gives way along <paramref name="dir"/> and comes back slowly. Not with Reduced motion.</summary>
        public static void PushBoss(CineShot s, Vector2 dir, float px, float back)
        {
            var v = s.fx.Boss != null ? s.fx.Boss.View : null;
            if (v == null || s.Calm || dir.sqrMagnitude < 0.01f) return;
            dir = dir.normalized * px;
            v.Key(BossPose.Move(dir.x, dir.y), 0.05f, 0.1f, back);
        }
    }
}

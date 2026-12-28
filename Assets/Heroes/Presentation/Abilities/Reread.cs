using System;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// reread (Quill Marrow, Reread). He writes the last ability of an ally down again, and the ink does it. Wind-up: a line of
    /// ink in the ally's colour runs out of his nib. Release (0.62): the line goes over the heroes and the ally stands up out of
    /// it, drawn in ink with an edge of its own colour (<see cref="InkAlly"/>), and strikes. Impact (0.9): ink bursts on the
    /// boss with the ally's own hit inside it. A copied heal runs as ink to every hero and wells up behind them; a copied
    /// shield shuts round the heroes who get it. Then the figure runs out. It is short on purpose: he casts more often than
    /// anyone. With nothing to copy he throws the ink himself.
    /// Reduced motion: the figure fades in where it stands, the splashes stand still, nothing runs.
    /// </summary>
    public sealed class Reread : AbilityFx
    {
        static RereadTuning K => Tuning<RereadTuning>.I;
        public override string Kind => "reread";
        CastLog of; int who; Color edge; InkAlly ally;

        public override void Begin(CineShot s)
        {
            var g = s.G; of = g != null && g.last != null && g.last.By != s.hero.Name ? g.last : null; who = of == null ? -1 : Array.FindIndex(g.team, x => x.Name == of.By);   // by name: he may have changed places since
            if (who < 0) of = null;
            if (of == null && s.preview && g != null) { who = s.slot == 0 ? 1 : 0; of = new CastLog { By = g.team[who].Name, Kind = g.team[who].Sp.Kind, Slot = who }; }
            edge = of != null ? Ink.Edge(g.team[who].C) : K.dusk; ally = null;
        }

        FxItem[] written;

        public override void Tick(CineShot s)
        {
            if (s.impacted) return; var k = K;
            if (s.At(0.3f, "write")) Write(s, k);
            if (of != null && s.At(k.beats.x, "ally")) ally = InkAlly.Rise(s, who, edge);
            if (!s.At(0.62f, "release")) return;
            if (written != null) foreach (var it in written) if (it != null) it.age = it.life;   // the writing leaves with his picture, it would hang over the gems
            s.S.Shake(1, Vector2.up);
            if (ally == null || s.Calm) { if (ally == null) Throw(s, k); return; }
            // the line he wrote goes over the row and feeds the figure
            Vector2 a = s.Launch, b = ally.Foot, mid = (a + b) / 2 + new Vector2(0, 130); float t0 = FxClock.RealT, time = s.Real(0.62f, 0.8f);
            foreach (var it in Ink.Line(FxLayer.Impact, () => Briar.On(a, mid, b, Ease.OutQuad((FxClock.RealT - t0) / time)), edge, k.line.x, 0.24f, time)) if (it != null) it.rt.SetSiblingIndex(ally.transform.GetSiblingIndex());
        }

        /// <summary>He writes: loops of wet ink run from the nib, away from his face.</summary>
        void Write(CineShot s, RereadTuning k)
        {
            if (s.Calm) return; float a = 0.3f, b = 0.56f, t0 = s.t; int side = s.figureRight ? -1 : 1;
            Vector2 At() { float q = s.Win(a, b); return s.Prop() + new Vector2(side * k.script.x * q, k.script.y * Mathf.Sin(q * k.script.z * 2 * Mathf.PI) - 30 * q); }
            written = Ink.Line(s.PropLayer, At, edge, k.line.x, k.line.y, s.Real(t0, b)); foreach (var it in written) s.Own(it);
        }

        void Throw(CineShot s, RereadTuning k)
        {
            if (!FxArt.Usable(Ink.Burst)) { BandShot.ToBoss(s, Tuning<BandShotTuning>.I.quill); return; }
            if (s.Calm) { KindsBKit.PathLine(s, s.Launch, s.Boss, edge, 0.62f, 0.88f, 34); return; }
            Vector2 a = s.Launch, b = s.Boss, mid = BandShot.Bend(a, b, 90);
            Ink.Line(FxLayer.Impact, () => Briar.On(a, mid, b, Ease.InQuad(s.Win(0.62f, 0.9f))), edge, k.line.x * 2, 0.22f, s.Real(0.62f, 0.9f));
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var k = K; var from = ally != null ? ally.Chest : s.Launch; var way = (s.Boss - from).normalized; bool again = false;
            if (Ink.Splash(FxLayer.Impact, s.Boss, k.splash.x, edge, k.splash.y, 0, UnityEngine.Random.value < 0.5f) == null) BandShot.Mark(s, Tuning<BandShotTuning>.I.quill, HeroHits.Looks.quill);
            else
            {
                KindsBKit.PushBoss(s, way, Tuning<BandShotTuning>.I.push, 0.4f); var boss = s.Boss;
                var looks = of != null ? HeroHits.Looks.Boss(of.Kind) : null; again = HeroHits.Has(looks);
                if (again) s.S.After(k.again.y, () => HeroHits.Play(looks, boss, way, k.again.x), true);   // the blow it was: these sheets are in memory, the ally is in the fight
            }
            s.S.Shake(3, way); s.S.HitStop(1); s.S.PostPulse(0.4f); AbilityNotes.Show(s, sp);
            if (ally != null) ally.Struck();
            if (sp == null || s.G == null || of == null || !(sp.Bool("heals") || sp.Bool("shields"))) return;
            for (int i = 0; i < s.G.team.Length && i < 5; i++)
            {
                if (!KindsBKit.Standing(s.G, i)) continue; int h = i; bool shield = sp.Bool("shields") && of.Sh != null && i < of.Sh.Length && of.Sh[i] > 0, heal = sp.Bool("heals"); if (!shield && !heal) continue;
                float land = s.Calm ? 0 : k.run.x + k.run.y + 0.03f * Mathf.Abs(i - s.slot); var to = HeroesFx.Card(i); var col = edge; var fx = s.fx;
                if (!s.Calm)
                {
                    Vector2 a = from, mid = new Vector2(to.x + Mathf.Sign(to.x - a.x) * 60, Mathf.Max(a.y, to.y) + 40);   // out over the row, then down on the hero
                     float go = land - k.run.y; float t0 = FxClock.RealT + go, time = k.run.y;
                    s.S.After(go, () => Ink.Line(FxLayer.Impact, () => Briar.On(a, mid, to, Ease.InOutSine((FxClock.RealT - t0) / time)), col, k.run.z, 0.13f, time), true);
                }
                s.S.After(land + 0.001f, () => { if (shield) Ink.Shut(fx, h, col); if (heal) Ink.Well(fx, h, col); fx.CardGlow(h, 0.6f); }, true);
            }
        }
    }

    /// <summary>Quill's ink, shared by Reread and Ditto: a wet line, a splash (flip-ink-burst) and ink that wells up (flip-ink-rise). Black, with the edge in the colour of the hero it copies.</summary>
    static class Ink
    {
        public const string Burst = "flip-ink-burst", Rise = "flip-ink-rise";
        static RereadTuning K => Tuning<RereadTuning>.I;

        public static Color Edge(int c) => Color.Lerp(HeroesPalette.Core(c), HeroesPalette.Glow(c), K.pale);

        /// <summary>A wet line behind a moving point: the bright edge first, the ink over it.</summary>
        public static FxItem[] Line(FxLayer layer, Func<Vector2> at, Color edge, float width, float stay, float time)
        {
            TrailLook Look(Color c, float w, float glow, bool add) => new TrailLook { col = c, additive = add, intensity = glow, width = w, end = 0.35f, tail = stay, longest = 1100, soft = add ? w * 0.4f : 3, samples = 48 };
            return new[] { Fx.Trail(layer, at, Look(Fx.Hdr(edge, 0.5f), width * 2.4f, 1f, true), time, 0, true), Fx.Trail(layer, at, Look(edge, width * 1.35f, 1.1f, false), time, 0, true), Fx.Trail(layer, at, Look(K.ink, width * 0.8f, 1, false), time, 0, true) };
        }

        public static FxItem Splash(FxLayer layer, Vector2 at, float width, Color edge, float life, float delay = 0, bool mirror = false)
        {
            return Fx.Flip(layer, Burst, at, width, ElementFx.Life(life), edge, 0, 1.15f, delay, true, (it, g, p) => it.rt.localScale = new Vector3(mirror ? -1 : 1, 1, 1));
        }

        /// <summary>Ink wells up behind a hero it heals.</summary>
        public static void Well(HeroesFx fx, int slot, Color edge)
        {
            var it = Fx.Flip(FxLayer.Impact, Rise, HeroesFx.CardFeet(slot), K.heal.x, ElementFx.Life(K.heal.y), edge, 0, 1.2f, 0, true); if (it == null) { BandShot.Open(fx, slot, "dusk-sigil", 0, 170, 0, ElementFx.Calm); return; }
            it.rt.pivot = new Vector2(0.5f, 0.1f); if (slot % 2 == 1) it.rt.localScale = new Vector3(-1, 1, 1); it.rt.sizeDelta = new Vector2(it.rt.sizeDelta.x, it.rt.sizeDelta.y * 1.35f); fx.BehindFigures(it);
            fx.FigureGlow(slot, edge, 0.5f, p => 0.55f * Ease.Bump(p, 0.25f), 1f, false, true, 1.1f);
        }

        /// <summary>The splash run backwards: ink shuts round a hero, and its edge stays lit on the figure for a moment.</summary>
        public static void Shut(HeroesFx fx, int slot, Color edge)
        {
            float life = ElementFx.Life(K.shield.y); bool calm = ElementFx.Calm; const int from = 11;
            var it = Fx.Flip(FxLayer.Impact, Burst, HeroesFx.Card(slot), K.shield.x, life, edge, 0, 1.2f, 0, true, (x, g, p) => { if (!calm) { g.Show(from * (1 - Ease.InQuad(p)) / Mathf.Max(0.01f, g.Rate)); g.color = Fx.Hdr(edge, Ease.Win(p, 0, 0.15f)); } });
            if (it == null) BandShot.Open(fx, slot, "dusk-sigil", 0, 170, 0, calm); else fx.BehindFigures(it);
            float at = calm ? 0 : life * 0.9f;
            fx.FigureGlow(slot, edge, 0.75f, p => 1 - Ease.InQuad(p), 1.07f, true, false, 1.2f, at); fx.FigureGlow(slot, edge, 0.4f, p => 0.6f * (1 - p), 1f, false, true, 1.1f, at);
        }

        /// <summary>Ditto: the copied match as a gem in ink, thrown from the piece to the boss.</summary>
        public static bool Again(HeroesFx fx, Vector2 from, int c)
        {
            var S = FxStage.I; if (S == null || fx == null || !FxArt.Usable(Burst)) return false;
            var k = K; var edge = Edge(c); var boss = fx.BossCentre; bool calm = ElementFx.Calm; float fly = calm ? 0.05f : k.gem.y * (CutsceneDirector.FastMode ? 0.8f : 1), wait = calm ? 0 : 0.1f;
            Splash(FxLayer.Travel, from, k.dittoSplash.x, edge, k.dittoSplash.z);
            if (!calm)
            {
                float t0 = FxClock.RealT; var mid = BandShot.Bend(from, boss, 90); Vector2 At() => Briar.On(from, mid, boss, Ease.InQuad((FxClock.RealT - t0 - wait) / fly));
                S.After(wait, () => Line(FxLayer.Travel, At, edge, k.line.x * 1.5f, 0.2f, fly), true);
                var gem = BoardLook.Gem(Mathf.Clamp(c, 0, 4), 0);
                // the gem's own cut: a bright edge, ink, and its facets faintly over it
                for (int i = 0; i < 3 && gem != null; i++)
                {
                    int part = i; var it0 = S.Sprite(FxLayer.Impact, gem, from, Vector2.one * k.gem.x * (part == 0 ? 1.2f : 1), Color.clear, part < 2 ? FxMat.Silhouette(1.05f) : FxMat.Alpha(), wait + fly, (it, p) =>
                    {
                        it.rt.anchoredPosition = At(); it.rt.localScale = Vector3.one * (0.5f + 0.5f * Ease.OutBack(it.age / 0.12f)); it.rt.localRotation = Quaternion.Euler(0, 0, -220 * Ease.Win(it.age, wait, wait + fly));
                        it.img.color = part == 0 ? edge : part == 1 ? k.ink : new Color(1, 1, 1, 0.55f);
                    }, 0, true);
                }
            }
            S.After(wait + fly, () =>
            {
                Splash(FxLayer.Impact, boss, k.dittoSplash.y, edge, k.dittoSplash.z, 0, true); Fx.ArtImpact(FxLayer.Impact, boss, HeroesPalette.Glow(Mathf.Clamp(c, 0, 4)), 300, 0.3f); S.Shake(2, Vector2.up);
            }, true);
            return true;
        }
    }

    /// <summary>
    /// The ally Quill copies, drawn in ink: its own painting in its strike pose (or its figure, when it has none), black under
    /// its colours, with a bright edge in its element. It rises out of a pool, strikes with the hit, stands a moment and runs
    /// out from the feet. Real time after the hit, story time before it.
    /// </summary>
    public sealed class InkAlly : MonoBehaviour
    {
        CineShot s; HeroesFx fx; int slot; string slug; Color edge; RectTransform rt; LivingFigure rim, body, paint; float gone = -1, unitW; bool struck; Vector2 home, way;
        static RereadTuning K => Tuning<RereadTuning>.I;

        /// <summary>The place its ink comes from, and its chest: play pixels.</summary>
        public Vector2 Foot => home + new Vector2(0, -40);
        public Vector2 Chest => home + way * K.lunge + new Vector2(0, 190);

        public static InkAlly Rise(CineShot s, int slot, Color edge)
        {
            var fig = s.fx.HeroFigure(slot); if (fig == null || fig.sprite == null) return null;
            var go = new GameObject("Ink ally", typeof(RectTransform)); var t = go.AddComponent<InkAlly>(); var k = K; t.rt = (RectTransform)go.transform; t.rt.SetParent(s.S.Layer(FxLayer.Impact), false);
            t.rt.anchorMin = t.rt.anchorMax = Vector2.zero; t.rt.pivot = new Vector2(0.5f, 0.5f); t.s = s; t.fx = s.fx; t.slot = slot; t.edge = edge; t.slug = HeroArtLibrary.Slug(s.G.team[slot].Name);
            t.home = new Vector2(540 + (s.slot < 2 ? -1 : 1) * k.stand.x, HeroesFx.CardFeet(slot).y + k.stand.y); t.way = (s.Boss - t.home).normalized; t.way = new Vector2(t.way.x * 0.5f, t.way.y).normalized;
            t.rim = t.Part("Edge", FxMat.Silhouette(1.15f)); t.body = t.Part("Ink", FxMat.Silhouette(1f)); t.paint = t.Part("Paint", FxMat.Alpha(1f)); t.Lay();
            var pool = Fx.Flip(FxLayer.Impact, Ink.Rise, t.home + new Vector2(0, 10), k.well, s.Real(k.beats.x, 0.9f) + k.stay.x + 0.1f, edge, 0, 1.15f, 0, true); if (pool != null) { pool.rt.pivot = new Vector2(0.5f, 0.12f); pool.rt.SetSiblingIndex(t.rt.GetSiblingIndex()); }   // behind the figure: it must be known at a glance
            return t;
        }

        LivingFigure Part(string name, Material mat)
        {
            var f = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(LivingFigure)).GetComponent<LivingFigure>();
            f.rectTransform.SetParent(rt, false); f.material = mat; f.raycastTarget = false; f.keepBorder = true; return f;
        }

        public void Struck() { struck = true; gone = 0; }

        void LateUpdate()
        {
            if (fx == null || fx.S == null || s == null || !struck && fx.Cine.Shot != s) { Destroy(gameObject); return; }   // the shot was cut
            if (gone >= 0) gone += FxClock.RealDt;
            if (gone > K.stay.x + K.stay.y) { Destroy(gameObject); return; }
            Lay();
        }

        void Lay()
        {
            var k = K; bool calm = s.Calm; float up = Ease.Win(s.t, k.beats.x, k.beats.y), hit = struck ? 1 : Ease.InCubic(Ease.Win(s.t, k.beats.z, 0.9f)), back = struck ? Ease.InOutSine(gone / (k.stay.x + k.stay.y)) : 0, run = struck ? Ease.Win(gone, k.stay.x, k.stay.x + k.stay.y) : 0;
            float size = Mathf.Lerp(k.size.x, k.size.y, hit), a = calm ? up * (1 - run) : Mathf.Clamp01(up * 2.5f) * (1 - Ease.InQuad(run));
            rt.anchoredPosition = home + (calm ? Vector2.zero : way * k.lunge * (hit - 0.35f * back) + new Vector2(0, -150 * (1 - Ease.OutCubic(up)) - 70 * run));
            rt.localScale = calm ? Vector3.one * k.size.x : new Vector3(size * (1 - 0.12f * (1 - up)) * (1 + 0.1f * run), size * Mathf.Lerp(0.55f, 1, Ease.OutBack(up, 1.3f)) * (1 - 0.18f * run), 1);
            var pk = Tuning<HeroPoseTuning>.I; var fig = fx.HeroFigure(slot); var look = HeroPoseLook.Find(slug); var pose = s.t < k.beats.z && !struck ? HeroPose.Windup : HeroPose.Strike;
            var sp = look != null && HeroPoseArt.Loaded(slug, pose) ? HeroPoseArt.Get(slug, pose) : null; float u = 0;
            if (sp != null && fig != null)
            {
                var now = fx.game != null ? fx.game.HeroPoseNow(slot) : null; var pt = now != null ? look.At(now.Value) : null; var want = look.At(pose);
                u = fig.rectTransform.sizeDelta.x / pk.canvas.x / (pt != null ? Mathf.Max(0.01f, pt.scale) : 1) * (want != null ? want.scale : 1);
            }
            foreach (var f in new[] { rim, body, paint })
            {
                var r = f.rectTransform; var was = f.sprite; r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.anchoredPosition = Vector2.zero;
                if (u > 0) { f.sprite = sp; r.pivot = new Vector2(pk.hips.x / pk.canvas.x, 1 - pk.hips.y / pk.canvas.y); r.sizeDelta = pk.canvas * u; }
                else if (fig != null) { f.sprite = fig.sprite; r.pivot = new Vector2(0.5f, 0.15f); r.sizeDelta = fig.rectTransform.rect.size; }
                f.sway = calm ? 0 : 9; f.time = Time.unscaledTime * 3; f.fadeBottom = Mathf.Lerp(0.34f, 1.1f, run);
                if (f.sprite != was) f.SetMaterialDirty();   // another pose is another texture
            }
            rim.rectTransform.localScale = Vector3.one * k.edge.x;
            rim.color = Fx.Hdr(edge, k.edge.y * a); body.color = Fx.Hdr(k.ink, a); paint.color = Fx.Hdr(Color.Lerp(edge, Color.white, 0.35f), k.paint * a);
            rim.SetVerticesDirty(); body.SetVerticesDirty(); paint.SetVerticesDirty();
        }
    }
}

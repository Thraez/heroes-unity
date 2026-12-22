using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// castnet (Pell, Cast Net).
    /// Wind-up: the net gathers in a bundle on the head of his staff, with the drops of his band.
    /// Release (0.62): one throw, two nets. One spins at the boss (flip-pell-net, a net simulated in Blender) and opens on the way;
    /// the big one opens out of his hands over the whole board (BoardFx.Net.cs).
    /// Impact (0.9): the first slaps shut round the boss in a burst of water. The second closes round every Tide gem and hauls them
    /// down their columns while the rest rises.
    /// Result: as they lie at the bottom, sea light runs up from each match they made to every standing hero, and only then the heal
    /// shows. More matches, more light. With none, a little light rises from the net itself.
    /// The rules sort once a move: a second net in the same move heals and hits only, so no net goes over the board then.
    /// Reduced motion: both nets fade in where they end, the heroes light up at once. Without the sheets it is Siphon's water.
    /// </summary>
    public sealed class CastNet : AbilityFx
    {
        public override string Kind => "castnet";
        const string Sheet = "flip-pell-net";
        readonly Siphon water = new Siphon();
        bool own;
        static CastNetTuning K => Tuning<CastNetTuning>.I;

        public override void Begin(CineShot s)
        {
            own = FxArt.Usable(Sheet); if (!own) { water.Begin(s); return; }
            var g = s.G; if (!s.preview && g != null && g.netMove != g.turn) s.fx.Board.NetCast(HeroesFx.Card(s.slot) + new Vector2(0, -40), s.c, () => s.impacted ? 1 : s.Win(0.6f, 0.88f));
            if (s.charImg == null) return;
            var k = K; bool calm = s.Calm;
            s.Own(Fx.Flip(s.PropLayer, Sheet, s.Prop("shell"), k.width.x, 9f, null, 0, 1, 0, true, (it, f, p) =>
            {
                // in his hand: the bundle turns on the staff and swells a little before he lets go
                float q = Ease.InOutSine(s.Win(k.gather.x, k.gather.y)); if (!calm) { f.Rate = 1; f.Show(0.9f * q); it.rt.localRotation = Quaternion.Euler(0, 0, 150 * q); }
                it.rt.anchoredPosition = s.Prop("shell"); it.rt.localScale = Vector3.one * Mathf.Lerp(0.35f, calm ? 0.5f : 1, q);
                f.color = new Color(1, 1, 1, Ease.Win(q, 0, 0.25f) * (1 - s.Win(s.BandShut.x, s.BandShut.y)));
            }));
        }

        public override void Tick(CineShot s)
        {
            if (!own) { water.Tick(s); return; }
            if (s.impacted) return;
            var u = Tuning<SiphonTuning>.I; if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.water * u.vignetteDim, s.Win(0.15f, 0.5f));
            if (s.At(0.62f, "release")) { Throw(s); s.S.Shake(1, Vector2.up); }
        }

        /// <summary>The net at the boss. It outlives the shot: it shuts round him in real time after the hit.</summary>
        static void Throw(CineShot s)
        {
            var k = K; var from = s.Launch; bool calm = s.Calm; float hit = -1; var mid = BandShot.Bend(from, s.Boss, k.fly.x);
            Fx.Flip(FxLayer.Impact, Sheet, calm ? s.Boss : from, calm ? k.width.z * 0.8f : k.width.z, 6f, null, 0, 1, 0, true, (it, f, p) =>
            {
                if (hit < 0 && s.impacted) hit = it.age;
                if (hit < 0 && it.age > 2.5f) { it.age = it.life; return; }   // a cast that was cut
                float after = hit < 0 ? 0 : it.age - hit, q = hit < 0 ? s.Win(0.62f, 0.9f) : 1, off = Ease.Win(after, k.shut.x + k.shut.y, k.shut.x + k.shut.y + k.shut.z);
                if (off >= 1) { it.age = it.life; return; }
                if (calm) { f.color = new Color(1, 1, 1, 0.9f * Ease.Win(q, 0.6f, 1) * (1 - off)); return; }
                var at = s.fx.BossCentre; float e = 0.6f * q + 0.4f * q * q; it.rt.anchoredPosition = Vector2.Lerp(Vector2.Lerp(from, mid, e), Vector2.Lerp(mid, at, e), e);
                f.Rate = 1; f.Show(hit < 0 ? Mathf.Lerp(0.6f, 6, Ease.OutQuad(q)) : 6 + 4.99f * Mathf.Clamp01(after / k.shut.x));
                float tug = hit < 0 ? 0 : Mathf.Sin(after * 60) * Mathf.Exp(-after * 9) * 0.05f;
                it.rt.localScale = Vector3.one * (Mathf.Lerp(k.width.y / k.width.z, 1, Ease.OutCubic(q)) + tug + 0.22f * Ease.OutCubic(off)); it.rt.localRotation = Quaternion.Euler(0, 0, -k.fly.y * (1 - q));
                f.color = new Color(1, 1, 1, Ease.Win(q, 0, 0.1f) * (1 - off));
            });
            if (calm) return;
            var b = BandShot.Wake(s, 90, 1.2f); b.trail = true; b.duration = s.Real(0.62f, 0.9f); b.real = true;
            Fx.Follow(Fx.Emit(FxLayer.Impact, from, b), () => { float q = s.Win(0.62f, 0.9f); return Vector2.Lerp(Vector2.Lerp(from, mid, q), Vector2.Lerp(mid, s.Boss, q), q); });
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            if (!own) { water.Impact(s, sp); AbilityNotes.Show(s, sp); return; }
            AbilityNotes.Show(s, sp); var k = K; var u = Tuning<SiphonTuning>.I; bool calm = s.Calm;
            BandShot.Mark(s, Tuning<BandShotTuning>.I.pell, HeroHits.Looks.pell); s.S.Shake(5, Vector2.up); s.S.HitStop(2); s.S.Punch(s.Boss, 0.9f); s.S.PostPulse(0.7f);
            if (s.preview) return;
            NukexSig.NumberBacking(s.Boss, Tuning<NukexTuning>.I); s.fx.Board.NetClose(s.full);
            var g = s.G; int n = sp != null ? sp.Int("n") : 0; bool sorted = sp == null || sp.Bool("sort");
            // where the light rises from: the middle of each match, or the board's upper edge
            var from = new System.Collections.Generic.List<Vector2>(); var cells = new System.Collections.Generic.List<Vector2>();
            if (n > 0) foreach (var m in Rules.FindGroups(g))
            {
                if (from.Count >= n) break; var c = Vector2.zero; int many = 0; foreach (int j in m.Cells) { c += HeroesFx.Cell(j); many++; cells.Add(HeroesFx.Cell(j)); }
                if (many > 0) from.Add(c / many);
            }
            float at = calm || !sorted ? 0.05f : BoardFx.NetTime(s.full) * k.beats.z, fly = k.rise.x * (s.full ? 1 : 0.8f);
            if (cells.Count > 0) s.S.After(at, () => { foreach (var c in cells) Fx.Glow(FxLayer.BoardFx, c, u.water, 250, 0.45f, 1.1f); }, true);
            float more = Mathf.Min(n, 4);
            for (int i = 0; i < g.team.Length && i < 5; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                int slot = i; float go = at + (calm ? 0 : k.rise.y * Mathf.Abs(i - s.slot)), there = go + (calm ? 0 : fly); s.fx.HoldHero(i, there + 0.02f);
                if (!calm)
                {
                    if (from.Count == 0) Light(s, new Vector2(HeroesFx.CardFeet(i).x, HeroesFx.CardFeet(i).y - 250), slot, go, fly, 120);
                    for (int m = 0; m < from.Count && m < 3; m++) Light(s, from[m], slot, go + 0.05f * m, fly, 160);
                }
                HeroHits.Sheet(HeroHits.Looks.pellHealed, HeroesFx.CardFeet(i), default, s.fx, there, k.bloom.x + k.bloom.y * more, i % 2 == 1); s.fx.HealLook(i, there);
                float a = k.figure.x + k.figure.y * more; s.fx.FigureGlow(i, u.water, 0.6f, p => a * Ease.Bump(p, 0.25f), 1f, false, true, 1.1f, there);
                if (more > 0) s.fx.FigureGlow(i, u.life, 0.75f, p => a * Ease.Bump(p, 0.3f), 1.035f, true, true, 1.2f, there);
                if (!calm) s.S.After(there, () => s.fx.Nudge(slot, Vector2.up * (5 + 3 * more), 0.3f), true);
            }
        }

        /// <summary>One thread of sea light from the board up to a hero, drops falling off it.</summary>
        static void Light(CineShot s, Vector2 from, int slot, float delay, float travel, float width)
        {
            var to = HeroesFx.Card(slot); var mid = new Vector2(Mathf.Lerp(from.x, to.x, 0.25f), Mathf.Lerp(from.y, to.y, 0.6f)); var S = s.S; int c = s.c; float share = s.Amount;
            S.After(delay, () =>
            {
                float begin = FxClock.RealT; Vector2 Now() { float q = Ease.InOutSine((FxClock.RealT - begin) / travel); return Vector2.Lerp(Vector2.Lerp(from, mid, q), Vector2.Lerp(mid, to, q), q); }
                ElementFx.Body(FxLayer.Impact, c, Now, width, travel); Fx.Glow(FxLayer.Impact, from, K.light, width * 1.6f, 0.3f, 1f);
                // its head: a bead of sea light with a painted drop in it, and drops that lag behind
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), from, Vector2.one * width * 1.1f, Fx.Hdr(K.light, 0), FxMat.Add(1.1f), travel, (it, p) => { it.rt.anchoredPosition = Now(); it.img.color = Fx.Hdr(K.light, 0.9f * Ease.Win(p, 0, 0.12f) * (1 - Ease.Win(p, 0.85f, 1))); }, 0, true);
                var b = new FxBurst { count = 0, rate = Mathf.Max(8, 42 * share), lifeMin = 0.25f, lifeMax = 0.45f, speedMin = 20, speedMax = 130, sizeMin = 18, sizeMax = 40, angle = 90, arc = 360, gravity = 700, additive = false, intensity = 1, shrink = true, real = true, trail = true, duration = travel }; b.Art("tide-drop", 1, 1.6f);
                Fx.Follow(Fx.Emit(FxLayer.Impact, from, b), Now);
            }, true);
        }

        public override float ResultShotDelay => 0.35f;
    }
}

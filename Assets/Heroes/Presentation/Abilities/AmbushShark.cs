using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Presentation.Audio;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Ambush (Oska's piece, Ambush). First bite: his gem breaks in a splash, a stream of water shoots to the boss and small
    /// jaws snap there. Then the wait: a fin with a wake circles in front of the boss, drawn from the rules' state each frame, so it
    /// is there exactly while an ambush waits. Second bite: the fin dives, wide jaws come up round the boss and slam shut, and the
    /// hit's number, the shake and the water come with the slam. When the next swap makes no match of four it turns away and sinks.
    /// Fin and jaws are painted (oska-fin, oska-jaw-up, oska-jaw-low), the water is the painted Tide art. Reduced motion:
    /// the fin stands still, the jaws appear closed and fade, nothing shakes. Fast effects: the lunge is shorter.
    /// </summary>
    public static class AmbushShark
    {
        const float Line = 1712, Reach = 330;   // the water line in front of the boss's feet, and how far the fin swims to each side
        static FxItem fin; static Game game; static float finFrom, leaveAt = -1, swim; static int leaveWhy;
        static int biteSlot = -1; static float biteAt, biteWait; static System.Action slamBend;   // the boss bends from the hit, in the stop of the slam

        /// <summary>Where the jaws may be, play px: over the boss, between the two boxes, under the Daze row and over the notice strip
        /// (HeroesGame.BossGap, read every frame since a Rush has a wider box).</summary>
        public static Rect Room = Rect.MinMaxRect(376, 1822, 704, 2160);
        /// <summary>The big jaws' outer edge this frame, play px, or an empty rect when there are none (for the tests).</summary>
        public static Rect JawsAt { get; private set; }
        const float Clear = 6, OutX = 0.565f;   // free space kept round the jaws, and half their painted width as a share of "wide"
        // the painted halves as shares of their width: how tall each is, and how far each one's middle is from the bite line when they are shut (the big upper tooth stands between the two big lower ones)
        const float UpTall = 0.389f, LowTall = 0.352f, Shut = 0.119f, OutY = 2 * OutX * (Shut + UpTall / 2);
        static bool Calm => ElementFx.Calm;
        /// <summary>The fin is on screen (for the tests and clips).</summary>
        public static bool FinShown => fin != null && fin.Alive && leaveAt < 0 && HeroesFx.Now >= finFrom;
        /// <summary>Seconds from the match to the slam of the big bite: after the match's own hit has landed.</summary>
        static float Lunge => Calm ? 0.7f : SettingsStore.I.GetBool(HeroesSettings.FastFx) ? 0.5f : 0.8f;

        // ------------------------------------------------------------------ the wait

        /// <summary>Every frame, from the board's state.</summary>
        public static void Tick(HeroesFx fx, Game g, Rect room)
        {
            Room = room;
            if (!ReferenceEquals(g, game)) { game = g; Drop(); finFrom = 0; leaveAt = -1; biteSlot = -1; }
            bool waits = false; if (g != null && !g.over) foreach (var h in g.team) waits |= Rules.AmbushWaits(g, h.Slot);
            if (waits && HeroesFx.Now >= finFrom) { if (leaveAt >= 0) { Drop(); leaveAt = -1; } if (fin == null || !fin.Alive) Rise(fx); }
            else if (!waits && fin != null && fin.Alive && leaveAt < 0) Leave(0);
        }
        static void Drop() { if (fin != null && fin.Alive) fin.life = Mathf.Min(fin.life, fin.age); fin = null; }
        static void Leave(int why) { if (fin == null || !fin.Alive || leaveAt >= 0) return; leaveAt = HeroesFx.Now; leaveWhy = why; }

        static void Rise(HeroesFx fx)
        {
            var S = fx.S; if (S == null) return;
            fin = S.Group(FxLayer.BoardFx, new Vector2(540, Line), 99999f, null, 0, true); var me = fin; float born = HeroesFx.Now; swim = 0;
            var pool = Kid(me.rt, FxTex.Get(FxShape.Glow), new Vector2(0, -6), new Vector2(330, 84), FxMat.Alpha());
            var wake = Kid(me.rt, FxArt.Pick("tide-splash", 1), new Vector2(-54, 18), new Vector2(150, 100), FxMat.Alpha());
            var body = new GameObject("fin", typeof(RectTransform)); var brt = (RectTransform)body.transform; brt.SetParent(me.rt, false); brt.sizeDelta = Vector2.zero;
            var skin = Kid(brt, FxArt.Get("oska-fin"), Vector2.zero, new Vector2(320, 166), FxMat.Alpha()); skin.rectTransform.pivot = new Vector2(0.5f, 0.05f);   // it stands on its painted water line
            if (!Calm) BandShot.Burst(FxLayer.BoardFx, new Vector2(540, Line + 20), "tide-splash", 0, 230, 0.45f);
            fin.tick = (it, p) =>
            {
                float now = HeroesFx.Now, t = now - born; bool calm = Calm; swim += calm ? 0 : Time.deltaTime;
                // it swims an ellipse: near and large one way, far and a little smaller the other
                float w = swim * 1.5f, side = Mathf.Sin(w), near = Mathf.Cos(w); if (calm) { side = -0.62f; near = 1; }
                float up = calm ? 1 : Ease.OutBack(Mathf.Clamp01(t / 0.35f), 1.3f), a = Mathf.Clamp01(t / 0.12f), size = 1 + 0.12f * near;
                if (leaveAt >= 0)
                {
                    float q = (now - leaveAt) / (leaveWhy == 1 ? 0.12f : 0.5f); if (q >= 1) { it.life = Mathf.Min(it.life, it.age); return; }
                    up *= 1 - Ease.InQuad(q); a *= calm ? 1 - q : 1 - Ease.Win(q, 0.7f, 1);   // sinks (0), or dives for the bite (1)
                }
                it.rt.anchoredPosition = new Vector2(540 + side * Reach, Line - 16 * near); float dir = calm || near >= 0 ? 1 : -1;
                it.rt.localScale = new Vector3(dir * size, size, 1);
                brt.localScale = new Vector3(1, Mathf.Max(0.001f, up), 1); brt.localRotation = Quaternion.Euler(0, 0, calm ? 0 : 3 * Mathf.Sin(t * 5));
                float under = Mathf.Clamp01(up); skin.color = new Color(1, 1, 1, a);
                pool.color = new Color(0.03f, 0.2f, 0.42f, 0.75f * a); wake.color = new Color(1, 1, 1, 0.9f * a * under);
            };
        }

        // ------------------------------------------------------------------ the bites

        /// <summary>His gem was cleared: water shoots from it to the boss and small jaws snap there. The fin comes up after that.</summary>
        public static void First(HeroesFx fx, int j)
        {
            var at = HeroesFx.Cell(j); var boss = fx.BossCentre; bool calm = Calm; float fly = calm ? 0 : SettingsStore.I.GetBool(HeroesSettings.FastFx) ? 0.22f : 0.34f;
            BandShot.Burst(FxLayer.BoardFx, at, "tide-splash", 0, 250, 0.45f);
            BandShot.Dart(FxLayer.Travel, at, boss, 40, 0, Mathf.Max(0.01f, fly), "tide-stream", 0, 190, null);
            Jaws(fx, 170, fly * 0.55f, fly * 0.45f + 0.06f, false); finFrom = Mathf.Max(finFrom, HeroesFx.Now + fly + 0.25f);
        }

        /// <summary>An ambush event: "bite" is the big one, anything else sends the fin away.</summary>
        public static void Hear(HeroesFx fx, GameEvent e)
        {
            if (e.Str("what") != "bite") { Leave(0); return; }
            float wait = Lunge; slamBend = null; biteSlot = e.Int("slot"); biteAt = HeroesFx.Now; biteWait = wait; Leave(1); finFrom = HeroesFx.Now + wait + 0.55f;
            var boss = fx.BossCentre; bool calm = Calm, fast = SettingsStore.I.GetBool(HeroesSettings.FastFx); var S = fx.S;
            if (!calm)
            {
                BandShot.Burst(FxLayer.BoardFx, new Vector2(boss.x, Line + 24), "tide-splash", 0, 420, wait);
                Jaws(fx, 0, wait * 0.3f, wait * 0.7f, true);
            }
            else Jaws(fx, 0, wait - 0.12f, 0.12f, true);
            S.After(wait, () =>
            {
                var c = fx.BossCentre + Vector2.down * 130;   // under the number, which stands at the boss's centre
                BandShot.Burst(FxLayer.Impact, c, "tide-splash", 3, fast ? 460 : 520, 0.45f);
                ElementFx.WaterAt(new List<Vector2> { c + Vector2.left * 110, c + Vector2.right * 110 }, 260, null, false);
                HeroesAudio.Play(SoundId.BossHitHeavy); Haptics.Hit(5); if (calm) return;
                S.Shake(6, Vector2.down); S.HitStop(4); slamBend?.Invoke(); slamBend = null; Fx.Flash(new Color(0.75f, 0.95f, 1f), 0.08f, 0.1f);
            }, true);
        }

        /// <summary>The big bite's own hit: seconds until the slam, when its number shows (HeroesFx.BossHit); 0 for any other hit.</summary>
        public static float TakeHit(GameEvent e, System.Action bend)
        {
            if (biteSlot < 0) return 0; int s = biteSlot; if (HeroesFx.Now - biteAt > 0.2f) { biteSlot = -1; return 0; }
            if (!e.Bool("big") || e.Int("slot") != s) return 0; biteSlot = -1;
            slamBend = bend; return biteWait;
        }

        /// <summary>Two rows of teeth in the free space over the boss: they open in <paramref name="open"/> seconds after
        /// <paramref name="delay"/> and are shut at the end of it. wide 0: as large as the space allows. The weight of the big bite is in
        /// its speed: it gapes, holds, and shuts within a few frames.</summary>
        static void Jaws(HeroesFx fx, float wide, float delay, float open, bool big)
        {
            var S = fx.S; float after = big ? 0.42f : 0.22f, life = open + after; bool calm = Calm; var room = Room;
            const float Squash = 1.06f; float most = (room.width - 2 * Clear) / (2 * OutX * Squash); if (room.xMin < 200) most = 262;   // no box on the left: the usual size, moved over
            if (wide <= 0) wide = Mathf.Min(most, 262); else wide = Mathf.Min(wide, most);
            // the middle of the space, as near the boss's own middle line as the boxes let it be
            float half = wide * OutX * Squash + Clear; var at = new Vector2(Mathf.Clamp(540, room.xMin + half, room.xMax - half), big ? room.center.y : room.center.y - 20);
            float gape = Mathf.Min(wide * 0.3f, room.height * 0.5f - Clear - wide * OutY);
            var grp = S.Group(FxLayer.Impact, at, life, null, delay, true); float art = 2 * OutX * wide;
            var low = Kid(grp.rt, FxArt.Get("oska-jaw-low"), Vector2.zero, new Vector2(art, art * LowTall), FxMat.Alpha()); var up = Kid(grp.rt, FxArt.Get("oska-jaw-up"), Vector2.zero, new Vector2(art, art * UpTall), FxMat.Alpha());
            grp.tick = (it, p) =>
            {
                float t = it.age, shut = calm ? 1 : Ease.InCubic(Ease.Win(t, open * (big ? 0.84f : 0.72f), open)), grow = calm ? 1 : Ease.OutCubic(Ease.Win(t, 0, open * 0.4f));
                float gap = Mathf.Lerp(gape * grow, 0, shut), a = Ease.Win(t, 0, calm ? 0.1f : open * 0.15f) * (1 - Ease.Win(t, open + after * 0.45f, life));
                float hit = t >= open && !calm ? 1 - Ease.Win(t, open, open + 0.16f) : 0;   // the slam: flatter and wider, then back
                var c = new Color(1, 1, 1, a); up.color = low.color = c;
                up.rectTransform.anchoredPosition = new Vector2(0, gap + art * Shut); low.rectTransform.anchoredPosition = new Vector2(0, -gap - art * Shut);
                float size = 0.35f + 0.65f * grow, sx = size * (1 + (Squash - 1) * hit), sy = size * (1 - 0.14f * hit), tall = (gap + wide * OutY) * sy;
                it.rt.localScale = new Vector3(sx, sy, 1);
                // the big jaws come up from the foot of the space
                var pos = at + (big ? Vector2.down * (gape + wide * OutY) * (1 - size) : Vector2.zero); it.rt.anchoredPosition = pos;
                if (big) JawsAt = a <= 0 ? default : new Rect(pos.x - wide * OutX * sx, pos.y - tall, 2 * wide * OutX * sx, 2 * tall);
            };
        }

        static Image Kid(RectTransform parent, Sprite sp, Vector2 pos, Vector2 size, Material mat)
        {
            var o = new GameObject("kid", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); var r = (RectTransform)o.transform; r.SetParent(parent, false); r.anchoredPosition = pos; r.sizeDelta = size;
            var im = o.GetComponent<Image>(); im.sprite = sp; im.material = mat; im.raycastTarget = false; im.preserveAspect = false; im.color = new Color(1, 1, 1, 0); return im;
        }
    }
}

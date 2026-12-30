using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Audio;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// The Veil Tyrant's dark curtains (Lab 'curtain'). He fades into the dark and two lengths of his robe fall over two columns; the
    /// heroes behind them are black shapes with pale eyes on a gem that keeps its colour, with arrows to the light. A hero who
    /// comes out gets the face back in a burst of light that flies to the bar. With the last one out the cloth tears down and he stands
    /// there exposed. If he strikes first, the curtains close and the dark leaps from each piece to its hero.
    /// The cloth comes from Tools/flipbooks/curtain_blender.py.
    /// </summary>
    public sealed class DarkCurtain
    {
        public const string Sheet = "flip-dark-curtain";
        const int Open = 7, Sway = 8, Tear = 16, Each = 8;

        readonly HeroesFx fx;
        FxStage S => fx.S;
        Game G => fx.G;
        static DarkCurtainTuning K => Tuning<DarkCurtainTuning>.I;
        static float Now => HeroesFx.Now;
        bool Calm => S.feel != null && S.feel.reducedMotion;
        static float Pace => CutsceneDirector.FastMode ? K.fast : 1;

        sealed class Drape { public int col; public RectTransform rt; public FlipGraphic cloth; public Image shade; public float at, swungAt = -9, side; }
        sealed class Eyes { public RectTransform rt; public Image ring; public Image[] eye = new Image[2], glow = new Image[2], arrow = new Image[2], edge = new Image[2]; public float dark, blink; }

        enum Act { None, Hang, Tear, Close }
        FxItem root; readonly List<Drape> drapes = new List<Drape>(); readonly Eyes[] eyes = new Eyes[5];
        readonly Image[] bossEye = new Image[2], bossGlow = new Image[2]; FxItem gaze; CanvasGroup boss; RectTransform bossBody;
        int waiting, held; float fallAt, leapAt = -1, actAt, gone, orphan; Act act; int told;

        /// <summary>Curtains in the picture (read by tests).</summary>
        public int Shown => root != null && act != Act.None ? drapes.Count : 0;
        /// <summary>How much this hero's piece is a shape in the dark, 0 to 1. HeroesGame.Pieces paints the face with it.</summary>
        public float Dark(int slot) => slot >= 0 && slot < 5 && eyes[slot] != null ? eyes[slot].dark : 0;
        /// <summary>Seconds from the last hero coming out to the boss breaking.</summary>
        public float BossBreaksAfter => K.bossBreaksAfter * Pace;

        public DarkCurtain(HeroesFx fx) { this.fx = fx; }

        public void Reset() { Clear(); waiting = 0; fallAt = -1; told = 0; }

        void Clear()
        {
            if (root != null && root.Alive) { root.go.SetActive(false); root.life = Mathf.Min(root.life, root.age); }
            if (gaze != null && gaze.Alive) { gaze.go.SetActive(false); gaze.life = Mathf.Min(gaze.life, gaze.age); }
            gaze = null; root = null; drapes.Clear(); act = Act.None; orphan = 0; gone = 0; for (int s = 0; s < 5; s++) eyes[s] = null; bossEye[0] = bossEye[1] = null;
            if (boss != null) boss.alpha = 1; boss = null; bossBody = null;
        }

        // ---- what the rules say

        /// <summary>Every rules event, before the other effects play it.</summary>
        public void Hear(GameEvent e)
        {
            if (e.T == "curtain")
            {
                switch (e.Str("op"))
                {
                    case "drop": waiting = e.Int("cols"); fallAt = -1; break;
                    case "out": if (root == null && waiting != 0) Fall(true); Out(e.Int("slot"), e.Int("j"), e.Int("n")); break;
                    case "in": if (act == Act.Hang) HeroesAudio.Play(SoundId.CurtainDrop, 0.6f, 1.3f); break;
                }
            }
            else if (e.T == "megabreak" && e.Bool("curtain")) Rip();
            else if (e.T == "hpiece" && e.Str("op") == "clear" && act == Act.Hang && told < 2 && Rules.CurtainsUp(G) && (G.boss.Behind >> e.Int("slot") & 1) != 0)
            {
                // said twice a fight at most: the match was a real one, the hero is still in the dark
                told++; fx.game.Say("Still in the dark. Swap heroes out sideways", 2.2f);
            }
        }

        /// <summary>A hero is out: the cloth is thrown aside, the light comes back and flies to the hero.</summary>
        void Out(int slot, int j, int left)
        {
            if (root == null || act != Act.Hang) return; var k = K; int c = Mathf.Clamp(G.team[slot].C, 0, 4); var glow = HeroesPalette.Glow(c);
            var to = j >= 0 ? HeroesFx.Cell(j) : HeroesFx.Card(slot); Drape near = null;
            foreach (var d in drapes) if (j >= 0 && (near == null || Mathf.Abs(d.col - j % 5) < Mathf.Abs(near.col - j % 5))) near = d;
            if (near != null) { near.swungAt = Now; near.side = Mathf.Sign(j % 5 - near.col); }
            HeroesAudio.Play(SoundId.HeroOut, 1, 1 + 0.12f * Mathf.Max(0, 2 - left), HeroesAudio.PanFor((to.x - 140) / 800f)); S.Shake(1);
            Fx.Glow(FxLayer.BoardFx, to, Color.Lerp(glow, Color.white, 0.35f), 360, 0.45f, 1.5f, 0.06f); Fx.Ring(FxLayer.BoardFx, to, glow, 80, 150, 0.32f, 1.1f, true);
            if (!Calm)
            {
                var edge = near != null ? new Vector2(HeroesFx.Cell(near.col).x + near.side * 100, to.y) : to;
                var rags = Rags(5); rags.angle = near != null && near.side < 0 ? 180 : 0; rags.arc = 110; rags.speedMin = 160; rags.speedMax = 520; rags.gravity = 900; rags.sizeMin = 64; rags.sizeMax = 104; Fx.Emit(FxLayer.BoardFx, edge, rags);
                Fx.Emit(FxLayer.BoardFx, to, Fx.Glints(Color.white, glow).Count(10));
            }
            Fly(to, HeroesFx.Card(slot) + new Vector2(0, -150), glow, k.fly * Pace, () => fx.CardGlow(slot, 0.6f));
            fx.Numbers.Pop("OUT!", to + new Vector2(0, j >= 0 && j < 5 ? -104 : 96), Color.Lerp(glow, Color.white, 0.6f), 74, 0.8f * Pace, 50);
        }

        /// <summary>Scraps of his robe that turn over as they fall.</summary>
        static FxBurst Rags(int n) => Fx.Shards(Color.white, Color.white).Count(n).Flip("flip-tumble-cloth", 1f);

        /// <summary>The light goes home in a bow, its ribbons waving behind it, quicker and quicker.</summary>
        void Fly(Vector2 from, Vector2 to, Color glow, float time, System.Action home)
        {
            const float Wide = 330, Head = 0.277f; var d = to - from; var side = new Vector2(-d.y, d.x).normalized * (to.x < 540 ? 1 : -1) * 90;
            Vector2 At(float q) => Vector2.Lerp(from, to, q) + side * Mathf.Sin(q * Mathf.PI);
            var it = Fx.Flip(FxLayer.Travel, "flip-rescue-light", from, Wide, time, Color.Lerp(glow, Color.white, 0.3f), 0, 1.7f, 0, true, (x, g, p) =>
            {
                float q = Ease.InQuad(p); var way = (At(Mathf.Min(1, q + 0.02f)) - At(Mathf.Min(0.98f, q))).normalized;
                x.rt.anchoredPosition = At(q) - way * Wide * Head; x.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            });
            if (it == null) Fx.Bolt(FxLayer.Travel, from, to, glow, time, 64, 60, home, FxShape.Glow, 1.6f, 9, 0.1f, true, true); else S.After(time, home, true);
        }

        /// <summary>The last hero is out: the cloth tears down and there he is.</summary>
        void Rip()
        {
            waiting = 0; if (root == null || act != Act.Hang) return; act = Act.Tear; float wait = 0.12f * Pace; actAt = Now + wait; gone = actAt + Each / K.fps.z * Pace; var r = root;
            S.After(wait, () =>
            {
                if (!r.Alive) return; HeroesAudio.Play(SoundId.CurtainTear); S.Shake(3); S.HitStop(1);
                foreach (var d in drapes)
                {
                    float x = HeroesFx.Cell(d.col).x; var points = new List<Vector2>(); for (int i = 0; i < 5; i++) points.Add(HeroesFx.Cell(i * 5 + d.col));
                    var ray = S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), new Vector2(x, FightLayout.BoardMid.y), new Vector2(420, 1500), Fx.Hdr(new Color(1f, 0.86f, 0.62f), 0.8f), FxMat.Add(1.5f), 0.55f, (it, p) => it.img.color = Fx.Hdr(new Color(1f, 0.86f, 0.62f), 0.8f * (1 - Ease.OutCubic(p))), 0, true);
                    ray.rt.SetAsFirstSibling(); if (Calm) continue;
                    var rags = Rags(10); rags.sizeMin = 70; rags.sizeMax = 130; rags.speedMin = 250; rags.speedMax = 760; Fx.EmitAt(FxLayer.BoardFx, points, rags, 10);
                }
            }, true);
            S.After(wait + 0.18f * Pace, () => { if (boss != null) boss.alpha = 1; Fx.Glow(FxLayer.Back, HeroesFx.BossHome + new Vector2(0, 80), new Color(1f, 0.88f, 0.7f), 1300, 0.7f, 1.8f); }, true);
        }

        /// <summary>Void Verdict is on its way and lands in <paramref name="land"/> seconds: the curtains close, and the dark leaps from each hidden piece to its hero.</summary>
        public void Landing(float land, IReadOnlyList<int> slots)
        {
            waiting = 0; if (root == null || act != Act.Hang) return; act = Act.Close; actAt = Now; gone = Now + land + 0.45f * Pace; held = 0; leapAt = Now + Mathf.Max(0, land - 0.24f * Pace); if (slots != null) foreach (int s in slots) held |= 1 << s; if (boss != null) boss.alpha = 1;
            HeroesAudio.Play(SoundId.CurtainDrop); if (slots == null) return; float fly = Mathf.Min(0.24f * Pace, land * 0.7f);
            foreach (int s in slots)
            {
                int j = Rules.HeroCell(G, s); var from = j >= 0 ? HeroesFx.Cell(j) : new Vector2(HeroesFx.Cell(drapes[0].col).x, HeroesFx.Cell(2).y); var to = HeroesFx.Card(s); var d = to - from; float turn = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                for (int i = 0; i < (Calm ? 1 : 4); i++)
                {
                    float late = land - fly + i * 0.025f, bow = (i - 1.5f) * 70;
                    var it = S.Sprite(FxLayer.Travel, FxTex.Get(FxShape.Smoke), from, new Vector2(420, 170), new Color(0.42f, 0.14f, 0.62f, 0.95f), FxMat.Alpha(1.2f), fly, (x, p) => { float q = Ease.InQuad(p); x.rt.anchoredPosition = Vector2.Lerp(from, to, q) + new Vector2(bow * Mathf.Sin(q * Mathf.PI), 0); }, late, true);
                    it.rt.localRotation = Quaternion.Euler(0, 0, turn);
                }
                S.After(land, () =>
                {
                    HeroesAudio.Play(SoundId.HeroHurt, 0.8f, 0.8f, HeroesAudio.PanFor(s / 4f)); fx.FlashHero(s);
                    Fx.Flip(FxLayer.Impact, "flip-shadow-burst", to, 520, 0.55f * Pace, Color.white, 0, 1.2f, 0, true); if (!Calm) Fx.Emit(FxLayer.Impact, to, Fx.Smoke(new Color(0.16f, 0.04f, 0.16f)).Count(7));
                }, true);
            }
        }

        // ---- every frame, after the events

        public void Tick(float dt)
        {
            if (S == null || G == null || G.boss == null) return;
            if (waiting != 0)
            {
                if (!Rules.CurtainsUp(G)) waiting = 0;
                // it waits for the last attack to finish, as the warning of Void Verdict does
                else if (fallAt < 0) { if (fx.Boss != null && fx.Boss.MegaOn) { fallAt = Now + K.start.x * Pace; var v = fx.Boss.View; if (v != null) { if (v.Posed) v.Player.Attack(BossPoseId.Rage, K.start.x * Pace, true, 0); else v.Key(new BossPose { dy = 26, sy = 0.04f }, K.start.x * Pace, 0.1f, 0.3f); } } }
                else if (Now >= fallAt) Fall(false);
            }
            if (root == null) return;
            orphan = act == Act.Hang && (!Rules.CurtainsUp(G) || G.over) ? orphan + dt : 0; if (orphan > 0.4f) { act = Act.Close; held = 0; actAt = Now; gone = Now + 0.45f; if (boss != null) boss.alpha = 1; }
            if (act != Act.Hang && Now >= gone) { Clear(); return; }
            Draw(dt);
        }

        void Fall(bool atOnce)
        {
            int cols = waiting; Clear(); waiting = 0; act = Act.Hang; var k = K; actAt = Now; int n = 0;
            root = S.Group(FxLayer.BoardFx, FightLayout.BoardMid, 99999f, null, 0, true); root.go.name = "DarkCurtain"; fx.game.UnderBanner(root.rt);
            for (int c = 0; c < 5; c++)
            {
                if ((cols >> c & 1) == 0) continue;
                var go = new GameObject("curtain" + c, typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.SetParent(root.rt, false); rt.anchoredPosition = new Vector2((c - 2) * 200, 0); rt.sizeDelta = Vector2.zero;
                var d = new Drape { col = c, rt = rt, at = atOnce || Calm ? -9 : Now + n * k.start.y * Pace }; d.shade = Kid(rt, FxShape.Square, Vector2.zero, new Vector2(196, FightLayout.BoardHeight), null);
                d.cloth = Abilities.ElementFx.Part(rt, Sheet, k.width, 1); if (d.cloth != null) { d.cloth.Set(FxArt.Tex(Sheet), FxArt.Flip(Sheet), false, false); d.cloth.Rate = 1; d.cloth.rectTransform.pivot = new Vector2(0.5f, 1); d.cloth.rectTransform.anchoredPosition = new Vector2(0, (FightLayout.BoardHeight - 1000) / 2 + k.width / FxArt.Aspect(Sheet) / 2 - k.down); }
                drapes.Add(d); int late = n++; if (!atOnce) S.After(late * k.start.y * Pace, () => { HeroesAudio.Play(SoundId.CurtainDrop, 1 - 0.06f * late, 1, HeroesAudio.PanFor(d.col / 4f)); S.Shake(1); }, true);
            }
            for (int s = 0; s < 5; s++)
            {
                var go = new GameObject("eyes" + s, typeof(RectTransform)); var e = eyes[s] = new Eyes { rt = (RectTransform)go.transform, blink = Now + Fx.Rand(1f, 3.5f) }; e.rt.SetParent(root.rt, false); e.rt.sizeDelta = Vector2.zero; e.ring = Kid(e.rt, FxShape.Ring, Vector2.zero, Vector2.one * k.ring, null);
                for (int i = 0; i < 2; i++)
                {
                    float x = i == 0 ? -1 : 1; e.glow[i] = Kid(e.rt, FxShape.Glow, new Vector2(x * k.eyeAt.x, k.eyeAt.y), new Vector2(70, 48), FxMat.Add(1.2f));
                    e.eye[i] = Kid(e.rt, FxShape.Dot, new Vector2(x * k.eyeAt.x, k.eyeAt.y), k.eyeSize, null); e.eye[i].rectTransform.localRotation = Quaternion.Euler(0, 0, x * 14);
                    e.edge[i] = Kid(e.rt, FxShape.Chevron, Vector2.zero, Vector2.one * (k.arrow.x + 20), FxMat.Alpha(1)); e.arrow[i] = Kid(e.rt, FxShape.Chevron, Vector2.zero, Vector2.one * k.arrow.x, FxMat.Alpha(1.3f));
                    e.edge[i].rectTransform.localRotation = e.arrow[i].rectTransform.localRotation = Quaternion.Euler(0, 0, x > 0 ? 90 : -90);
                }
            }
            if (fx.Boss != null && fx.Boss.View != null && fx.Boss.View.body != null)
            {
                bossBody = fx.Boss.View.body; boss = bossBody.GetComponent<CanvasGroup>(); if (boss == null) boss = bossBody.gameObject.AddComponent<CanvasGroup>();
                gaze = S.Group(FxLayer.BoardFx, HeroesFx.BossHome, 99999f, null, 0, true); gaze.go.name = "TyrantEyes"; gaze.rt.SetAsLastSibling();
                for (int i = 0; i < 2; i++) { bossEye[i] = Kid(gaze.rt, FxShape.Dot, Vector2.zero, k.bossEyeSize, FxMat.Alpha(1.5f)); bossGlow[i] = Kid(gaze.rt, FxShape.Glow, Vector2.zero, k.bossEyeSize * 2.6f, FxMat.Add(1.4f)); bossEye[i].rectTransform.localRotation = Quaternion.Euler(0, 0, i == 0 ? -14 : 14); }
            }
            if (!atOnce) fx.game.Say("Pull your heroes out of the dark!", 2.2f);
        }

        static Image Kid(RectTransform parent, FxShape shape, Vector2 at, Vector2 size, Material m)
        {
            var go = new GameObject(shape.ToString(), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(parent, false); r.anchoredPosition = at; r.sizeDelta = size;
            var im = go.GetComponent<Image>(); im.sprite = FxTex.Get(shape); if (m != null) im.material = m; im.raycastTarget = false; im.color = Color.clear; return im;
        }

        void Draw(float dt)
        {
            var k = K; bool calm = Calm, hang = act == Act.Hang, last = G.boss.Timer <= 1; float t = Now - actAt, closing = act == Act.Close ? Mathf.Clamp01((gone - Now) / (0.4f * Pace)) : 1;
            foreach (var d in drapes)
            {
                float f, solid = 1, dark; float age = Now - d.at;
                if (act == Act.Tear) { f = t < 0 ? Sway : Tear + Mathf.Min(Each - 1, t * k.fps.z / Pace); if (calm && t >= 0) { f = Sway; solid = 1 - Mathf.Clamp01(t / 0.3f); } dark = t < 0 ? 1 : 1 - Mathf.Clamp01(t / 0.15f); }
                // it closes: back to the thick frames, and after the blow it runs up again
                else if (act == Act.Close) { f = closing >= 1 ? 4 : calm ? 4 : 4 * closing; if (calm) solid = closing; dark = closing; }
                else if (age < Open / (k.fps.x / Pace)) { f = Mathf.Max(0, age * k.fps.x / Pace); solid = age < 0 ? 0 : 1; dark = Mathf.Clamp01(age * 3 / Pace); }
                else { f = calm ? Sway : Sway + Mathf.PingPong(Mathf.Max(0, age - Open / (k.fps.x / Pace)) * k.fps.y * (last ? 1.6f : 1), Each - 1); dark = 1; }
                float q = (Now - d.swungAt) / k.swing.y, swing = q < 1 && !calm ? Mathf.Sin(q * Mathf.PI * 2.5f) * (1 - q) : 0;
                if (d.cloth != null) { d.cloth.Show(f); d.cloth.color = new Color(1, 1, 1, solid); d.cloth.rectTransform.localRotation = Quaternion.Euler(0, 0, d.side * swing * k.swing.x / 11f); d.cloth.rectTransform.localScale = new Vector3(1 - 0.10f * Mathf.Abs(swing), k.tall * FightLayout.BoardHeight / 1000, 1); }
                d.shade.color = new Color(0.03f, 0.0f, 0.05f, k.shade * dark * solid);
            }
            bool leaps = act == Act.Close && Now < leapAt; int behind = hang ? G.boss.Behind : leaps ? held : 0;
            for (int s = 0; s < 5; s++)
            {
                var e = eyes[s]; int j = Rules.HeroCell(G, s); int c = j >= 0 ? j % 5 : -1; bool inside = (hang || leaps) && (behind >> s & 1) != 0 && j >= 0; Drape over = null; foreach (var d in drapes) if (d.col == c) over = d;
                // the face goes dark when the cloth has come down as far as its row
                bool covered = inside && over != null && (over.at < 0 || (Now - over.at) * k.fps.x / Pace > 1.2f + 0.6f * (j / 5));
                e.dark = Mathf.MoveTowards(e.dark, covered ? 1 : 0, dt / (covered ? 0.16f : 0.10f));
                bool show = j >= 0 && e.dark > 0; if (e.rt.gameObject.activeSelf != show) e.rt.gameObject.SetActive(show); if (!show) continue;
                e.rt.anchoredPosition = HeroesFx.Cell(j) - FightLayout.BoardMid + fx.Board.Offset(j);
                if (Now > e.blink + 0.16f) e.blink = Now + Fx.Rand(1.4f, 4f); float lid = calm ? 1 : Now > e.blink ? 0.12f : 1;
                float beat = calm ? 0.6f : 0.5f + 0.5f * Mathf.Sin(Now * (last ? 9 : 4)), look = calm ? 0 : 3 * Mathf.Sin(Now * 0.9f + s * 2);
                var gem = Color.Lerp(HeroesPalette.Core(G.team[s].C), HeroesPalette.Glow(G.team[s].C), 0.3f); gem.a = e.dark * (0.8f + 0.2f * beat); e.ring.color = gem;   // the gem keeps its colour in the dark
                for (int i = 0; i < 2; i++)
                {
                    float x = i == 0 ? -1 : 1; e.eye[i].rectTransform.localScale = leaps ? new Vector3(1.35f, 1.5f, 1) : new Vector3(1, lid, 1); e.eye[i].rectTransform.anchoredPosition = new Vector2(x * k.eyeAt.x + look, k.eyeAt.y);
                    var col = k.eyes; col.a = e.dark; e.eye[i].color = col; e.glow[i].color = Fx.Hdr(new Color(0.75f, 0.72f, 1f), 0.5f * e.dark * lid); e.glow[i].rectTransform.anchoredPosition = e.eye[i].rectTransform.anchoredPosition;
                    // an arrow only where that swap can be made
                    int b = j + (int)x; bool can = c + (int)x >= 0 && c + (int)x < 5 && (G.boss.Curtain >> c + (int)x & 1) == 0 && !Rules.FixedCell(G, j) && !Rules.FixedCell(G, b) && G.res == null && covered && hang && fx.Board.Offset(j) == Vector2.zero;
                    float on = can ? e.dark * (0.72f + 0.28f * beat) : 0; var at = new Vector2(x * (k.arrow.y + (calm ? 0 : 9 * beat)), 0);
                    e.arrow[i].rectTransform.anchoredPosition = e.edge[i].rectTransform.anchoredPosition = at; e.arrow[i].color = new Color(1f, 0.93f, 0.72f, on); e.edge[i].color = new Color(0.06f, 0.01f, 0.06f, 0.95f * on);
                }
            }
            if (boss == null) return; float fade = Mathf.Clamp01((Now - actAt) / (0.5f * Pace));
            if (hang) boss.alpha = Mathf.Lerp(1, k.ghost, fade);
            for (int i = 0; i < 2; i++)
            {
                if (bossEye[i] == null) continue; float side = i == 0 ? -1 : 1, open = calm ? 1 : Mathf.Repeat(Now, 3.7f) < 0.14f ? 0.1f : 1;
                bossEye[i].rectTransform.anchoredPosition = k.bossEyes + new Vector2(side * k.bossEyeGap + (calm ? 0 : 4 * Mathf.Sin(Now * 0.8f)), 0); bossEye[i].rectTransform.localScale = new Vector3(1, open, 1);
                bossEye[i].color = new Color(1f, 0.72f, 0.84f, hang ? fade : 0); bossGlow[i].color = Fx.Hdr(new Color(1f, 0.25f, 0.55f), hang ? 0.7f * fade : 0); bossGlow[i].rectTransform.anchoredPosition = bossEye[i].rectTransform.anchoredPosition;
            }
        }
    }
}

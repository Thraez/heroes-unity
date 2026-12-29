using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The painted poses in the hero row: <see cref="PosePlayer"/> picks the pose, this puts it on the figure. A hero whose
    /// poses are not there (<see cref="HeroPoseArt"/>) has no player, and keeps the old figure, breath and lean.
    /// </summary>
    public sealed partial class HeroesGame
    {
        float overFor; bool posesTrimmed; int chainLink; float cheerFor;

        /// <summary>The pose hero <paramref name="slot"/> shows now, or null for a hero without poses.</summary>
        public HeroPose? HeroPoseNow(int slot) => Posed(slot, out var v) ? v.player.Pose : (HeroPose?)null;

        /// <summary>True when the hero in this slot has painted poses.</summary>
        public bool HeroPosed(int slot) => Posed(slot, out _);

        /// <summary>After a win: real seconds since the team started to cheer, 0 while the boss still falls and while leftover specials go
        /// off (Leftovers), so the results wait for the last of them. The cheer itself goes on. Below 0 when no standing hero has the pose.</summary>
        public float CheerTime
        {
            get
            {
                if (g == null || !g.over || !g.won) return -1;
                if (Director != null && Director.Left.Playing) return 0;
                for (int i = 0; i < heroes.Length; i++) if (Posed(i, out _) && i < g.team.Length && g.team[i].Hp > 0) return cheerFor;
                return -1;
            }
        }

        bool Posed(int slot, out HeroView v) { v = slot >= 0 && slot < heroes.Length ? heroes[slot] : null; return v != null && v.player != null; }

        /// <summary>The height a hero's base figure is drawn at, play pixels, whatever pose or prop makes its picture bigger.</summary>
        public float HeroFigureHeight(int slot) => slot >= 0 && slot < heroes.Length && heroes[slot] != null ? heroes[slot].figHeight : 0;

        /// <summary>
        /// Where the prop's tip is in the strike pose, play pixels, worked out from the data: the effects ask for it just
        /// before the row shows the pose. It stays on the screen. False for a hero without poses.
        /// </summary>
        public bool HeroStrikeTip(int slot, out Vector2 at)
        {
            if (!HeroTip(slot, HeroPose.Strike, out at)) return false;
            var k = Tuning<HeroPoseTuning>.I; at.x = Mathf.Clamp(at.x, k.launchEdge, W - k.launchEdge); return true;
        }

        /// <summary>Where the prop's tip is on this frame if the hero shows pose <paramref name="p"/>, of a cast or of a match, play pixels. False for a hero without poses.</summary>
        public bool HeroTip(int slot, HeroPose p, out Vector2 at, bool cast = true)
        {
            at = default; if (!Posed(slot, out var v)) return false;
            var k = Tuning<HeroPoseTuning>.I; at = PosePoint(slot, v, p, cast, k);
            // where the painted hand really is on this frame: the camera has pushed in and the pose stretches, so the place at rest
            // was about 150 px under Sola's raised hand, on Wren beside her
            var pt = v.look.At(p); var s = Director != null ? Director.S : null;
            if (pt != null && s != null && v.figure != null)
            {
                float more = (cast ? CastShift(slot, v, k) - v.castX : PoseShift(slot, v, p, k, out _)) - v.figShift;
                var local = new Vector2(pt.tip.x - k.hips.x, k.hips.y - pt.tip.y) * (v.poseU * pt.scale) + new Vector2(more, 0);
                at = s.Layer(FxLayer.Impact).InverseTransformPoint(v.figure.rectTransform.TransformPoint(local));
            }
            return true;
        }

        /// <summary>Where the prop's tip is in the picture this hero shows on this very frame, play pixels. False for a hero without poses.</summary>
        public bool HeroTipNow(int slot, out Vector2 at)
        {
            at = default; if (!Posed(slot, out var v) || v.shown == null || Director == null) return false;
            var k = Tuning<HeroPoseTuning>.I; var pt = v.look.At(v.shown.Value); if (pt == null) return false;
            at = Director.S.Layer(FxLayer.Impact).InverseTransformPoint(v.figure.rectTransform.TransformPoint(new Vector2(pt.tip.x - k.hips.x, k.hips.y - pt.tip.y) * (v.poseU * pt.scale)));
            return true;
        }

        /// <summary>Seconds until the strike of the last match this hero was told of, or -1 when it has none waiting.</summary>
        public float HeroStrikeIn(int slot) => Posed(slot, out var v) ? v.player.StrikeIn : -1;

        /// <summary>A match of this hero's colour: it strikes just after the match's light has landed on its prop.</summary>
        static float MatchDelay(HeroStageTuning k) { var f = Tuning<HeroesFxTuning>.I; return f.orbViaCard ? f.orbDelay + f.orbToCard + Tuning<HeroPoseTuning>.I.strikeAfter : k.leanDelay; }

        /// <summary>A boss hit on this hero (HeroesFx.CardHitBlocked): 0 light, 1 normal, 2 heavy.</summary>
        public void HeroHurt(int slot, int weight, bool shielded)
        {
            if (!Posed(slot, out var v)) return;
            var f = Tuning<HeroPoseTuning>.I.hurtForce;
            v.player.Hurt(weight <= 0 ? f.x : weight == 1 ? f.y : f.z, shielded || weight <= 0);
        }

        /// <summary>Loads the poses of the fight's team and frees the last team's. Every figure shows its library picture when this runs.</summary>
        void LoadPoses()
        {
            var slugs = new HashSet<string>(); foreach (var h in g.team) slugs.Add(HeroArtLibrary.Slug(h.Name));
            HeroPoseArt.Keep(slugs); chainLink = 0; cheerFor = 0; overFor = 0; posesTrimmed = false;
        }

        /// <summary>Gives the figure in slot <paramref name="i"/> its hero's poses. Call it after FitFigure, which places the library figure they are lined up with.</summary>
        void SeatPoses(int i, HeroView v, HeroStageTuning k, bool fresh)
        {
            var pk = Tuning<HeroPoseTuning>.I; string name = g.team[i].Name, slug = HeroArtLibrary.Slug(name);
            v.look = v.artFigure && HeroPoseArt.Has(slug) ? HeroPoseLook.Find(slug) : null; v.shown = null; v.shownCast = false; v.behind = v.casting = false; v.castK = v.castX = v.figShift = 0;
            if (v.look == null) { v.player = null; return; }
            if (v.player == null) { v.player = new PosePlayer { phase = i * 0.37f }; fresh = true; }
            v.player.m = pk.motion; v.player.hasIdleB = v.look.idleB; v.player.hasStrike2 = v.look.At(HeroPose.Strike2) != null;
            if (fresh) v.player.Reset();
            var fr = v.figure.rectTransform; Vector2 size = fr.sizeDelta, at = fr.anchoredPosition;
            // play pixels for one pixel of the library figure, then the place of the canvas's hips in the pose box
            float shownPx = pk.figureHeight * Mathf.Clamp(k.CropFor(name), 0.2f, 1f), u = size.y / shownPx;
            v.hipAt = new Vector2(at.x - size.x * 0.5f + v.look.hip.x * u, at.y + (shownPx - v.look.hip.y) * u);
            v.poseU = u / Mathf.Max(0.01f, v.look.scale);
            ShowPose(i, v, v.player.Pose, v.player.Act == PoseAct.Cast, pk);
        }

        /// <summary>How far a caster stands from its place for the whole cast: the strike's own move, and far enough in from the
        /// sides that the prop stays in view from the deepest coil to the last strike.</summary>
        static float CastShift(int slot, HeroView v, HeroPoseTuning k)
        {
            HeroPoseLook.Point strike = v.look.At(HeroPose.Strike), coil = v.look.At(HeroPose.Windup); if (strike == null) return 0;
            float at = FightLayout.Col(slot) + v.hipAt.x, hit = at + (strike.tip.x - k.hips.x) * v.poseU * strike.scale;
            float wind = coil == null ? at : at + (coil.tip.x - k.hips.x - k.motion.coilBack) * v.poseU * coil.scale;
            var through = v.look.At(HeroPose.Strike2); float last = through == null ? at : at + (through.tip.x - k.hips.x + PosePlayer.Strike2Push) * v.poseU * through.scale;
            float shift = slot < N - 1 ? strike.shift : 0;
            float left = k.castEdge.x - Mathf.Min(hit, wind, last - k.castShake), right = W - k.castEdge.x - Mathf.Max(hit, wind, last + k.castShake);   // no less than left, no more than right
            return Mathf.Clamp(Mathf.Min(Mathf.Max(shift, left), right), -k.castEdge.y, k.castEdge.y);
        }

        /// <summary>The slot whose figure with painted poses is casting now, from its windup on, or -1.</summary>
        int PoseCaster { get { var s = Director.Cine != null ? Director.Cine.Shot : null; return s != null && Posed(s.slot, out var v) && v.player.Act == PoseAct.Cast ? s.slot : -1; } }

        /// <summary>How far hero <paramref name="i"/> stands aside for a caster beside it, play pixels; it eases there and back.</summary>
        float StepAside(int i, HeroView v)
        {
            var k = Tuning<HeroPoseTuning>.I; int c = ReducedMotion ? -1 : PoseCaster, d = i - c; float to = 0;
            if (c >= 0 && Mathf.Abs(d) >= 1 && Mathf.Abs(d) <= 2 && heroes[c].player.Pose != HeroPose.Follow)
            {
                float own = CastShift(c, heroes[c], k); to = k.stepAside.x + (own * d > 0 ? Mathf.Abs(own) * k.stepAside.y : 0);
                to = Mathf.Min(to, k.stepAside.z) * (Mathf.Abs(d) == 2 ? k.stepAside.w : 1) * Mathf.Sign(d);
            }
            if (ReducedMotion) return v.aside = 0;
            return v.aside = Mathf.MoveTowards(v.aside, to, k.stepAside.z / Mathf.Max(0.01f, k.castMove) * FxClock.RealDt);
        }

        /// <summary>Sideways move of a match pose in this slot: the look's own, and in from the side of the screen when a strike's tip would leave it.</summary>
        static float PoseShift(int slot, HeroView v, HeroPose p, HeroPoseTuning k, out bool edge)
        {
            edge = false; if (slot == 0 || (p != HeroPose.Strike && p != HeroPose.Strike2 && p != HeroPose.Follow)) return 0;
            var pt = v.look.At(HeroPose.Strike); if (pt == null) return 0;
            float shift = slot < N - 1 ? pt.shift : 0;
            float over = FightLayout.Col(slot) + v.hipAt.x + shift + (pt.tip.x - k.hips.x) * v.poseU * pt.scale - (W - k.edge);
            if (over > 0) { edge = true; shift = Mathf.Max(shift - over, -k.edgeMost); }
            return p != HeroPose.Follow ? shift : shift * 0.5f;   // the follow-through is half way back
        }

        /// <summary>The prop's tip in a pose, play pixels, with the hero standing at rest in its slot.</summary>
        static Vector2 PosePoint(int slot, HeroView v, HeroPose p, bool cast, HeroPoseTuning k)
        {
            var pt = v.look.At(p) ?? v.look.At(HeroPose.Base); float u = v.poseU * pt.scale;
            return new Vector2(FightLayout.Col(slot) + v.hipAt.x + (cast ? CastShift(slot, v, k) : PoseShift(slot, v, p, k, out _)) + (pt.tip.x - k.hips.x) * u, Tuning<HeroStageTuning>.I.hipLine + v.hipAt.y + (k.hips.y - pt.tip.y) * u);
        }

        /// <summary>Puts a pose on the figure, its flash and its ready rim: the picture, its size, and the hips on their point.</summary>
        void ShowPose(int slot, HeroView v, HeroPose p, bool cast, HeroPoseTuning k)
        {
            if (v.shown == p && v.shownCast == cast) return;
            v.shown = p; v.shownCast = cast;
            string slug = v.look.slug; if (!HeroPoseArt.Loaded(slug, p)) p = HeroPose.Base;
            var pt = v.look.At(p); var sp = HeroPoseArt.Get(slug, p); float u = v.poseU * (pt != null ? pt.scale : 1);
            // a caster moves as a whole (PoseHero), so its figure keeps one place from the windup to the follow-through
            v.behind = false; float shift = v.figShift = cast ? 0 : PoseShift(slot, v, p, k, out v.behind);
            if (!cast && v.look.wideStrike && (p == HeroPose.Strike || p == HeroPose.Strike2)) v.behind = true;
            foreach (var im in new[] { v.figure, v.flash, v.silhouette })
            {
                im.sprite = sp; var rt = im.rectTransform;
                rt.pivot = new Vector2(k.hips.x / k.canvas.x, 1 - k.hips.y / k.canvas.y); rt.sizeDelta = k.canvas * u; rt.anchoredPosition = v.hipAt + new Vector2(shift, 0);
            }
        }

        /// <summary>One frame of a hero with poses: feeds its player, shows the pose, and moves the pose box (RefreshHero has placed the hero itself).</summary>
        void PoseHero(int i, HeroView v, bool down, float dk, float wk, HeroStageTuning k)
        {
            var pk = Tuning<HeroPoseTuning>.I; var p = v.player; var shot = Director.Cine != null ? Director.Cine.Shot : null;
            p.m = pk.motion; p.calm = ReducedMotion; p.fast = CutsceneDirector.FastMode; p.chainLink = chainLink; p.chainOver = g.res == null;
            if (shot != null && shot.slot == i) p.Cast(shot, shot.t, PoseRelease(shot.kind), shot.impacted, FxClock.Stopped, shot.Real(shot.t, PoseRelease(shot.kind))); else p.Cast(null, 0, 0, false, false);
            if (g.over && g.won && !down && Director.Boss != null && Director.Boss.Dead) p.Cheer(pk.cheer.x + pk.cheer.y * i);
            p.Step(FxClock.Dt, down);
            ShowPose(i, v, p.Pose, p.Act == PoseAct.Cast, pk);
            bool casting = p.Act == PoseAct.Cast;
            if (casting) v.castTo = CastShift(i, v, pk);
            v.castK = p.calm ? (casting ? 1 : 0) : Mathf.MoveTowards(v.castK, casting ? 1 : 0, FxClock.RealDt / Mathf.Max(0.01f, pk.castMove));
            v.castX = v.castTo * Mathf.SmoothStep(0, 1, v.castK); v.casting = casting || (v.castK > 0.02f && Mathf.Abs(v.castX) > 4);

            float u = v.poseU, breath = 0;
            if (!p.calm && (p.Act == PoseAct.Idle || p.Act == PoseAct.Cheer))
            {
                // the same pace and phase as the heroes without poses, so the row breathes as one crowd
                float per = Mathf.Max(0.5f, k.breathe.y * (1f + k.breatheSpread * (Mathf.Repeat(i * 0.618f, 1f) - 0.5f)));
                breath = Mathf.Sin(2f * Mathf.PI * (hudClock / per + i * 0.37f));
            }
            float size = Mathf.Lerp(1f, pk.down.x, dk), wound = down ? 0 : wk;
            float y = Mathf.Min(pk.liftMost, p.Y * u + pk.breath.y * breath) - k.woundPose.x * wound - pk.down.y * dk;
            v.pose.anchoredPosition = new Vector2(k.clipWidth * 0.5f + p.X * u + v.castX + v.aside, y);
            float tilt = down || p.calm ? 0 : Director.CardTilt(i) + (i >= 2 ? -1f : 1f) * k.woundPose.y * wound;
            v.pose.localRotation = Quaternion.Euler(0, 0, tilt - p.Lean);
            v.pose.localScale = new Vector3(size * p.SX, size * p.SY * (1 + pk.breath.x * breath), 1);
            // the lit copy of a caster is put on it now, so the two never show two poses or two sizes on one frame
            if (shot != null && shot.slot == i) shot.followRow?.Invoke();
            if (p.Struck && !p.calm) StrikeSmear(i, v, p, pk);
            if (p.Landed && !p.calm) Thud(i, v, pk);
        }

        /// <summary>A fallen hero lands: dust rolls out along the ledge to both sides and the screen takes a small knock.</summary>
        void Thud(int i, HeroView v, HeroPoseTuning k)
        {
            var at = new Vector2(FightLayout.Col(i) + v.hipAt.x, FightLayout.Feet(i).y + 14); var c = k.dust; int count = Mathf.RoundToInt(k.dustCount * (v.player.fast ? 0.5f : 1));
            foreach (float way in new[] { 0f, 180f })
            {
                var b = Heroes.VFX.Fx.Smoke(c).Count(count); b.arc = 36; b.angle = way == 0 ? 12 : 168; b.radius = 26; b.lifeMin = 0.35f; b.lifeMax = 0.6f;
                b.speedMin = 90; b.speedMax = 260; b.sizeMin = 34; b.sizeMax = 70; b.gravity = -30; b.Settle(3);
                Heroes.VFX.Fx.Emit(FxLayer.Impact, at, b);
            }
            Director.S.Shake(k.thudShake, Vector2.down);
        }

        /// <summary>The story time a kind's attack leaves the row: the moment its storyboard asks for the launch point.</summary>
        public static float PoseRelease(string kind) => kind == "healx" ? Tuning<HealXTuning>.I.bladeFrom : kind == "shield" ? Tuning<ShieldTuning>.I.slabFrom : kind == "gate" ? Abilities.GateSlam.Fall : 0.62f;

        /// <summary>The smear from the coil to the strike in the hero's colour, with a few sparks off the tip.</summary>
        void StrikeSmear(int i, HeroView v, PosePlayer p, HeroPoseTuning k)
        {
            bool cast = p.Act == PoseAct.Cast; float power = cast ? 1 : p.Power; int c = g.team[i].C;
            Color hot = HeroesPalette.Core(c), glow = HeroesPalette.Glow(c);
            HeroTip(i, HeroPose.Windup, out var from, cast); HeroTip(i, HeroPose.Strike, out var to, cast); var mid = (from + to) / 2;
            var hip = new Vector2(FightLayout.Col(i) + v.hipAt.x + v.castX, Tuning<HeroStageTuning>.I.hipLine + v.hipAt.y);
            float bow = v.look.smear == HeroPoseLook.Smear.Straight ? 0 : k.smearBow, width = (cast ? k.smearWidth.y : k.smearWidth.x) * power, life = cast ? k.smearLife.y : k.smearLife.x;
            PoseSmear.Play(Director, cast, from, mid + (mid - hip).normalized * Vector2.Distance(from, to) * bow, to, width, k.smearAlpha, life, hot, glow);
            float big = cast ? 1.6f : power;
            if (v.look.smear == HeroPoseLook.Smear.Ground)
                Director.BehindFigures(Heroes.VFX.Fx.Ring(FxLayer.Impact, new Vector2(to.x, FightLayout.Feet(i).y + 12), glow, 40, 120 * big, 0.26f, 1.6f, true, 0, 0.3f));
            int count = Mathf.RoundToInt((cast ? k.sparks.y : k.sparks.x * power) * (p.fast ? 0.5f : 1f)); if (count <= 0) return;
            to.x = Mathf.Min(to.x, W - 6);
            var b = Heroes.VFX.Fx.Sparks(hot, glow).Count(count);
            b.lifeMin = 0.16f; b.lifeMax = 0.32f; b.speedMin = 120; b.speedMax = cast ? 520 : 340; b.sizeMin = 5; b.sizeMax = 12;
            if (cast) b.Settle(4);   // a plain strike comes with every match, so its sparks stay on the tip
            Heroes.VFX.Fx.Emit(FxLayer.Impact, to, b);
        }

        /// <summary>Two heroes swapped places: their figures go with them, each keeping its pose and how far it has sunk or sagged.</summary>
        void SwapFigures(int a, int b)
        {
            if (a == b || a < 0 || b < 0 || a >= heroes.Length || b >= heroes.Length || heroes[a] == null || heroes[b] == null) return;
            HeroView x = heroes[a], y = heroes[b]; var k = Tuning<HeroStageTuning>.I;
            (x.player, y.player) = (y.player, x.player);
            (x.downK, y.downK) = (y.downK, x.downK); (x.woundK, y.woundK) = (y.woundK, x.woundK); (x.lastHp, y.lastHp) = (y.lastHp, x.lastHp);
            (x.hurtT, y.hurtT) = (y.hurtT, x.hurtT); (x.hitAge, y.hitAge) = (y.hitAge, x.hitAge); (x.bigHit, y.bigHit) = (y.bigHit, x.bigHit);
            (x.wasReady, y.wasReady) = (y.wasReady, x.wasReady); (x.readyAt, y.readyAt) = (y.readyAt, x.readyAt); (x.propK, y.propK) = (y.propK, x.propK);
            foreach (int i in new[] { a, b }) { float prop = heroes[i].propK; DressHero(i, heroes[i], k); SeatPoses(i, heroes[i], k, false); heroes[i].propK = prop; heroes[i].segCount = -1; heroes[i].leanAt = -1; }
            OrderHeroes();
        }

        /// <summary>A while after the fight the poses nobody shows are freed; the next fight loads them again.</summary>
        void TrimPoses()
        {
            if (g.over && g.won && Director.Boss != null && Director.Boss.Dead) cheerFor += FxClock.RealDt;
            if (!g.over || posesTrimmed) return;
            overFor += FxClock.RealDt; if (overFor < 6f || (Director.Cine != null && Director.Cine.Active)) return;
            posesTrimmed = true;
            foreach (var v in heroes) if (v != null && v.player != null) HeroPoseArt.Trim(v.look.slug, v.player.Pose);
        }
    }
}

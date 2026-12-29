using System;

namespace Heroes.Presentation
{
    /// <summary>The painted poses of a hero in the row, one file each in Resources/Poses/&lt;slug&gt;.</summary>
    public enum HeroPose { Base, IdleB, Windup, Strike, Follow, Hurt, Down, Cheer, Strike2 }

    /// <summary>What a hero in the row is doing now, the weakest first: a stronger one covers a weaker one.</summary>
    public enum PoseAct { Idle, Cheer, Attack, Hurt, Cast, Down }

    /// <summary>The lengths and sizes of the pose motion. Seconds of the effect clock, pixels of the painted canvas (1536 wide), degrees.</summary>
    [Serializable]
    public sealed class PoseMotion
    {
        /// <summary>Seconds the windup shows before a match attack lands (3 frames at 30 fps).</summary>
        public float windup = 0.1f;
        /// <summary>Seconds the strike holds in a match attack.</summary>
        public float strike = 0.1f;
        /// <summary>The least seconds between two strikes of one hero, so a long chain stays calm.</summary>
        public float chainGap = 0.35f;
        /// <summary>Seconds the damped bounce back into the base pose takes.</summary>
        public float settle = 0.4f;
        /// <summary>Story seconds before the release the coiled figure stretches.</summary>
        public float stretch = 0.02f;
        /// <summary>The same in real seconds, for a cast that says how long it still has (1 frame at 30 fps): the last thing before the strike.</summary>
        public float stretchLast = 0.034f;
        /// <summary>Real seconds before that in which the coil sinks to its deepest: the part the row shows once the band is shut.</summary>
        public float deepen = 0.13f;
        /// <summary>The deepest coil: how far it draws back, the share of its height it loses, and how far it leans back.</summary>
        public float coilBack = 85, coilSink = 0.085f, coilLean = 7;
        /// <summary>Story seconds at the start of a cast the base dips before the windup.</summary>
        public float dip = 0.06f;
        /// <summary>Seconds of the follow-through after a cast's hit.</summary>
        public float follow = 0.34f;
        /// <summary>Seconds a cast's strike stays after its hit, the hit-stop not counted (2 to 3 frames at 30 fps).</summary>
        public float holdHit = 0.08f;
        /// <summary>Seconds the second strike shows, for a hero who has one: in a cast from the end of the hit-stop, in a match after the strike.</summary>
        public float strike2 = 0.1f;
        /// <summary>The longest a cast's strike waits for its hit, in seconds.</summary>
        public float holdMost = 1.4f;
        /// <summary>Seconds the hurt pose shows on a hit, and on a light or shielded one.</summary>
        public float hurt = 0.42f, flinch = 0.2f;
        /// <summary>Sideways shake of a hit, and its push back.</summary>
        public float shake = 26, push = 40;
        /// <summary>Seconds a fallen hero drops before it lands (4 frames at 30 fps), how far it sinks and leans on the way, and how flat it lands, as a share of its height.</summary>
        public float drop = 0.13f, dropSink = 110, dropLean = 9, dropSquash = 0.12f;
        /// <summary>Seconds a revived hero takes to rise, and how far below its place it comes from.</summary>
        public float rise = 0.2f, riseFrom = 120;
        /// <summary>The last link of a chain of this many or more follows through: for how long, and how long its strike waits to learn that the chain is over.</summary>
        public int lastLink = 3; public float lastFollow = 0.16f, lastHold = 0.3f;
        /// <summary>The cheer: hop height, seconds of one hop and how many before the hero stands and holds it.</summary>
        public float hop = 60, hopTime = 0.36f; public int hops = 3;
        /// <summary>Seconds between two changes of the base and the second idle pose, where a hero has one that does not jump.</summary>
        public float idleEvery = 3.1f;
        /// <summary>Length of holds and settles with Fast effects on.</summary>
        public float fast = 0.6f;
    }

    /// <summary>
    /// Picks the pose of one hero in the row and the small move that goes with it. No Unity in here, so the order of the
    /// acts and the limit in a chain can be tested on their own. A covered act still runs, so it never plays late.
    /// Poses snap: only squash, stretch and a short push carry the eye from one to the next.
    /// </summary>
    public sealed class PosePlayer
    {
        public PoseMotion m = new PoseMotion();
        /// <summary>Reduced motion: poses change, nothing moves. Fast effects: shorter holds.</summary>
        public bool calm, fast;
        /// <summary>The second idle pose may be used.</summary>
        public bool hasIdleB;
        /// <summary>The hero has a second strike pose: the arm has come through, right after the hit.</summary>
        public bool hasStrike2;
        /// <summary>Where in the idle swap this hero starts, as a share of one change, so a row never swaps together.</summary>
        public float phase;

        /// <summary>The newest link of the chain on the board, whoever made it, and whether the board has come to rest since.</summary>
        public int chainLink; public bool chainOver;

        // ---- what to show
        public HeroPose Pose { get; private set; }
        public PoseAct Act { get; private set; }
        /// <summary>Move in painted pixels, size, and degrees to the right.</summary>
        public float X { get; private set; }
        public float Y { get; private set; }
        public float SX { get; private set; } = 1;
        public float SY { get; private set; } = 1;
        public float Lean { get; private set; }
        /// <summary>True on the step a strike shows first: the smear starts here. <see cref="Power"/> is its size, 1 for a plain match.</summary>
        public bool Struck { get; private set; }
        public float Power { get; private set; }

        /// <summary>True on the step a falling hero lands.</summary>
        public bool Landed { get; private set; }

        double now; float idleT;
        bool down; float downAge, riseAge = -1;
        // cast
        object cast; enum Stage { None, Coil, Strike, Strike2, Follow }
        Stage stage; float stageAge, castT, castRelease, castLeft = -1, hitAge; bool castHit, castGone, stopped;
        // hurt
        float hurtAge = -1, hurtLen, hurtAmp;
        // attack: the strike that plays or waits, and the one after it
        struct Blow { public double at; public float power; public int link; public bool done; }
        Blow a, b; bool hasA, hasB; double lastStrike = -99, followAt = -1;
        // cheer
        double cheerAt = -1;
        // settle
        double settleAt = -99; float settleAmp;

        float F => fast ? m.fast : 1f;

        /// <summary>A new fight: back to the base pose with nothing running.</summary>
        public void Reset()
        {
            down = Landed = false; riseAge = -1; followAt = -1; chainLink = 0; chainOver = false; cast = null; stage = Stage.None; hurtAge = -1; hasA = hasB = false; lastStrike = now - 99; cheerAt = -1; settleAt = now - 99; idleT = phase % 1 * m.idleEvery; Struck = false;
            Set(HeroPose.Base, PoseAct.Idle);
        }

        /// <summary>
        /// A match in the hero's colour: strike in <paramref name="delay"/> seconds, when its light lands. The first waiting
        /// strike keeps its time. The next one waits for the gap, and a newer match takes its place, so the last link of a
        /// chain always gets its strike. <paramref name="link"/> is the match's place in the chain, 1 for the first: the
        /// last link of a long chain also gets a follow-through (<see cref="chainLink"/>, <see cref="chainOver"/>).
        /// </summary>
        public void Match(float power, float delay, int link = 1)
        {
            if (down) return;
            double want = now + delay;
            if (!hasA) { a = new Blow { at = Math.Max(want, lastStrike + m.chainGap), power = power, link = link }; hasA = true; return; }
            if (!a.done && want < a.at + 0.12) { a.power = Math.Max(a.power, power); a.link = Math.Max(a.link, link); return; }   // two matches of one link land together: one strike
            b = new Blow { at = Math.Max(want, a.at + m.chainGap), power = power, link = link }; hasB = true;
        }

        /// <summary>Seconds until the strike that the last <see cref="Match"/> asked for or joined, or -1 when none waits.</summary>
        public float StrikeIn => hasB ? (float)(b.at - now) : hasA && !a.done ? (float)(a.at - now) : -1;

        /// <summary>A boss hit. A light or shielded one is a short flinch, and never cuts a heavy one short.</summary>
        public void Hurt(float force, bool light)
        {
            if (down) return;
            if (light && hurtAge >= 0 && hurtLen > m.flinch * F) return;
            hurtAge = 0; hurtLen = (light ? m.flinch : m.hurt) * F; hurtAmp = light ? force * 0.5f : force;
        }

        /// <summary>The fight is won: cheer after <paramref name="delay"/> seconds, until the next fight.</summary>
        public void Cheer(float delay) { if (cheerAt < 0) cheerAt = now + delay; }

        /// <summary>
        /// The running cast of this hero, told on every frame before <see cref="Step"/>: <paramref name="id"/> is the cutscene
        /// (null when there is none), <paramref name="t"/> its story time, <paramref name="release"/> the story time its
        /// attack leaves, <paramref name="hit"/> whether it landed and <paramref name="stop"/> whether the hit-stop runs.
        /// <paramref name="left"/>: real seconds until the release, so the deep coil lasts as long as the eye needs whatever
        /// the story's pace (below 0: not known, and only the short stretch before the release shows).
        /// </summary>
        public void Cast(object id, float t, float release, bool hit, bool stop, float left = -1)
        {
            stopped = stop;
            if (id == null) { castGone = true; return; }
            if (!ReferenceEquals(id, cast)) { cast = id; stage = Stage.Coil; stageAge = hitAge = 0; }
            castGone = false; castT = t; castRelease = release; castHit = hit; castLeft = t < release ? left : -1;
        }

        /// <summary>One frame: <paramref name="dt"/> is the effect clock's step (0 during hit-stop).</summary>
        public void Step(float dt, bool isDown)
        {
            now += dt; idleT += dt; Struck = Landed = false; stageAge += dt;
            bool wasStrike = Pose == HeroPose.Strike; var was = Act;

            if (isDown != down)
            {
                down = isDown; hasA = hasB = false; followAt = -1; hurtAge = -1; cheerAt = -1;
                if (down) { stage = Stage.None; downAge = -dt; riseAge = -1; } else riseAge = -dt;
            }
            if (down) { float before = downAge; downAge += dt; Landed = before < m.drop * F && downAge >= m.drop * F; }
            else if (riseAge > -1 && (riseAge += dt) >= m.rise * F) { riseAge = -1; Settle(0.8f); }

            // cast
            if (stage == Stage.Coil)
            {
                if (castHit || (!castGone && castT >= castRelease)) { stage = Stage.Strike; stageAge = hitAge = 0; }
                else if (castGone) { stage = Stage.None; Settle(0.6f); }
            }
            if (stage == Stage.Strike && castHit) hitAge += dt;
            if (hasStrike2 && stage == Stage.Strike && castHit && !stopped && hitAge > 0 && stageAge >= m.strike * F) { stage = Stage.Strike2; stageAge = 0; }
            if (stage == Stage.Strike2 && stageAge >= m.strike2 * F) { stage = Stage.Follow; stageAge = 0; }
            if (stage == Stage.Strike && ((castHit && !stopped && hitAge >= m.holdHit && stageAge >= m.strike * F) || castGone || stageAge > m.holdMost)) { stage = Stage.Follow; stageAge = 0; }
            if (stage == Stage.Follow && stageAge >= m.follow * F) { stage = Stage.None; Settle(1f); }
            if (castGone && stage == Stage.None) cast = null;

            // hurt
            if (hurtAge >= 0 && (hurtAge += dt) > hurtLen) { hurtAge = -1; if (stage == Stage.None) Settle(0.6f * hurtAmp); }

            // attack
            if (hasA && now >= a.at && !a.done) { a.done = true; lastStrike = a.at; Power = a.power; }
            float hold = m.strike * F;
            bool ends = hasA && a.done && now >= a.at + hold * (0.8f + 0.2f * a.power) + (hasStrike2 && !(hasB && now >= b.at - m.windup) ? m.strike2 * F : 0);   // the next strike cuts the second one
            if (ends && followAt >= 0) ends = now >= followAt + m.lastFollow * F || (hasB && now >= b.at - m.windup);
            else if (ends && !hasB && a.link >= m.lastLink && a.link == chainLink)
            {
                // the newest link so far: it holds its strike a moment until the chain is over, then follows through
                if (chainOver) { followAt = now; ends = false; } else ends = now >= a.at + m.lastHold;
            }
            if (ends)
            {
                followAt = -1;
                if (hurtAge < 0 && stage == Stage.None) Settle(0.7f * a.power);
                hasA = hasB; a = b; hasB = false;
            }

            // ---- the strongest act shows
            if (down) { ShowDown(); return; }
            if (stage != Stage.None) { ShowCast(); Struck = Pose == HeroPose.Strike && !(wasStrike && was == PoseAct.Cast); if (Struck) Power = 2f; return; }
            if (hurtAge >= 0) { ShowHurt(); return; }
            if (hasA && now >= a.at - m.windup)
            {
                ShowAttack(); Struck = Pose == HeroPose.Strike && !(wasStrike && was == PoseAct.Attack); return;
            }
            if (riseAge >= 0) { ShowRise(); return; }
            if (cheerAt >= 0 && now >= cheerAt) { ShowCheer((float)(now - cheerAt)); return; }
            if (idleT >= 2 * m.idleEvery) idleT -= 2 * m.idleEvery;
            Set(hasIdleB && idleT >= m.idleEvery ? HeroPose.IdleB : HeroPose.Base, PoseAct.Idle);
            ShowSettle();
        }

        void Settle(float amp) { settleAt = now; settleAmp = Math.Min(1.4f, amp); idleT = phase % 1 * m.idleEvery * 0.7f; }

        void Set(HeroPose p, PoseAct act, float x = 0, float y = 0, float sx = 1, float sy = 1, float lean = 0)
        {
            Pose = p; Act = act;
            if (calm) { x = y = lean = 0; sx = sy = 1; }
            X = x; Y = y; SX = sx; SY = sy; Lean = lean;
        }

        static float Exp(float v) => (float)Math.Exp(v);

        void ShowCast()
        {
            if (stage == Stage.Coil)
            {
                if (castT < m.dip) { float d = castT / m.dip; Set(HeroPose.Base, PoseAct.Cast, 0, 0, 1 + 0.015f * d, 1 - 0.035f * d); return; }
                if (castLeft >= 0 ? castLeft <= m.stretchLast : castT >= castRelease - m.stretch) { Set(HeroPose.Windup, PoseAct.Cast, 24, 0, 0.98f, 1.05f, 3f); return; }
                // it sinks in, a little past the mark first, then keeps coiling slowly until the release
                float over = Exp(-(castT - m.dip) * 30f), u = Math.Min(1, (castT - m.dip) / Math.Max(0.01f, castRelease - m.dip));
                float x = -22 - 12 * u, sx = 1.005f + 0.018f * u, sy = 0.985f - 0.03f * u + 0.03f * over, lean = -2.2f - 1.4f * u - 1.5f * over;
                if (castLeft >= 0)
                {
                    // the last part, which the row shows: one clear pull back and down that eases into its end
                    float d = Math.Max(0, Math.Min(1, 1 - (castLeft - m.stretchLast) / Math.Max(0.01f, m.deepen))); d = 1 - (1 - d) * (1 - d);
                    x += (-m.coilBack - x) * d; sx += (1 + 0.6f * m.coilSink - sx) * d; sy += (1 - m.coilSink - sy) * d; lean += (-m.coilLean - lean) * d;
                }
                Set(HeroPose.Windup, PoseAct.Cast, x, 0, sx, sy, lean);
                return;
            }
            if (stage == Stage.Strike2) { ShowStrike2(PoseAct.Cast, stageAge, 1.2f); return; }
            if (stage == Stage.Strike) { ShowStrike(PoseAct.Cast, castHit ? Math.Min(stageAge, hitAge + 0.03f) : stageAge, 1.2f); return; }   // it jolts once more as it lands
            ShowFollow(PoseAct.Cast, stageAge / Math.Max(0.01f, m.follow * F), 1);
        }

        void ShowFollow(PoseAct act, float q, float power)
        {
            q = Math.Min(1, q); float e = 1 - (1 - q) * (1 - q);
            Set(HeroPose.Follow, act, (40 - 28 * e) * power, 0, 1 + (0.03f - 0.025f * e) * power, 1 - (0.05f - 0.04f * e) * power, 1.2f * (1 - e) * power);
        }

        void ShowStrike(PoseAct act, float age, float power)
        {
            // a hard stretch on the first frames that eases into the hold
            float k = Exp(-age * 22f) * power;
            Set(HeroPose.Strike, act, 20, 0, 1 - 0.02f * k, 1 + 0.045f * k, 0.8f + 2f * k);
        }

        /// <summary>How far forward the second strike ends, canvas pixels.</summary>
        public const float Strike2Push = 34;
        /// <summary>The arm has come through: a push forward that eases out.</summary>
        void ShowStrike2(PoseAct act, float age, float power)
        {
            float k = Exp(-age * 18f) * power; Set(HeroPose.Strike2, act, Strike2Push - 14 * k, 0, 1 + 0.03f * k, 1 - 0.03f * k, 2.4f - 1.2f * k);
        }

        void ShowAttack()
        {
            if (now < a.at)
            {
                float u = 1 - (float)(a.at - now) / m.windup;
                Set(HeroPose.Windup, PoseAct.Attack, -16 * a.power, 0, 1 + 0.012f * a.power, 1 - 0.025f * u * a.power, -1.5f * a.power);
            }
            else if (followAt >= 0) ShowFollow(PoseAct.Attack, (float)(now - followAt) / Math.Max(0.01f, m.lastFollow * F), 0.7f);
            else if (hasStrike2 && now >= a.at + m.strike * F * (0.8f + 0.2f * a.power)) ShowStrike2(PoseAct.Attack, (float)(now - a.at) - m.strike * F * (0.8f + 0.2f * a.power), a.power);
            else ShowStrike(PoseAct.Attack, (float)(now - a.at), a.power);
        }

        /// <summary>The figure buckles and drops faster and faster, then lands flat on its knees and comes up to the kneel.</summary>
        void ShowDown()
        {
            float len = m.drop * F;
            if (downAge < len && !calm) { float q = downAge / len, e = q * q; Set(HeroPose.Hurt, PoseAct.Down, -10 * q, -m.dropSink * e, 1 - 0.02f * e, 1 + 0.03f * e, -m.dropLean * q); return; }
            float land = Exp(-(downAge - len) * 13f); Set(HeroPose.Down, PoseAct.Down, 0, 0, 1 + 0.6f * m.dropSquash * land, 1 - m.dropSquash * land);
        }

        /// <summary>Back from the kneel: a push off the ground, then the hero comes up from below and a little past its height.</summary>
        void ShowRise()
        {
            float q = Math.Min(1, riseAge / Math.Max(0.01f, m.rise * F));
            if (calm) { Set(HeroPose.Base, PoseAct.Down); return; }
            if (q < 0.4f) { float d = q / 0.4f; Set(HeroPose.Down, PoseAct.Down, 0, 0, 1 + 0.02f * (1 - d), 0.95f + 0.1f * d); return; }
            float e = (q - 0.4f) / 0.6f; e = 1 - (1 - e) * (1 - e); Set(HeroPose.Base, PoseAct.Down, 0, -m.riseFrom * (1 - e), 0.98f + 0.01f * e, 1.05f - 0.02f * e);
        }

        void ShowHurt()
        {
            float q = Exp(-hurtAge * 9f) * hurtAmp, x = -m.push * hurtAmp * (0.4f + 0.6f * q) + m.shake * q * (float)Math.Cos(hurtAge * 75f);
            Set(HeroPose.Hurt, PoseAct.Hurt, x, 0, 1 + 0.01f * hurtAmp, 1 - 0.03f * hurtAmp, 1f * hurtAmp + 3f * q);
        }

        void ShowCheer(float age)
        {
            float y = 0, sx = 1, sy = 1; int n = (int)(age / m.hopTime);
            if (n < m.hops)
            {
                float p = age / m.hopTime - n, big = 1 - 0.28f * n; y = 4 * p * (1 - p) * m.hop * big;
                float land = Math.Max(0, 1 - Math.Min(p, 1 - p) * 6) * big; sy = 1 - 0.05f * land; sx = 1 + 0.03f * land;
            }
            Set(HeroPose.Cheer, PoseAct.Cheer, 0, y, sx, sy);
        }

        void ShowSettle()
        {
            float t = (float)(now - settleAt), len = m.settle * F; if (t >= len || t < 0) return;
            float s = t * (m.settle / Math.Max(0.01f, len)), q = Exp(-12f * s) * (float)Math.Cos(22f * s) * settleAmp * (1 - t / len);
            Set(Pose, Act, 14 * q, 0, 1 + 0.015f * q, 1 - 0.03f * q, 1.6f * q);
        }
    }
}

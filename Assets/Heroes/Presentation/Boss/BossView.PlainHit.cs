using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// How a boss takes a plain match. Each boss has its own motion (<see cref="PlainPose"/>) and its own chips
    /// (<see cref="PlainChips"/>); the size of the match sets how much. A special it sets off counts as the size above a five; spells go through <see cref="Hit"/>.
    /// </summary>
    public abstract partial class BossView
    {
        float plainAt = -9, plainAge = 9, plainWeight, plainSide = 1; BossPose plainFrom, plainNow;

        /// <summary>Seconds since the last plain match landed, in the time of its motion (quicker with Fast effects). A hit-stop holds it, as it holds the sparks of the hit.</summary>
        protected float PlainAge => plainAge * (CutsceneDirector.FastMode ? Tuning<PlainHitTuning>.I.fast : 1);
        /// <summary>What the last plain match adds to the body this frame.</summary>
        public BossPose PlainNow => plainNow;
        /// <summary>Gems in that match, or <see cref="PlainHitTuning.Special"/>.</summary>
        protected int PlainSize { get; private set; } = 3;

        /// <summary>A plain match of <paramref name="n"/> lands at <paramref name="at"/>, shot from <paramref name="from"/> (play px).</summary>
        public void PlainHit(int n, Vector2 from, Vector2 at)
        {
            var k = Tuning<PlainHitTuning>.I;
            flashLeft = Mathf.Max(flashLeft, Tuning<BossStageTuning>.I.flashSmall * PlainHitTuning.Of(k.flash, n));
            flash = Mathf.Max(flash, Mathf.Min(1, flashLeft * 4));
            bool again = plainAt == time;   // the second colour of the same blast: one reaction for both
            LastHitAt = HeroesFx.Now; LastHitBig = false; if (again && n <= PlainSize) return;
            if (Posed && Player.Dead) return;
            plainFrom = plainNow; plainAt = time; plainAge = 0; PlainSize = n; plainWeight = PlainHitTuning.Of(k.weight, n);
            plainSide = from.x <= at.x ? 1 : -1;   // pushed away from the hero who shot
            PlainChips(k, at, Calm ? k.calm : 1);
        }

        /// <summary>The motion <paramref name="t"/> seconds after the hit; <paramref name="side"/> is 1 when pushed to the right.</summary>
        protected virtual BossPose PlainPose(PlainHitTuning k, float t, float side) =>
            new BossPose { dy = -k.heavyPush.y, sy = -k.heavyGive.x * 0.5f, rot = -side * k.heavyGive.y * 0.5f } * Push(t, k.heavyTime);
        /// <summary>The little pieces a plain match knocks off him.</summary>
        protected virtual void PlainChips(PlainHitTuning k, Vector2 at, float share) { }

        /// <summary>In, held and out again, 0 to 1 to 0.</summary>
        protected static float Push(float t, Vector3 span) =>
            t < span.x ? Ease.OutCubic(t / Mathf.Max(0.001f, span.x)) : t < span.x + span.y ? 1 : 1 - Ease.InOutSine(Mathf.Clamp01((t - span.x - span.y) / Mathf.Max(0.001f, span.z)));

        BossPose StepPlain(float dt)
        {
            if (!FxClock.Stopped) plainAge += dt;
            float t = PlainAge; if (t > 2) return plainNow = default;
            var k = Tuning<PlainHitTuning>.I;
            var p = Calm ? new BossPose { rot = -plainSide * k.heavyGive.y, sy = -k.heavyGive.x * 0.5f } * (Push(t, k.heavyTime) * k.calm) : PlainPose(k, t, plainSide);
            float share = !PoseMoved ? 1 : Player.Dead ? 0 : Player.Attacking ? k.posed.x : k.posed.y;
            // a hit on top of the last one takes over from where that one left him
            return plainNow = p * (plainWeight * share) + plainFrom * (1 - Mathf.Clamp01(t / Mathf.Max(0.001f, k.blend)));
        }
    }
}

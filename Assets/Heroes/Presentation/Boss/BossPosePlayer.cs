using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>The painted poses of a boss. Base is the figure it always had.</summary>
    public enum BossPoseId { Base, Windup, Strike, Rage, Hurt, Fallen }

    /// <summary>Timing and size of the boss pose motion. Seconds are real seconds, pixels are play pixels.</summary>
    [Serializable]
    public sealed class BossPoseMotion
    {
        [Tooltip("Seconds before the hit that the strike pose snaps in: two frames, so the effect has time to leave the hand.")] public float lead = 0.034f;
        [Tooltip("Seconds the strike holds after the hit: one target, and the whole row.")] public Vector2 hold = new Vector2(0.3f, 0.5f);
        [Tooltip("Seconds of the wobble when it is back in the base pose.")] public float settle = 0.4f;
        [Tooltip("Seconds of a flinch, and of the longer one when the player breaks it.")] public Vector2 hurt = new Vector2(0.2f, 0.45f);
        [Tooltip("At least this long between two flinches, from start to start.")] public float hurtEvery = 1f;
        [Tooltip("Seconds it reels in the hurt pose before it goes down.")] public float stagger = 0.16f;
        [Tooltip("Length of every hold with Fast effects.")] public float fast = 0.65f;

        [Header("Shape")]
        [Tooltip("Breath while it waits coiled: share of its height, and seconds of one breath.")] public Vector2 coilBreath = new Vector2(0.01f, 3.2f);
        [Tooltip("The pop when it coils: share of its height.")] public float coilPop = 0.06f;
        [Tooltip("How far it sinks into the wind-up just before the hit: share of its height, and pixels.")] public Vector2 coil = new Vector2(0.05f, 12);
        [Tooltip("The stretch in the last frames of the wind-up: share of its height, and seconds.")] public Vector2 stretch = new Vector2(0.07f, 0.06f);
        [Tooltip("The strike: share it stretches as it snaps in, and share it squashes on the hit.")] public Vector2 strike = new Vector2(0.09f, 0.07f);
        [Tooltip("Share of the way to the hero that the strike lunges sideways, and the most, pixels.")] public Vector2 lunge = new Vector2(0.28f, 120);
        [Tooltip("The flinch: pixels it is thrown back, and degrees.")] public Vector2 flinch = new Vector2(24, 2.5f);
        [Tooltip("The fall: share it squashes as it lands.")] public float fall = 0.16f;
    }

    /// <summary>
    /// Which painted pose a boss shows and how it moves in it. Plain numbers, no scene, so EditMode tests can run it. Order,
    /// strongest first: fallen, the attack that plays, a flinch, the wind-up, the base. Poses swap on one frame; the snap is
    /// squash and stretch on top, never a fade from one picture to the other.
    /// </summary>
    public sealed class BossPosePlayer
    {
        public BossPoseMotion k = new BossPoseMotion();
        /// <summary>Reduced motion: the poses still change, nothing moves.</summary>
        public bool calm;
        /// <summary>Fast effects: shorter holds.</summary>
        public bool fast;

        public BossPoseId Pose { get; private set; }
        /// <summary>The pose shown before this one, and seconds since the change.</summary>
        public BossPoseId Before { get; private set; }
        public float Since { get; private set; }
        /// <summary>True on the step the pose changed.</summary>
        public bool Changed { get; private set; }
        public bool Attacking { get; private set; }
        public bool Dead { get; private set; }
        /// <summary>Added to the figure: pixels, size about the feet (1 is none), degrees.</summary>
        public float X { get; private set; }
        public float Y { get; private set; }
        public float SX { get; private set; } = 1;
        public float SY { get; private set; } = 1;
        public float Lean { get; private set; }

        BossPoseId attack; bool armed;
        float atkT, snapAt, hitAt, freeAt, push, hurtLeft, sinceHurt = 99, deadT, clock;
        float cancelLeft, cancelAge;
        public bool Cancelling => cancelLeft > 0;
        float impactWeight, impactDirection, impactRelease = -1;
        const float ImpactRise = 0.09f, ImpactReturn = 0.26f;

        /// <summary>A directional reaction to a heavy blow. Its first bend advances on real time even during hit-stop.</summary>
        public void Impact(float direction)
        {
            if (Dead || calm) return;
            impactDirection = direction < 0 ? -1 : 1;
            impactWeight = 0.32f;
            impactRelease = -1;
        }

        float Hold(float s) => s * (fast ? k.fast : 1);

        /// <summary>
        /// The pose of an attack. Strike is the blow at one hero and every mega; Rage is the Colossus's sweeping fist, the Swarm's
        /// passing wave, the Warden's frost and wall, the Tyrant's drain and veil, and every boss calling a piece onto the board.
        /// </summary>
        public static BossPoseId For(string kind, bool sweep, bool mega)
        {
            // the kind comes first: the mega flag can already be up for the plain attack right before a mega
            switch (kind)
            {
                case "sweep": case "frost": case "drain": case "veil": case "piece": return BossPoseId.Rage;
                case "mega": return BossPoseId.Strike;
                default: return sweep && !mega ? BossPoseId.Rage : BossPoseId.Strike;
            }
        }

        /// <summary>True while the boss acts on the next move.</summary>
        public void Arm(bool on) => armed = on;

        /// <summary>An attack starts: wind-up now, the strike pose two frames before <paramref name="land"/> (seconds from now), then back.</summary>
        public void Attack(BossPoseId pose, float land, bool row, float sideways)
        {
            if (Dead) return;
            Attacking = true; attack = pose == BossPoseId.Rage ? pose : BossPoseId.Strike;
            atkT = 0; hitAt = land; snapAt = Mathf.Max(0, land - k.lead); push = sideways; hurtLeft = 0;
            freeAt = land + Hold(row ? k.hold.y : k.hold.x);
        }

        /// <summary>The player hurt it. False when it does not flinch: it strikes, is down, or flinched less than a second ago (a break always shows).</summary>
        public bool Hurt(bool broken = false)
        {
            if (Dead || Attacking || (sinceHurt < k.hurtEvery && !broken)) return false;
            sinceHurt = 0; hurtLeft = Hold(broken ? k.hurt.y : k.hurt.x); return true;
        }

        /// <summary>A cancelled mega loses its whole wind-up and hangs low, unlike a short daze flinch.</summary>
        public void CancelMega()
        {
            if (Dead) return;
            Attacking = false; hurtLeft = 0; armed = false;
            cancelAge = 0; cancelLeft = Hold(0.75f);
            sinceHurt = 0;
        }

        public void Die()
        {
            if (Dead) return;
            Dead = true; Attacking = false; hurtLeft = 0; cancelLeft = 0; deadT = 0; impactWeight = 0; impactRelease = -1;
        }

        /// <summary>The pose the rules above pick right now.</summary>
        public BossPoseId Pick()
        {
            if (Dead) return deadT < Hold(k.stagger) ? BossPoseId.Hurt : BossPoseId.Fallen;
            if (Cancelling) return BossPoseId.Hurt;
            if (Attacking) return atkT < snapAt - 0.0005f ? BossPoseId.Windup : attack;
            if (hurtLeft > 0) return BossPoseId.Hurt;
            return armed ? BossPoseId.Windup : BossPoseId.Base;
        }

        /// <summary>
        /// Moves time on by <paramref name="dt"/> real seconds. <paramref name="stopped"/>: a hit-stop holds the picture and its
        /// shape, so the strike stays up that much longer. The way to the hit runs through a hit-stop, as the attack's own
        /// timers do.
        /// </summary>
        public void Step(float dt, bool stopped = false)
        {
            Changed = false;
            bool frozen = stopped && !(Attacking && atkT < hitAt);
            float realDt = Mathf.Max(0, dt);
            // The body bends during hit-stop. All other pose timers hold exactly as before.
            if (impactWeight != 0 && !calm)
            {
                if (stopped && impactRelease < 0) impactWeight = Mathf.MoveTowards(impactWeight, 1, realDt / ImpactRise);
                else
                {
                    if (impactRelease < 0) impactRelease = 0;
                    impactRelease += realDt;
                    impactWeight = impactRelease >= ImpactReturn ? 0
                        : Mathf.Exp(-impactRelease * 12) * Mathf.Cos(impactRelease * 18);
                }
            }
            if (frozen) dt = 0;
            clock += dt; Since += dt; sinceHurt += dt;
            if (hurtLeft > 0) hurtLeft = Mathf.Max(0, hurtLeft - dt);
            if (cancelLeft > 0) { cancelLeft = Mathf.Max(0, cancelLeft - dt); cancelAge += dt; }
            if (Dead) deadT += dt;
            if (Attacking) { atkT += dt; if (atkT >= freeAt) Attacking = false; }
            var p = Pick();
            if (p != Pose) { Before = Pose; Pose = p; Since = 0; Changed = true; }
            if (!frozen || Changed || Mathf.Abs(impactWeight) > 0.0001f) Shape();
        }

        static float Wobble(float t, float fade, float speed) => Mathf.Exp(-t * fade) * Mathf.Cos(t * speed);

        void Shape()
        {
            X = Y = Lean = 0; SX = SY = 1;
            float side = push > 1 ? 1 : push < -1 ? -1 : 0, t = Since;
            bool blow = Pose == BossPoseId.Strike || Pose == BossPoseId.Rage;
            if (blow) X = push;   // where the hand lands, so it stays with Reduced motion
            if (calm) return;
            if (blow)
            {
                float hit = atkT - hitAt;
                if (hit < 0) { SY += k.strike.x; SX -= k.strike.x * 0.4f; }
                else { float q = k.strike.y * Wobble(hit, 12, 22); SY -= q; SX += q * 0.7f; }
                Lean -= side * 1.5f * Mathf.Exp(-t * 6);
                Recoil();
                return;
            }
            switch (Pose)
            {
                case BossPoseId.Windup:
                {
                    float pop = k.coilPop * Wobble(t, 11, 19);
                    SY += pop + k.coilBreath.x * Mathf.Sin(clock * Mathf.PI * 2 / Mathf.Max(0.5f, k.coilBreath.y)); SX -= pop * 0.5f;
                    if (!Attacking) break;
                    float c = Mathf.Clamp01(atkT / Mathf.Max(0.01f, snapAt)), up = Mathf.Clamp01((atkT - (snapAt - k.stretch.y)) / Mathf.Max(0.01f, k.stretch.y));
                    c = c * c * (3 - 2 * c);
                    SY += k.stretch.x * up - k.coil.x * c * (1 - up); SX += k.coil.x * 0.6f * c * (1 - up) - k.stretch.x * 0.4f * up;
                    Y -= k.coil.y * c * (1 - up); Lean += side * 2.5f * c;   // it leans away from the hero it will hit
                    break;
                }
                case BossPoseId.Hurt:
                {
                    if (Cancelling)
                    {
                        float drop = EaseDrop(cancelAge / Mathf.Max(0.01f, Hold(0.75f)));
                        Y -= 38f * drop; X += 28f * drop; Lean -= 10f * drop;
                        SY -= 0.13f * drop; SX += 0.08f * drop;
                        break;
                    }
                    float f = Mathf.Exp(-t * 9);
                    // With a live directional recoil, the painted hurt pose only lends a small squash.
                    // Otherwise its fixed positive X would cancel a hit arriving from the right.
                    bool liveImpact = Mathf.Abs(impactWeight) > 0.0001f;
                    float share = liveImpact ? 0.25f : 1f, dir = liveImpact ? impactDirection : 1f;
                    Y += k.flinch.x * 0.4f * f * share; X += dir * k.flinch.x * f * share;
                    Lean -= dir * k.flinch.y * f * share; SY -= 0.04f * f * share; SX += 0.03f * f * share;
                    break;
                }
                case BossPoseId.Fallen:
                {
                    float d = k.fall * Wobble(t, 9, 20); SY -= d; SX += d * 0.5f;
                    break;
                }
                default:
                    if (Before != BossPoseId.Base && t < k.settle) { float s = 0.05f * Wobble(t, 11, 21) * (1 - t / k.settle); SY += s; SX -= s * 0.6f; }
                    break;
            }
            Recoil();
        }

        static float EaseDrop(float t)
        {
            float down = Mathf.Clamp01(t / 0.24f);
            float settle = Mathf.Clamp01((t - 0.55f) / 0.45f);
            return (1f - Mathf.Pow(1f - down, 3f)) * (1f - settle * settle);
        }

        void Recoil()
        {
            if (calm || impactWeight == 0) return;
            float w = impactWeight;
            X += impactDirection * k.flinch.x * w;
            Y += k.flinch.x * 0.38f * w;
            Lean -= impactDirection * k.flinch.y * 1.8f * w;
            SX += 0.035f * w;
            SY -= 0.055f * w;
        }
    }
}

using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The moon of Wren's Eclipse: the painted dusk-moon slides over the board, the board goes dark, and at the hit its light
    /// (flip-corona) stands out all round it. It waits like that until the rules take her gems, then shrinks into the ban row of
    /// the boss plate. It is not owned by the shot, since the gems break after the shot; a shot cut before the hit lets it go.
    /// Reduced motion: it fades in and out where it stands, and the sign fades in at its place.
    /// </summary>
    public sealed class EclipseMoon
    {
        const float Edge = 0.60f;   // the moon's edge in a cell of flip-corona, share of the half cell (corona.py)
        readonly CineShot s; readonly ShatterTuning u; readonly FxItem group; readonly Image night, disc; readonly bool calm;
        readonly FxItem corona; Vector2 at; float size, light, hitAt = -1, goAt = -1;

        /// <summary>The colour is banned, so the moon ends as its sign on the boss plate. False: it only fades.</summary>
        public bool Sign;

        /// <summary>Null when the painted moon is missing.</summary>
        public static EclipseMoon Rise(CineShot s, ShatterTuning u) => FxArt.Usable("dusk-moon") ? new EclipseMoon(s, u) : null;

        static Vector2 Mid => (HeroesFx.Cell(0) + HeroesFx.Cell(24)) * 0.5f;

        EclipseMoon(CineShot s, ShatterTuning u)
        {
            this.s = s; this.u = u; calm = s.Calm;
            group = s.S.Group(FxLayer.BoardFx, Vector2.zero, u.shellMaxLife + 2, Tick, 0, true); group.go.name = "eclipse moon";
            SiphonSig.Anchor(group.rt);
            float wide = HeroesFx.Cell(1).x - HeroesFx.Cell(0).x;
            night = SiphonSig.Part(group.rt, null, Mid, Vector2.one * wide * 5, Color.clear, FxMat.Alpha());
            disc = SiphonSig.Part(group.rt, FxArt.Get("dusk-moon"), Mid, Vector2.one * u.moonSize, Color.clear, FxMat.Alpha());
            corona = Fx.Flip(FxLayer.BoardFx, "flip-corona", Mid, u.moonSize / Edge, u.shellMaxLife + 2, null, 0, u.coronaBright, 0, true, (it, g, _) =>
            {
                if (group == null || !group.Alive) { g.color = Color.clear; it.age = it.life; return; }
                Lay(it, g);
            });
        }

        /// <summary>The next <see cref="Go"/> is only the shells being laid again, not the break.</summary>
        public void Stay() { goAt = -1; }

        /// <summary>The gems break, or there is nothing to wait for: it leaves.</summary>
        public void Go() { if (goAt < 0 && group.Alive) goAt = group.age; }

        void Lay(FxItem it, FlipGraphic g) { it.rt.anchoredPosition = at; it.rt.sizeDelta = Vector2.one * size / Edge; g.color = new Color(1, 1, 1, light); }

        void Tick(FxItem it, float _)
        {
            if (!s.impacted && s.fx.Cine != null && s.fx.Cine.Shot != s) { Sign = false; Go(); }
            if (it.age > u.shellMaxLife) Go();
            if (s.impacted && hitAt < 0) hitAt = it.age;
            float k = s.impacted ? 1 : Ease.InOutSine(s.Win(u.sweepTime.x - 0.03f, 0.9f)), on = s.impacted ? 1 : s.Win(u.sweepTime.x - 0.03f, calm ? 0.88f : u.sweepTime.x + 0.03f);
            at = Mid + (calm ? Vector2.zero : Vector2.Lerp(u.moonFrom, Vector2.zero, k)); size = u.moonSize;
            float hit = hitAt < 0 ? 0 : it.age - hitAt;
            // the light comes up as the last of the sun goes, flares at the hit and breathes while it waits
            light = s.Win(0.8f, 0.9f) * 0.5f; if (hitAt >= 0) light = Mathf.Lerp(u.moonLight.x, u.moonLight.y, Mathf.Clamp01(hit / 0.35f)) * Mathf.Clamp01(0.5f + hit / 0.08f);
            if (hitAt >= 0 && !calm) size *= 1 + 0.05f * Mathf.Exp(-hit * 9);
            // the board goes dark only as the moon closes, and clears again while the gems wait to break: a dim board on every cast is a cost
            float dark = hitAt < 0 ? s.Win(0.78f, 0.9f) : Mathf.Lerp(1, 0.55f, Mathf.Clamp01(hit / 0.3f)), face = on;

            if (goAt >= 0)
            {
                float t = it.age - goAt, take = Mathf.Max(0.05f, ElementFx.Life(u.moonGo.x)), p = Mathf.Clamp01(t / take), left = Mathf.Clamp01((take + u.moonGo.y - t) / 0.3f);
                dark *= 1 - Mathf.Clamp01(t / 0.18f);
                if (!Sign || t >= take + u.moonGo.y) { left = Sign ? 0 : 1 - Mathf.Clamp01(t / 0.25f); if (left <= 0) { it.age = it.life; light = 0; return; } }
                else if (calm)
                {
                    // out on the board, then in at the plate
                    bool there = t > 0.25f; float a = there ? Mathf.Clamp01((t - 0.25f) / 0.25f) : 1 - t / 0.25f; face *= a; light *= a;
                    if (there) { at = Plate; size = u.moonSign; }
                }
                else
                {
                    // it draws in first and only then flies, small, up the gap between the second and the third hero
                    size = Mathf.Lerp(u.moonSize, u.moonSign, Ease.OutCubic(Mathf.Clamp01(p * 1.7f))); float q = Ease.InOutSine(Mathf.Clamp01((p - 0.35f) / 0.65f));
                    at = SiphonSig.Bez(Mid, Vector2.Lerp(Mid, Plate, 0.5f) + new Vector2(-60, 0), Plate, q);
                    if (p >= 1) size *= 1 + 0.35f * Mathf.Exp(-(t - take) * 12);
                }
                face *= left; light *= left;
            }
            night.color = new Color(u.moonNight.r, u.moonNight.g, u.moonNight.b, u.moonNight.a * dark);
            disc.rectTransform.anchoredPosition = at; disc.rectTransform.sizeDelta = Vector2.one * size; disc.color = new Color(1, 1, 1, face * (goAt >= 0 ? 1 : u.moonAlpha));
            if (corona != null && corona.Alive && corona.data is FlipGraphic lit) Lay(corona, lit);   // it may have had its turn before the moon moved
        }

        /// <summary>Left of the ban text on the boss plate, where the knot goes without a moon.</summary>
        Vector2 Plate { get { var bp = Tuning<BossPlateTuning>.I; return bp.statusPos + bp.statusSize / 2 + u.moonSignAt; } }
    }
}

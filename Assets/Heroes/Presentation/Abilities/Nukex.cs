using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// nukex (Oska Deepfang, Riptide). Storyboard section 4, FAST column, with the part 10 payoff (NukexSig).
    /// Wind-up in the band: a ring of water fangs spins up round her and closes in under a deep-blue vignette.
    /// Release (timeline 0.6): every Tide gem on the board flares in turn and throws a fang of water; the fangs spiral
    /// up to the left of the boss, where a hooked riptide wave rises (0.74 to 0.88), and land on its lip together at
    /// 0.86 as its claws. The wave is bigger with more Tide gems (and has more claws, up to six).
    /// Impact (0.9): impact frame, shake and hit-stop that climb with n (S4 H2 for a thin board up to S6 H3 for a
    /// flooded one); the wave tears across the boss left to right and leaves claw tears, spray and torn fangs on it.
    /// Result: the water falls back on the team, one drop per standing card, and each card shows the heal as it lands:
    /// a frame of green water running round the card, bubbles up its sides, and its heal number (held until then).
    /// n = 0 still lands: a thin drip from her card and a small wave with two claws.
    /// Everything before the hit runs on the cutscene timeline, so it fits the fast and the full cutscene alike; the
    /// wave, the tear and the backwash are not owned by the shot, so they finish after the fast cutscene ends.
    /// </summary>
    public sealed class Nukex : AbilityFx
    {
        public override string Kind => "nukex";
        readonly List<int> cells = new List<int>();
        readonly List<int> shownCells = new List<int>();
        NukexSig.Rig form;
        float W, H; int claws; Sprite plate;

        // the board is frozen during the cine, so this is the n the rules will count
        void Scan(CineShot s)
        {
            cells.Clear();
            var g = s.G; if (g == null || g.gems == null) return;
            for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == s.c) cells.Add(j);
        }

        static float Flood(int n) => Mathf.Clamp01(n / 10f);   // 0 thin .. 1 flooded

        void Size(NukexTuning u, int n)
        {
            float w = Flood(n);
            W = Mathf.Lerp(u.waveWidthMin, u.waveWidthMax, w) * (n == 0 ? u.thinWaveScale : 1);
            H = W * u.waveAspect;
            claws = Mathf.Clamp(u.clawsMin + n / 2, 1, NukexSig.MaxClaws);
        }

        public override void Begin(CineShot s)
        {
            var u = Tuning<NukexTuning>.I;
            Scan(s);
            NukexSig.FrontX = -1; NukexSig.HealLanded = false;
            NukexSig.Wave(u);   // build the shapes now, not on the hit frame
            Size(u, cells.Count);
            plate = s.art != null ? s.art.fx : null;
            BuildSwirl(s, u);

            // the gems taking part: all of them, or spread evenly over the board above the cap
            shownCells.Clear();
            int shown = Mathf.Min(cells.Count, Mathf.Max(1, u.maxTeeth));
            for (int i = 0; i < shown; i++)
                shownCells.Add(cells[shown == cells.Count ? i : Mathf.RoundToInt(i * (cells.Count - 1) / (float)Mathf.Max(1, shown - 1))]);

            // the wave forming left of the boss; the teeth land on its claws
            var front = new Vector2(u.frontStart, u.waveBottom);
            form = NukexSig.BuildWave(front, W, H, claws, plate, u, 9f, true);
            if (form != null)
            {
                s.Own(form.item);
                var rig = form; bool teeth = shown > 0;
                float formAt = u.formAt, formDone = u.formDone, from = u.formFrom, arrive = u.arriveAt, plateA = u.plateAlpha;
                form.item.tick = (it, p) =>
                {
                    float k = Ease.Win(s.t, formAt, formDone);
                    it.rt.localScale = Vector3.one * Mathf.Max(0.01f, from + (1 - from) * Ease.OutBack(k, 1.4f));
                    it.rt.anchoredPosition = front + new Vector2(0, Mathf.Sin(s.t * 14f) * 6f);
                    float a = Ease.Win(s.t, formAt, formAt + 0.04f);
                    rig.Show(a, teeth ? Ease.Win(s.t, arrive - 0.015f, arrive + 0.015f) : k, plateA);
                };
            }

            for (int i = 0; i < shownCells.Count; i++)
            {
                var home = HeroesFx.Cell(shownCells[i]);
                var target = NukexSig.ClawPoint(i % claws, front, W, H, u);
                float side = home.x < 540 ? 1 : -1;
                NukexSig.ThrowTooth(s, home, target, u.flareAt + i * u.flareStep, side, u);
            }
        }

        /// <summary>The riptide in the band: a ring of water fangs spinning faster and tighter round her, over a soft deep-blue glow.</summary>
        void BuildSwirl(CineShot s, NukexTuning u)
        {
            if (s.charImg == null) return;
            var host = s.charImg;
            s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * 10, Fx.Hdr(u.deep, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                if (host == null) return;
                float k = s.Win(0.12f, 0.55f) * (1 - s.Win(0.58f, 0.66f));
                it.rt.anchoredPosition = s.ToPlay(host, u.maw);
                it.rt.sizeDelta = Vector2.one * (u.glowSize + u.glowGain * k);
                it.img.color = Fx.Hdr(u.navy, u.glowAlpha * k);
            }, 0, true));
            int count = u.swirlCount;
            for (int i = 0; i < count; i++)
            {
                float a0 = i * 360f / count;
                for (int layer = 0; layer < 2; layer++)
                {
                    bool rim = layer == 1;
                    s.Own(s.S.Sprite(FxLayer.CineFront, rim ? NukexSig.ToothRim : NukexSig.Tooth, Vector2.zero, u.toothSize, Fx.Hdr(u.sea, 0), FxMat.Alpha(), 9f, (it, p) =>
                    {
                        if (host == null) return;
                        float k = Ease.OutCubic(s.Win(0.12f, 0.55f));
                        float fade = 1 - s.Win(0.58f, 0.66f);
                        float ang = a0 + s.t * (u.spinBase + u.spinGain * k);
                        float r = u.radiusStart - u.radiusClose * k;
                        var off = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad) * u.squash) * r;
                        it.rt.anchoredPosition = s.ToPlay(host, u.maw) + off;
                        it.rt.localRotation = Quaternion.Euler(0, 0, ang);   // tips lead round the spin (a tooth points up at 0)
                        it.rt.sizeDelta = u.toothSize * (u.toothScaleMin + u.toothScaleGain * k);
                        var c = rim ? u.foam : Color.Lerp(u.sea, u.deep, k);
                        it.img.color = Fx.Hdr(c, Mathf.Min(1, k * 2) * fade * (rim ? u.toothRimAlpha : 1));
                    }, 0, true));
                }
            }
        }

        public override void Tick(CineShot s)
        {
            if (s.impacted) return;   // every beat here is wind-up or release
            var u = Tuning<NukexTuning>.I;
            if (s.t >= 0.15f && s.t < 0.62f) s.S.vignetteColor = Color.Lerp(Color.black, u.deep * u.vignetteDim, s.Win(0.15f, 0.5f));
            if (s.t >= 0.6f) FadeIntroLines(s);

            for (int i = 0; i < shownCells.Count; i++)
                if (s.At(u.flareAt + i * u.flareStep, "flare" + i)) NukexSig.GemFlare(s, HeroesFx.Cell(shownCells[i]), u);

            if (shownCells.Count == 0 && s.At(0.62f, "thin"))
            {
                // no Tide gems: a single thin drip from the card into the small wave, so the hit still has a source
                var to = NukexSig.ClawPoint(0, new Vector2(u.frontStart, u.waveBottom), W, H, u);
                s.Own(Fx.Bolt(FxLayer.Impact, s.CardTop, to, u.deep, u.thinLife, u.thinWidth, u.thinArc, null, FxShape.Glow, u.thinIntensity, u.thinTrail, 0, true, true));
            }
            if (s.At(0.62f, "rel")) s.S.Shake(shownCells.Count >= 6 ? 2 : 1, Vector2.up);
        }

        /// <summary>
        /// The cutscene's speed lines toward the band (Cutscene.cs and CutinBeat.cs, Fx.SpeedLines on CineBack) can still
        /// be faintly up as the teeth fly, crossing the board as thin grey lines. At the release they fade out over
        /// 0.04 s through a CanvasGroup on their group, so the board is clear for the teeth. Only groups made of "line"
        /// children are touched; their own ticks and lives run on.
        /// </summary>
        static void FadeIntroLines(CineShot s)
        {
            var layer = s.S.Layer(FxLayer.CineBack);
            if (layer == null) return;
            float a = 1 - s.Win(0.6f, 0.64f);
            for (int i = 0; i < layer.childCount; i++)
            {
                var ch = layer.GetChild(i);
                if (ch.childCount == 0 || ch.GetChild(0).name != "line") continue;
                var cg = ch.GetComponent<CanvasGroup>();
                if (cg == null) { cg = ch.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false; }
                cg.alpha = Mathf.Min(cg.alpha, a);
            }
        }

        public override void Impact(CineShot s, GameEvent sp)
        {
            var u = Tuning<NukexTuning>.I;
            if (form != null && form.item != null && form.item.Alive) Object.Destroy(form.item.go);
            form = null;
            int n = sp.Has("n") ? sp.Int("n") : cells.Count;
            if (n != cells.Count) Size(u, n);
            float w = Flood(n);
            var at = s.Boss;

            Fx.ImpactFrame(s.shadow, at, u.crest, s.BossTargets, n >= 6 ? 2 : 1, kit: true);
            s.S.Shake(n >= 8 ? 6 : n >= 4 ? 5 : 4, Vector2.right);
            s.S.HitStop(n >= 8 ? 3 : 2);
            s.S.Punch(at, u.punchBase + u.punchGain * w);
            s.S.PostPulse(u.postBase + u.postGain * w);

            // the wave tears across the boss, from where it formed
            NukexSig.Sweep(at, W, H, claws, plate, w, u);
            if (!s.preview) NukexSig.NumberBacking(at, u);   // a Lab preview pops no number

            // Riptide without its heal (15 Dec first batch, heal 0): no water falls back on the team, and the cast line drops
            // the heal words (set just after the HUD's own line, which does not know the heal is gone)
            if (s.sp != null && s.sp.Heal <= 0) { AbilityNotes.Show(s, sp, late: true); return; }
            // result: the water falls back on every standing card, which shows its heal as the drop lands
            var g = s.G;
            if (g == null || g.team == null) return;
            for (int i = 0; i < g.team.Length; i++)
            {
                if (!KindsBKit.Standing(g, i)) continue;
                float delay = u.backDelay + u.backStep * i;
                // hold the bar (and its + number) until the drop reaches this card
                if (s.fx != null) s.fx.HoldHero(i, delay + u.backTravel + 0.02f);
                // born just under the panel floor, so no drop crosses the boss labels
                var from = new Vector2(at.x + (i - 2) * 90, u.waveBottom - 30);
                NukexSig.Backwash(s.fx, i, from, delay, u);
            }
        }
    }
}

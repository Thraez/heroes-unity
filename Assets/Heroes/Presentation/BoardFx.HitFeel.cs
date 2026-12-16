using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    public sealed partial class BoardFx
    {
        readonly List<GameEvent> pendingBlasts = new List<GameEvent>();
        readonly List<BlastLook> blastLooks = new List<BlastLook>();
        FxItem brightCentre;
        int blastLink;

        void ResetBlastLooks()
        {
            pendingBlasts.Clear();
            blastLooks.Clear();
            brightCentre = null;
            blastLink = 0;
        }

        internal void FinishBlasts(int chain = 0)
        {
            if (pendingBlasts.Count == 0) { blastLink = 0; return; }
            chain = Mathf.Max(chain, blastLink);
            var k = Tuning<HitFeelTuning>.I;
            bool sharedCentre = chain >= k.starFromLink;
            GameEvent winner = null;
            if (sharedCentre)
            {
                if (brightCentre != null && brightCentre.Alive) brightCentre.go.SetActive(false);
                EndItem(brightCentre);
                foreach (var old in blastLooks) old.Leave();
                foreach (var e in pendingBlasts)
                    if (winner == null || BlastSize(e) >= BlastSize(winner)) winner = e;
            }

            foreach (var e in pendingBlasts)
            {
                var look = new BlastLook(S);
                blastLooks.Add(look);
                bool main = e == winner;
                S.ObserveBoardEffects(look.Add, () =>
                {
                    FinishPrimeMark(e.Int("at"), !sharedCentre);
                    if (sharedCentre && !main) BoardLook.SecondaryBlast(this, e);
                    else BoardLook.Blast(this, e, sharedCentre);
                    if (main) Star(e, chain, k);
                });
            }
            pendingBlasts.Clear();
            blastLink = 0;
        }

        static int BlastSize(GameEvent e)
        {
            int kind = e.Int("kind");
            if (kind == 4) return int.MaxValue;
            return e.Ints("cells")?.Count ?? 0;
        }

        void Star(GameEvent e, int chain, HitFeelTuning k)
        {
            var p = HeroesFx.Cell(e.Int("at"));
            var glow = HeroesPalette.Glow(Mathf.Clamp(e.Int("k"), 0, 4));
            float life = k.Duration(k.starLife);
            float reach = Mathf.Min(k.starRingMax, k.starRingTo + k.starRingStep * (chain - k.starFromLink));
            if (ReducedMotion)
                S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.RingThin), p, Vector2.one * (reach * 2), glow, FxMat.Add(k.starRingBright), life);
            else
                Fx.Ring(FxLayer.BoardFx, p, glow, k.starRingFrom, reach, life, k.starRingBright);
            brightCentre = S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Star), p, Vector2.one * k.starSize,
                Color.white, FxMat.Add(k.starBright), life, (it, u) => it.img.color = Fx.Hdr(Color.white, 1 - Ease.InQuad(u)), real: true);
            brightCentre.go.name = "Bright blast centre";
        }

        void TickBlastLooks()
        {
            for (int i = blastLooks.Count - 1; i >= 0; i--)
                if (!blastLooks[i].Tick()) blastLooks.RemoveAt(i);
        }

        int nextBlastColour = -1, nextLightCell = -1;
        float nextLightStarts, nextLightSpan;
        FxItem nextLight;

        void ClearNextLight()
        {
            EndItem(nextLight);
            nextLight = null;
            nextLightCell = -1;
        }

        bool NextLightIsOn(int cell) =>
            cell == nextLightCell && nextLight != null && nextLight.Alive && FxClock.RealT >= nextLightStarts;

        float NextGemScale(int cell)
        {
            if (!NextLightIsOn(cell) || ReducedMotion) return 1f;
            float amount = Ease.OutQuad((FxClock.RealT - nextLightStarts) / nextLightSpan);
            return Mathf.Lerp(1f, Tuning<HitFeelTuning>.I.nextSqueeze, amount);
        }

        void LightNextAfterFall()
        {
            int colour = nextBlastColour;
            nextBlastColour = -1;
            if (colour < 0 || S == null || fx.G?.prime == null) return;

            // The first primed gem after gravity goes first on the next step. Blast cells omit primed gems,
            // so the last blast supplies the rim colour without drawing a line between unproven endpoints.
            int cell = System.Array.FindIndex(fx.G.prime, primed => primed);
            ClearNextLight();
            if (cell < 0 || cell >= fallH.Length) return;
            var k = Tuning<HitFeelTuning>.I;
            float wait = (float)Data.SpecialStepT;
            nextLightSpan = Mathf.Min(wait, k.Duration(k.nextLightSeconds));
            if (nextLightSpan <= 0) return;
            float delay = wait - nextLightSpan;
            nextLightCell = cell;
            nextLightStarts = FxClock.RealT + delay;
            var at = HeroesFx.Cell(cell);
            var col = Fx.Hdr(HeroesPalette.Glow(colour), k.nextRimAlpha);
            nextLight = S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.RingThin), at + Offset(cell),
                Vector2.one * k.nextRimSize, col, FxMat.Add(k.nextRimBright), nextLightSpan + k.nextLightGrace,
                (it, _) =>
                {
                    it.rt.anchoredPosition = at + Offset(cell);
                    it.rt.localScale = Vector3.one * NextGemScale(cell);
                    if (!fx.G.prime[cell]) ClearNextLight();
                }, delay, true);
            nextLight.go.name = "Next special rim";
        }

        sealed class BlastLook
        {
            readonly FxStage stage;
            readonly List<CanvasGroup> images = new List<CanvasGroup>();
            readonly List<(ParticleSystem ps, Gradient original)> particles = new List<(ParticleSystem, Gradient)>();
            readonly float began = FxClock.RealT;
            float fadeAt = -1;
            float alpha = 1f;
            bool behind;

            public BlastLook(FxStage stage) { this.stage = stage; }
            public void Leave() { if (fadeAt < 0) fadeAt = FxClock.RealT; }

            public void Add(GameObject obj)
            {
                var particle = obj.GetComponent<ParticleSystem>();
                if (particle != null)
                {
                    var item = (particle, particle.colorOverLifetime.color.gradient);
                    particles.Add(item);
                    if (alpha < 1f) Tint(item);
                    if (behind) Under(particle);
                    return;
                }
                var image = obj.GetComponent<CanvasGroup>() ?? obj.AddComponent<CanvasGroup>();
                image.alpha = alpha;
                if (behind) Under(image);
                images.Add(image);
            }

            void Under(CanvasGroup image) => image.transform.SetParent(stage.Layer(FxLayer.Back), true);
            void Under(ParticleSystem particle)
            {
                particle.transform.SetParent(stage.Layer(FxLayer.Back), true);
                particle.GetComponent<ParticleSystemRenderer>().sortingOrder = (int)FxLayer.Back;
            }

            void Tint((ParticleSystem ps, Gradient original) item)
            {
                if (item.original == null) return;
                var keys = item.original.alphaKeys;
                for (int i = 0; i < keys.Length; i++) keys[i].alpha *= alpha;
                var faded = new Gradient();
                faded.SetKeys(item.original.colorKeys, keys);
                var colours = item.ps.colorOverLifetime;
                colours.color = new ParticleSystem.MinMaxGradient(faded);
            }

            public bool Tick()
            {
                images.RemoveAll(image => image == null);
                particles.RemoveAll(item => item.ps == null);
                if (fadeAt >= 0 && !behind)
                {
                    var k = Tuning<HitFeelTuning>.I;
                    float progress = Ease.Win(FxClock.RealT - fadeAt, 0, k.Duration(k.starFade));
                    alpha = Mathf.Lerp(1f, k.starOldAlpha, progress);
                    foreach (var image in images) image.alpha = alpha;
                    foreach (var item in particles) Tint(item);
                    if (progress >= 1)
                    {
                        behind = true;
                        foreach (var image in images) Under(image);
                        foreach (var item in particles) Under(item.ps);
                    }
                }
                // Delayed effects can still add to the look after its first short-lived pieces disappear.
                return images.Count > 0 || particles.Count > 0 || FxClock.RealT - began < Tuning<HitFeelTuning>.I.starTrackingWindow;
            }
        }
    }
}

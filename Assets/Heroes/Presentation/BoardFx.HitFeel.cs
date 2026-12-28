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

        static bool ReadableChains => SettingsStore.I.GetBool(HeroesSettings.ReadableChains);
        static bool OneBrightBlast => ReadableChains || SettingsStore.I.GetBool(HeroesSettings.OneStar);
        static bool LightNextBlast => ReadableChains || SettingsStore.I.GetBool(HeroesSettings.LightNext);

        void ResetBlastLooks()
        {
            pendingBlasts.Clear();
            blastLooks.Clear();
            brightCentre = null;
            blastLink = 0;
        }

        internal void FinishBlasts(int chain = 0)
        {
            if (pendingBlasts.Count == 0) blastLink = 0; else DrawBlasts(chain);
        }
        void DrawBlasts(int chain)
        {
            chain = Mathf.Max(chain, blastLink);
            var k = Tuning<HitFeelTuning>.I;
            bool sharedCentre = chain >= k.starFromLink;
            GameEvent winner = null;
            if (sharedCentre)
            {
                if (brightCentre != null && brightCentre.Alive) brightCentre.go.SetActive(false);
                EndItem(brightCentre);
                // a match of this same step has dimmed the older looks already, and its own look stays
                if (!SameLink(linkAt)) foreach (var old in blastLooks) old.Leave();
                foreach (var e in pendingBlasts)
                    if (winner == null || BlastSize(e) >= BlastSize(winner)) winner = e;
            }

            // emptied first: an error while drawing must not leave the same blasts to fail again every frame
            var blasts = pendingBlasts.ToArray();
            pendingBlasts.Clear();
            foreach (var e in blasts)
            {
                bool main = e == winner;
                // Link fades the pictures of the last link, the same as without this switch; the look dims what Link leaves alone
                Observed(() =>
                {
                    FinishPrimeMark(e.Int("at"), !sharedCentre);
                    if (sharedCentre && !main) BoardLook.SecondaryBlast(this, e);
                    else BoardLook.Blast(this, e, sharedCentre);
                    if (main)
                    {
                        Star(e, chain, k);
                        if (ReadableChains) UnderGemTail(e, k);
                    }
                });
            }
            blastLink = 0;
        }

        /// <summary>One bright centre, for a match: from link starFromLink on, the dust and sparks of older links fade back.</summary>
        void MatchLook(GameEvent e)
        {
            if (e.Int("chain") >= Tuning<HitFeelTuning>.I.starFromLink && !SameLink(linkAt)) foreach (var old in blastLooks) old.Leave();
            Observed(() => BoardLook.Match(this, e));
        }

        void Observed(System.Action draw)
        {
            var look = new BlastLook(ReadableChains ? S.Layer(FxLayer.Travel) : null);
            blastLooks.Add(look);
            Link(() => S.ObserveBoardEffects(look.Add, draw));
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
            float bright = k.starRingBright;
            if (ReadableChains) { reach *= k.chainRingSize; bright = k.chainRingBright; }
            if (ReducedMotion)
                S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.RingThin), p, Vector2.one * (reach * 2), glow, FxMat.Add(bright), life);
            else
                Fx.Ring(FxLayer.BoardFx, p, glow, k.starRingFrom, reach, life, bright, ReadableChains);
            brightCentre = S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Star), p, Vector2.one * k.starSize,
                Color.white, FxMat.Add(k.starBright), life, (it, u) => it.img.color = Fx.Hdr(Color.white, 1 - Ease.InQuad(u)), real: true);
            brightCentre.go.name = "Bright blast centre";
        }

        // A low-colour afterglow lives in the cell hierarchy, so falling gems cover it naturally.
        void UnderGemTail(GameEvent e, HitFeelTuning k)
        {
            int cell = e.Int("at");
            var gem = fx.CellRect(cell);
            var col = HeroesPalette.Glow(Mathf.Clamp(e.Int("k"), 0, 4));
            var pos = gem.parent is RectTransform root ? root.rect.size * 0.5f : Vector2.zero;
            if (gem.parent == null) return;
            var tail = S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Glow), pos, Vector2.one * k.starSize,
                Fx.Hdr(col, 0), FxMat.Add(1), k.Duration(k.starTailLife),
                (it, u) => it.img.color = Fx.Hdr(col, k.starOldAlpha * Ease.Bump(u, 0.15f)),
                k.Duration(k.starLife * 0.5f), true);
            tail.go.name = "Blast tail under gem";
            tail.rt.SetParent(gem.parent, false);
            tail.rt.SetSiblingIndex(gem.GetSiblingIndex());
        }

        void TickBlastLooks()
        {
            for (int i = blastLooks.Count - 1; i >= 0; i--)
                if (!blastLooks[i].Tick()) blastLooks.RemoveAt(i);
        }

        int nextBlastOrigin = -1, nextBlastColour, nextBlastKind;
        IReadOnlyList<int> newlyPrimed;
        int nextLightCell = -1;
        float nextLightStarts, nextLightSpan;
        FxItem nextLight, nextSpark;

        public void Primed(IReadOnlyList<int> cells) => newlyPrimed = cells;

        void ClearNextLight()
        {
            EndCue(nextLight);
            EndCue(nextSpark);
            nextLight = nextSpark = null;
            nextLightCell = -1;
        }

        static void EndCue(FxItem cue)
        {
            if (cue == null || !cue.Alive) return;
            cue.go.SetActive(false);
            cue.delay = 0;
            cue.started = true;
            EndItem(cue);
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
            int origin = nextBlastOrigin;
            var fresh = newlyPrimed;
            nextBlastOrigin = -1;
            newlyPrimed = null;
            var game = fx.G;
            if (origin < 0 || S == null || game?.prime == null) return;

            // Both the rules and the cue use first primed cell in post-gravity board order.
            int cell = System.Array.FindIndex(game.prime, primed => primed);
            ClearNextLight();
            if (cell < 0 || cell >= fallH.Length) return;
            var k = Tuning<HitFeelTuning>.I;
            float wait = (float)Data.SpecialStepT;
            nextLightSpan = Mathf.Min(wait, k.Duration(k.nextLightSeconds));
            if (nextLightSpan <= 0) return;
            float delay = wait - nextLightSpan;
            var from = HeroesFx.Cell(origin);
            var at = HeroesFx.Cell(cell);
            var to = at + Offset(cell);
            var glow = HeroesPalette.Glow(nextBlastColour);
            if (ReadableChains && !ReducedMotion && fresh != null)
            {
                foreach (int was in fresh)
                {
                    if (LandedCell(was) != cell || !CanReachNext(origin, was, game.gems[cell])) continue;
                    float room = Mathf.Max(0, nextLightSpan - k.chainSparkHold);
                    float pulse = Mathf.Min(room, Mathf.Min(k.chainSparkMax, Vector2.Distance(from, to) / Tuning<BoardLookTuning>.I.sweep));
                    if (pulse > 0) { SparkToNext(from, at, cell, glow, pulse, delay, k); delay += pulse; nextLightSpan -= pulse; }
                    break;
                }
            }

            nextLightCell = cell;
            nextLightStarts = FxClock.RealT + delay;
            var col = Fx.Hdr(glow, k.nextRimAlpha);
            nextLight = S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.RingThin), to,
                Vector2.one * k.nextRimSize, col, FxMat.Add(k.nextRimBright), nextLightSpan + k.nextLightGrace,
                (it, _) =>
                {
                    if (it != nextLight) return;
                    it.rt.anchoredPosition = at + Offset(cell);
                    it.rt.localScale = Vector3.one * NextGemScale(cell);
                    if (!game.prime[cell]) ClearNextLight();
                }, delay, true);
            nextLight.go.name = "Next special rim";
        }

        bool CanReachNext(int origin, int target, int colour)
        {
            if (origin == target) return false;
            int rows = Mathf.Abs(origin / Data.Gemc - target / Data.Gemc);
            int cols = Mathf.Abs(origin % Data.Gemc - target % Data.Gemc);
            return nextBlastKind == 4 || (nextBlastKind == 3 && (rows <= 1 || cols <= 1))
                || (nextBlastKind == 2 && colour == nextBlastColour) || (nextBlastKind == 1 && (rows == 0 || cols == 0));
        }

        void SparkToNext(Vector2 from, Vector2 at, int cell, Color glow, float seconds, float delay, HitFeelTuning k)
        {
            nextSpark = S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Streak), from,
                k.chainSparkSize, Fx.Hdr(glow, 0), FxMat.Add(k.nextRimBright), seconds, (it, u) =>
                {
                    var to = at + Offset(cell);
                    var path = to - from;
                    it.rt.anchoredPosition = Vector2.Lerp(from, to, Ease.OutQuad(u));
                    it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg);
                    it.img.color = Fx.Hdr(glow, Ease.Bump(u, 0.15f));
                }, delay, true);
            nextSpark.go.name = "Blast handoff spark";
        }

        /// <summary>Particles and travelling rays of one blast or match. Board pictures and words are faded by Link.</summary>
        sealed class BlastLook
        {
            readonly List<(ParticleSystem ps, Gradient original)> particles = new List<(ParticleSystem, Gradient)>();
            readonly List<CanvasGroup> rays = new List<CanvasGroup>();
            readonly RectTransform travel;
            readonly float began = FxClock.RealT;
            float fadeAt = -1;
            float alpha = 1f;

            public BlastLook(RectTransform travel) { this.travel = travel; }

            public void Leave() { if (fadeAt < 0) fadeAt = FxClock.RealT; }

            public void Add(GameObject obj)
            {
                if (!obj.TryGetComponent<ParticleSystem>(out var particle))
                {
                    if (obj.transform.parent == travel)
                    {
                        var group = obj.GetComponent<CanvasGroup>() ?? obj.AddComponent<CanvasGroup>();
                        rays.Add(group);
                        if (alpha < 1f) group.alpha = alpha;
                    }
                    return;
                }
                var item = (particle, particle.colorOverLifetime.color.gradient);
                particles.Add(item);
                if (alpha < 1f) Tint(item);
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
                particles.RemoveAll(item => item.ps == null);
                rays.RemoveAll(group => group == null);
                var k = Tuning<HitFeelTuning>.I;
                if (fadeAt >= 0 && alpha > k.starOldAlpha)
                {
                    float progress = Ease.Win(FxClock.RealT - fadeAt, 0, k.Duration(k.starFade));
                    float to = progress >= 1 ? k.starOldAlpha : Mathf.Lerp(1f, k.starOldAlpha, Mathf.Floor(progress * 4) / 4);   // four steps: each one builds a gradient per system
                    if (to < alpha)
                    {
                        alpha = to;
                        foreach (var item in particles) Tint(item);
                        foreach (var group in rays) group.alpha = alpha;
                    }
                }
                // Delayed effects can still add to the look after its first short-lived pieces disappear.
                return particles.Count > 0 || rays.Count > 0 || FxClock.RealT - began < k.starTrackingWindow;
            }
        }
    }
}

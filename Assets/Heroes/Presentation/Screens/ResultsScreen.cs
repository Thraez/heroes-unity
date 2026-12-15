using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;
using Heroes.VFX;

namespace Heroes.Presentation
{
    /// <summary>
    /// Win or loss, drawn stars, the score counting up, header, summary, stats, bests, feats, Copy result (daily fights),
    /// Fight again and Change team. On a win the three stars are drawn from code (no font glyph): the won ones stamp in one
    /// by one with a ray burst behind them, the rest stay as outlines. The motion plays once and then holds; with menu
    /// motion off (tests) the screen opens on its finished state.
    /// </summary>
    public sealed class ResultsScreen : MenuScreen
    {
        TextMeshProUGUI verdict, header, summary, stats, scoreLine; UiButton copy; string copyText; Image breakArt;
        const float BreakHeight = 460;
        Game shown; string statText;

        RectTransform starRow;
        readonly Image[] starFull = new Image[3], starHollow = new Image[3], rayA = new Image[3], rayB = new Image[3], glow = new Image[3];
        UiTicker ticker; float t; int starsWon; double scoreTarget; string scoreTail = "";

        public ResultsScreen(HeroesApp app) : base(app) { }

        public override void Build(RectTransform frame)
        {
            MakeModal(frame, "Results", null, false);
            var k = Tuning<UiKitTuning>.I;
            verdict = UiKit.Text(Card, "", T.fontTitle, T.text, TextAlignmentOptions.Center, FontStyles.Bold);
            // three drawn stars in a centred row
            starRow = UiKit.HBox(Card, "Stars", k.starGap, 0, TextAnchor.MiddleCenter);
            UiKit.Le(starRow.gameObject, minH: k.starSize, prefH: k.starSize, flexW: 1);
            for (int i = 0; i < 3; i++)
            {
                var slot = UiKit.Rect(starRow, "Star" + i);
                UiKit.Le(slot.gameObject, minW: k.starSize, minH: k.starSize, prefW: k.starSize, prefH: k.starSize, flexW: 0);
                // behind the rays: a soft gold glow, starGlowSize across, that blooms as the star lands
                glow[i] = Centred(slot, "Glow", Heroes.VFX.FxTex.Get(FxShape.Glow), k.starGlow, 0);
                glow[i].rectTransform.sizeDelta = new Vector2(k.starGlowSize, k.starGlowSize);
                rayA[i] = Centred(slot, "RaysA", Heroes.VFX.FxTex.Get(FxShape.Star), k.starRays, 0);
                rayB[i] = Centred(slot, "RaysB", Heroes.VFX.FxTex.Get(FxShape.Star), k.starRays, 45);
                starHollow[i] = Centred(slot, "Hollow", UiKit.Star(true), k.starEmpty, 0);
                starFull[i] = Centred(slot, "Full", UiKit.Star(false), k.starWon, 0);
            }
            scoreLine = UiKit.Text(Card, "", k.scoreFont, T.accent, TextAlignmentOptions.Center, FontStyles.Bold);
            // The boss's broken art, shown on a win only. Hidden until a boss has some, so the screen is unchanged without it.
            breakArt = UiKit.Img(Card, "BreakArt", Color.white); breakArt.preserveAspect = true; breakArt.type = Image.Type.Simple;
            UiKit.Le(breakArt.gameObject, minH: BreakHeight, prefH: BreakHeight, flexW: 1);
            breakArt.gameObject.SetActive(false);
            header = UiKit.Text(Card, "", T.fontHeading, T.text, TextAlignmentOptions.Center, FontStyles.Bold);
            summary = UiKit.Text(Card, "", T.fontHelp, T.textMuted, TextAlignmentOptions.Center);
            stats = UiKit.Text(Card, "", T.fontBody, T.text, TextAlignmentOptions.Center);   // centred under the centred header
            stats.lineSpacing = 12;
            copy = UiKit.Button(Card, "Copy result", T, false, () =>
            {
                GUIUtility.systemCopyBuffer = copyText;
                copy.SetLabel(GUIUtility.systemCopyBuffer == copyText ? "Copied" : "Copy failed");
            });
            UiKit.Button(Card, "Fight again", T, true, () => app.FightAgain());
            UiKit.Button(Card, "Change team", T, false, () => app.OpenTeamPick());
            ticker = Root.gameObject.AddComponent<UiTicker>(); ticker.tick = Tick; ticker.enabled = false;
        }

        static Image Centred(Transform parent, string name, Sprite sprite, Color c, float angle)
        {
            var im = UiKit.Img(parent, name, c); im.sprite = sprite; im.type = Image.Type.Simple;
            var r = im.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = Vector2.zero;
            float s = Tuning<UiKitTuning>.I.starSize; r.sizeDelta = new Vector2(s, s); r.localRotation = Quaternion.Euler(0, 0, angle);
            return im;
        }

        /// <summary>
        /// The bests and feats of a finished fight. With save on it records them like a real result. With save off (Fight Launcher
        /// fights are tools, not play) it only reads: nothing is written, and nothing is called a new best or a new feat.
        /// </summary>
        public static BestUpdate Tally(SettingsStore store, Game g, bool save, out List<string> earned, out List<string> fresh)
        {
            string key = store.BestKeyFor(g);
            earned = Rules.FeatsEarned(g);
            if (save)
            {
                var u = store.RecordFight(key, g.won, g.score, g.stars, g.made, g.bestHit, g.maxChain);
                fresh = store.AddFeats(earned);
                return u;
            }
            fresh = new List<string>();
            return new BestUpdate { Best = store.GetBest(key) ?? new BestRecord() };
        }

        /// <summary>Fill the screen from a finished fight. Records the best and the feats once per fight, unless save is off.</summary>
        public void Present(Game g, DayInfo daily, bool save = true)
        {
            bool fresh = false;
            if (!ReferenceEquals(shown, g))
            {
                shown = g; fresh = true;
                var u = Tally(Store, g, save, out var fe, out var newFeats);
                statText = FightText.Stats(g, T, u, fe, newFeats, true);
                if (!save) statText += "\n<size=80%>" + UiKit.Tint("Launcher fight: bests and feats are not saved", T.textMuted) + "</size>";
                scoreTail = FightText.ContractNote(g) + (u.NewScore ? "  " + UiKit.Tint("new best", T.text) : "");
            }
            verdict.text = g.won ? UiKit.Tint("VICTORY", T.toggleOn) : UiKit.Tint("DEFEAT", T.danger);
            var art = g.won && g.boss != null ? HeroArtLibrary.BossArt(g.boss.D.Name) : null;
            breakArt.sprite = art != null ? art.broken : null; breakArt.gameObject.SetActive(breakArt.sprite != null);
            header.text = FightText.Header(g);
            summary.text = FightText.Summary(g);
            stats.text = statText;
            copy.SetActive(daily != null);
            copy.SetLabel("Copy result");
            if (daily != null)
            {
                var on = new List<string>();
                foreach (var sw in Data.LabSwitches) if (Store.GetBool(sw.Key)) on.Add(sw.Key);
                copyText = FightText.DailyText(daily, g, on);
            }
            // stars and the score line belong to a win (the HTML block shows them only then)
            starsWon = Mathf.Clamp(g.stars, 0, 3); scoreTarget = g.score;
            starRow.gameObject.SetActive(g.won); scoreLine.gameObject.SetActive(g.won);
            if (g.won && fresh && MenuMotion.Plays) { t = 0; ticker.enabled = true; Apply(); }
            else { ticker.enabled = false; t = 1e6f; Apply(); }
        }

        void Tick(float dt)
        {
            var k = Tuning<UiKitTuning>.I;
            float before = t;
            t += dt; Apply();
            // one star sound as each won star appears (only the animated count-up gets here, so a held screen stays quiet)
            for (int i = 0; i < starsWon; i++) { float at = k.starFirst + i * k.starStep; if (before < at && t >= at) Heroes.Presentation.Audio.HeroesAudio.Star(i); }
            float end = Mathf.Max(k.countDelay + k.countTime + k.scorePunchTime, k.starFirst + 2 * k.starStep + Mathf.Max(k.starPopTime, k.starRayTime));
            if (t > end) { t = 1e6f; Apply(); ticker.enabled = false; }
        }

        /// <summary>Draws the stars and score at time t since the screen opened. A huge t is the finished, held state.</summary>
        void Apply()
        {
            var k = Tuning<UiKitTuning>.I; bool reduced = MenuMotion.Reduced;
            for (int i = 0; i < 3; i++)
            {
                bool won = i < starsWon;
                starHollow[i].color = k.starEmpty;
                starFull[i].gameObject.SetActive(won);
                if (!won) { rayA[i].gameObject.SetActive(false); rayB[i].gameObject.SetActive(false); glow[i].gameObject.SetActive(false); continue; }
                float start = k.starFirst + i * k.starStep;
                float q = (t - start) / Mathf.Max(0.01f, k.starPopTime);
                var fr = starFull[i].rectTransform;
                if (q <= 0) { fr.localScale = Vector3.zero; }
                else
                {
                    float sc = reduced ? 1f : Mathf.Lerp(k.starPopFrom, 1f, Ease.OutCubic(q));
                    fr.localScale = new Vector3(sc, sc, 1);
                    var c = k.starWon; c.a *= Ease.OutCubic(q * 2f); starFull[i].color = c;
                }
                // the rays flash out from the star as it lands, turning a little, then fade
                float land = start + k.starPopTime * 0.55f;
                float r = (t - land) / Mathf.Max(0.01f, k.starRayTime);
                bool rays = r > 0 && r < 1;
                rayA[i].gameObject.SetActive(rays); rayB[i].gameObject.SetActive(rays); glow[i].gameObject.SetActive(rays);
                if (rays)
                {
                    var gc = k.starGlow; gc.a *= 1f - Ease.InQuad(r); glow[i].color = gc;
                    float gs = 0.7f + 0.3f * Ease.OutCubic(r); glow[i].rectTransform.localScale = new Vector3(gs, gs, 1);
                    float rs = 0.6f + (k.starRayScale - 0.6f) * Ease.OutCubic(r);
                    var rc = k.starRays; rc.a *= 1f - Ease.InQuad(r);
                    rayA[i].color = rc; rayB[i].color = rc;
                    rayA[i].rectTransform.localScale = new Vector3(rs, rs, 1); rayB[i].rectTransform.localScale = new Vector3(rs * k.starRayInner, rs * k.starRayInner, 1);
                    rayA[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 25f * r); rayB[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45f - 25f * r);
                }
            }
            // score: counts from 0 with an ease out, then a small punch when it lands; the note and "new best" come with the landing
            float p = Mathf.Clamp01((t - k.countDelay) / Mathf.Max(0.01f, k.countTime));
            bool landed = p >= 1;
            scoreLine.text = "Score " + (landed ? FightText.Num(scoreTarget) : System.Math.Round(scoreTarget * Ease.OutCubic(p)).ToString("0", System.Globalization.CultureInfo.InvariantCulture)) + (landed ? scoreTail : "");
            float pq = (t - k.countDelay - k.countTime) / Mathf.Max(0.01f, k.scorePunchTime);
            float punch = !reduced && pq > 0 && pq < 1 ? 1f + k.scorePunch * Mathf.Sin(Mathf.PI * pq) : 1f;
            scoreLine.rectTransform.localScale = new Vector3(punch, punch, 1);
        }

        /// <summary>For capture tests: jump the stars and count-up to a time since the screen opened.</summary>
        public void SeekForTest(float seconds) { t = seconds; Apply(); }
    }
}

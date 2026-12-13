using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>Win or loss, header, summary, score and stars, bests, feats, Copy result (daily fights), Fight again and Change team.</summary>
    public sealed class ResultsScreen : MenuScreen
    {
        TextMeshProUGUI verdict, header, summary, stats; UiButton copy; string copyText; Image breakArt;
        const float BreakHeight = 460;
        Game shown; string statText;

        public ResultsScreen(HeroesApp app) : base(app) { }

        public override void Build(RectTransform frame)
        {
            MakeModal(frame, "Results", null, false);
            verdict = UiKit.Text(Card, "", T.fontTitle, T.text, TextAlignmentOptions.Center, FontStyles.Bold);
            // The boss's broken art, shown on a win only. Hidden until a boss has some, so the screen is unchanged without it.
            breakArt = UiKit.Img(Card, "BreakArt", Color.white); breakArt.preserveAspect = true; breakArt.type = Image.Type.Simple;
            UiKit.Le(breakArt.gameObject, minH: BreakHeight, prefH: BreakHeight, flexW: 1);
            breakArt.gameObject.SetActive(false);
            header = UiKit.Text(Card, "", T.fontHeading, T.text, TextAlignmentOptions.Center, FontStyles.Bold);
            summary = UiKit.Text(Card, "", T.fontHelp, T.textMuted, TextAlignmentOptions.Center);
            stats = UiKit.Text(Card, "", T.fontBody, T.text);
            stats.lineSpacing = 12;
            copy = UiKit.Button(Card, "Copy result", T, false, () =>
            {
                GUIUtility.systemCopyBuffer = copyText;
                copy.SetLabel(GUIUtility.systemCopyBuffer == copyText ? "Copied" : "Copy failed");
            });
            UiKit.Button(Card, "Fight again", T, true, () => app.FightAgain());
            UiKit.Button(Card, "Change team", T, false, () => app.OpenTeamPick());
        }

        /// <summary>Fill the screen from a finished fight. Records the best and the feats once per fight.</summary>
        public void Present(Game g, DayInfo daily)
        {
            if (!ReferenceEquals(shown, g))
            {
                shown = g;
                string key = Store.BestKeyFor(g);
                var u = Store.RecordFight(key, g.won, g.score, g.stars, g.made, g.bestHit, g.maxChain);
                var fe = Rules.FeatsEarned(g);
                var fresh = Store.AddFeats(fe);
                statText = FightText.Stats(g, T, u, fe, fresh);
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
        }
    }
}

using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>The boss info modal the HTML opens when you tap the boss: its name, element, the trait lines, the mega rule, the break rule (Break meter on) and the attack pattern.</summary>
    public sealed class BossInfoModal : MenuScreen
    {
        TextMeshProUGUI title, tag, traits, small; UiButton close;
        RectTransform header, backdrop; Image bust;
        const float BustSize = 190;
        public BossInfoModal(HeroesApp app) : base(app) { }

        public override void Build(RectTransform frame)
        {
            MakeModal(frame, "BossInfo", null, false);
            // The header holds the name, the element tag, the bust and the trait lines, so a painted splash can sit behind just them.
            header = UiKit.VBox(Card, "Header", T.spacing, T.padding * 0.5f);
            var top = UiKit.HBox(header, "Top", T.spacing, 0, TextAnchor.MiddleLeft);
            var names = UiKit.VBox(top, "Names", 6, 0, TextAnchor.MiddleLeft); UiKit.Le(names.gameObject, flexW: 1);
            title = UiKit.Text(names, "", T.fontTitle, T.text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            tag = UiKit.Text(names, "", T.fontSmall, T.text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            bust = UiKit.Img(top, "Bust", Color.white); bust.preserveAspect = true; bust.type = Image.Type.Simple;
            UiKit.Le(bust.gameObject, minW: BustSize, minH: BustSize, prefW: BustSize, prefH: BustSize, flexW: 0);
            bust.gameObject.SetActive(false);
            traits = UiKit.Text(header, "", T.fontBody, T.text);
            small = UiKit.Text(Card, "", T.fontHelp, T.textMuted);
            close = UiKit.Button(Card, "Close", T, true, () => app.CloseBossInfo());
        }

        public static string MegaLine(BossState b)
        {
            var m = b.D.Mega;
            return "Mega: " + m.Name + " lands for " + FightText.Num(m.Mul) + " times a " + (m.Kind == "sweep" ? "sweep on everyone" : "strike") + ". " + b.MegaNeed + " damage while it charges breaks it.";
        }

        public static string PatternLine(BossDef d)
        {
            var sb = new StringBuilder("Pattern: ");
            for (int i = 0; i < d.Pat.Length; i++) { if (i > 0) sb.Append(", "); sb.Append(d.Pat[i]); }
            return sb.Append(". Every ").Append(Data.MegaEvery).Append("th attack is the mega.").ToString();
        }

        public void Present(Game g)
        {
            var b = g.boss; var d = b.D;
            int idx = System.Array.IndexOf(Data.Bosses, d);
            title.text = UiKit.Tint(d.Name, T.BossName(Mathf.Max(0, idx)));
            tag.text = UiKit.Tint(Data.Cols[d.El].Name.ToUpperInvariant(), T.Element(d.El));
            var sb = new StringBuilder();
            foreach (var t in d.Traits) sb.Append(t).Append("\n\n");
            traits.text = sb.ToString().TrimEnd();
            var s2 = new StringBuilder(MegaLine(b)).Append("\n\n").Append(PatternLine(d));
            if (g.lab.@break) s2.Append("\n\nBreak meter: strong-element damage and every ability fill it. Full, the boss skips its next attack, takes 50% more for 2 moves, and a mega in progress is cancelled.");
            small.text = s2.ToString();

            var art = HeroArtLibrary.BossArt(d.Name);
            // the splash already shows the boss behind the header, so the bust is only the fallback when there is no splash
            bool hasSplash = art != null && art.splash != null;
            bust.sprite = art != null && !hasSplash ? art.bust : null; bust.gameObject.SetActive(bust.sprite != null);
            if (backdrop != null) { backdrop.SetParent(null, false); Object.Destroy(backdrop.gameObject); backdrop = null; }
            backdrop = UiKit.Backdrop(header, art != null ? art.splash : null, T.panel, 0.55f, 0);
            if (backdrop != null) backdrop.SetAsFirstSibling();
        }
    }
}

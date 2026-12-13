using System.Text;
using TMPro;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>The boss info modal the HTML opens when you tap the boss: its name, element, the trait lines, the mega rule, the break rule (Break meter on) and the attack pattern.</summary>
    public sealed class BossInfoModal : MenuScreen
    {
        TextMeshProUGUI title, tag, traits, small; UiButton close;
        public BossInfoModal(HeroesApp app) : base(app) { }

        public override void Build(RectTransform frame)
        {
            MakeModal(frame, "BossInfo", null, false);
            title = UiKit.Text(Card, "", T.fontTitle, T.text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            tag = UiKit.Text(Card, "", T.fontSmall, T.text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            traits = UiKit.Text(Card, "", T.fontBody, T.text);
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
        }
    }
}

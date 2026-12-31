using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The combo meter beside the boss (Lab switch 'combo', Rules.ComboEnd): the move's plain damage adds up as each shot
    /// lands, and the chain's multiplier grows next to it. When the chain is over the multiplier slams into the pot, which
    /// jumps to the whole: pot times multiplier, what the boss really lost to the board.
    /// </summary>
    public sealed partial class DamageNumbers
    {
        Game G => fx.G;
        bool ComboOn => (G != null && G.lab != null && G.lab.combo) && G.vault == null;
        bool potOpen; double comboTotal, comboMul = 1; int comboLinks;
        int slamN; float slamT; Vector2 slamFrom;

        static string MulText(double m) => "x" + m.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Seconds from the last shot's landing to the slam.</summary>
        internal float ComboSlamIn { get { var k = Tuning<DamageNumbersTuning>.I; return 0.03f + k.comboHold + k.comboSlam; } }

        /// <summary>The rules' sum of a finished move: kept until the last shot has landed (Tick calls ChainEnd then).</summary>
        internal void Combo(int links, double mul, double total) { comboLinks = links; comboMul = mul; comboTotal = total; if (links < 2) potOpen = false; }

        void StartSlam(int n, DamageNumbersTuning k)
        {
            if (comboLinks < 2) { potOpen = false; FinishPersistentChain(k.chainLife, k); return; }   // the fight or the boss ended first
            slamN = n; slamT = 0; slamFrom = chainCounter != null && chainCounter.Alive ? chainCounter.rt.anchoredPosition : k.comboMulAt;
            if (fx.G.res != null) Slam();   // the next move is already going: no time for the slide
        }

        void SlamTick(float dt)
        {
            if (slamN == 0) return;
            var k = Tuning<DamageNumbersTuning>.I; slamT += dt;
            float p = Mathf.Clamp01((slamT - k.comboHold) / Mathf.Max(0.01f, k.comboSlam));
            if (chainCounter != null && chainCounter.Alive && !Calm) chainCounter.rt.anchoredPosition = Vector2.Lerp(slamFrom, k.comboPotAt, p * p);
            if (p >= 1) Slam();
        }

        void Slam()
        {
            var k = Tuning<DamageNumbersTuning>.I; int n = slamN, lv = Mathf.Clamp(n, 0, 5), past = Mathf.Clamp(n - 2, 0, 5);
            slamN = 0; potOpen = false; comboLinks = 0; HidePersistentChain();
            if (total == null || !total.Alive) MakeTotal();
            if (total == null || totalText == null) return;
            totalSum = comboTotal; totalLast = HeroesFx.Now;
            totalText.text = Mathf.RoundToInt((float)comboTotal).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            totalText.color = lv < 3 ? k.chainLowColour : k.chainColours[lv]; totalText.fontSize = k.comboEndSize.x + k.comboEndSize.y * past;
            if (totalNote != null) { totalNote.text = n + " CHAIN  " + MulText(comboMul); totalNote.color = totalText.color; totalNote.rectTransform.anchoredPosition = new Vector2(0, totalText.fontSize * 0.5f + k.elementWordSize * 0.5f); }
            total.age = 0; total.life = k.totalLife;
            totalPop = totalPopLen = k.totalEndTime; totalPopAmt = k.totalEndPunch.x + k.totalEndPunch.y * past;
            if (n >= k.chainBurstFrom) ChainBurst(n, k);
        }
    }
}

using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The feel of the plain move, display only. The gem under the finger lifts on the frame it is touched (<see cref="Finger"/>)
    /// and settles as it slides. It says the touch was heard, never what a swap would do. The match a swap made
    /// waits the few frames the swapped gem needs to arrive, then bursts and pushes its neighbours (<see cref="BurstWait"/>).
    /// </summary>
    public sealed partial class BoardFx
    {
        /// <summary>The cell picked by a tap, or -1: its gem stays lifted until the second tap.</summary>
        public int Picked = -1;
        /// <summary>The cell under the finger, or -1: its gem lifts.</summary>
        public int Finger = -1;
        readonly float[] lift = new float[FightLayout.MostCells];
        int slideA = -1, slideB = -1;

        void ResetMove()
        {
            System.Array.Clear(lift, 0, 25);
            for (int j = 0; j < FightLayout.Cells; j++) pushT[j] = giveT[j] = 99;
            waitFrame = -1; lateBorn.Clear();
            Picked = Finger = slideA = slideB = -1;
        }

        void MoveTick(float dt)
        {
            var tk = Tuning<BoardFxTuning>.I;
            for (int j = 0; j < FightLayout.Cells; j++)
            {
                if (pushT[j] < 99) pushT[j] += dt;
                if (giveT[j] < 99) giveT[j] += dt;
                float want = j == Finger || j == Picked ? 1 : 0;
                if (lift[j] != want) lift[j] = Mathf.MoveTowards(lift[j], want, dt / Mathf.Max(0.01f, tk.liftTime));
            }
        }

        float LiftScale(int j) => lift[j] <= 0 ? 1 : 1 + Tuning<BoardFxTuning>.I.liftScale * Ease.OutQuad(lift[j]);

        /// <summary>A swap starts: each gem takes its lift along and settles on the way.</summary>
        void SlideStart(int a, int b)
        {
            slideA = a; slideB = b; Finger = -1;
            (lift[a], lift[b]) = (lift[b], lift[a]);
        }

        // ------------------------------------------------------------------ arrive, then burst

        readonly Vector2[] pushBy = new Vector2[FightLayout.MostCells]; readonly float[] pushT = new float[FightLayout.MostCells];
        int waitFrame = -1; float waitFor;
        readonly List<(int land, int kind, IReadOnlyList<int> group, int from)> lateBorn = new List<(int, int, IReadOnlyList<int>, int)>();

        /// <summary>The wait of this frame's match, 0 for anything but the first match of a plain swap.</summary>
        float WaitNow => waitFrame == Time.frameCount ? waitFor : 0;

        /// <summary>
        /// Seconds the look of this match waits so the swapped gem is seen to arrive. The rules match, clear and drop in the
        /// frame of the swap, so without it the gem burst in its new cell before it had moved. Only the first link of a swap
        /// waits, and not when a blast, a fusion or a cast goes off in the same step. One answer for the whole step.
        /// </summary>
        public float BurstWait(GameEvent e)
        {
            if (waitFrame == Time.frameCount) return waitFor;
            var tk = Tuning<BoardFxTuning>.I; var cells = e.Ints("cells"); var g = fx.G;
            if (S == null || g == null || cells == null || tk.arrive <= 0 || slideA < 0 || e.Int("chain") > 1) return 0;
            int at = Contains(cells, slideA) ? slideA : Contains(cells, slideB) ? slideB : -1;
            if (at < 0 || swapT[at] > 0) return 0;
            int most = 0;
            foreach (var x in g.ev)
            {
                if (x.T == "blast" || x.T == "fusion" || x.T == "special" || x.T == "spell") return 0;
                if (x.T == "fall") foreach (int f in x.Ints("fall")) { if (f < 0) return 0; most = Mathf.Max(most, f); }
            }
            float way = Mathf.Clamp01(swapFrom[at].magnitude / tk.fallPerCell * 1.5f);   // a held or dragged gem has less far to go
            float room = (float)Data.StepT - tk.landSpare - Mathf.Sqrt(2 * most * tk.fallPerCell / tk.gravity);
            waitFrame = Time.frameCount;
            return waitFor = Mathf.Max(0, Mathf.Min(tk.arrive * way * (CutsceneDirector.FastMode ? tk.arriveFast : 1), room));
        }

        /// <summary>The matched gems as they stood, with the swapped one sliding in, until the burst takes over.</summary>
        void HoldGems(IReadOnlyList<int> cells, float wait)
        {
            if (fx.game == null) return;
            foreach (int j in cells)
            {
                if (j < 0 || j >= FightLayout.Cells) continue;
                bool slides = j == slideA || j == slideB; int was = j == slideA ? slideB : j == slideB ? slideA : j;
                Vector2 home = HeroesFx.Cell(j), from = slides ? swapFrom[j] : Vector2.zero; float born = HeroesFx.Now, up = LiftScale(j);
                var tk = Tuning<BoardFxTuning>.I;
                var it = S.Group(FxLayer.BoardFx, home + from, wait + 0.02f, (q, p) =>
                {
                    float k = SwapEase((HeroesFx.Now - born) / tk.swapTime, tk);
                    q.rt.anchoredPosition = home + from * (1 - k); q.rt.localScale = Vector3.one * Mathf.Lerp(up, 1, k);
                }, 0, true);
                fx.game.GemCopy(was, it.rt);   // the cells still show the board from before the swap
            }
        }

        /// <summary>Draws a match, now or when the swapped gem has arrived, with the special it made.</summary>
        void Burst(GameEvent e, IReadOnlyList<int> cells, System.Action draw)
        {
            float wait = WaitNow;
            if (wait <= 0 || cells == null) { draw(); Push(e, cells); return; }
            HoldGems(cells, wait);
            S.After(wait, () =>
            {
                draw(); Push(e, cells);
                for (int i = lateBorn.Count - 1; i >= 0; i--)
                    if (ReferenceEquals(lateBorn[i].group, cells)) { var b = lateBorn[i]; lateBorn.RemoveAt(i); Slam(b.land, b.kind, b.group, b.from); }
            }, true);
        }

        /// <summary>A special made by a waiting match stays unseen until that match bursts. False: draw it now.</summary>
        bool BornLater(int land, int kind, IReadOnlyList<int> group, int from)
        {
            if (WaitNow <= 0 || group == null) return false;
            slamT[land] = -WaitNow - 0.05f;   // unseen; Slam starts its clock
            lateBorn.Add((land, kind, group, from)); return true;
        }

        /// <summary>The burst pushes the gems beside it outward for a moment. Gems that fall do not feel it.</summary>
        void Push(GameEvent e, IReadOnlyList<int> cells)
        {
            if (cells == null || ReducedMotion) return;
            var tk = Tuning<BoardFxTuning>.I; int n = Mathf.Max(cells.Count, e.Int("n"));
            float px = n >= 5 ? tk.push.z : n == 4 ? tk.push.y : tk.push.x;
            var by = new Vector2[FightLayout.MostCells];
            foreach (int m in cells)
                foreach (int d in new[] { -5, 5, -1, 1 })
                {
                    int j = m + d; if (j < 0 || j >= FightLayout.Cells || (d == 1 && j % 5 == 0) || (d == -1 && m % 5 == 0) || Contains(cells, j)) continue;
                    by[j] += (HeroesFx.Cell(j) - HeroesFx.Cell(m)).normalized;
                }
            for (int j = 0; j < FightLayout.Cells; j++) if (by[j] != Vector2.zero) { pushBy[j] = by[j].normalized * px; pushT[j] = 0; }
        }

        Vector2 PushOffset(int j)
        {
            var tk = Tuning<BoardFxTuning>.I; if (pushT[j] >= tk.pushTime.x || fallH[j] > 0) return Vector2.zero;
            float p = pushT[j] / tk.pushTime.x, o = tk.pushTime.y;
            return pushBy[j] * (p < o ? Ease.OutQuad(p / o) : 1 - Ease.InOutSine((p - o) / (1 - o)));
        }

        /// <summary>From Fall: a gem that slid into its cell and drops from there keeps its slide.</summary>
        void CarrySlide(IReadOnlyList<int> fall, float[] oldT)
        {
            if (slideA < 0) return; var tk = Tuning<BoardFxTuning>.I;
            Vector2 fa = swapFrom[slideA], fb = swapFrom[slideB]; float ta = oldT[0], tb = oldT[1];
            for (int j = 5; j < FightLayout.Cells && j < fall.Count; j++)
            {
                int src = fall[j] > 0 ? j - 5 * fall[j] : -1; if (src < 0) continue;
                if (src == slideA && ta < tk.swapTime) { swapFrom[j] = fa; swapT[j] = ta; }
                else if (src == slideB && tb < tk.swapTime) { swapFrom[j] = fb; swapT[j] = tb; }
            }
        }

        // ------------------------------------------------------------------ weight

        readonly float[] giveT = new float[FightLayout.MostCells], giveBy = new float[FightLayout.MostCells];

        /// <summary>From Fall: the gems hang for a moment, then drop one after another from the bottom of each column. The last still
        /// lands inside the rules step, so nothing waits for it.</summary>
        void HangFalls(float wait)
        {
            var tk = Tuning<BoardFxTuning>.I; float step = (float)Data.StepT - tk.landSpare;
            for (int c = 0; c < 5; c++)
            {
                int k = 0;
                for (int j = FightLayout.LowRow + c; j >= 0; j -= 5)
                {
                    if (lastFall[j] <= 0) continue;
                    float room = Mathf.Max(wait, step - fallLand[j]);
                    fallT[j] = -Mathf.Min(wait + tk.hang + tk.stagger * k++, room);
                }
            }
        }

        /// <summary>How hard a gem lands: light after one cell, heavy after a long fall.</summary>
        float LandWeight(int j)
        {
            var tk = Tuning<BoardFxTuning>.I;
            return Mathf.Lerp(tk.landWeight.x, tk.landWeight.y, Mathf.InverseLerp(tk.fallPerCell, tk.landLong, fallH[j]));
        }

        /// <summary>A gem has landed on cell j: the one at rest under it gives way a little, and the one under that a little less.</summary>
        void Give(int j)
        {
            if (ReducedMotion) return;
            float by = LandWeight(j) * Tuning<BoardFxTuning>.I.give.x;
            for (int d = j + 5; d < FightLayout.Cells && by > 0.05f; d += 5, by *= 0.5f) { if (fallH[d] > 0) return; giveT[d] = 0; giveBy[d] = by; }
        }

        float GiveNow(int j)
        {
            float life = Tuning<BoardFxTuning>.I.give.y; if (giveT[j] >= life || fallH[j] > 0) return 0;
            return giveBy[j] * Ease.Bump(giveT[j] / life, 0.3f);
        }

        /// <summary>The later cell of two that are changing places: its tile would be drawn over the gem that leaves it. -1 when nothing slides.</summary>
        int SlideUnder()
        {
            float t = Tuning<BoardFxTuning>.I.swapTime;
            return slideA >= 0 && (swapT[slideA] < t || swapT[slideB] < t) ? Mathf.Max(slideA, slideB) : -1;
        }
    }
}

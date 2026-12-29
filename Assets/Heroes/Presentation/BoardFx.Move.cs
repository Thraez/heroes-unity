using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The feel of the plain move, display only. The gem under the finger lifts on the frame it is touched (<see cref="Finger"/>)
    /// and settles as it slides. It says the touch was heard, never what a swap would do.
    /// </summary>
    public sealed partial class BoardFx
    {
        /// <summary>The cell picked by a tap, or -1: its gem stays lifted until the second tap.</summary>
        public int Picked = -1;
        /// <summary>The cell under the finger, or -1: its gem lifts.</summary>
        public int Finger = -1;
        readonly float[] lift = new float[25];
        int slideA = -1, slideB = -1;

        void ResetMove()
        {
            System.Array.Clear(lift, 0, 25);
            Picked = Finger = slideA = slideB = -1;
        }

        void MoveTick(float dt)
        {
            var tk = Tuning<BoardFxTuning>.I;
            for (int j = 0; j < 25; j++)
            {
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

        /// <summary>The later cell of two that are changing places: its tile would be drawn over the gem that leaves it. -1 when nothing slides.</summary>
        int SlideUnder()
        {
            float t = Tuning<BoardFxTuning>.I.swapTime;
            return slideA >= 0 && (swapT[slideA] < t || swapT[slideB] < t) ? Mathf.Max(slideA, slideB) : -1;
        }
    }
}

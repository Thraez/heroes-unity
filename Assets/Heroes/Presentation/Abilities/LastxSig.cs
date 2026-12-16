using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>Ione's Night Cut (<see cref="Lastx"/>): how many cuts the team's lost health earns, how long each is, and the
    /// dark patch under the big number. The cuts themselves are painted (BandShot).</summary>
    internal static class LastxSig
    {
        static float EndFade(CineShot s, LastxTuning u) => 1 - s.Win(u.endFade.x, u.endFade.y);

        /// <summary>How many cuts the miss gives (cuts whose <see cref="LastxTuning.CutLook.from"/> it has reached).</summary>
        public static int CutCount(LastxTuning u, float miss)
        {
            int n = 0;
            if (u.cuts != null) foreach (var c in u.cuts) if (c != null && miss >= c.from - 1e-4f) n++;
            return Mathf.Max(1, n);
        }

        public static LastxTuning.CutLook Look(LastxTuning u, int i) =>
            u.cuts != null && i < u.cuts.Length && u.cuts[i] != null ? u.cuts[i] : new LastxTuning.CutLook();

        public static float Length(LastxTuning u, int i, float miss) => (u.bladeLength + u.bladeLengthGain * miss) * Look(u, i).scale;

        /// <summary>A soft dark patch under the big damage number (made after the light, so it draws over it), for contrast.</summary>
        public static void Backing(CineShot s, LastxTuning u)
        {
            var col = u.backingColour; float peak = u.backingAlpha; var size = u.backingSize;
            s.Own(s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), s.Boss + u.backingOffset, size, Fx.Hdr(col, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float si = s.SinceImpact;
                it.img.color = Fx.Hdr(col, peak * Ease.Win(si, 0.01f, 0.05f) * EndFade(s, u));
            }, 0, true));
        }
    }
}

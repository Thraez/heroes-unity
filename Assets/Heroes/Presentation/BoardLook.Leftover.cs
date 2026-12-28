using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    public static partial class BoardLook
    {
        /// <summary>
        /// A blast or prism left over after the win goes off (Leftovers.cs): the beams or rays of the real thing, thinner and
        /// dimmer, and the gems break and are gone. No shake, freeze, word or painted sheet, so it does not read as a hit.
        /// </summary>
        internal static void Leftover(BoardFx b, Leftovers.Shot s, LeftoverTuning k)
        {
            var S = b.Host != null ? b.Host.S : null; if (S == null) return;
            var tk = Tuning<BoardLookTuning>.I; var p = HeroesFx.Cell(s.cell); int c = Mathf.Clamp(s.colour, 0, 4); var col = HeroesPalette.Glow(c); bool prism = s.kind == 2;
            Color Dim(Color x, float by) => new Color(x.r * by, x.g * by, x.b * by, 1);
            if (!prism) for (int a = 0; a < 4; a++) Beam(S, p, a * 90, EdgeDist(p, a), Dim(col, k.beam.y), tk.b1Beam * k.beam.x);
            else Flare(S, p, Dim(col, k.flare.y), tk.b2FlareSize * k.flare.x, tk.b2FlareLife, tk.b2FlareBright);
            var from = new List<Vector2>();
            for (int i = 0; i < s.cells.Count; i++)
            {
                int j = s.cells[i], kc = Mathf.Clamp(s.colours[i], 0, 4); var at = HeroesFx.Cell(j); float far = Vector2.Distance(at, p); from.Add(at);
                float wait = i == 0 ? 0 : prism ? Mathf.Min(tk.maxStagger, tk.b2RayBase + far / tk.prismRayDivisor) : Mathf.Min(tk.maxStagger, far / tk.sweep);
                if (prism && i > 0) Ray(S, p, at, Dim(HeroesPalette.Glow(kc), k.ray), HeroesPalette.Core(kc), wait);
                Pop(b, S, j, kc, wait, 0, 0, tk.blastPopSwell, null, null, k.flash);
            }
            var bits = ShardBurst(c, k.bits.x, 1, 1, tk); bits.lifeMax = Mathf.Min(bits.lifeMax, k.bitLife); bits.lifeMin = Mathf.Min(bits.lifeMin, bits.lifeMax * 0.6f);
            Fx.EmitAt(FxLayer.BoardFx, from, bits, k.bits.y);
        }
    }
}

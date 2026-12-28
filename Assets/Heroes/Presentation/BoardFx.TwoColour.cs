using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Abilities;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Lab 'twocolour': the gem on the right of Pell's gem counts as Tide and as its own colour. A ring of painted water runs round
    /// the rim of its square with a small Tide gem on one corner ("also Tide"), and nothing lies over the gem, so its own colour reads
    /// first. A gem that is Tide itself has the water and no small gem: it is one colour. Drawn from state like the boss's marks: it is there exactly while the rule works. Reduced motion: the water stands still.
    /// </summary>
    public sealed partial class BoardFx
    {
        FxItem poolRing; int poolCell = -1;

        void UpdatePool(Game g)
        {
            int at = -1; if (g.hpc != null && g.lab.twocolour) for (int s = 0; s < g.team.Length && at < 0; s++) at = Rules.GlowCell(g, s);
            if (at == poolCell && (at < 0 || (poolRing != null && poolRing.Alive))) return;
            if (poolRing != null) EndItem(poolRing); poolRing = null; poolCell = at; if (at >= 0) poolRing = PoolRing(at);
        }

        FxItem PoolRing(int j)
        {
            const float Half = 84, Corner = 40, Thick = 30, Badge = 62; const int Steps = 9;
            var grp = S.Group(FxLayer.BoardFx, HeroesFx.Cell(j), 99999f, null, 0, true);
            // a dark line under the water keeps it apart from a blue or a pale gem
            var under = ShieldMesh.Make(grp.rt, FxMat.Alpha()); var water = ShieldMesh.Make(grp.rt, FxMat.Alpha(), FxArt.Tex("tide-wash"));
            var back = KidImage(grp.rt, FxTex.Get(FxShape.Dot), new Vector2(68, 66), Vector2.one * (Badge + 14), FxMat.Alpha());
            var also = KidImage(grp.rt, BoardLook.Gem(1, 0), new Vector2(68, 66), Vector2.one * Badge, FxMat.Alpha());
            float run = 0;
            // the ring's inner edge point and its outward direction, all the way round a square with round corners
            var rim = new List<(Vector2 p, Vector2 d, float len)>(); float sum = 0;
            for (int q = 0; q < 4; q++)
                for (int i = 0; i <= Steps; i++)
                {
                    float a = (q * 90 + 90f * i / Steps) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var mid = new Vector2(q == 0 || q == 3 ? 1 : -1, q < 2 ? 1 : -1) * (Half - Corner); var p = mid + d * Corner;
                    if (rim.Count > 0) sum += (p - rim[rim.Count - 1].p).magnitude; rim.Add((p, d, sum));
                }
            sum += (rim[0].p - rim[rim.Count - 1].p).magnitude; rim.Add((rim[0].p, rim[0].d, sum));
            void Band(UnityEngine.UI.VertexHelper vh, float from, float to, bool painted)
            {
                for (int i = 0; i < rim.Count; i++)
                {
                    var (p, d, len) = rim[i]; float u = 2 * len / sum + run; float wave = painted ? 2.5f * Mathf.Sin(len * 0.05f + run * 40) : 0;
                    vh.AddVert(p + d * from, Color.white, new Vector4(u, 0.04f)); vh.AddVert(p + d * (to + wave), Color.white, new Vector4(u, 0.97f));
                    if (i > 0) { int v = 2 * i; vh.AddTriangle(v - 2, v - 1, v + 1); vh.AddTriangle(v - 2, v + 1, v); }
                }
            }
            under.build = vh => Band(vh, -7, 10, false); water.build = vh => Band(vh, -8, Thick - 8, true);
            float born = HeroesFx.Now;
            grp.tick = (it, p) =>
            {
                bool calm = ReducedMotion; float t = HeroesFx.Now - born, a = Mathf.Clamp01(t / 0.15f) * (fx.G != null && fx.G.hpc != null ? 1 : 0);
                it.rt.anchoredPosition = HeroesFx.Cell(j) + Offset(j); it.rt.localScale = Vector3.one * (calm ? 1 : Mathf.Lerp(1.25f, 1, Ease.OutCubic(Mathf.Clamp01(t / 0.25f))));
                run = calm ? 0 : t * 0.12f; if (fx.G != null && fx.G.ice[j] != 0) a *= 0.6f;   // the frost on a frozen gem shows through
                under.color = new Color(0.02f, 0.09f, 0.22f, 0.8f * a); water.color = new Color(1, 1, 1, a); water.SetVerticesDirty();
                float b = fx.G != null && fx.G.gems[j] != 1 ? a : 0; back.color = new Color(0.01f, 0.06f, 0.16f, 0.95f * b); also.color = new Color(1, 1, 1, b);
                also.rectTransform.localScale = Vector3.one * (calm ? 1 : 1 + 0.05f * Mathf.Sin(t * 3));
            };
            return grp;
        }
    }
}

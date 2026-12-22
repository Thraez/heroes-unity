using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Buoy (Mirel's piece reaches the bottom row): she lands in a splash (flip-tide-crown, its front half over her piece) and bobs
    /// on it, and a ring of water rolls out over the board. Each standing hero lifts, turns sea blue and shows the heal as the
    /// ring gets there. With High Tide it is only the splash: the wave carries the heal. It waits for the gem to land, so it is right after a swap, a fall and High Tide alike. Reduced motion: the
    /// splash stands still, the heroes light up at once.
    /// </summary>
    public static class BuoyWater
    {
        const string Crown = "flip-tide-crown";

        /// <summary>Plays it at cell j; false when the sheet is missing, so the caller draws its burst.</summary>
        public static bool Play(HeroesFx fx, Game g, int j, Color heal, float glow)
        {
            var S = fx.S; if (S == null || g == null || !FxArt.Usable(Crown)) return false;
            var k = Tuning<HighTideTuning>.I; bool calm = ElementFx.Calm, fast = CutsceneDirector.FastMode; var at = HeroesFx.Cell(j);
            float land = calm ? 0 : fx.Board.LandIn(j) * 0.9f, share = fast ? k.fastShare : 1;
            Fx.Flip(FxLayer.BoardFx, Crown, at + Vector2.down * k.crown.z, k.crown.x, k.crown.y * (fast ? 0.8f : 1), null, 0, 1, land, true);
            fx.Board.Bob(j, land); if (fx.Board.TideOn) return true;   // High Tide's wave is the ring, and shows both heals as it gets there
            float reach = 0; foreach (var h in Rules.Living(g)) if (h.Slot >= 0 && h.Slot < 5) reach = Mathf.Max(reach, (HeroesFx.CardFeet(h.Slot) - at).magnitude);
            if (reach <= 0) return true;
            float roll = k.ring.x * share, start = land + 0.05f; if (!calm) Ring(S, k, at, reach + 60, roll, start);
            foreach (var h in Rules.Living(g))
            {
                if (h.Slot < 0 || h.Slot >= 5) continue;
                int s = h.Slot; float there = calm ? 0 : start + roll * (HeroesFx.CardFeet(s) - at).magnitude / (reach + 60);
                if (there > 0) fx.HoldHero(s, there + 0.02f);
                fx.FigureGlow(s, k.sea, glow, p => 0.4f * Ease.Bump(p, 0.25f), 1f, false, true, 1.2f, there);
                fx.FigureGlow(s, heal, glow * 1.3f, p => 0.55f * Ease.Bump(p, 0.3f), 1.035f, true, true, 1.2f, there);
                if (!calm) S.After(there, () => fx.Nudge(s, Vector2.up * k.lift.x, k.lift.y), true);
            }
            return true;
        }

        /// <summary>A ring of painted water, its foam outward, from the cell to the heroes' ledge. It ends there: no water over a face.</summary>
        static void Ring(FxStage S, HighTideTuning k, Vector2 at, float reach, float life, float delay)
        {
            var tex = FxArt.Tex("tide-wash"); if (tex == null) return;
            var it0 = S.Group(FxLayer.BoardFx, at, life + 0.1f, null, delay, true); var mesh = ShieldMesh.Make(it0.rt, FxMat.Alpha(), tex); mesh.color = Color.white;
            float r = 0, a = 0, u = 0, ledge = HeroesFx.CardFeet(0).y;
            mesh.build = vh =>
            {
                const int n = 72; float thick = Mathf.Lerp(k.ring.y, k.ring.z, u), inner = Mathf.Max(0, r - thick);
                float round = Mathf.Max(3, Mathf.Round(2 * Mathf.PI * Mathf.Max(r, 200) / (thick * 5.8f)));   // whole pictures round the ring
                for (int i = 0; i <= n; i++)
                {
                    float w = 2 * Mathf.PI * i / n; var d = new Vector2(Mathf.Cos(w), Mathf.Sin(w)); float wave = 1 + 0.02f * Mathf.Sin(w * 7 + u * 9);
                    float high = at.y + d.y * r, dry = 1 - Mathf.Clamp01((high - ledge + 40) / 90); var col = new Color(1, 1, 1, a * dry);
                    vh.AddVert(d * inner * wave, col, new Vector4(round * i / n, 0.02f)); vh.AddVert(d * r * wave, col, new Vector4(round * i / n, 0.98f));
                    if (i == 0) continue;
                    int v = i * 2; vh.AddTriangle(v - 2, v - 1, v + 1); vh.AddTriangle(v - 2, v + 1, v);
                }
            };
            it0.tick = (it, p) => { u = Mathf.Clamp01(it.age / life); r = Mathf.Lerp(70, reach, u); a = k.ringAlpha * Ease.Win(u, 0, 0.1f) * (1 - 0.35f * u) * (1 - Ease.Win(it.age, life, life + 0.1f)); mesh.SetVerticesDirty(); };
        }
    }
}

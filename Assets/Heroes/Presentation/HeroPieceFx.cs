using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation.Abilities;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// One-off effects of the hero-piece events (hpiece), built from the shared kit: rings, glows, glints, motes and the
    /// figure glow. HeroesGame.Pieces.cs calls in here from its event hook; the medallions themselves are drawn from state
    /// there. Cells in the events are where the gems stood before the step's fall, so effects land where the piece was.
    /// </summary>
    public sealed class HeroPieceFx
    {
        readonly HeroesFx fx;
        public HeroPieceFx(HeroesFx fx) { this.fx = fx; }
        FxStage S => fx.S;

        static Color Glow(int c) => HeroesPalette.Glow(Mathf.Clamp(c, 0, 4));
        static Color Core(int c) => HeroesPalette.Core(Mathf.Clamp(c, 0, 4));
        static bool Cell(int j) => j >= 0 && j < 25;

        /// <summary>A cleared piece: a ghost medallion pops and fades where it stood, with a ring and a few glints.</summary>
        public void Ghost(int j, int c)
        {
            if (S == null || !Cell(j)) return;
            var k = Tuning<HeroPieceTuning>.I; var at = HeroesFx.Cell(j); var col = Glow(c);
            float tot = k.face + 2 * k.rim, grow = S.feel != null && S.feel.reducedMotion ? 1f : k.ghostGrow;
            S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Ring), at, Vector2.one * tot, Fx.Hdr(col, 0), FxMat.Add(2f), k.ghostTime, (it, p) =>
            {
                it.rt.localScale = Vector3.one * Mathf.Lerp(1f, grow, Ease.OutCubic(p));
                it.img.color = Fx.Hdr(col, 1 - Ease.InQuad(p));
            });
            Fx.Glow(FxLayer.BoardFx, at, col, k.cellGlow, k.ghostTime, 1.6f);
            Fx.Emit(FxLayer.BoardFx, at, Fx.Glints(Core(c), col).Count(6));
        }

        /// <summary>A power went off: a mark on the cells or the hero it touched.</summary>
        public void Power(GameEvent e, Game g)
        {
            if (S == null || g == null) return;
            var k = Tuning<HeroPieceTuning>.I;
            int j = e.Int("j"), slot = e.Int("slot"); if (slot < 0 || slot >= g.team.Length) return;
            int c = g.team[slot].C; var col = Glow(c);
            var at = Cell(j) ? HeroesFx.Cell(j) : HeroesFx.Card(slot);
            switch (e.Str("key"))
            {
                case "anvil":
                    // the blast itself slams in through BoardFx.Born; this marks who left it
                    Fx.Ring(FxLayer.BoardFx, at, col, k.cellRing.x, k.cellRing.y * 1.3f, k.cellRingLife, 2.5f);
                    break;
                case "spring":
                    CellRing(at, k.healColour, k);
                    foreach (var h in Rules.Living(g))
                        if (h.Slot >= 0 && h.Slot < 5) fx.FigureGlow(h.Slot, k.healColour, k.figureGlowTime, p => 0.7f * Ease.Bump(p, 0.3f), 1f, false, true, 1.2f);
                    break;
                case "shade":
                    BandShot.Burst(FxLayer.BoardFx, at, "dusk-sigil", 0, k.cellGlow, 0.45f);
                    break;
                case "thread":
                    {
                        // a quick thread of light from Wren to every piece in her row
                        if (!Cell(j)) break;
                        int row = j / 5;
                        for (int b = row * 5; b < row * 5 + 5; b++)
                            if (b != j && g.hpc != null && g.hpc[b] >= 0)
                                Fx.Bolt(FxLayer.BoardFx, at, HeroesFx.Cell(b), col, k.moteTime * 0.6f, 30, 0, null, FxShape.Glow, 2.5f, 6, 0, false, true);
                        CellRing(at, col, k);
                        break;
                    }
                case "flare":
                case "tidepool":
                    {
                        // the gems that changed colour light up in the piece's colour
                        var cells = e.Ints("cells"); if (cells == null) break;
                        float d = 0;
                        foreach (int b in cells)
                        {
                            if (!Cell(b)) continue;
                            var p = HeroesFx.Cell(b);
                            // a painted burst of the element on each, one after the other
                            bool ember = c == 0; S.After(d, () => BandShot.Burst(FxLayer.BoardFx, p, ember ? "ember-burst" : "tide-splash", 0, k.cellGlow, 0.4f), true);
                            d += 0.04f;
                        }
                        var burst = c == 0 ? Fx.Embers(Core(c), col).Count(10) : Fx.Glints(Core(c), col).Count(6);
                        Fx.Emit(FxLayer.BoardFx, at, burst);
                        break;
                    }
                case "watering":
                    {
                        int to = e.Int("to"); if (to < 0 || to >= 5) break;
                        var chargeCol = k.chargeColour; float glowT = k.figureGlowTime;
                        // painted drops of water run up the column to the hero
                        for (int i = 1; i < 3; i++) BandShot.Dart(FxLayer.Travel, at, HeroesFx.Card(to), 30 + 20 * i, 0.06f * i, k.moteTime, "tide-drop", i, 34, null);
                        BandShot.Dart(FxLayer.Travel, at, HeroesFx.Card(to), 30, 0, k.moteTime, "tide-drop", 0, 46, () =>
                        {
                            fx.CardGlow(to, 0.5f);
                            fx.FigureGlow(to, chargeCol, glowT, p => 0.6f * Ease.Bump(p, 0.25f), 1f, false, true, 1.2f);
                            BandShot.Open(fx, to, "tide-splash", 0, 170, 0, S.feel != null && S.feel.reducedMotion);
                        });
                        break;
                    }
                case "glint":
                    {
                        var boss = fx.BossCentre;
                        BandShot.Dart(FxLayer.Travel, at, boss, 40, 0, k.moteTime * 1.4f, "sun-glint", 1, 90, () => BandShot.Burst(FxLayer.Impact, boss, "sun-flare", 0, 240, 0.45f, 20));
                        break;
                    }
                default:
                    CellRing(at, col, k);
                    break;
            }
        }

        /// <summary>Light Feet: Sola's free step leaves a few glints on her new cell.</summary>
        public void FreeStep(int j, int c)
        {
            if (S == null || !Cell(j)) return;
            var at = HeroesFx.Cell(j);
            Fx.Emit(FxLayer.BoardFx, at, Fx.Glints(Core(c), Glow(c)).Count(8));
            CellRing(at, Glow(c), Tuning<HeroPieceTuning>.I);
        }

        /// <summary>
        /// Bark: the hero who took the cut hit gets a soft rim in the shield colour behind its figure and a short glint on
        /// its chest, and the guard's piece and aura cells glow on the board. No ring: the thick ring at brightness 2.5 on
        /// the body top was a flat white circle over the guarded hero's face (pm_bark).
        /// </summary>
        public void Bark(int slot, int by, Game g)
        {
            if (S == null || slot < 0 || slot >= 5) return;
            var k = Tuning<HeroPieceTuning>.I; var col = k.guardColour;
            var rim = k.guardRimColour; rim.a = 1;
            fx.FigureGlow(slot, rim, k.figureGlowTime, p => k.guardRimAlpha * Ease.Bump(p, 0.2f), k.guardRimScale, true, true, 1.2f);
            // the glint: one small star that opens and is gone in guardGlintTime, capped like everything drawn over a figure,
            // and a few sparks off it
            var chest = HeroesFx.Card(slot) + k.guardGlintAt;
            float ga = Mathf.Min(k.guardGlintAlpha, HeroesFx.FigureCoverMax / 1.2f), gs = k.guardGlintSize, rot0 = Fx.Rand(-15, 15);
            S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), chest, Vector2.one * gs * 0.3f, Fx.Hdr(rim, 0), FxMat.Add(1.2f), Mathf.Max(0.05f, k.guardGlintTime), (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * gs * (0.3f + 0.7f * Ease.OutCubic(p));
                it.rt.localRotation = Quaternion.Euler(0, 0, rot0 + 30 * p);
                it.img.color = Fx.Hdr(Color.Lerp(Color.white, rim, 0.5f), ga * Ease.Bump(p, 0.25f));
            }, 0, true);
            var sparks = Fx.Glints(Color.white, rim).Count(5); sparks.sizeMin = 14; sparks.sizeMax = 28; sparks.intensity = 2f; sparks.radius = 40;
            Fx.Emit(FxLayer.Impact, chest, sparks);
            int from = g != null ? Rules.HeroCell(g, by) : -1;
            if (Cell(from))
            {
                var cells = new List<int> { from }; cells.AddRange(Rules.PieceAuraCells(g, by));
                float d = 0;
                foreach (int b in cells) { if (Cell(b)) Fx.Glow(FxLayer.BoardFx, HeroesFx.Cell(b), col, k.cellGlow * 0.8f, 0.3f, 1.6f, d); d += 0.03f; }
            }
        }

        /// <summary>
        /// Pieces side by side went off together: a ring on each piece and a charge glow on each hero; a joint hit also pulls
        /// a mote from every piece to the group's middle and throws a big ring from there.
        /// </summary>
        public void Team(IReadOnlyList<int> cells, IReadOnlyList<int> slots, bool joint, Game g)
        {
            if (S == null || cells == null) return;
            var k = Tuning<HeroPieceTuning>.I; var gold = k.linkColour;
            Vector2 mid = Vector2.zero; int n = 0;
            foreach (int j in cells) if (Cell(j)) { mid += HeroesFx.Cell(j); n++; }
            if (n == 0) return; mid /= n;
            for (int i = 0; i < cells.Count; i++)
            {
                int j = cells[i]; if (!Cell(j)) continue;
                var at = HeroesFx.Cell(j);
                int s = slots != null && i < slots.Count ? slots[i] : -1;
                var col = g != null && s >= 0 && s < g.team.Length ? Glow(g.team[s].C) : gold;
                Fx.Ring(FxLayer.BoardFx, at, col, k.cellRing.x, k.cellRing.y * (joint ? 1.4f : 1.1f), k.cellRingLife, 3f);
                if (s >= 0 && s < 5) fx.CardGlow(s, 0.45f);
                if (joint) Fx.Bolt(FxLayer.BoardFx, at, mid, gold, k.moteTime * 0.7f, 36, 0, null, FxShape.Glow, 3f, 6, 0, true, true);
            }
            if (!joint) return;
            float t = k.moteTime * 0.7f;
            Fx.Ring(FxLayer.Impact, mid, gold, k.jointRing.x, k.jointRing.y, 0.5f, 3f, true, t);
            Fx.Glow(FxLayer.Impact, mid, Color.white, k.cellGlow * 1.6f, 0.4f, 2.5f, t);
            S.After(t, () => S.Shake(2), true);
        }

        /// <summary>A queued piece came back: a ring and glints on its cell as the drop lands.</summary>
        public void Back(int j, int c, float land)
        {
            if (S == null || !Cell(j)) return;
            var k = Tuning<HeroPieceTuning>.I; var at = HeroesFx.Cell(j);
            Fx.Ring(FxLayer.BoardFx, at, Glow(c), k.cellRing.x, k.cellRing.y, k.cellRingLife, 2.5f, false, land * 0.8f);
            S.After(land * 0.8f, () => Fx.Emit(FxLayer.BoardFx, at, Fx.Glints(Core(c), Glow(c)).Count(6)), true);
        }

        static void CellRing(Vector2 at, Color col, HeroPieceTuning k) => Fx.Ring(FxLayer.BoardFx, at, col, k.cellRing.x, k.cellRing.y, k.cellRingLife, 2.5f);
    }
}

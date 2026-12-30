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
        static bool Cell(int j) => j >= 0 && j < FightLayout.Cells;

        /// <summary>A cleared piece: a ghost medallion pops and fades where it stood, with a burst of its colour and a few glints.</summary>
        public void Ghost(int j, int c)
        {
            if (S == null || !Cell(j)) return;
            var k = Tuning<HeroPieceTuning>.I; var at = HeroesFx.Cell(j); var col = Glow(c);
            float tot = k.face + 2 * k.rim;
            Open(at, col, tot * k.ghostGrow, k);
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
                    // the blast itself slams in through BoardFx.Born; her hammer forges it there, and a thread says who left it
                    From(slot, at, col, k);
                    if (!AnvilStrike.Play(fx, j)) Open(at, col, k.burstSize * 1.3f, k);
                    break;
                case "fang" when FangEel.Bite(fx, e, g): break;
                case "buoy" when Cell(j) && BuoyWater.Play(fx, g, j, k.healColour, k.figureGlowTime): break;
                case "shortfuse" when Cell(j) && ShortFuse.Lay(fx, j): break;
                case "spring":
                case "buoy":
                    Open(at, k.healColour, k.burstSize, k);
                    foreach (var h in Rules.Living(g))
                        if (h.Slot >= 0 && h.Slot < 5) fx.FigureGlow(h.Slot, k.healColour, k.figureGlowTime, p => 0.7f * Ease.Bump(p, 0.3f), 1f, false, true, 1.2f);
                    break;
                case "cover": Open(at, col, k.burstSize, k); OrrinShield.Take(fx, e); break;   // the stone shield in front of the hero he guards
                case "seedpod" when SeedBed.Drop(fx, j): From(slot, at, col, k); break;   // Linnea: the seed itself is drawn from the rules' state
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
                        Open(at, col, k.burstSize, k);
                        break;
                    }
                case "afterimage":
                    {
                        // her match stays as shadows and cuts what lands in it (ShadeCut); without the sheet her sign shows on each space
                        var cells = e.Ints("cells"); if (cells == null || ShadeCut.Stand(g, cells)) break;
                        foreach (int b in cells) if (Cell(b)) BandShot.Burst(FxLayer.BoardFx, HeroesFx.Cell(b), "dusk-sigil", 0, k.cellGlow, 0.45f);
                        break;
                    }
                case "dive" when DiveShark.Play(fx, g, e): break;   // her shark, down the column and through the gems
                case "dive":
                    {
                        // without the sheet: she lands in a splash, and the gems she breaks splash with her
                        BandShot.Burst(FxLayer.BoardFx, at, "tide-splash", 0, k.cellGlow * 1.4f, 0.5f);
                        var cells = e.Ints("cells"); if (cells == null) break;
                        foreach (int b in cells) if (Cell(b)) BandShot.Burst(FxLayer.BoardFx, HeroesFx.Cell(b), "tide-splash", 0, k.cellGlow, 0.45f);
                        if (!Calm) S.Shake(2, Vector2.down);
                        break;
                    }
                case "moth":
                    {
                        // a moth leaves her cell and lights the blast it lands on; with no blast left it flutters up and fades
                        int to = e.Has("to") ? e.Int("to") : -1; bool hit = Cell(to);
                        if (!Cell(j)) break;
                        Open(at, col, k.burstSize, k);
                        Moth(at, hit ? HeroesFx.Cell(to) : at + new Vector2(60, 190), hit, k);
                        if (!hit) break;
                        float land = Calm ? 0 : k.mothTime.x; var p = HeroesFx.Cell(to);
                        Fx.Glow(FxLayer.BoardFx, p, col, k.cellGlow * 1.3f, 0.4f, 2f, land * 0.85f);
                        Open(p, col, k.burstSize * 1.2f, k, land * 0.85f);
                        break;
                    }
                case "flare":   // Tide Pool is a standing glow, drawn from state in HeroesGame.Pieces (PieceAuras)
                    {
                        // the gems that changed colour light up in the piece's colour
                        var cells = e.Ints("cells"); if (cells == null) break;
                        float d = 0;
                        if (c != 0)
                        {
                            // water breaks on every cell at once, all its drops in one system
                            var wet = new System.Collections.Generic.List<Vector2>(); foreach (int b in cells) if (Cell(b)) wet.Add(HeroesFx.Cell(b));
                            ElementFx.WaterAt(wet, k.cellGlow, null, false, 0, 1, FxLayer.BoardFx);
                        }
                        else foreach (int b in cells)
                        {
                            if (!Cell(b)) continue;
                            var p = HeroesFx.Cell(b);
                            // a painted burst of the element on each, one after the other
                            S.After(d, () => BandShot.Burst(FxLayer.BoardFx, p, "ember-burst", 0, k.cellGlow, 0.4f), true);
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
                case "hearth":
                    {
                        // a flame stands up on every Ember gem beside him and throws a coal at the boss; ice goes in a splash
                        var hot = e.Ints("cells"); var melt = e.Ints("melt"); var boss = fx.BossCentre; int n = 0;
                        if (hot != null) foreach (int b in hot)
                            {
                                if (!Cell(b)) continue;
                                var p = HeroesFx.Cell(b);
                                Paint(FxLayer.BoardFx, p + new Vector2(0, 20), "ember-tongue", n % 4, 110, 0.5f, 0, Color.white, 0.04f * n);
                                BandShot.Dart(FxLayer.Travel, p, boss, 30 + 20 * n, 0.08f + 0.05f * n, k.moteTime * 1.2f, "ember-coal", n % 4, 64, null);
                                n++;
                            }
                        if (n > 0) S.After(0.08f + k.moteTime * 1.2f, () => BandShot.Burst(FxLayer.Impact, boss, "ember-burst", 0, 170 + 30 * n, 0.45f), true);
                        if (melt != null) foreach (int b in melt) if (Cell(b)) BandShot.Burst(FxLayer.BoardFx, HeroesFx.Cell(b), "tide-splash", 0, k.cellGlow * 0.8f, 0.45f);
                        break;
                    }
                case "ambush" when Cell(j): AmbushShark.First(fx, j); break;
                case "hook":
                    {
                        // a stream of water drags each gem from where it was to its place beside her
                        var to = e.Ints("cells"); var from = e.Ints("from"); if (to == null || from == null) break;
                        for (int i = 0; i < to.Count && i < from.Count; i++)
                        {
                            if (!Cell(to[i]) || !Cell(from[i])) continue;
                            Vector2 a = HeroesFx.Cell(from[i]), b = HeroesFx.Cell(to[i]);
                            Strip(a, b, "tide-stream", k.stripWidth.x, k.stripTime, 0.05f * i);
                            Paint(FxLayer.BoardFx, b, "tide-splash", 3, k.cellGlow * 0.8f, 0.4f, 0, Color.white, 0.05f * i + k.stripTime * 0.4f);
                        }
                        break;
                    }
                case "graft":
                    {
                        // vines run out of his cell and a bud opens on every gem they reach, lit in its new colour
                        var cells = e.Ints("cells"); int to = e.Int("to"); if (cells == null) break;
                        var nc = to >= 0 && to < g.team.Length ? Glow(g.team[to].C) : col; float d = 0;
                        foreach (int b in cells)
                        {
                            if (!Cell(b)) continue;
                            var p = HeroesFx.Cell(b);
                            if (Briar.Graft(at, p, d, b < j)) { d += 0.04f; continue; }   // a vine runs to it and thorns shut round the gem
                            Strip(at, p, "grove-vine", k.stripWidth.x * 0.6f, k.stripTime, d);
                            Fx.Glow(FxLayer.BoardFx, p, nc, k.cellGlow, 0.45f, 2f, d + k.stripTime * 0.3f);
                            Paint(FxLayer.BoardFx, p, "grove-bloom", 3, 92, 0.5f, 0, Color.white, d + k.stripTime * 0.3f);
                            d += 0.04f;
                        }
                        if (to >= 0 && to < 5) fx.CardGlow(to, 0.4f);
                        break;
                    }
                case "temper":
                    {
                        // his hammer comes down on the blast; the wide blast itself is the board's own
                        int b = e.Int("at"); if (!Cell(b)) break;
                        From(slot, HeroesFx.Cell(b), col, k);
                        var p = HeroesFx.Cell(b); bool calm = Calm;
                        S.Sprite(FxLayer.BoardFx, FxArt.Pick("prop-hammer"), p, new Vector2(120, 180), new Color(1, 1, 1, 0), FxMat.Alpha(), 0.4f, (it, q) =>
                        {
                            it.rt.localRotation = Quaternion.Euler(0, 0, calm ? -20 : Mathf.Lerp(60, -35, Ease.InQuad(Ease.Win(q, 0, 0.35f))));
                            it.img.color = new Color(1, 1, 1, Ease.Win(q, 0, 0.1f) * (1 - Ease.Win(q, 0.6f, 1)));
                        }, 0, true);
                        Paint(FxLayer.BoardFx, p, "sun-flare", 0, k.cellGlow * 1.3f, 0.45f, 0, Color.white, 0.14f);
                        Open(at, col, k.burstSize, k);
                        break;
                    }
                case "stonefall":
                    {
                        // he lands: dust to both sides and a crack that grows with the fall, then a stone's worth of light at the boss
                        float d = k.stoneLand, w = k.stoneCrack.x + k.stoneCrack.y * Mathf.Max(0, e.Int("rows") - 1); var boss = fx.BossCentre;
                        From(slot, at, col, k);
                        Paint(FxLayer.BoardFx, at, "fx-crack", 0, w, 0.5f, Fx.Rand(-30, 30), Color.Lerp(col, Color.white, 0.3f), d);
                        for (int i = 0; i < 2; i++) Paint(FxLayer.BoardFx, at + new Vector2(i == 0 ? -70 : 70, -56), "fx-dust", i, 150, 0.55f, 0, new Color(0.85f, 0.78f, 0.62f), d);
                        BandShot.Dart(FxLayer.Travel, at, boss, 40, d, k.moteTime * 1.2f, "colossus-debris", 1, 70, () => Paint(FxLayer.Impact, boss, "fx-impact", 0, w, 0.4f, 0, col, 0));
                        S.After(d, () => S.Shake(1), true);
                        break;
                    }
                case "scythe":
                    {
                        // two blades, corner to corner of what the X reaches on the board, and every cut gem breaks in its colour
                        if (!Cell(j)) break;
                        int r = j / 5, cc = j % 5;
                        for (int q = 0; q < 2; q++)
                        {
                            int dir = q == 0 ? 1 : -1, up = Mathf.Min(r, dir > 0 ? cc : 4 - cc), dn = Mathf.Min(4 - r, dir > 0 ? 4 - cc : cc);
                            if (up + dn == 0) continue;
                            Strip(HeroesFx.Cell(j - up * (5 + dir)), HeroesFx.Cell(j + dn * (5 + dir)), "dusk-slash", k.stripWidth.y, k.stripTime, 0.06f * q);
                        }
                        var cells = e.Ints("cells"); var ks = e.Ints("ks");
                        if (cells != null) for (int i = 0; i < cells.Count; i++)
                                if (Cell(cells[i])) Paint(FxLayer.BoardFx, HeroesFx.Cell(cells[i]), "fx-gemshard", i % 4, k.cellGlow, 0.45f, Fx.Rand(-35, 35), Glow(ks != null && i < ks.Count ? ks[i] : c), 0.06f);
                        break;
                    }
                case "ditto":
                    {
                        // the match flies again: a shard of night from Quill, and the mark of the copied match on the boss in its own colour
                        var boss = fx.BossCentre; var mc = Glow(e.Int("c")); int by = e.Int("by");
                        From(slot, at, col, k); if (by >= 0 && by < 5) fx.CardGlow(by, 0.4f);
                        if (Ink.Again(fx, at, e.Int("c"))) break;   // the copied match as a gem in ink
                        BandShot.Burst(FxLayer.BoardFx, at, "dusk-sigil", 0, k.cellGlow, 0.45f);
                        for (int i = 0; i < 2; i++) BandShot.Dart(FxLayer.Travel, at, boss, 30 + 60 * i, 0.07f * i, k.moteTime * 1.3f, "dusk-shard", i, 80, null);
                        for (int i = 0; i < 2; i++) Paint(FxLayer.Impact, boss + new Vector2(50 * i - 25, 30 * i - 15), "fx-impact", 1 + i, 240 + 90 * i, 0.45f, 25 * i, mc, k.moteTime * 1.3f + 0.1f * i);
                        break;
                    }
                default:
                    Open(at, col, k.burstSize, k);
                    break;
            }
        }

        bool Calm => S.feel != null && S.feel.reducedMotion;

        /// <summary>One painted piece that opens at a point and fades, like BandShot.Burst, with a delay and a tint for the grey pieces.
        /// Reduced motion: it fades in at full size.</summary>
        void Paint(FxLayer layer, Vector2 at, string art, int cell, float width, float life, float turn, Color tint, float delay)
        {
            var sp = FxArt.Pick(art, cell); if (sp == null) return;
            bool calm = Calm; var col = FxArt.Tintable(art) ? tint : Color.white;
            var it0 = S.Sprite(layer, sp, at, new Vector2(width, width / Mathf.Max(0.05f, FxArt.Aspect(art))), Fx.Hdr(col, 0), FxArt.Additive(art) ? FxMat.Add(1.2f) : FxMat.Alpha(), life, (it, p) =>
            {
                it.rt.localScale = Vector3.one * (calm ? 1 : 0.55f + 0.45f * Ease.OutCubic(p * 2.5f));
                it.img.color = Fx.Hdr(col, Ease.Win(p, 0, 0.1f) * (1 - Ease.InQuad(Ease.Win(p, 0.35f, 1))));
            }, delay, true);
            it0.rt.localRotation = Quaternion.Euler(0, 0, turn);
        }

        /// <summary>A painted strip laid from one cell to another, its right end at <paramref name="to"/>. It runs out along the
        /// way and fades; with Reduced motion it only fades.</summary>
        void Strip(Vector2 from, Vector2 to, string art, float width, float life, float delay)
        {
            var sp = FxArt.Pick(art); if (sp == null) return;
            bool calm = Calm; var d = to - from; float len = d.magnitude + 60; var dir = d.normalized; var start = from - dir * 30;
            var it0 = S.Sprite(FxLayer.BoardFx, sp, from, new Vector2(calm ? len : 1, width), new Color(1, 1, 1, 0), FxArt.Additive(art) ? FxMat.Add(1.4f) : FxMat.Alpha(), life, (it, p) =>
            {
                float l = calm ? len : len * Mathf.Max(0.05f, Ease.OutCubic(Ease.Win(p, 0, 0.45f)));
                it.rt.sizeDelta = new Vector2(l, width); it.rt.anchoredPosition = start + dir * l * 0.5f;
                it.img.color = new Color(1, 1, 1, Ease.Win(p, 0, 0.08f) * (1 - Ease.InQuad(Ease.Win(p, 0.5f, 1))));
            }, delay, true);
            it0.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        /// <summary>Lab 'boardcast': the gems a cast counted light up in the caster's colour, and a thread of light runs from each to the hero.</summary>
        public void BoardCast(int slot, int c, IReadOnlyList<int> cells)
        {
            if (S == null || cells == null) return;
            var k = Tuning<HeroPieceTuning>.I; float d = 0;
            foreach (int j in cells)
            {
                if (!Cell(j)) continue; var at = HeroesFx.Cell(j);
                Fx.Glow(FxLayer.BoardFx, at, Glow(c), k.cellGlow, k.ghostTime * 1.6f, 1.8f, d);
                Open(at, Glow(c), k.burstSize, k, d);
                if (!Calm) Fx.Bolt(FxLayer.Travel, at, HeroesFx.Card(slot), Glow(c), k.threadTime, k.threadWidth, 0, null, FxShape.Glow, 1.6f, 8, d, true, true);
                d += 0.04f;
            }
        }

        /// <summary>Lab 'specialcombo': a blast or a prism caught this piece. A big burst in the hero's colour where it stood, a
        /// thread back to its hero, then what it did lands on the heroes, the board or the boss.</summary>
        public void Combo(GameEvent e, Game g)
        {
            int j = e.Int("j"), slot = e.Int("slot"); if (S == null || g == null || !Cell(j) || slot < 0 || slot >= g.team.Length) return;
            var k = Tuning<HeroPieceTuning>.I; int c = g.team[slot].C; var col = Glow(c); var at = HeroesFx.Cell(j);
            Open(at, col, k.burstSize * 1.7f, k); Fx.Glow(FxLayer.BoardFx, at, col, k.cellGlow * 1.5f, k.ghostTime * 1.4f, 2f);
            Fx.Emit(FxLayer.BoardFx, at, Fx.Glints(Core(c), col).Count(12)); From(slot, at, col, k);
            switch (e.Str("key"))
            {
                case "heal":
                    foreach (var h in Rules.Living(g)) if (h.Slot < 5) fx.FigureGlow(h.Slot, k.healColour, k.figureGlowTime, p => 0.8f * Ease.Bump(p, 0.3f), 1f, false, true, 1.2f);
                    break;
                case "shield":
                case "charge":
                    foreach (var h in Rules.Living(g)) if (h.Slot < 5)
                    {
                        Fx.Bolt(FxLayer.Travel, at, HeroesFx.Card(h.Slot), col, k.moteTime, k.threadWidth, 0, null, FxShape.Glow, 1.6f, 8, 0.03f * h.Slot, true, true);
                        fx.FigureGlow(h.Slot, e.Str("key") == "charge" ? k.chargeColour : col, k.figureGlowTime, p => 0.7f * Ease.Bump(p, 0.3f), 1f, false, true, 1.2f);
                    }
                    break;
                case "hit":
                    BandShot.Dart(FxLayer.Travel, at, fx.BossCentre, 40, 0, k.moteTime, "sun-glint", 1, 80, null);
                    break;
            }
        }

        /// <summary>Light Feet: Sola's free step draws a ribbon of light to her new cell and turns there (SolaTwin.LightStep), or leaves a few glints when that sheet is missing.</summary>
        public void FreeStep(int j, int c)
        {
            if (S == null || !Cell(j) || Abilities.SolaTwin.LightStep(fx, j)) return;
            var at = HeroesFx.Cell(j);
            Fx.Emit(FxLayer.BoardFx, at, Fx.Glints(Core(c), Glow(c)).Count(8));
            var k = Tuning<HeroPieceTuning>.I; Open(at, Glow(c), k.burstSize, k);
        }

        /// <summary>
        /// Bark: a root climbs from the guard's piece to the hero over it, a big bark plate locks in front of that hero just
        /// before the hit lands, takes it with a flare and bursts (BarkPlates.Guard); a soft rim in the shield colour goes up
        /// behind the figure. The guard's piece and aura cells glow on the board. Without the plate art a short glint on the
        /// hero's chest stands in for it.
        /// </summary>
        public void Bark(int slot, int by, Game g)
        {
            if (S == null || slot < 0 || slot >= 5) return;
            var k = Tuning<HeroPieceTuning>.I; var col = k.guardColour;
            var rim = k.guardRimColour; rim.a = 1; int from = g != null ? Rules.HeroCell(g, by) : -1;
            bool plate = FxArt.Usable("bark-plate");
            // the hurt event that says when the hit lands comes right after this one
            S.After(0.001f, () =>
            {
                float land = Mathf.Clamp(fx.shown.heroHold[slot] - HeroesFx.Now, 0, 1);
                fx.FigureGlow(slot, rim, k.figureGlowTime, p => k.guardRimAlpha * Ease.Bump(p, 0.2f), k.guardRimScale, true, true, 1.2f, land);
                if (plate) BarkPlates.Guard(fx, slot, from, land);
            }, true);
            if (!plate)
            {
                var chest = HeroesFx.Card(slot) + k.guardGlintAt;
                float ga = Mathf.Min(k.guardGlintAlpha, HeroesFx.FigureCoverMax / 1.2f), gs = k.guardGlintSize, rot0 = Fx.Rand(-15, 15);
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), chest, Vector2.one * gs * 0.3f, Fx.Hdr(rim, 0), FxMat.Add(1.2f), Mathf.Max(0.05f, k.guardGlintTime), (it, p) =>
                {
                    it.rt.sizeDelta = Vector2.one * gs * (0.3f + 0.7f * Ease.OutCubic(p));
                    it.rt.localRotation = Quaternion.Euler(0, 0, rot0 + 30 * p);
                    it.img.color = Fx.Hdr(Color.Lerp(Color.white, rim, 0.5f), ga * Ease.Bump(p, 0.25f));
                }, 0, true);
            }
            if (Cell(from))
            {
                var cells = new List<int> { from }; cells.AddRange(Rules.PieceAuraCells(g, by));
                float d = 0;
                foreach (int b in cells) { if (Cell(b)) Fx.Glow(FxLayer.BoardFx, HeroesFx.Cell(b), col, k.cellGlow * 0.8f, 0.3f, 1.6f, d); d += 0.03f; }
            }
        }

        /// <summary>
        /// Pieces side by side went off together: a burst on each piece and a charge glow on each hero; a joint hit also pulls
        /// a mote from every piece to the group's middle and throws a big burst from there.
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
                Open(at, col, k.burstSize * (joint ? 1.3f : 1.1f), k);
                if (g != null && s >= 0 && s < g.team.Length) FeatureFx.Charge(fx, j, s, g.team[s].C);
                if (joint) Fx.Bolt(FxLayer.BoardFx, at, mid, gold, k.moteTime * 0.7f, 36, 0, null, FxShape.Glow, 3f, 6, 0, true, true);
            }
            if (!joint) return;
            float t = k.moteTime * 0.7f;
            Paint(FxLayer.Impact, mid, "fx-impact", 2, k.jointRing.y, 0.5f, Fx.Rand(0, 360), gold, t);
            Fx.Glow(FxLayer.Impact, mid, Color.white, k.cellGlow * 1.6f, 0.4f, 2.5f, t);
            S.After(t, () => S.Shake(2), true);
            FeatureFx.Joint(fx, mid, slots, t);
        }

        /// <summary>A queued piece came back: a burst and glints on its cell as the drop lands.</summary>
        public void Back(int j, int c, float land)
        {
            if (S == null || !Cell(j)) return;
            var k = Tuning<HeroPieceTuning>.I; var at = HeroesFx.Cell(j);
            Open(at, Glow(c), k.burstSize, k, land * 0.8f);
            S.After(land * 0.8f, () => Fx.Emit(FxLayer.BoardFx, at, Fx.Glints(Core(c), Glow(c)).Count(6)), true);
        }

        // Wren's moth, the one her old Eclipse flies. Reduced motion shows no flight, only the marks at both ends.
        void Moth(Vector2 from, Vector2 to, bool hit, HeroPieceTuning k)
        {
            if (Calm) return;
            var sp = Heroes.Presentation.Abilities.BanSig.MothSprite(Tuning<BanTuning>.I); if (sp == null) return;
            var d = to - from; var mid = (from + to) / 2 + (d.sqrMagnitude > 1 ? new Vector2(-d.y, d.x).normalized : Vector2.up) * k.mothFlap.y;
            float life = hit ? k.mothTime.x : k.mothTime.y;
            S.Sprite(FxLayer.Travel, sp, from, k.mothSize, new Color(1, 1, 1, 0), FxMat.Alpha(), life, (it, q) =>
            {
                float u = Ease.OutCubic(q), v = 1 - u;
                it.rt.anchoredPosition = v * v * from + 2 * v * u * mid + u * u * to;
                var dir = v * (mid - from) + u * (to - mid);
                it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90);
                it.rt.localScale = new Vector3(0.4f + 0.6f * Mathf.Abs(Mathf.Cos(q * life * k.mothFlap.x * Mathf.PI)), 1, 1);
                it.img.color = new Color(1, 1, 1, Mathf.Clamp01(q * 10) * (hit ? 1 : 1 - Ease.Win(q, 0.5f, 1)));
            }, 0, true);
        }

        /// <summary>The mark on a cell a power touched: a painted burst in the hero's colour, turned a new way each time. It was a
        /// drawn ring so bright that every colour burnt out to the same white circle.</summary>
        void Open(Vector2 at, Color col, float width, HeroPieceTuning k, float delay = 0)
            => Paint(FxLayer.BoardFx, at, "fx-impact", Fx.Rand(0, 1) < 0.5f ? 0 : 3, width, k.cellRingLife, Fx.Rand(0, 360), new Color(col.r * k.burstBright, col.g * k.burstBright, col.b * k.burstBright), delay);

        /// <summary>Who did it: a thread of light in the hero's colour runs from its figure to the cell and the figure lights up,
        /// so a power on the board points back at its owner. With Reduced motion only the figure lights up.</summary>
        void From(int slot, Vector2 to, Color col, HeroPieceTuning k)
        {
            if (slot < 0 || slot >= 5) return;
            fx.FigureGlow(slot, col, k.figureGlowTime, p => 0.7f * Ease.Bump(p, 0.15f), 1f, false, true, 1.2f);
            if (Calm) return;
            fx.Nudge(slot, Vector2.down * k.threadNudge, 0.25f);
            Fx.Bolt(FxLayer.Travel, HeroesFx.Card(slot), to, col, k.threadTime, k.threadWidth, 0, null, FxShape.Glow, 1.6f, 8, 0, true, true);
        }
    }
}

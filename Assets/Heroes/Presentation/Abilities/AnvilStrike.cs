using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Vessa's piece (Anvil): an anvil comes up under the cell where her blast is born and one hammer blow forges it
    /// (vessa-anvil, Tools/flipbooks/blender/anvil.py). The blow lands as the blast slams in (BoardFx.Born, gather time), throws
    /// a fan of sparks, bounces and is gone in half a second. The new blast is drawn over the anvil, so its colour never
    /// hides. Fast effects: fewer sparks, gone sooner. Reduced motion: both fade in where they rest, no swing.
    /// </summary>
    static class AnvilStrike
    {
        static readonly Color hot = new Color(1f, 0.55f, 0.2f);

        /// <summary>Call it on the power's event. False without the picture, so the caller keeps its mark.</summary>
        public static bool Play(HeroesFx fx, int j)
        {
            var S = FxStage.I; if (S == null || fx == null || fx.game == null || j < 0 || j >= FightLayout.Cells || FxArt.Pick("vessa-anvil", 0) == null) return false;
            // the event says where her piece was cleared; the blast falls with its column in the same step, so wait for that
            int cell = j; System.Action<GameEvent> saw = e => { if (e.T == "fall") cell = Landed(e.Ints("fall"), j); };
            fx.game.Seen += saw;
            S.After(0.001f, () => { if (fx != null && fx.game != null) fx.game.Seen -= saw; Strike(S, HeroesFx.Cell(cell), cell % 5 >= 3 ? -1 : 1); }, true);
            return true;
        }

        static int Landed(IReadOnlyList<int> fall, int j)
        {
            if (fall != null && fall.Count == 25) for (int r = 4; r >= 0; r--) if (r - fall[r * 5 + j % 5] == j / 5) return r * 5 + j % 5;
            return j;
        }

        static void Strike(FxStage S, Vector2 at, int side)
        {
            bool calm = ElementFx.Calm; float hit = Tuning<BoardFxTuning>.I.gather, life = calm ? 0.6f : CutsceneDirector.FastMode ? 0.42f : 0.56f, wide = 262, ham = 226;
            Vector2 foot = at + new Vector2(0, -34);
            S.Sprite(FxLayer.BoardFx, FxArt.Pick("vessa-anvil", 0), foot, Vector2.one * wide, new Color(1, 1, 1, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float t = it.age, up = Ease.OutBack(t / 0.08f), dent = t < hit ? 0 : Mathf.Exp(-(t - hit) * 22);
                if (!calm) { it.rt.localScale = new Vector3(side * (0.6f + 0.4f * up) * (1 + 0.10f * dent), (0.6f + 0.4f * up) * (1 - 0.14f * dent), 1); it.rt.anchoredPosition = foot + new Vector2(0, -14 * dent); }
                else it.rt.localScale = new Vector3(side, 1, 1);
                it.img.color = new Color(1, 1, 1, Ease.Win(t, 0, calm ? 0.12f : 0.04f) * (1 - Ease.Win(p, 0.68f, 1)));
            }, 0, true);
            // the hammer turns round its grip; its face meets the top of the gem
            var grip = at + new Vector2(side * 0.724f * ham, 26 + 0.21f * ham);
            var h = S.Sprite(FxLayer.Travel, FxArt.Pick("vessa-anvil", 1), grip, Vector2.one * ham, new Color(1, 1, 1, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float t = it.age, deg;
                if (calm) deg = 24;
                else if (t < hit) { float q = t / hit; deg = 62 + 26 * Mathf.Sin(Mathf.Min(1, q * 2) * Mathf.PI / 2) - 88 * Ease.InCubic((q - 0.35f) / 0.65f); }   // up a little more, then down
                else deg = 34 * Mathf.Sin(Mathf.Clamp01((t - hit) / 0.22f) * Mathf.PI * 0.62f);   // it bounces off
                it.rt.localRotation = Quaternion.Euler(0, 0, -side * deg); it.rt.localScale = new Vector3(side, 1, 1);
                it.img.color = new Color(1, 1, 1, Ease.Win(t, 0, calm ? 0.12f : 0.03f) * (1 - Ease.Win(p, 0.55f, 0.9f)));
            }, 0, true);
            h.rt.pivot = new Vector2(0.9f, 0.53f);
            S.After(hit, () =>
            {
                var top = at + new Vector2(0, 30);
                Fx.Glow(FxLayer.BoardFx, top, hot, 240, 0.2f, 0.6f);
                if (calm) return;
                var s = Fx.Sparks(Color.white, hot); s.count = ElementFx.Bits(26); s.angle = 90; s.arc = 170; s.speedMin = 260; s.speedMax = 980; s.gravity = 1900; s.sizeMin = 9; s.sizeMax = 18; s.lifeMin = 0.3f; s.lifeMax = 0.6f; s.intensity = 2f; s.real = true; s.Settle(3);
                Fx.Emit(FxLayer.Travel, top, s);
                var c = new FxBurst { count = ElementFx.Bits(9), lifeMin = 0.4f, lifeMax = 0.75f, speedMin = 240, speedMax = 620, sizeMin = 16, sizeMax = 30, angle = 90, arc = 150, gravity = 1700, real = true }.Cols(Color.white, hot).Art("ember-coal", 1.2f);
                Fx.Emit(FxLayer.Travel, top, c);
                S.Shake(2, Vector2.down);
            }, true);
        }
    }
}

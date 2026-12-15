using Heroes.VFX;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Small pieces of Brann's Rekindle (<see cref="Rekindle"/>): a round ember that rises and cools, and the hop of a raised
    /// hero. Both run on the effect clock and are not owned by the shot, so they finish when the fast cutscene ends first.
    /// </summary>
    static class ReviveSig
    {
        static Sprite dot;
        static FxStage S => FxStage.I;

        /// <summary>A round soft dot: a full core to 35% of the radius, then soft to the edge. For the embers.</summary>
        public static Sprite Dot => dot != null ? dot : dot = Make("revive_dot", 32, 32, DotAlpha);

        /// <summary>
        /// One round ember on the effect clock: rises <paramref name="rise"/> canvas px over its life (fast at first, then
        /// slowing), drifts <paramref name="drift"/> sideways with a small wobble, shrinks a little and cools from
        /// <paramref name="hot"/> to <paramref name="cold"/> as it fades. Additive at brightness 1 so it keeps its colour.
        /// </summary>
        public static void Mote(Vector2 at, float rise, float drift, float size, float life, Color hot, Color cold, float delay = 0)
        {
            if (S == null) return;
            float ph = Fx.Rand(0, 6.28f), freq = Fx.Rand(5f, 9f), wob = Fx.Rand(3f, 8f);
            S.Sprite(FxLayer.Impact, Dot, at, Vector2.one * size, Fx.Hdr(hot, 0), FxMat.Add(1f), life, (it, p) =>
            {
                float up = rise * (1 - Mathf.Pow(1 - p, 1.6f));
                float side = drift * p + wob * (Mathf.Sin(it.age * freq + ph) - Mathf.Sin(ph));
                it.rt.anchoredPosition = at + new Vector2(side, up);
                it.rt.sizeDelta = Vector2.one * size * (1 - 0.35f * p);
                float a = Mathf.Clamp01(p / 0.08f) * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.6f) / 0.4f)));
                it.img.color = Fx.Hdr(Color.Lerp(hot, cold, Ease.OutQuad(p)), a);
            }, delay);
        }

        /// <summary>
        /// The fallen card hops up and settles back: a short group whose card shake component moves the card rectangle
        /// and puts it back when the group ends. No hop under Reduced motion.
        /// </summary>
        public static void Hop(CineShot s, int slot, float delay, ReviveTuning u)
        {
            if (S == null) return;
            RectTransform card = null;
            try { card = s.fx.CardRect(slot); } catch (System.Exception) { card = null; }
            if (card == null) return;
            float height = u.hopHeight, life = Mathf.Max(0.01f, u.hopLife);
            var g = S.Group(FxLayer.Impact, Vector2.zero, life + delay + 0.05f);
            var shake = g.go.AddComponent<SelfShieldSig.CardShake>();
            shake.card = card;
            shake.offset = () =>
            {
                if (S.feel != null && S.feel.reducedMotion) return Vector2.zero;
                float t = g.age - delay;
                return new Vector2(0, height * Ease.OutBack(Ease.Win(t, 0, 0.14f), 1.4f) * (1 - Ease.InOutSine(Ease.Win(t, 0.14f, life))));
            };
        }

        static int Scaled(int n) => n <= 0 ? 0 : S != null && S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(n * S.feel.particleScale)) : n;

        delegate float AlphaFn(int x, int y, int w, int h);

        static Sprite Make(string name, int w, int h, AlphaFn fn)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(fn(x, y, w, h)) * 255));
            tex.SetPixels32(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        static float Radius(int x, int y, int w, int h)
        {
            float dx = ((x + 0.5f) / w - 0.5f) * 2, dy = ((y + 0.5f) / h - 0.5f) * 2;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static float DotAlpha(int x, int y, int w, int h) => 1 - Mathf.SmoothStep(0.35f, 1f, Mathf.Clamp01(Radius(x, y, w, h)));
    }
}

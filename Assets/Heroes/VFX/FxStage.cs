using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Heroes.VFX
{
    /// <summary>
    /// Sorting layers for effects. Each is a nested Canvas (override sorting) under the play rect, so effects shake and
    /// zoom with the game. Particles in a layer render at its order + 1. The game UI itself is order 0; the background
    /// sits at <see cref="Back"/> - 5 so boss auras can go behind the boss.
    /// </summary>
    public enum FxLayer { Back = -5, BoardFx = 10, Travel = 20, CineBack = 30, CineMid = 35, CineFront = 40, Impact = 50, Numbers = 60, Screen = 70 }

    /// <summary>One running sprite effect, ticked on the effect clock (or real time) until its life ends.</summary>
    public sealed class FxItem
    {
        public GameObject go; public RectTransform rt; public Image img;
        public float age, life, delay; public bool real, started, guarded;
        public Action<FxItem, float> tick; public Action<FxItem> done;
        public Vector2 a, b; public Color col; public float f0, f1; public object data;
        public bool Alive => go != null;
    }

    /// <summary>
    /// The effect stage: layer canvases, the sprite-effect list, screen shake, camera punch, flashes and the post
    /// volume. One per game, made by the presentation code with <see cref="Create"/>. Everything reads
    /// <see cref="FxClock"/>; nothing here touches the rules.
    /// </summary>
    public sealed class FxStage : MonoBehaviour
    {
        public static FxStage I { get; private set; }
        public FxFeel feel;
        public RectTransform play;
        public Vector2 size = new Vector2(1080, 2400);

        readonly Dictionary<FxLayer, RectTransform> layers = new Dictionary<FxLayer, RectTransform>();
        Action<GameObject> boardSpawn;
        readonly List<FxItem> items = new List<FxItem>();
        readonly List<ParticleSystem> systems = new List<ParticleSystem>();

        // camera
        float shakeAmp; Vector2 shakeDir; int leanLeft; Vector2 shakeOff;
        float punchT = -1, punchAmt; Vector2 punchFocus;
        /// <summary>Zoom (1 = none) and focus point in play px, read by the play-fit code.</summary>
        public float Zoom { get; private set; } = 1f;
        public Vector2 Focus { get; private set; }
        public Vector2 ShakeOffset => shakeOff;
        /// <summary>Extra zoom a cutscene holds (added to the punch), and its focus.</summary>
        public float holdZoom; public Vector2 holdFocus;

        // post
        Volume volume; Bloom bloom; ChromaticAberration chroma; Vignette vignette; ColorAdjustments adjust;
        float bloomPulse, chromaPulse; public float vignetteHold; public Color vignetteColor = Color.black; public float saturationHold;
        readonly List<float> flashTimes = new List<float>();

        /// <summary>Asked every frame: true freezes the effect clock (the game is paused), so effects do not finish behind a menu.</summary>
        public Func<bool> IsPaused;
        public Func<bool> HoldCamera;
        public bool Frozen { get; private set; }

        // loss drain: grey over 600 ms of the effect clock (frozen while paused), started by LossDrain
        float lossT = -1, lossLen = 0.6f; Image lossVeil;
        /// <summary>0..1 how far the screen has drained to grey.</summary>
        public float LossAmount => lossT < 0 ? 0 : Mathf.Clamp01((FxClock.RealT - lossT) / Mathf.Max(0.01f, lossLen));
        public bool LossActive => lossT >= 0;

        public static FxStage Create(RectTransform play, FxFeel feel)
        {
            var go = new GameObject("FxStage");
            var s = go.AddComponent<FxStage>();
            s.play = play; s.feel = feel != null ? feel : ScriptableObject.CreateInstance<FxFeel>();
            s.size = play.sizeDelta;
            s.Focus = s.size / 2; s.holdFocus = s.size / 2;
            foreach (FxLayer l in Enum.GetValues(typeof(FxLayer))) s.MakeLayer(l);
            s.MakeVolume();
            I = s;
            FxClock.Reset();
            return s;
        }

        void OnDestroy() { if (I == this) I = null; if (volume != null) Destroy(volume.gameObject); }

        void MakeLayer(FxLayer l)
        {
            var go = new GameObject("Fx_" + l, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(play, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; rt.pivot = Vector2.zero;
            var c = go.AddComponent<Canvas>(); c.overrideSorting = true; c.sortingOrder = (int)l;
            layers[l] = rt;
        }

        public RectTransform Layer(FxLayer l) => layers[l];

        /// <summary>Collects board and travel effects made by one blast, including its delayed spawns.</summary>
        public void ObserveBoardEffects(Action<GameObject> spawned, Action draw)
        {
            var previous = boardSpawn;
            boardSpawn = spawned;
            try { draw(); }
            finally { boardSpawn = previous; }
        }

        void ObserveBoardEffect(GameObject go, RectTransform parent)
        {
            if (boardSpawn != null && (parent == layers[FxLayer.BoardFx] || parent == layers[FxLayer.Travel])) boardSpawn(go);
        }
        public static int Order(FxLayer l) => (int)l + 1;

        void MakeVolume()
        {
            var go = new GameObject("FxVolume");
            volume = go.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 10;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            bloom = p.Add<Bloom>(true); chroma = p.Add<ChromaticAberration>(true); vignette = p.Add<Vignette>(true); adjust = p.Add<ColorAdjustments>(true);
            bloom.threshold.Override(feel.bloomThreshold); bloom.scatter.Override(feel.bloomScatter); bloom.intensity.Override(feel.bloomBase);
            bloom.highQualityFiltering.Override(!Application.isMobilePlatform);   // the costly bicubic upscale; on a phone the plain one gives the same glow, a touch less smooth
            chroma.intensity.Override(0); vignette.intensity.Override(0); vignette.smoothness.Override(0.45f); adjust.saturation.Override(0);
            volume.sharedProfile = p;
        }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            Frozen = IsPaused != null && IsPaused();
            FxClock.Tick(Frozen ? 0f : Mathf.Min(Time.deltaTime, 0.1f));
            float dt = FxClock.Dt, rdt = FxClock.RealDt;

            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                if (it.go == null) { items.RemoveAt(i); continue; }
                float step = it.real ? rdt : dt;
                if (it.delay > 0) { it.delay -= step; if (it.delay > 0) { if (it.go.activeSelf) it.go.SetActive(false); continue; } step = -it.delay; it.delay = 0; }
                if (!it.started) { it.started = true; it.go.SetActive(true); }
                // first tick after the item was made (its parts exist by now): guard its code-drawn meshes
                if (!it.guarded) { it.guarded = true; FxMeshGuard.AddTo(it.go); }
                it.age += step;
                float p = it.life > 0 ? Mathf.Clamp01(it.age / it.life) : 1;
                try { it.tick?.Invoke(it, p); } catch (Exception e) { Debug.LogException(e); it.age = it.life; }
                if (it.age >= it.life) { try { it.done?.Invoke(it); } catch (Exception e) { Debug.LogException(e); } Destroy(it.go); items.RemoveAt(i); }
            }

            TickFollows();
            // particles follow the effect clock, so hit-stop freezes them too; the real ones only stop on pause
            float sim = FxClock.Stopped || Frozen ? 0f : FxClock.Slow, simReal = Frozen ? 0f : 1f;
            for (int i = systems.Count - 1; i >= 0; i--)
            {
                var ps = systems[i];
                // a system that destroyed itself: drop its speed entry too, or the table grows with every cast
                if (ps == null) { Forget(ps); systems.RemoveAt(i); continue; }
                float want = (reals.Contains(ps) ? simReal : sim) * Speed(ps);
                var m = ps.main; if (m.simulationSpeed != want) m.simulationSpeed = want;
            }

            if (HoldCamera?.Invoke() != true) UpdateCamera(rdt);
            UpdatePost(rdt);
        }

        readonly Dictionary<ParticleSystem, float> speeds = new Dictionary<ParticleSystem, float>();
        float Speed(ParticleSystem ps) => speeds.TryGetValue(ps, out var s) ? s : 1f;
        /// <summary>How many particle systems have a speed entry. It follows the tracked list (tests).</summary>
        public int SpeedEntries => speeds.Count;

        // systems that ignore hit-stop and slow-mo, systems whose particles stay behind a moving emitter, and the emitters that move
        readonly HashSet<ParticleSystem> reals = new HashSet<ParticleSystem>(), trails = new HashSet<ParticleSystem>();
        // trails that carry the speed of their point and swirl round its path: (share of the speed, px of the swirl)
        readonly Dictionary<ParticleSystem, Vector2> carries = new Dictionary<ParticleSystem, Vector2>();
        sealed class Follower { public ParticleSystem ps; public Func<Vector2> point; public bool trail; public Vector2 carry, last; public float age, arc; public bool moved; }
        readonly List<Follower> follows = new List<Follower>();
        /// <summary>How many emitters are following a point (tests).</summary>
        public int Following => follows.Count;

        void Forget(ParticleSystem ps) { if (ReferenceEquals(ps, null)) return; speeds.Remove(ps); reals.Remove(ps); trails.Remove(ps); carries.Remove(ps); }

        /// <summary>Moves the emitter to <paramref name="point"/> (px of its parent layer) now and every frame until the system is gone. Use <see cref="Fx.Follow"/>.</summary>
        public void Follow(ParticleSystem ps, Func<Vector2> point)
        {
            follows.RemoveAll(x => x.ps == ps);
            var f = new Follower { ps = ps, point = point, trail = trails.Contains(ps) };
            if (f.trail && carries.TryGetValue(ps, out var c)) { f.carry = c; f.arc = ps.shape.arc; }
            follows.Add(f); MoveTo(f, 0);
        }

        static void MoveTo(Follower f, float dt)
        {
            var p = f.point();
            if (!float.IsFinite(p.x) || !float.IsFinite(p.y)) return;
            var rt = (RectTransform)f.ps.transform;
            if (!f.trail) { rt.anchoredPosition = p; return; }
            // the system stands still and only the place new particles appear moves, so the old ones stay in the air
            var at = p - rt.anchoredPosition;
            var sh = f.ps.shape;
            if (f.carry != Vector2.zero && dt > 0)
            {
                // new particles leave along the flight at a share of its speed, so the trail runs on behind the head instead of
                // hanging where it was dropped, and the place they leave from turns round the path, so the trail swirls
                f.age += dt; var go = f.moved ? (p - f.last) / dt : Vector2.zero; f.last = p; f.moved = true;
                float speed = go.magnitude;
                if (speed > 1)
                {
                    var m = f.ps.main; m.startSpeed = new ParticleSystem.MinMaxCurve(speed * f.carry.x * 0.6f, speed * f.carry.x);
                    sh.rotation = new Vector3(0, 0, Mathf.Atan2(go.y, go.x) * Mathf.Rad2Deg - f.arc / 2);
                    at += Vector2.Perpendicular(go / speed) * Mathf.Sin(f.age * 26f) * f.carry.y;
                }
            }
            else if (f.carry != Vector2.zero) { f.last = p; f.moved = true; }
            sh.position = at;
            var v = f.ps.velocityOverLifetime;
            if (v.enabled) { v.orbitalOffsetX = at.x; v.orbitalOffsetY = at.y; }   // the centre of an inward pull moves with it
        }

        void TickFollows()
        {
            for (int i = follows.Count - 1; i >= 0; i--)
            {
                var f = follows[i];
                if (f.ps == null) { follows.RemoveAt(i); continue; }
                if (Frozen) continue;
                try { MoveTo(f, reals.Contains(f.ps) ? FxClock.RealDt : FxClock.Dt); } catch (Exception e) { Debug.LogException(e); follows.RemoveAt(i); }
            }
        }

        /// <summary>Puts a particle system on the effect clock and the system budget. <paramref name="real"/>: it ignores hit-stop
        /// and slow-mo and stops only on pause. <paramref name="trail"/>: its particles stay behind when it follows a point.</summary>
        public void Track(ParticleSystem ps, float speed = 1f, bool oneShot = true, bool real = false, bool trail = false, Vector2 carry = default)
        {
            speeds[ps] = speed;
            if (real) reals.Add(ps);
            if (trail) trails.Add(ps);
            if (trail && carry != Vector2.zero) carries[ps] = carry;
            systems.Add(ps);
            ObserveBoardEffect(ps.gameObject, ps.transform.parent as RectTransform);
            if (oneShot)
            {
                // Destroy waits for the end of the frame, so a system cut here still counts as alive until then. Take it off the
                // list as it is cut, and keep cutting until the count is back under the cap (several can start in one frame).
                int alive = 0; for (int i = 0; i < systems.Count; i++) if (systems[i] != null) alive++;
                for (int i = 0; i < systems.Count && alive > feel.maxSystems; i++)
                {
                    var old = systems[i];
                    if (old == null || old == ps || old.main.stopAction != ParticleSystemStopAction.Destroy) continue;
                    systems.RemoveAt(i); Forget(old); Destroy(old.gameObject); alive--; i--;
                }
            }
        }

        void UpdateCamera(float rdt)
        {
            bool rm = feel.reducedMotion;
            // shake: lean along the push for a few frames, then random, decaying
            if (Frozen) { }   // paused: hold the offset where it is, no new jitter and no decay, so resume does not jump
            else if (shakeAmp > 0 && !rm)
            {
                if (leanLeft > 0) { leanLeft--; shakeOff = shakeDir * shakeAmp * feel.shakeLean; }
                else shakeOff = new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)) * shakeAmp;
                if (!FxClock.Stopped) shakeAmp = Mathf.Max(0, shakeAmp - feel.shakeDecay * rdt);
            }
            else { shakeOff = Vector2.zero; shakeAmp = 0; }

            float punch = 0;
            if (punchT >= 0 && !rm)
            {
                punchT += rdt;
                punch = punchT < feel.punchIn ? Ease.OutCubic(punchT / feel.punchIn) : 1 - Ease.InOutSine((punchT - feel.punchIn) / feel.punchOut);
                punch *= punchAmt;
                if (punchT > feel.punchIn + feel.punchOut) punchT = -1;
            }
            float hz = rm ? 0 : holdZoom;
            // while it shakes the view scales in just enough (shakeAmp on each side) that the offset never shows the screen edge
            Zoom = 1 + punch + hz + (rm ? 0 : shakeAmp * 2f / Mathf.Max(1f, size.x));
            float tot = punch + hz;
            Focus = tot > 0.0001f ? (punchFocus * punch + holdFocus * hz) / tot : size / 2;
        }

        void UpdatePost(float rdt)
        {
            bloomPulse = Mathf.MoveTowards(bloomPulse, 0, rdt * feel.bloomImpact / Mathf.Max(0.01f, feel.bloomFade));
            chromaPulse = Mathf.MoveTowards(chromaPulse, 0, rdt * feel.chromaImpact / Mathf.Max(0.01f, feel.chromaFade));
            bloom.intensity.value = feel.bloomBase + bloomPulse;
            bloom.threshold.value = feel.bloomThreshold;
            chroma.intensity.value = Mathf.Clamp01(chromaPulse);
            vignette.intensity.value = Mathf.Clamp01(vignetteHold);
            vignette.color.value = vignetteColor;
            float grey = LossAmount;
            adjust.saturation.value = Mathf.Clamp(saturationHold - 100f * grey, -100, 100);
            if (lossVeil != null) lossVeil.color = new Color(0.02f, 0.024f, 0.04f, 0.35f * grey);
        }

        /// <summary>
        /// Loss drain (heroes.html fxDrawLoss): the screen goes grey over <paramref name="sec"/> seconds with a 35 percent
        /// dark veil on top. Runs on the real clock, so hit-stop does not slow it and a pause freezes it. Stays until
        /// <see cref="ClearLoss"/> or <see cref="Clear"/>. Starting it twice keeps the first start.
        /// </summary>
        public void LossDrain(float sec = 0.6f)
        {
            if (lossT >= 0) return;
            lossT = FxClock.RealT; lossLen = sec;
            var go = new GameObject("loss_veil", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(layers[FxLayer.Screen], false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(-300, -300); rt.offsetMax = new Vector2(300, 300);
            rt.SetAsFirstSibling();
            lossVeil = go.GetComponent<Image>(); lossVeil.raycastTarget = false; lossVeil.color = new Color(0.02f, 0.024f, 0.04f, 0);
        }

        public void ClearLoss()
        {
            lossT = -1;
            if (lossVeil != null) { Destroy(lossVeil.gameObject); lossVeil = null; }
        }

        // ------------------------------------------------------------------ camera API

        float[] shakeShare, stopShare; Vector2 pulseShare;
        /// <summary>Scales every shake and freeze by its tier and every pulse by its strength (setting "Loudness ladder"); null tables are off.</summary>
        public void SetLadder(float[] shake, float[] stop, Vector2 pulse) { shakeShare = shake; stopShare = stop; pulseShare = pulse; }
        static float Share(float[] t, int tier) => t != null && tier < t.Length ? t[tier] : 1;

        /// <summary>Screen shake by tier S0..S6. Never adds: takes the larger. Optional push direction (play px).</summary>
        public void Shake(int tier, Vector2 dir = default)
        {
            tier = Mathf.Clamp(tier, 0, feel.shake.Length - 1);
            float a = feel.shake[tier] * Share(shakeShare, tier);
            if (a <= shakeAmp) return;
            shakeAmp = a;
            if (dir.sqrMagnitude > 0.0001f) { shakeDir = dir.normalized; leanLeft = feel.shakeLeanFrames; }
        }

        /// <summary>Hit-stop by tier H0..H5.</summary>
        public void HitStop(int tier) { tier = Mathf.Clamp(tier, 0, feel.hitStop.Length - 1); FxClock.HitStop(feel.hitStop[tier] * Share(stopShare, tier)); }

        /// <summary>Camera punch toward a point in play px. <paramref name="scale"/> multiplies the feel's punch zoom.</summary>
        public void Punch(Vector2 focus, float scale = 1f) { punchT = 0; punchAmt = feel.punchZoom * scale; punchFocus = focus; }

        /// <summary>Bloom and chromatic split pulse for an impact (0..1 strength).</summary>
        public void PostPulse(float strength = 1f) { if (shakeShare != null) strength *= Mathf.Lerp(pulseShare.x, pulseShare.y, Mathf.InverseLerp(0.4f, 1f, strength)); bloomPulse = Mathf.Max(bloomPulse, feel.bloomImpact * strength); chromaPulse = Mathf.Max(chromaPulse, feel.chromaImpact * strength); }

        /// <summary>True (and counted) if a full-screen flash is allowed now under the flashes-per-second cap.</summary>
        public bool FlashOk()
        {
            float now = FxClock.RealT;
            flashTimes.RemoveAll(t => now - t > 1f);
            if (flashTimes.Count >= feel.flashesPerSecond) return false;
            flashTimes.Add(now); return true;
        }

        // ------------------------------------------------------------------ sprite effects

        /// <summary>
        /// Spawns a UI image in a layer, centred at <paramref name="pos"/> (play px), ticked by <paramref name="tick"/>
        /// with progress 0..1 over <paramref name="life"/> seconds of the effect clock (or real time).
        /// </summary>
        public FxItem Sprite(FxLayer layer, Sprite sp, Vector2 pos, Vector2 size, Color col, Material mat, float life, Action<FxItem, float> tick = null, float delay = 0, bool real = false)
        {
            var go = new GameObject(sp != null ? sp.name : "fx", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(layers[layer], false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = sp; img.color = col; img.material = mat; img.raycastTarget = false;
            var it = new FxItem { go = go, rt = rt, img = img, life = life, tick = tick, delay = delay, real = real, a = pos, col = col };
            if (delay > 0) go.SetActive(false); else it.started = true;
            items.Add(it);
            ObserveBoardEffect(go, layers[layer]);
            return it;
        }

        /// <summary>An empty timed container (for groups of children or pure timers).</summary>
        public FxItem Group(FxLayer layer, Vector2 pos, float life, Action<FxItem, float> tick = null, float delay = 0, bool real = false)
        {
            var go = new GameObject("fxgroup", typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(layers[layer], false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = Vector2.zero;
            var it = new FxItem { go = go, rt = rt, life = life, tick = tick, delay = delay, real = real, a = pos };
            if (delay > 0) go.SetActive(false); else it.started = true;
            items.Add(it);
            ObserveBoardEffect(go, layers[layer]);
            return it;
        }

        /// <summary>Runs <paramref name="act"/> after <paramref name="delay"/> seconds of the effect clock.</summary>
        public void After(float delay, Action act, bool real = false)
        {
            if (delay <= 0) { act(); return; }
            var spawned = boardSpawn;
            Group(FxLayer.Screen, Vector2.zero, 0, null, delay, real).done = _ =>
            {
                if (spawned == null) act(); else ObserveBoardEffects(spawned, act);
            };
        }

        /// <summary>Removes every running effect (new fight).</summary>
        public void Clear()
        {
            foreach (var it in items) if (it.go != null) Destroy(it.go);
            items.Clear();
            // cut systems leave the list and the speed table here: Destroy waits for the end of the frame, so they are not null yet
            for (int i = systems.Count - 1; i >= 0; i--)
            {
                var ps = systems[i];
                if (ps != null && ps.main.stopAction != ParticleSystemStopAction.Destroy) continue;
                Forget(ps);
                if (ps != null) Destroy(ps.gameObject);
                systems.RemoveAt(i);
            }
            follows.Clear();
            ClearLoss();
            shakeAmp = 0; punchT = -1; holdZoom = 0; vignetteHold = 0; saturationHold = 0; bloomPulse = chromaPulse = 0;
            FxClock.Reset();
        }

        public int LiveItems => items.Count;

        /// <summary>Particle systems alive now (the cap is FxFeel.maxSystems).</summary>
        public int LiveSystems { get { int n = 0; for (int i = 0; i < systems.Count; i++) if (systems[i] != null) n++; return n; } }
        /// <summary>Particles alive now, over every tracked system (measuring and tests).</summary>
        public int LiveParticles { get { int n = 0; for (int i = 0; i < systems.Count; i++) if (systems[i] != null) n += systems[i].particleCount; return n; } }
        /// <summary>Flipbooks on screen now, counted by their graphic (measuring and tests).</summary>
        public int LiveFlips { get { int n = 0; for (int i = 0; i < items.Count; i++) if (items[i].data is FlipGraphic) n++; return n; } }

        Tonemapping tonemap;
        /// <summary>Overrides the project tonemapper on the effect volume (review A/B shots): 0 none, 1 neutral, 2 ACES, -1 off.</summary>
        public void TonemapOverride(int mode)
        {
            if (tonemap == null) tonemap = volume.sharedProfile.Add<Tonemapping>(true);
            tonemap.active = mode >= 0;
            if (mode >= 0) tonemap.mode.Override((TonemappingMode)mode);
        }
    }

    /// <summary>
    /// Second line of defence for the code-drawn effect meshes (ribbons, strips, beams in the ability signatures). One
    /// NaN or infinite vertex makes the canvas assert "Invalid AABB" every frame until the graphic dies, so a mesh with
    /// one is cleared (nothing draws that frame) and the graphic is named in one error per type. The real fix belongs
    /// where the bad value is made; this only keeps one bad frame from breaking the canvas. Added by
    /// <see cref="FxStage"/> to the custom graphics under each effect item when it starts.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FxMeshGuard : MonoBehaviour, IMeshModifier
    {
        static readonly List<Graphic> found = new List<Graphic>();
        static readonly List<Vector3> verts = new List<Vector3>();
        static readonly HashSet<string> told = new HashSet<string>();

        /// <summary>Puts a guard on every graphic under <paramref name="root"/> made by this project (not plain Images or text).</summary>
        public static void AddTo(GameObject root)
        {
            root.GetComponentsInChildren(true, found);
            for (int i = 0; i < found.Count; i++)
            {
                var g = found[i];
                var ns = g.GetType().Namespace;
                if (ns == null || !ns.StartsWith("Heroes")) continue;
                if (g.GetComponent<FxMeshGuard>() == null) g.gameObject.AddComponent<FxMeshGuard>();
            }
            found.Clear();
        }

        public void ModifyMesh(Mesh mesh)
        {
            mesh.GetVertices(verts);
            // Clear keeps the old (NaN) bounds, and SetMesh reads the bounds: reset them too
            if (!AllFinite()) { Tell(); mesh.Clear(); mesh.bounds = new Bounds(); }
            verts.Clear();
        }

        public void ModifyMesh(VertexHelper vh)
        {
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                if (!Finite(v.position)) { Tell(); vh.Clear(); return; }
            }
        }

        static bool Finite(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);

        static bool AllFinite()
        {
            for (int i = 0; i < verts.Count; i++) if (!Finite(verts[i])) return false;
            return true;
        }

        void Tell()
        {
            var g = GetComponent<Graphic>();
            string key = g != null ? g.GetType().FullName : name;
            if (!told.Add(key)) return;
            var parent = transform.parent != null ? transform.parent.name : "-";
            Debug.LogError("[FxMeshGuard] non-finite vertex in " + key + " on '" + name + "' (parent '" + parent + "'); mesh skipped. Fix the value where it is made.");
        }
    }
}

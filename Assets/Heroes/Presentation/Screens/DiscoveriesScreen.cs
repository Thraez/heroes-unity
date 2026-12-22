using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;
using Heroes.VFX;

namespace Heroes.Presentation
{
    /// <summary>
    /// The Discoveries page (round 1, bet 5): one card for every fusion, hero team-up and way to stop a boss's mega. A found
    /// card shows its picture, its name and what it does, and plays the picture when tapped. An unfound one is a dark shape of
    /// the same picture with a hint of what kind of thing to try, never a move. No counts, no rewards, no percentage.
    /// Opened from a link on boss select that shows only while the setting is on.
    /// </summary>
    public sealed class DiscoveriesScreen : MenuScreen
    {
        static DiscoveriesTuning K => Tuning<DiscoveriesTuning>.I;
        static MenuTuning M => Tuning<MenuTuning>.I;

        RectTransform list; ScrollRect scroll; DiscoveryLoop loop;
        readonly Dictionary<string, DiscoveryPictureBox> boxes = new Dictionary<string, DiscoveryPictureBox>();
        public DiscoveryLoop Loop => loop;

        /// <summary>Scrolls the page, 1 the top and 0 the end.</summary>
        public void ScrollTo(float top) { if (scroll != null) scroll.verticalNormalizedPosition = Mathf.Clamp01(top); }

        /// <summary>Taps the card, as a finger would. False when it is not found yet.</summary>
        public bool PlayCard(string key) { var x = Discoveries.Entry(key); if (x == null || !Discoveries.IsFound(key) || !boxes.TryGetValue(key, out var b)) return false; loop.Play(b, x); return loop.Playing; }
        public DiscoveriesScreen(HeroesApp app) : base(app) { }

        public override void Build(RectTransform frame)
        {
            MakePage(frame, "Discoveries", "Discoveries", "What works together. Tap a found one to see it play.");
            list = ScrollList(out scroll, M.pageGap);
            UiParts.Button(Card, "Back", UiStyle.Secondary, () => app.CloseDiscoveries()).rt.name = "DiscoveriesBack";
            loop = Root.gameObject.AddComponent<DiscoveryLoop>(); loop.store = Store;
        }

        protected override void OnShow() { Rebuild(); scroll.verticalNormalizedPosition = 1; }

        static readonly string[] heads = { "Special gems", "Heroes together", "Stopping a mega" };

        /// <summary>Draws every card again from what is found now.</summary>
        public void Rebuild()
        {
            if (list == null) return;
            loop.Stop(); UiKit.Clear(list); boxes.Clear();
            for (int g = 0; g < heads.Length; g++)
            {
                var cards = Discoveries.All.Where(x => (int)x.Group == g).ToList(); if (cards.Count == 0) continue;
                UiParts.Section(list, heads[g]);
                for (int i = 0; i < cards.Count; i += 2)
                {
                    var row = UiParts.RowBox(list, "Row" + g + "-" + i / 2, K.cardGap, TextAnchor.UpperLeft);
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
                    for (int j = 0; j < 2; j++)
                    {
                        if (i + j < cards.Count) MakeCard(row, cards[i + j]);
                        else UiKit.Le(UiKit.Rect(row, "Gap").gameObject, minW: 0, prefW: 0, flexW: 1, flexH: 0);   // a lone card keeps its half
                    }
                }
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
        }

        void MakeCard(RectTransform row, DiscoveryEntry x)
        {
            var k = K; var m = M; bool found = Discoveries.IsFound(x.Key);
            DiscoveryPictureBox box = null;
            var card = UiParts.Card(row, "Card-" + x.Key, k.cardHeight, found ? (System.Action)(() => loop.Play(box, x)) : null);
            UiKit.Le(card.rt.gameObject, minW: 0, minH: k.cardHeight, prefW: 0, prefH: k.cardHeight, flexW: 1, flexH: 0);   // two cards and a lone one are all the same width
            card.SetEdge(found ? m.gold : new Color(0, 0, 0, 0));
            UiKit.Vert(card.content, 10, 24); var v = card.content;
            box = DiscoveryPictureBox.Make(v, x, found); boxes[x.Key] = box;
            if (found)
            {
                UiParts.Fitted(v, x.Name, k.nameFont, m.white, true, TextAlignmentOptions.Left);
                UiParts.Text(v, x.Text(), m.smallFont, m.ink);
            }
            else UiParts.Text(v, x.Hint, m.smallFont, m.ink3);
        }
    }

    /// <summary>The picture of a card: a box with gems, round portraits or both, and the place the moving picture plays in.</summary>
    public sealed class DiscoveryPictureBox
    {
        public RectTransform rt; public DiscoveryArt art; public bool found;
        public readonly List<Graphic> shapes = new List<Graphic>();

        public static DiscoveryPictureBox Make(RectTransform parent, DiscoveryEntry x, bool found)
        {
            var k = Tuning<DiscoveriesTuning>.I; var b = new DiscoveryPictureBox { art = x.Art, found = found };
            var back = UiKit.Img(parent, "Picture", k.pictureBack, UiKit.Rounded(14)); b.rt = back.rectTransform;
            UiKit.Le(back.gameObject, minH: k.pictureHeight, prefH: k.pictureHeight, flexW: 1, flexH: 0);
            back.gameObject.AddComponent<RectMask2D>();
            var row = UiKit.Rect(b.rt, "Shapes"); UiKit.Stretch(row);
            var h = UiKit.Horz(row, 14, 0, TextAnchor.MiddleCenter); h.childForceExpandHeight = false; h.childForceExpandWidth = false; h.childControlWidth = true; h.childControlHeight = true;
            var art = x.Art; int things = art.Heroes.Length / 2 + (art.Boss >= 0 ? 1 : 0) + art.Gems.Length / 2; float size = things >= 3 ? k.portraitMany : k.portrait;
            for (int i = 0; i + 1 < art.Heroes.Length; i += 2) { int a = art.Heroes[i], c = art.Heroes[i + 1]; b.Portrait(row, size, p => p.SetHero(a, c)); }
            if (art.Boss >= 0) { var d = Data.Bosses.FirstOrDefault(d0 => d0.El == art.Boss); if (d != null) b.Portrait(row, size, p => p.SetBoss(d), 1.25f); }
            for (int i = 0; i + 1 < art.Gems.Length; i += 2)
            {
                var im = UiKit.Img(row, "Gem", found ? Color.white : k.shape, BoardLook.Gem(art.Gems[i], art.Gems[i + 1])); im.preserveAspect = true;
                UiKit.Le(im.gameObject, minW: k.gem, minH: k.gem, prefW: k.gem, prefH: k.gem, flexW: 0, flexH: 0); b.shapes.Add(im);
            }
            return b;
        }

        void Portrait(RectTransform row, float size, System.Action<UiPortrait> set, float scale = 1)
        {
            var k = Tuning<DiscoveriesTuning>.I; var p = UiParts.Portrait(row, size * scale); set(p);
            if (!found)
            {
                p.picture.color = k.shape; p.disc.color = k.shape; p.letter.color = k.shape; p.veil.gameObject.SetActive(false); p.ShowGem(false);
                p.ring.color = new Color(0.16f, 0.16f, 0.2f, 1);
            }
            shapes.Add(p.picture);
        }
    }

    /// <summary>
    /// Plays the picture of the card that was tapped, in the card's own picture box with the existing flipbook art, and frees
    /// the sheets this page loaded when the page closes. Under Reduced motion the picture stays still. One card plays at a time.
    /// </summary>
    public sealed class DiscoveryLoop : MonoBehaviour
    {
        public SettingsStore store;
        FlipGraphic g; FlipSheet sheet; float age, until; readonly HashSet<string> mine = new HashSet<string>();
        public bool Playing => g != null;
        /// <summary>The sheet shown now, for tests.</summary>
        public string Sheet { get; private set; }
        public bool Still { get; private set; }

        public void Play(DiscoveryPictureBox box, DiscoveryEntry x)
        {
            Stop(); string name = x.Art.Loop; sheet = FxArt.Flip(name); if (sheet == null || box == null) return;
            if (!FxArt.Loaded(name)) mine.Add(name);
            if (!FxArt.Usable(name)) { mine.Remove(name); return; }
            var k = Tuning<DiscoveriesTuning>.I; Still = store != null && store.GetBool(HeroesSettings.ReducedMotion);
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)); var rt = (RectTransform)go.transform; rt.SetParent(box.rt, false);
            float h = k.pictureHeight * k.loopSize; rt.sizeDelta = new Vector2(h * FxArt.Aspect(name), h); rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            g = go.AddComponent<FlipGraphic>(); bool add = FxArt.Additive(name);
            g.material = add ? FxMat.Add(1.2f) : FxMat.Alpha(1.2f); g.Set(FxArt.Tex(name), sheet, add, Still);
            g.color = FxArt.Tintable(name) ? x.Art.Tint : Color.white; Sheet = name; age = 0; until = k.playSeconds;
        }

        void Update()
        {
            if (g == null) return;
            age += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float len = sheet.loop ? 1000f : sheet.Length + 0.4f, t = sheet.loop ? age : age % len;
            g.Show(Mathf.Min(t, sheet.Length + 0.1f));
            var c = g.color; c.a = Still ? Mathf.Clamp01((until - age) * 2) : (t > sheet.Length ? 0 : 1) * Mathf.Clamp01((until - age) * 3); g.color = c;
            if (age >= until) Stop();
        }

        /// <summary>Takes the playing picture away. Its sheet stays loaded until the page closes.</summary>
        public void Stop() { if (g != null) { Destroy(g.gameObject); g = null; } Sheet = null; }

        void OnDisable() { Stop(); foreach (var n in mine) FxArt.Free(n); mine.Clear(); }
    }
}

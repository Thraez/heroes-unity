using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Heroes.Logic;
using Heroes.VFX;

namespace Heroes.Presentation
{
    /// <summary>
    /// "A hero joins": the page after the win that brought a hero. The hero cheers in a burst of their colour, a flash, and the
    /// painted splash stands with name, rarity and the ability in one sentence. "Add to team" puts them in the journey's team,
    /// "Later" does not; a hero the player chose is seated already and has one button. A tap skips to the end; Reduced motion starts there. HeroesApp.AfterNews shows it, one hero at a time.
    /// </summary>
    public sealed class JoinScreen : MenuScreen
    {
        RectTransform foot, splash, splashBox, burst, words, buttons; Image shade, glow, flash, cheer; Image[] rays, sparks; CanvasGroup wordsGroup, buttonsGroup;
        TextMeshProUGUI kicker, name, ability, note; RectTransform pills; UiTicker ticker; string slug; int colour; float t; Action then; Sprite own;

        public JoinScreen(HeroesApp app) : base(app) { }
        static ChapterTuning C => Tuning<ChapterTuning>.I;
        static MenuTuning K => Tuning<MenuTuning>.I;

        /// <summary>The slug of the hero on the page.</summary>
        public string Hero => slug;

        public override void Build(RectTransform frame)
        {
            var k = K; var c = C;
            Root = UiKit.Img(frame, "Join", k.pageBase, null, true).rectTransform; UiKit.Stretch(Root); Root.gameObject.AddComponent<RectMask2D>();
            glow = UiKit.Img(Root, "Glow", Color.white, FxTex.Get(FxShape.Glow)); glow.type = Image.Type.Simple; At(glow.rectTransform, c.joinFigure, new Vector2(2100, 2100));
            burst = UiKit.Rect(Root, "Burst"); At(burst, c.joinFigure, Vector2.zero); rays = new Image[c.joinRays];
            for (int i = 0; i < rays.Length; i++)
            {
                var r = rays[i] = UiKit.Img(burst, "Ray", Color.white, FxTex.Get(FxShape.Wedge)); r.type = Image.Type.Simple; r.rectTransform.anchorMin = r.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                r.rectTransform.pivot = new Vector2(0.5f, 0); r.rectTransform.sizeDelta = new Vector2(230, 1500); r.rectTransform.localEulerAngles = new Vector3(0, 0, 360f * i / rays.Length);
            }
            cheer = UiKit.Img(Root, "Cheer", Color.white); cheer.type = Image.Type.Simple; cheer.preserveAspect = true; At(cheer.rectTransform, c.joinFigure, c.joinFigureSize);
            // the picture is cut off at the waist, so its foot goes into the dark of the page
            foot = UiKit.Rect(Root, "Foot"); UiKit.Stretch(foot); var dark = UiKit.Img(foot, "Dark", k.pageBase).rectTransform; dark.anchorMin = Vector2.zero; dark.anchorMax = Vector2.one; dark.offsetMin = Vector2.zero; dark.offsetMax = new Vector2(0, -c.joinFigureFoot.x);
            var fade = UiKit.Img(foot, "Fade", k.pageBase, UiKit.FadeDown()); fade.type = Image.Type.Simple; var fr = fade.rectTransform; fr.anchorMin = new Vector2(0, 1); fr.anchorMax = Vector2.one; fr.pivot = new Vector2(0.5f, 0.5f); fr.sizeDelta = new Vector2(0, c.joinFigureFoot.y); fr.anchoredPosition = new Vector2(0, -c.joinFigureFoot.x + c.joinFigureFoot.y * 0.5f); fr.localScale = new Vector3(1, -1, 1);
            splashBox = UiKit.Rect(Root, "Splash"); splashBox.anchorMin = new Vector2(0, 1); splashBox.anchorMax = Vector2.one; splashBox.pivot = new Vector2(0.5f, 1); splashBox.sizeDelta = new Vector2(0, c.joinSplash); splashBox.gameObject.AddComponent<RectMask2D>(); splashBox.gameObject.AddComponent<CanvasGroup>();
            splash = UiKit.CoverImage(splashBox, "Cover", null, Color.white);
            shade = UiKit.Img(Root, "Shade", k.pageBase, UiKit.FadeDown()); shade.type = Image.Type.Simple; var sr = shade.rectTransform; sr.anchorMin = new Vector2(0, 1); sr.anchorMax = Vector2.one; sr.pivot = new Vector2(0.5f, 0.5f); sr.sizeDelta = new Vector2(0, c.joinFade); sr.anchoredPosition = new Vector2(0, -c.joinSplash + c.joinFade * 0.5f); sr.localScale = new Vector3(1, -1, 1);   // solid at the bottom
            sparks = new Image[c.joinSparks]; for (int i = 0; i < sparks.Length; i++) { sparks[i] = UiKit.Img(Root, "Spark", Color.white, FxTex.Get(FxShape.Glow)); sparks[i].type = Image.Type.Simple; At(sparks[i].rectTransform, c.joinFigure, Vector2.zero); }

            words = UiKit.VBox(Root, "Words", 18, 0, TextAnchor.LowerCenter); words.anchorMin = Vector2.zero; words.anchorMax = new Vector2(1, 0); words.pivot = new Vector2(0.5f, 0); words.offsetMin = new Vector2(c.joinSide, 0); words.offsetMax = new Vector2(-c.joinSide, 0); words.anchoredPosition = new Vector2(0, c.joinWordsY); UiKit.FitHeight(words); wordsGroup = words.gameObject.AddComponent<CanvasGroup>();
            kicker = UiParts.Text(words, "", k.sectionFont + 6, k.gold, true, TextAlignmentOptions.Center, true); kicker.characterSpacing = 6;
            name = UiParts.Fitted(words, "", c.joinNameFont, k.white, true, TextAlignmentOptions.Center);
            pills = UiParts.RowBox(words, "Pills", 14, TextAnchor.MiddleCenter);
            ability = UiParts.Text(words, "", c.joinTextFont, k.ink, align: TextAlignmentOptions.Center);
            note = UiParts.Text(words, "", k.smallFont, k.ink2, align: TextAlignmentOptions.Center);
            buttons = UiKit.VBox(Root, "Buttons", 10, 0, TextAnchor.LowerCenter); buttons.anchorMin = Vector2.zero; buttons.anchorMax = new Vector2(1, 0); buttons.pivot = new Vector2(0.5f, 0); buttons.offsetMin = new Vector2(c.joinSide, 0); buttons.offsetMax = new Vector2(-c.joinSide, 0); buttons.anchoredPosition = new Vector2(0, k.pageBottom); UiKit.FitHeight(buttons); buttonsGroup = buttons.gameObject.AddComponent<CanvasGroup>();
            UiParts.Button(buttons, "Add to team", UiStyle.Primary, () => Close(true), UiIcon.Team).rt.name = "JoinAdd"; add = buttons.GetChild(0).GetComponentInChildren<TextMeshProUGUI>();
            later = UiParts.Button(buttons, "Later", UiStyle.Quiet, () => Close(false)); later.rt.name = "JoinLater";
            flash = UiKit.Img(Root, "Flash", Color.white); UiKit.Stretch(flash.rectTransform);
            var tap = new UiButton { fill = UiKit.Img(Root, "Skip", new Color(0, 0, 0, 0), null, true) }; tap.rt = tap.fill.rectTransform; UiKit.Stretch(tap.rt); var b = tap.rt.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(Skip); skip = tap.rt;
            Card = words; ticker = Root.gameObject.AddComponent<UiTicker>(); ticker.tick = Tick; Root.gameObject.SetActive(false);
        }
        RectTransform skip; TextMeshProUGUI add; UiButton later; bool seated;

        // at: from the middle of the page's top edge
        static void At(RectTransform r, Vector2 at, Vector2 size) { r.anchorMin = r.anchorMax = new Vector2(0.5f, 1); r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = at; r.sizeDelta = size; }

        /// <summary>Fills the page for a hero. Show it next; then runs when the player leaves it.</summary>
        public void Present(string slug, Action then)
        {
            this.slug = slug; this.then = then; var k = K; if (!Ownership.Find(slug, out colour, out int pick)) return;
            var h = Data.Heroes[colour][pick]; var e = UiParts.Element(colour); var art = HeroArtLibrary.HeroArt(h.Name); var step = app.Journey.starSteps.Find(s => s.hero == slug);
            kicker.text = step != null ? step.stars + " STARS: A HERO JOINS" : "A HERO JOINS"; name.text = h.Name;
            UiKit.Clear(pills); UiParts.Pill(pills, Data.Rar[h.R].Name, k.rarities[Mathf.Clamp(h.R, 0, k.rarities.Length - 1)]); UiParts.ElementPill(pills, colour, Data.Cols[colour].Name);
            ability.text = "<b>" + UiKit.Tint(h.Sp.Name + ".", e) + "</b> " + MenuText.Ability(h);
            // a hero the player chose sits in the team already: one button, no "Later"
            seated = app.Progress.Team[colour] == pick; later.SetActive(!seated); add.text = !seated ? "Add to team" : app.OnToTeam && app.Progress.Unmet.Count <= 1 ? "Pick your team" : "Continue";
            var now = Data.Heroes[colour][app.Progress.Team[colour]]; note.text = seated ? app.Seated ?? "" : "Takes the place of " + now.Name.Split(' ')[0] + ". You can change that on the team page."; note.gameObject.SetActive(note.text.Length > 0);
            Drop(); var p = Resources.Load<Sprite>(HeroPoseArt.PathOf(slug, HeroPose.Cheer)); if (p == null) p = own = HeroPoseArt.Load(HeroPoseArt.PathOf(slug, HeroPose.Cheer), out _);
            if (p == null && art != null) p = art.figure; cheer.sprite = p;
            var im = splash.GetChild(0).GetComponent<Image>(); im.sprite = art != null ? (art.splash != null ? art.splash : art.figure) : null; im.enabled = im.sprite != null;
            if (im.sprite != null) im.GetComponent<AspectRatioFitter>().aspectRatio = im.sprite.rect.width / im.sprite.rect.height;
            im.rectTransform.anchorMin = im.rectTransform.anchorMax = im.rectTransform.pivot = new Vector2(0.5f, 1);   // a tall picture keeps its top, where the face is
        }

        // The sprite made here for a pose that was not imported as one. The picture under it is the fight's too, so it stays.
        void Drop() { if (own != null) { cheer.sprite = null; UnityEngine.Object.Destroy(own); own = null; } }

        protected override void OnShow()
        {
            t = 0; ticker.enabled = true;
            if (!MenuMotion.Plays || MenuMotion.Reduced) Skip();
            else { Apply(); Audio.HeroesAudio.Play(Audio.SoundId.Win); }
        }

        void Close(bool add) { var go = then; then = null; if (slug == null) return; if (add) app.AddToJourneyTeam(slug); app.Progress.Meet(slug); slug = null; app.AfterNews(go); }
        /// <summary>"Later", and the back button.</summary>
        public void Later() { if (t < C.joinTime.w) Skip(); else Close(false); }   // a chosen hero stays seated

        void Skip() { t = 1e6f; ticker.enabled = false; Apply(); }
        void Tick(float dt)
        {
            float was = t; t += dt; var c = C.joinTime; Apply();
            if (was < c.y && t >= c.y) Audio.HeroesAudio.Play((Audio.SoundId)((int)Audio.SoundId.CastEmber + colour));
            if (t > c.w + 1.5f) Skip();
        }

        /// <summary>For pictures: the page at a time since it opened.</summary>
        public void SeekForTest(float seconds) { t = seconds; ticker.enabled = false; Apply(); }

        // joinTime: the hero stands, the flash, the words are in, the buttons answer
        void Apply()
        {
            var c = C; var at = c.joinTime; var e = UiParts.Element(colour); bool first = t < at.y;
            float pop = Mathf.Clamp01(t / at.x), show = Mathf.Clamp01((t - at.y) / 0.6f);
            cheer.gameObject.SetActive(first && cheer.sprite != null); burst.gameObject.SetActive(first); foot.gameObject.SetActive(first); glow.gameObject.SetActive(first);
            if (first)
            {
                float hop = Mathf.Abs(Mathf.Sin(Mathf.Max(0, t - at.x) * 9f)) * 26f, s = Mathf.Lerp(0.55f, 1f, Ease.OutBack(pop)) + 0.05f * Mathf.Max(0, t - at.x);
                cheer.rectTransform.localScale = new Vector3(s, s, 1); cheer.rectTransform.anchoredPosition = c.joinFigure + new Vector2(0, hop); cheer.color = new Color(1, 1, 1, Mathf.Clamp01(pop * 3));
                burst.localEulerAngles = new Vector3(0, 0, t * 16f); float grow = Ease.OutCubic(pop); burst.localScale = new Vector3(grow, grow, 1);
                for (int i = 0; i < rays.Length; i++) { var rc = Color.Lerp(e, Color.white, i % 2 * 0.35f); rc.a = 0.34f * grow; rays[i].color = rc; }
                var g = e; g.a = 0.75f * grow; glow.color = g;
            }
            var box = splashBox.GetComponent<CanvasGroup>(); box.alpha = first ? 0 : 1; shade.enabled = !first;
            float zoom = Mathf.Lerp(c.joinZoom, 1f, Ease.OutCubic(show)); splash.localScale = new Vector3(zoom, zoom, 1);
            var f = Color.Lerp(e, Color.white, 0.75f); f.a = t < at.y ? 0.85f * Mathf.Clamp01((t - at.y + 0.1f) / 0.1f) : 0.85f * (1 - Ease.OutCubic((t - at.y) / 0.45f)); flash.color = f; flash.enabled = f.a > 0.01f;
            for (int i = 0; i < sparks.Length; i++)
            {
                float u = Mathf.Repeat(i * 0.618f + 0.13f, 1f), v = Mathf.Repeat(i * 0.414f + 0.37f, 1f), p = (t - at.y - 0.12f * v) / Mathf.Lerp(0.7f, 1.5f, u); bool on = p > 0 && p < 1;
                if (sparks[i].gameObject.activeSelf != on) sparks[i].gameObject.SetActive(on); if (!on) continue;
                float ang = (i / (float)sparks.Length + 0.05f * u) * 2 * Mathf.PI, d = Mathf.Lerp(420, 1150, v) * Ease.OutCubic(p), z = Mathf.Lerp(26, 74, u) * (1 - 0.6f * p);
                var r = sparks[i].rectTransform; r.anchoredPosition = c.joinFigure + new Vector2(Mathf.Cos(ang) * d, Mathf.Sin(ang) * d - 260 * p * p); r.sizeDelta = new Vector2(z, z); var sc = Color.Lerp(e, Color.white, 0.3f + 0.5f * v); sc.a = 1 - Ease.InQuad(p); sparks[i].color = sc;
            }
            float w = Mathf.Clamp01((t - at.y - 0.1f) / Mathf.Max(0.01f, at.z - at.y - 0.1f)); wordsGroup.alpha = w; words.anchoredPosition = new Vector2(0, c.joinWordsY - 60 * (1 - Ease.OutCubic(w)));
            float ns = Mathf.Lerp(1.35f, 1f, Ease.OutBack(w)); name.rectTransform.localScale = new Vector3(ns, ns, 1);
            bool ready = t >= at.w; buttonsGroup.alpha = Mathf.Clamp01((t - at.z) / Mathf.Max(0.01f, at.w - at.z)); buttonsGroup.interactable = buttonsGroup.blocksRaycasts = ready; if (skip.gameObject.activeSelf == ready) skip.gameObject.SetActive(!ready);
        }
    }
}

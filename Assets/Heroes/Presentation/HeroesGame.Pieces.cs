using System.Collections.Generic;
using System.Globalization;
using Heroes.Logic;
using Heroes.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// Hero-piece mode (Lab switch heropieces, rules in Logic/HeroPieces.cs), the parts drawn from state each frame: the face
    /// medallion on a hero's gem (it rides the gem's fall and swap because it lives in the cell's overlay node), a link
    /// between two pieces side by side, a faint aura on the cells a working passive marks, a ready ring on Light Feet, and a
    /// small waiting face over the column of a piece that is queued to come back. The one-off effects of the hpiece events
    /// are in HeroPieceFx. With the switch off g.hpc is null and nothing here shows.
    /// </summary>
    public sealed partial class HeroesGame
    {
        sealed class PieceView
        {
            public RectTransform root; public Image under, back, bust, rim, ready; public TextMeshProUGUI initial; public string forHero;
        }

        readonly PieceView[] pieceViews = new PieceView[FightLayout.MostCells];
        readonly Image[] pieceAura = new Image[FightLayout.MostCells], pieceWash = new Image[FightLayout.MostCells];   // pieceWash: Pell's Tide glow, a watery wash over the gem
        readonly PieceView[] pieceWait = new PieceView[5];
        readonly List<Image> pieceLinks = new List<Image>();
        RectTransform pieceLinkRoot, pieceWaitRoot;
        readonly Image[] gatePosts = new Image[2]; float gateShown; int gateCol = -1;
        readonly float[] piecePulse = { 99, 99, 99, 99, 99 }, pieceFlare = { 99, 99, 99, 99, 99 }, pieceWaitAge = { 99, 99, 99, 99, 99 };
        readonly bool[] pieceStrong = new bool[5];
        readonly int[] pieceNoteMove = { -1, -1, -1, -1, -1 };
        readonly float[] pieceDrop = new float[FightLayout.MostCells];
        readonly Color[] auraCol = new Color[FightLayout.MostCells];
        int piecesLinked; string pieceNoteText; float pieceClock;
        HeroPieceFx pieceFx;

        // ------------------------------------------------------------------ read by the tests

        /// <summary>The face medallion of this hero's piece while it shows on the board, else null.</summary>
        public GameObject PieceFace(int slot)
        {
            if (g == null || g.hpc == null) return null;
            int j = Rules.HeroCell(g, slot); var pv = j >= 0 ? pieceViews[j] : null;
            return pv != null && pv.root.gameObject.activeInHierarchy ? pv.root.gameObject : null;
        }
        /// <summary>The small waiting face over this hero's column while its piece is queued, else null.</summary>
        public GameObject PieceWaiting(int slot) => slot >= 0 && slot < 5 && pieceWait[slot] != null && pieceWait[slot].root.gameObject.activeInHierarchy ? pieceWait[slot].root.gameObject : null;
        /// <summary>Links drawn this frame between pieces side by side.</summary>
        public int PieceLinksShown => piecesLinked;
        /// <summary>Link i of this frame (pairs in cell order, right neighbour before the one below), or null.</summary>
        public RectTransform PieceLink(int i) => i >= 0 && i < piecesLinked && i < pieceLinks.Count ? pieceLinks[i].rectTransform : null;
        /// <summary>Cells showing a passive aura this frame.</summary>
        public int PieceAurasShown { get { int n = 0; foreach (var a in pieceAura) if (a != null && a.gameObject.activeSelf) n++; return n; } }

        // ------------------------------------------------------------------ build

        /// <summary>From HudBuildCell: the aura frame (on the cell, under the overlays) and the medallion (in the overlay node, so it follows the gem).</summary>
        void PieceBuildCell(int j, RectTransform cellRoot, RectTransform over)
        {
            var k = Tuning<HeroPieceTuning>.I;
            var aura = Img(cellRoot, "PieceAura", 0, 0, 192, 192, new Color(1, 1, 1, 0), AuraSprite(k), UiArt.Get("piece-aura") == null);   // the painted frame is drawn for one cell, so it is not sliced
            aura.raycastTarget = false; aura.transform.SetSiblingIndex(over.GetSiblingIndex());
            aura.gameObject.SetActive(false); pieceAura[j] = aura;
            var wash = Img(cellRoot, "PieceTideGlow", 0, 0, 172, 172, new Color(1, 1, 1, 0), RoundSprite(34), true);   // the gem shows through it
            wash.raycastTarget = false; wash.transform.SetSiblingIndex(over.GetSiblingIndex());
            wash.gameObject.SetActive(false); pieceWash[j] = wash;
            var pv = BuildMedallion(over, "HeroPiece", k.face, k.rim, true);
            pv.root.gameObject.SetActive(false); pieceViews[j] = pv;
        }

        /// <summary>From HudBuildBoard: the link layer, over every cell inside the board clip.</summary>
        void PieceBuildBoard()
        {
            var clip = cells[0] != null ? cells[0].border.transform.parent : null; if (clip == null) return;
            // size 0 at the clip's corner: the links anchor to this root's centre, so their positions are clip px
            pieceLinkRoot = HNode(clip, "PieceLinks", 0, 0, 0, 0);
        }

        static Sprite AuraSprite(HeroPieceTuning k) { var art = UiArt.Get("piece-aura"); return art != null ? art : SoftFrameSprite(20, Mathf.Max(2, k.auraGlow)); }

        /// <summary>How far out the rim reaches: the painted frame is wider than the drawn one, since its hole has to fit the face.</summary>
        static float RimSize(float face, float rim) => UiArt.Get("piece-frame") != null ? face * Tuning<HeroPieceTuning>.I.frameSize : face + 2 * rim;

        /// <summary>A round face: a dark backing, the bust in a round mask, a ring rim in the element colour over the mask edge.</summary>
        PieceView BuildMedallion(Transform parent, string name, float face, float rim, bool withReady)
        {
            float tot = face + 2 * rim;
            var pv = new PieceView();
            pv.root = PNode(parent, name, tot);
            if (withReady)
            {
                // a ready piece lights its whole cell with the painted aura; the drawn ring stands in without it
                var aura = UiArt.Get("piece-aura");
                pv.ready = PImg(pv.root, "ReadyRing", aura != null ? 196 : tot * Tuning<HeroPieceTuning>.I.readyRing, aura != null ? aura : CircleRingSprite(), Color.white);
                pv.ready.gameObject.SetActive(false);
            }
            pv.under = PImg(pv.root, "Under", tot, CircleSprite(), Color.black);
            pv.back = PImg(pv.root, "Face", face, CircleSprite(), Color.black);
            var m = pv.back.gameObject.AddComponent<Mask>(); m.showMaskGraphic = true;
            pv.bust = PImg(pv.back.transform, "Bust", face, null, Color.white); pv.bust.enabled = false;
            pv.initial = MakeText(pv.back.transform, "Initial", 0, 0, face, face, Tuning<HeroPieceTuning>.I.initialFont * face / 112f, TextAlignmentOptions.Center, Color.white);
            pv.initial.fontStyle = FontStyles.Bold; var irt = pv.initial.rectTransform; irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f); irt.anchoredPosition = Vector2.zero;
            // the ring sprite's hole is 50/62 of its radius, so at this size it covers the mask's hard edge by a few px
            // the painted frame is grey metal tinted by the element colour. No FxMat on it: that shader has no clip rect, so a
            // piece dropping into the top row would show its frame over the hero strips
            var frame = UiArt.Get("piece-frame");
            pv.rim = PImg(pv.root, "Rim", RimSize(face, rim), frame != null ? frame : CircleRingSprite(), Color.white);
            return pv;
        }

        static RectTransform PNode(Transform parent, string name, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(size, size);
            return rt;
        }

        static Image PImg(Transform parent, string name, float size, Sprite sp, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(size, size);
            var im = go.GetComponent<Image>(); im.sprite = sp; im.color = c; im.raycastTarget = false;
            return im;
        }

        /// <summary>Puts the hero's face in the window: the bust zoomed on its face point, else the stage figure on its head, else the initial.</summary>
        void FitFace(PieceView pv, Hero h, float face)
        {
            pv.forHero = h.Name;
            var k = Tuning<HeroPieceTuning>.I; var art = HeroArtLibrary.HeroArt(h.Name);
            var br = pv.bust.rectTransform; Sprite sp = null; float w = 0, ht = 0; Vector2 at = Vector2.zero;
            if (art != null && art.bust != null)
            {
                sp = art.bust; float asp = sp.rect.width / Mathf.Max(1f, sp.rect.height), s = face * k.bustZoom;
                if (asp >= 1) { w = s; ht = s / asp; } else { ht = s; w = s * asp; }
                at = new Vector2((0.5f - k.bustFace.x) * w, (0.5f - k.bustFace.y) * ht);
            }
            else if (art != null && art.figure != null)
            {
                sp = art.figure; var row = Tuning<HeroStageTuning>.I.FigureFor(h.Name);
                ht = face * k.figureZoom; w = ht * sp.rect.width / Mathf.Max(1f, sp.rect.height);
                at = new Vector2((0.5f - row.headX) * w, (0.5f - (1f - row.headTop - k.figureFaceDrop)) * ht);
            }
            pv.bust.sprite = sp; pv.bust.enabled = sp != null; pv.bust.preserveAspect = false;
            br.sizeDelta = new Vector2(w, ht); br.anchoredPosition = at;
            pv.initial.text = sp == null && !string.IsNullOrEmpty(h.Name) ? h.Name.Substring(0, 1) : "";
        }

        /// <summary>Colours, dimming and the hero's face for a medallion this frame. alpha follows the gem (dead colour, locked board).</summary>
        void PaintMedallion(PieceView pv, Hero h, float face, bool off, float alpha, float flash)
        {
            var k = Tuning<HeroPieceTuning>.I;
            if (pv.forHero != h.Name) FitFace(pv, h, face);
            var c = cols[Mathf.Clamp(h.C, 0, 4)];
            var rim = Color.Lerp(Color.Lerp(c, Color.white, k.rimWhiten), Color.white, flash); rim.a = alpha; pv.rim.color = rim;
            var back = c * k.backDim; back.a = alpha; pv.back.color = back; pv.under.color = back;
            var t = off ? k.offTint : Color.white; t.a = alpha; pv.bust.color = t; pv.initial.color = t;
        }

        // ------------------------------------------------------------------ per frame

        /// <summary>From HudCell, after the boss piece overlays: the medallion on cell j.</summary>
        void PieceCell(int j, CellView v)
        {
            var pv = pieceViews[j]; if (pv == null) return;
            int s = g.hpc != null ? g.hpc[j] : -1; bool caged = g.friend >= 0 && g.piece != null && g.piece[j] != null && g.piece[j].K == "cage"; if (caged) s = g.friend;   // Lab 'friend': the hero behind the bars
            bool on = s >= 0 && s < g.team.Length && v.gem.gameObject.activeSelf;
            if (pv.root.gameObject.activeSelf != on) pv.root.gameObject.SetActive(on);
            if (!on) return;
            var k = Tuning<HeroPieceTuning>.I; var h = g.team[s];
            var pp = Rules.PowerOf(h);
            bool off = h.Hp <= 0 || (pp != null && !Rules.HeroPieceOn(g, s));
            float pq = piecePulse[s] / Mathf.Max(0.01f, k.pulseTime), pulse = pq < 1 ? Mathf.Sin(Mathf.PI * pq) : 0;
            if (caged) off = false; PaintMedallion(pv, h, k.face, off, caged ? 1 : v.gem.color.a, pulse); float shut = Director != null ? Director.Curtain.Dark(s) : 0; if (shut > 0) { var dc = Color.Lerp(pv.bust.color, Tuning<DarkCurtainTuning>.I.silhouette, shut); dc.a = pv.bust.color.a; pv.bust.color = dc; }   // Lab 'curtain': a shape in the dark, on the gem's own colour
            // Reduced motion: the pulse only flashes the rim, and a piece that comes back appears in its cell
            float sc = ReducedMotion ? 1f : 1f + pulse * (pieceStrong[s] ? k.pulseScale.y : k.pulseScale.x);
            Vector2 pos = Vector2.zero;
            float dq = pieceDrop[j] / Mathf.Max(0.01f, k.dropTime);
            if (dq < 1 && !ReducedMotion) { pos.y = k.dropHeight * (1 - Ease.OutCubic(dq)); sc *= Mathf.LerpUnclamped(0.6f, 1f, Ease.OutBack(dq)); }
            if (caged) pos.y += Tuning<HeroesGameHudTuning>.I.cageFace;
            pv.root.anchoredPosition = pos; pv.root.localScale = new Vector3(sc, sc, 1);
            // Light Feet: a ring while Sola's free step is ready. Cover: while Orrin will still take an attack
            bool ready = pp != null && !off && !caged && (pp.Key == "lightfeet" ? Rules.FreeStepReady(g) : pp.Key == "cover" && !h.CoverUsed);
            if (pv.ready.gameObject.activeSelf != ready) pv.ready.gameObject.SetActive(ready);
            if (ready) { var rc = Color.Lerp(cols[Mathf.Clamp(h.C, 0, 4)], Color.white, 0.4f); rc.a = Mathf.Lerp(0.45f, 1f, PieceBreath(4f)); pv.ready.color = rc; }
        }

        /// <summary>From Refresh, after the cells: timers, auras, links and waiting faces.</summary>
        void PieceRefresh()
        {
            float dt = Time.deltaTime; pieceClock += dt;
            for (int s = 0; s < 5; s++) { piecePulse[s] += dt; pieceFlare[s] += dt; pieceWaitAge[s] += dt; }
            for (int j = 0; j < FightLayout.Cells; j++) pieceDrop[j] += dt;
            bool live = g.hpc != null;
            PieceAuras(live); if (Director != null) Abilities.AmbushShark.Tick(Director, g, BossGap());
            PieceLinks(live); GatePosts(dt);
            PieceWaits(live);
        }

        // A slow 0 to 1 wave for glows; held in the middle with Reduced motion on.
        float PieceBreath(float speed) => ReducedMotion ? 0.5f : 0.5f + 0.5f * Mathf.Sin(pieceClock * speed);

        void PieceAuras(bool live)
        {
            var k = Tuning<HeroPieceTuning>.I;
            for (int j = 0; j < FightLayout.Cells; j++) auraCol[j] = new Color(0, 0, 0, 0);
            if (live)
                for (int s = 0; s < g.team.Length; s++)
                {
                    var pp = Rules.PowerOf(g.team[s]); if (pp == null || !pp.Passive || (g.lab.twocolour && pp.Key == "tidepool")) continue;   // Lab 'twocolour' draws its own ring (BoardFx.UpdatePool)
                    var c = Color.Lerp(cols[Mathf.Clamp(g.team[s].C, 0, 4)], Color.white, 0.2f);
                    foreach (int j in Rules.PieceAuraCells(g, s)) if (j >= 0 && j < FightLayout.Cells) auraCol[j] = c;
                }
            float br = PieceBreath(Mathf.PI * 2 * k.auraBreath);
            // Tide Pool: a Tide wash over the gem on Pell's right, lighter bands drifting across it; the gem's own face shows through
            for (int j = 0; j < FightLayout.Cells; j++)
            {
                var w = pieceWash[j]; if (w == null) continue;
                bool tide = false;
                if (live) for (int s = 0; s < g.team.Length && !tide; s++) tide = Rules.GlowCell(g, s) == j;
                bool show = tide && !g.lab.twocolour && cells[j].gem.gameObject.activeSelf;
                if (w.gameObject.activeSelf != show) w.gameObject.SetActive(show);
                if (show)
                {
                    float sh = ReducedMotion ? 0.5f : 0.5f + 0.5f * Mathf.Sin(pieceClock * 2.2f + j);
                    var c = Color.Lerp(cols[1], new Color(0.75f, 0.95f, 1f), 0.35f + 0.3f * sh); c.a = Mathf.Lerp(0.34f, 0.5f, sh) * cells[j].gem.color.a; w.color = c;
                }
            }
            for (int j = 0; j < FightLayout.Cells; j++)
            {
                var a = pieceAura[j]; if (a == null) continue;
                bool on = auraCol[j].a > 0 && cells[j].gem.gameObject.activeSelf;
                if (a.gameObject.activeSelf != on) a.gameObject.SetActive(on);
                if (on) { var c = auraCol[j]; c.a = Mathf.Lerp(k.auraAlpha.x, k.auraAlpha.y, br); a.color = c; }
            }
        }

        /// <summary>
        /// Two faint lines like door posts at the sides of the column Thorne's Gate Slam will break, from the time his bar is
        /// nearly full until he casts. It states where the slam lands and moves with his gem; it never points at a swap.
        /// </summary>
        void GatePosts(float dt)
        {
            if (pieceLinkRoot == null || g == null || g.team == null) return;
            int col = -1;
            if (!g.over && Director != null && !Director.Cine.Active) foreach (var h in g.team) if (h != null && h.Hp > 0 && h.Sp != null && h.Sp.Kind == "gate" && h.Hush <= 0 && h.Charge >= h.Need * 0.8) { col = Rules.GateColumn(g, h.Slot); break; }
            if (col != gateCol && gateShown > 0) gateShown = Mathf.MoveTowards(gateShown, 0, dt / 0.12f);   // out, then in again at the new column
            else { gateCol = col; gateShown = Mathf.MoveTowards(gateShown, col >= 0 ? 1 : 0, dt / 0.3f); }
            GateMark = gateShown > 0 ? gateCol : -1; if (gateShown <= 0 && gatePosts[0] == null) return;
            float br = PieceBreath(2.4f);
            for (int i = 0; i < 2; i++)
            {
                var im = gatePosts[i]; if (im == null) im = gatePosts[i] = PImg(pieceLinkRoot, "GatePost" + i, 10, FxTex.Get(FxShape.Glow), Color.white);
                bool on = gateShown > 0 && gateCol >= 0; if (im.gameObject.activeSelf != on) im.gameObject.SetActive(on); if (!on) continue;
                var mid = CellLocal(10 + gateCol); im.rectTransform.sizeDelta = new Vector2(30, 1700); im.rectTransform.anchoredPosition = mid + new Vector2((i == 0 ? -0.5f : 0.5f) * CellPitch, 0);
                im.color = new Color(0.66f, 0.95f, 0.35f, gateShown * Mathf.Lerp(0.5f, 0.7f, br));
            }
        }
        /// <summary>The column the mark stands on now, -1 for none (tests).</summary>
        public int GateMark { get; private set; } = -1;
        /// <summary>Puts a picture over the whole board but under the message line, so the words stay readable (the dark curtains).</summary>
        internal void UnderBanner(RectTransform rt)
        {
            if (bannerBg == null) return; var at = rt.anchoredPosition; rt.SetParent(play, false); rt.anchorMin = rt.anchorMax = Vector2.zero; rt.anchoredPosition = at; rt.SetSiblingIndex(bannerBg.transform.GetSiblingIndex());
        }

        static Vector2 CellLocal(int j) => new Vector2((j % N) * CellPitch + 100, FightLayout.BoardHeight - (j / N + 0.5f) * FightLayout.RowStep);

        void PieceLinks(bool live)
        {
            piecesLinked = 0;
            if (pieceLinkRoot != null && live)
            {
                var k = Tuning<HeroPieceTuning>.I; var bfx = Director.Board;
                var clasp = UiArt.Get("piece-link");
                float tot = RimSize(k.face, k.rim) * FightLayout.CellScale, br = PieceBreath(Mathf.PI * 2 * k.linkBreath);
                for (int a = 0; a < FightLayout.Cells; a++)
                {
                    if (g.hpc[a] < 0) continue;
                    // right and down neighbours only, so each pair is drawn once; Thread's row joins show as its aura instead
                    for (int side = 0; side < 2; side++)
                    {
                        int b = side == 0 ? a % N < N - 1 ? a + 1 : -1 : a + N < FightLayout.Cells ? a + N : -1;
                        if (b < 0 || !Rules.HeroTouching(g, a, b)) continue;
                        if (!cells[a].gem.gameObject.activeSelf || !cells[b].gem.gameObject.activeSelf) continue;
                        Vector2 pa = CellLocal(a) + bfx.Offset(a), pb = CellLocal(b) + bfx.Offset(b), d = pb - pa;
                        float len = Mathf.Max(0, d.magnitude - tot * 0.9f);
                        if (len < 2) continue;
                        var im = LinkImage(piecesLinked++);
                        int sa = g.hpc[a], sb = g.hpc[b];
                        float fl = Mathf.Min(pieceFlare[sa], pieceFlare[sb]) / Mathf.Max(0.01f, k.linkFlare), flare = fl < 1 ? 1 - fl : 0;
                        var rt = im.rectTransform;
                        rt.anchoredPosition = (pa + pb) * 0.5f; rt.sizeDelta = new Vector2(len + 10, k.linkWidth * (1 + flare));
                        rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                        var c = Color.Lerp(k.linkColour, Color.white, flare); c.a = Mathf.Lerp(Mathf.Lerp(k.linkAlpha.x, k.linkAlpha.y, br), 1f, flare) * cells[a].gem.color.a;
                        if (clasp != null)
                        {
                            // the painted clasp keeps its shape and colours: its hooks reach over both frames, and it swells when the pair goes off
                            float w = (d.magnitude - tot) + 2 * k.claspReach; rt.sizeDelta = new Vector2(w, w * clasp.rect.height / Mathf.Max(1, clasp.rect.width)) * (1 + 0.25f * flare);
                            c = new Color(1, 1, 1, cells[a].gem.color.a);
                        }
                        im.color = c;
                    }
                }
            }
            for (int i = 0; i < pieceLinks.Count; i++) { bool on = i < piecesLinked; if (pieceLinks[i].gameObject.activeSelf != on) pieceLinks[i].gameObject.SetActive(on); }
        }

        Image LinkImage(int i)
        {
            while (pieceLinks.Count <= i)
            {
                var im = PImg(pieceLinkRoot, "Link" + pieceLinks.Count, 10, UiArt.Get("piece-link") ?? FxTex.Get(FxShape.Streak), Color.white);
                if (UiArt.Get("piece-link") == null) im.material = FxMat.Add(1.6f);
                pieceLinks.Add(im);
            }
            return pieceLinks[i];
        }

        void PieceWaits(bool live)
        {
            var k = Tuning<HeroPieceTuning>.I;
            if (pieceWaitRoot == null && live && bannerBg != null)
            {
                // built late so it sits over the ledge and the strips, just under the message line and the panels
                // size 0 at the play corner, so the faces' positions are play px
                pieceWaitRoot = HNode(play, "PieceWaiting", 0, 0, 0, 0);
                pieceWaitRoot.SetSiblingIndex(bannerBg.transform.GetSiblingIndex());
                float rim = Mathf.Max(3f, k.rim * k.waitSize / Mathf.Max(1f, k.face));
                for (int s = 0; s < 5; s++) { pieceWait[s] = BuildMedallion(pieceWaitRoot, "Waiting" + s, k.waitSize - 2 * rim, rim, false); pieceWait[s].root.gameObject.SetActive(false); }
            }
            if (pieceWaitRoot == null) return;
            for (int s = 0; s < 5; s++)
            {
                var pv = pieceWait[s];
                bool on = live && s < g.team.Length && g.hpq.Contains(s) && !Rules.HeroPieceHeld(g, s) && !g.over;   // not before its hero's first cast
                if (on && !pv.root.gameObject.activeSelf) pieceWaitAge[s] = 0;
                if (pv.root.gameObject.activeSelf != on) pv.root.gameObject.SetActive(on);
                if (!on) continue;
                var h = g.team[s];
                float rim = Mathf.Max(3f, k.rim * k.waitSize / Mathf.Max(1f, k.face));
                PaintMedallion(pv, h, k.waitSize - 2 * rim, h.Hp <= 0, k.waitAlpha, 0);
                float bob = ReducedMotion ? 0 : k.waitBob.x * Mathf.Sin(pieceClock * Mathf.PI * 2 * k.waitBob.y + s);
                pv.root.anchoredPosition = new Vector2(FightLayout.Col(s) + k.waitOffset.x, FightLayout.BoardTop + k.waitOffset.y + bob);
                float sc = ReducedMotion ? 1f : Mathf.Max(0.01f, Ease.OutBack(pieceWaitAge[s] / 0.25f));
                pv.root.localScale = new Vector3(sc, sc, 1);
            }
        }

        void PieceReset()
        {
            for (int s = 0; s < 5; s++) { piecePulse[s] = pieceFlare[s] = pieceWaitAge[s] = 99; pieceStrong[s] = false; pieceNoteMove[s] = -1; }
            for (int j = 0; j < FightLayout.Cells; j++) pieceDrop[j] = 99;
            pieceNoteText = null;
        }

        // ------------------------------------------------------------------ events

        /// <summary>From Play: an hpiece event. Pulses, links and drop-ins here; the board and hero effects in HeroPieceFx; one note line.</summary>
        void PieceSee(GameEvent e)
        {
            if (e.T != "hpiece" || g == null || g.hpc == null) return;
            if (pieceFx == null && Director != null) pieceFx = new HeroPieceFx(Director);
            string op = e.Str("op"); int slot = e.Int("slot");
            switch (op)
            {
                case "clear":
                    if (pieceFx != null && ValidSlot(slot)) pieceFx.Ghost(e.Int("j"), g.team[slot].C);
                    break;
                case "power":
                    {
                        string key = e.Str("key");
                        Pulse(slot, false);
                        if (pieceFx != null) pieceFx.Power(e, g);
                        bool passive = Rules.PowerOf(ValidSlot(slot) ? g.team[slot] : null)?.Passive ?? false;
                        PieceNote(slot, PowerLine(e, key, slot), passive);
                        break;
                    }
                case "combo":
                    Pulse(slot, true);
                    if (pieceFx != null) pieceFx.Combo(e, g);
                    PieceNote(slot, "Combo! " + ComboLine(e, slot), false);
                    break;
                case "ambush":
                    {
                        // Ambush: the shark's second bite, or it leaves
                        string what = e.Str("what"); if (Director != null) Abilities.AmbushShark.Hear(Director, e);
                        if (what == "bite") { Pulse(slot, true); PieceNote(slot, "Ambush! " + FirstOf(slot) + " bites " + KitTrials.BigBite(g.lab).ToString("0.#", CultureInfo.InvariantCulture) + " times as hard", false); }
                        break;
                    }
                case "step":
                    if (!e.Bool("free")) break;
                    Pulse(slot, false);
                    if (pieceFx != null) pieceFx.FreeStep(e.Int("j"), ValidSlot(slot) ? g.team[slot].C : 0);
                    PieceNote(slot, FirstOf(slot) + " stepped for free", true);
                    break;
                case "bark":
                    {
                        int by = e.Int("by");
                        Pulse(by, false);
                        if (pieceFx != null) pieceFx.Bark(slot, by, g);
                        string pct = JsMath.Round(100.0 * (1 - Data.BarkTake)).ToString(CultureInfo.InvariantCulture);
                        PieceNote(by, (by == slot ? FirstOf(by) + " braced" : FirstOf(by) + " guarded " + FirstOf(slot)) + ": " + pct + "% less damage", true);
                        break;
                    }
                case "team":
                    {
                        var slots = e.Ints("slots"); bool joint = e.Bool("joint");
                        if (slots != null) foreach (int s in slots) { Pulse(s, true); if (ValidSlot(s)) pieceFlare[s] = 0; }
                        if (pieceFx != null) pieceFx.Team(e.Ints("cells"), slots, joint, g);
                        int n = e.Int("n");
                        PieceNote(-1, joint ? "Side by side: " + n + " heroes hit together" : "Side by side: " + n + " heroes gain charge", false);
                        break;
                    }
                case "back":
                    {
                        // the gem turns into the piece where it lies and swells; one that came as a new gem falls with the board
                        int j = e.Int("j"); bool fell = e.Bool("fall"); if (j >= 0 && j < FightLayout.Cells) pieceDrop[j] = 99;
                        if (!fell) Pulse(slot, true);
                        if (pieceFx != null && ValidSlot(slot)) pieceFx.Back(j, g.team[slot].C, !fell ? 0 : Tuning<HeroPieceTuning>.I.dropTime);
                        break;
                    }
            }
        }

        bool ValidSlot(int s) => g != null && s >= 0 && s < g.team.Length && s < 5;

        void Pulse(int s, bool strong)
        {
            if (!ValidSlot(s)) return;
            // a team pulse already running is not weakened by a plain one in the same step
            if (strong || piecePulse[s] >= Tuning<HeroPieceTuning>.I.pulseTime * 0.5f || !pieceStrong[s]) pieceStrong[s] = strong;
            piecePulse[s] = 0;
        }

        /// <summary>
        /// The cast note line for a piece. An ability's note on screen is never replaced. A passive says its line once per
        /// move per hero, since Spring and Shade can go off on every resolve step.
        /// </summary>
        void PieceNote(int slot, string text, bool passive)
        {
            if (string.IsNullOrEmpty(text) || hNoteText == null) return;
            if (hNoteT > 0 && hNoteText.text != pieceNoteText) return;
            if (passive && ValidSlot(slot)) { if (pieceNoteMove[slot] == g.turn) return; pieceNoteMove[slot] = g.turn; }
            var col = ValidSlot(slot) ? cols[Mathf.Clamp(g.team[slot].C, 0, 4)] : Tuning<HeroPieceTuning>.I.linkColour;
            Note(text, col, Tuning<HeroPieceTuning>.I.noteSeconds);
            pieceNoteText = hNoteText.text;
        }

        /// <summary>Lab 'specialcombo': one plain line for what a piece caught by a blast or a prism added.</summary>
        string ComboLine(GameEvent e, int slot)
        {
            string who = FirstOf(slot); int n = e.Int("n");
            switch (e.Str("key"))
            {
                case "burst": return who + " breaks the gems around";
                case "heal": return who + " healed the team " + (100.0 * Data.ComboHeal * n).ToString("0.#", CultureInfo.InvariantCulture) + "%";
                case "shield": return who + " shielded the heroes over the blast";
                case "charge": return who + " filled every bar by " + JsMath.Round(100 * Data.ComboCharge).ToString(CultureInfo.InvariantCulture) + "%";
                case "moth": return who + " sent a second moth";
                default: return who + " hit the boss";
            }
        }

        /// <summary>One plain line for what a piece power did, built from the rules numbers.</summary>
        string PowerLine(GameEvent e, string key, int slot)
        {
            string who = FirstOf(slot);
            string colour = ValidSlot(slot) ? Data.Cols[Mathf.Clamp(g.team[slot].C, 0, 4)].Name : "";
            var cl = e.Ints("cells"); int n = cl != null ? cl.Count : 0;
            switch (key)
            {
                case "anvil": return who + " left a blast behind";
                case "spring": return who + " healed the team " + JsMath.Round(100.0 * Data.SpringHeal).ToString(CultureInfo.InvariantCulture) + "%";
                case "buoy": return who + " healed the team " + JsMath.Round(100.0 * KitTrials.Buoy(g.lab)).ToString(CultureInfo.InvariantCulture) + "%";
                case "thread": return who + " tied the row together";
                case "afterimage": return who + " broke " + n + (n == 1 ? " new gem" : " new gems");
                case "seedpod": return who + " left a seed: match through it for a shield";
                case "fang": return who + "'s eel bit the boss";
                case "shortfuse": return who + " left a fuse: it blasts with your next swap";
                case "cover": { int f = e.Int("for"); return who + " took the hit for " + (f == e.Int("slot") ? "himself" : FirstOf(f)); }
                case "dive": return who + " dived and broke " + n + (n == 1 ? " gem" : " gems");
                case "moth": return e.Has("to") ? who + "'s moth set off a blast" : who + "'s moth found no blast";
                case "flare": return n <= 0 ? null : who + " turned " + n + (n == 1 ? " gem " : " gems ") + colour;
                case "watering": if (g.lab.nocasts) return who + " watered " + FirstOf(e.Int("to"));   // no bars yet, so no word of charge
                    return who + " gave " + FirstOf(e.Int("to")) + " +" + Data.WaterCharge.ToString(CultureInfo.InvariantCulture) + " charge";
                case "glint": return who + ": the boss waits " + Data.GlintWait + (Data.GlintWait == 1 ? " more move" : " more moves");
                case "hearth": return n <= 0 ? who + " melted the ice" : who + " burned the boss from " + n + (n == 1 ? " gem" : " gems");
                case "ambush": return who + " bites. Match " + KitTrials.AmbushMatch + " or more next for a much harder bite";
                case "hook": return who + " pulled " + n + " Tide" + (n == 1 ? " gem" : " gems") + " closer";
                case "graft": { int to = e.Int("to"); return n <= 0 || !ValidSlot(to) ? null : who + " turned " + n + (n == 1 ? " gem " : " gems ") + Data.Cols[Mathf.Clamp(g.team[to].C, 0, 4)].Name; }
                case "temper": return who + " made the blast three wide";
                case "stonefall": { int r = e.Int("rows"); return who + " fell " + r + (r == 1 ? " row" : " rows") + " and shook the boss"; }
                case "scythe": return n <= 0 ? null : who + " cut " + n + (n == 1 ? " gem" : " gems");
                case "ditto": return who + " landed " + (e.Int("by") == slot ? "that match" : FirstOf(e.Int("by")) + "'s match") + " again";
                case "shade": return who + ": that match hit x" + Data.ShadeMul.ToString(CultureInfo.InvariantCulture);
                default: return null;
            }
        }
    }
}

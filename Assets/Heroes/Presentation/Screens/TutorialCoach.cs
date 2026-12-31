using System.Collections.Generic;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The first-fight tutorial and the hints after it. HeroesApp makes one in Init and starts the guided fight on the first
    /// launch (TutorialGate). It talks to the fight only through IFightHost: it hears the rules events, finds parts of the
    /// screen to point at, and limits input while a step waits for the player. It never writes the rules state and never
    /// holds the rules clock; in moves mode nothing happens until the player moves, so a step can simply wait.
    ///
    /// Steps, in order (at most 8; break is left out when the Break meter is off):
    ///  swap    one ring round a real matching swap found on the board; the hand swipes the gem that makes the line.
    ///          Only that swap is taken
    ///  hero    a ring and an arrow on the hero whose colour matched and its strip: it attacked and its charge bar filled
    ///  line    an arrow at the next-attack box
    ///  fill    free play until a hero's bar is full
    ///  cast    Tap to fire on: tap that hero. Off: the ability cast on its own, a ring on the hero
    ///  special a swap that matches four if the board has one (only that swap is taken), else a ring on the board
    ///  break   a ring round the daze meter and an arrow at it. If the boss breaks before
    ///          special, break moves up to show right after cast (or next, if cast is past), so it is taught when it happens
    ///  down    a ring round the five heroes: heroes fall, all down loses
    /// Steps that explain end on a tap anywhere or Next; Skip ends the tutorial on any step. A step waits for the fight's
    /// message line to finish before it shows, and while a panel is up the message line waits (IFightHost.MessagesWait),
    /// so a toast such as "Break!" never sits under the dim.
    ///
    /// Hints, for the first TutorialTuning.hintFights fights while TutorialGate.On: one line, once each, the first time a
    /// special gem is made, a move is refused, a mega is planned, the boss breaks and a hero goes down.
    /// </summary>
    public sealed class TutorialCoach : MonoBehaviour
    {
        HeroesApp app; IFightHost host; TutorialOverlay ov;
        static TutorialTuning K => Tuning<TutorialTuning>.I;

        public static TutorialCoach Create(HeroesApp app)
        {
            var c = app.gameObject.AddComponent<TutorialCoach>();
            c.app = app; c.host = app.Host;
            c.ov = new TutorialOverlay(app.Frame, app.Theme, c.Next, c.Skip);
            if (c.host != null) { c.host.FightEvent += c.OnEvent; c.host.SwapRefused += c.OnRefused; }
            return c;
        }

        void OnDestroy()
        {
            if (host != null) { host.FightEvent -= OnEvent; host.SwapRefused -= OnRefused; host.MessagesWait = false; }
        }

        public TutorialOverlay Overlay => ov;

        // ------------------------------------------------------------------ state a test can read

        /// <summary>True from Begin until the tutorial is finished, skipped or its fight ends.</summary>
        public bool Running { get; private set; }
        /// <summary>True while a step's panel is up.</summary>
        public bool Showing => Running && showing;
        /// <summary>The step's id (swap, hero, line, fill, cast, special, break, down), or null.</summary>
        public string StepId => Running && idx >= 0 && idx < steps.Count ? steps[idx] : null;
        /// <summary>1-based number of the step on screen, and how many steps this fight has.</summary>
        public int StepNumber => idx + 1;
        public int StepCount => steps.Count;
        /// <summary>The swap the step asks for (both -1 when none).</summary>
        public int WantA => wantA;
        public int WantB => wantB;
        /// <summary>The hero the step asks the player to tap (-1 when none).</summary>
        public bool WantsFire => fireSlot >= 0;
        public int FireSlot => fireSlot;
        /// <summary>The step only explains: a tap or Next goes on.</summary>
        public bool WaitsTap => explain;
        /// <summary>The step lets the player play freely until something happens.</summary>
        public bool FreePlay => free;
        /// <summary>Blocks the boss info tap zone (HeroesApp) while a step is up.</summary>
        public bool Blocking => Running;

        // ------------------------------------------------------------------ tutorial state

        readonly List<string> steps = new List<string>();
        int idx = -1; bool showing, stepDone, explain, free;
        int wantA = -1, wantB = -1, fireSlot = -1, handFrom = -1, handTo = -1;
        int heroSlot = -1, readySlot = -1, castSlot = -1; bool watchMatch;
        float waitT;
        Game bound, before; bool awaiting;

        /// <summary>Call just before the guided fight is started: the coach takes the next new fight as its own.</summary>
        public void Begin()
        {
            if (Running) EndQuiet();
            Running = true; awaiting = true; before = host != null ? host.Game : null; bound = null;
            steps.Clear(); idx = -1; showing = false; stepDone = false;
            heroSlot = readySlot = castSlot = -1; watchMatch = false;
            hintsShown.Clear(); queue.Clear(); hintLine = null;
            ov.HideStep();
        }

        /// <summary>Next on a step that explains (the tap catcher and the Next button call this).</summary>
        public void Next()
        {
            if (!Showing || !explain) return;
            stepDone = true;
        }

        /// <summary>Skip: the tutorial ends here and does not come back on its own.</summary>
        public void Skip()
        {
            if (!Running) return;
            Finish(false);
        }

        void Finish(bool completed)
        {
            Running = false; showing = false; awaiting = false;
            TutorialGate.Done = true;
            if (host != null) { host.SetInputGate(null, null); host.MessagesWait = false; }
            ov.HideStep();
            var g = host != null ? host.Game : null;
            if (completed && g != null && !g.over) Say(K.doneText);
        }

        /// <summary>The tutorial's fight went away (restart or a new fight): stop without a closing line.</summary>
        void EndQuiet()
        {
            Running = false; showing = false; awaiting = false;
            TutorialGate.Done = true;
            if (host != null) { host.SetInputGate(null, null); host.MessagesWait = false; }
            ov.HideStep();
        }

        void BuildSteps(Game g)
        {
            steps.Clear();
            steps.AddRange(new[] { "swap", "hero", "line", "fill", "cast", "special" });
            if (g.lab.@break) steps.Add("break");
            steps.Add("down");
        }

        // ------------------------------------------------------------------ per frame

        Game lastSeen;

        void Update()
        {
            if (host == null || ov == null) return;
            float dt = MenuMotion.Dt;
            var g = host.Game;
            if (!ReferenceEquals(g, lastSeen)) { lastSeen = g; NewFight(g); }
            bool menu = app != null && app.AnyMenuOpen;
            if (ov.root.gameObject.activeSelf == menu) ov.root.gameObject.SetActive(!menu);
            if (menu) return;
            if (Running) TickTutorial(g, dt);
            // the message line waits while a panel with the dim is up; it plays between steps, in the free step and after the tutorial
            bool wait = Showing && !free && g != null && ReferenceEquals(g, bound);
            if (host.MessagesWait != wait) host.MessagesWait = wait;
            TickLesson(g, dt);
            TickHints(g, dt);
            ov.Tick(dt);
        }

        void NewFight(Game g)
        {
            if (lessonAwait && g != null && !host.StandIn && !ReferenceEquals(g, lessonBefore)) { lessonAwait = false; lessonGame = g; }
            else if (lessonLine != null && !lessonAwait && !ReferenceEquals(g, lessonGame)) EndLesson();
            if (g == null || host.StandIn) { hintsOn = lateOn = false; return; }
            if (Running && awaiting && !ReferenceEquals(g, before)) { awaiting = false; bound = g; BuildSteps(g); }
            else if (Running && !awaiting && !ReferenceEquals(g, bound)) EndQuiet();
            // hints: the first few fights while the gate is open
            hintLine = null; hintsOn = lateOn = false; megaSeen = g.boss != null && g.boss.Kind == "mega"; megaHint = null; queue.Clear(); hintsShown.Clear();
            lateOn = TutorialGate.On && (!quietNext || lessonLine != null);   // a fight with a lesson is quiet, but a fall still needs its word
            if (quietNext) { quietNext = false; return; }
            if (TutorialGate.On && TutorialGate.HintFights < K.hintFights) { hintsOn = true; TutorialGate.HintFights = TutorialGate.HintFights + 1; }
        }

        void TickTutorial(Game g, float dt)
        {
            if (awaiting || g == null || !ReferenceEquals(g, bound)) { ov.HideStep(); return; }
            if (g.over) { EndQuiet(); return; }
            if (idx < 0) Advance(g);
            if (!Running) return;
            string id = steps[idx];
            if (!showing)
            {
                waitT += dt;
                if (Ready(id, g)) Show(id, g);
                if (stepDone) { Advance(g); return; }                       // done before it had to show (a bar was already full)
                if (!showing) { if (waitT > K.stepWaitLimit) Advance(g); return; }   // never leave the player stuck behind a step
            }
            Track(id, g);
            if (stepDone) Advance(g);
        }

        void Advance(Game g)
        {
            idx++; showing = false; stepDone = false; waitT = 0;
            wantA = wantB = fireSlot = handFrom = handTo = -1; explain = false; free = false;
            ov.HideStep();
            // between steps nothing may be swapped or tapped, so the board waits for the next step
            host.SetInputGate((a, b) => false, s => false);
            while (idx < steps.Count && Skippable(steps[idx], g)) idx++;
            if (idx >= steps.Count) Finish(true);
        }

        /// <summary>A step with nothing to show is passed over: the cast step when no hero got a full bar.</summary>
        bool Skippable(string id, Game g)
        {
            if (id != "cast") return false;
            if (castSlot < 0) return true;
            var h = g.team[castSlot];
            return g.lab.tapfire && (h.Hp <= 0 || h.Charge < h.Need);
        }

        bool Ready(string id, Game g)
        {
            if (!host.Settled || host.MessageShowing) return false;   // a toast such as "Break!" plays out in the open first
            if (id == "cast" && g.lab.tapfire) return castSlot >= 0 && Rules.CanFire(g, castSlot);
            return true;
        }

        void Show(string id, Game g)
        {
            showing = true;
            var k = K; bool last = idx == steps.Count - 1;
            string line; bool overBoard = false;   // the panel goes over the boss, or over the board when its subject is up there
            switch (id)
            {
                case "swap":
                    {
                        if (!FindSwap(g, 3, out wantA, out wantB)) { showing = false; return; }
                        Mover(g, wantA, wantB, out handFrom, out handTo);
                        line = k.swapText;
                        host.SetInputGate(PairOnly(wantA, wantB), s => false);
                        watchMatch = true;
                        break;
                    }
                case "hero":
                    if (heroSlot >= 0 && heroSlot < g.team.Length)
                    {
                        var h = g.team[heroSlot];
                        line = string.Format(k.heroNamedText, UiKit.Tint(Data.Cols[h.C].Name, UiParts.Element(h.C)), h.Name.Split(' ')[0]);
                    }
                    else { heroSlot = 0; line = k.heroText; }
                    explain = true; overBoard = true;
                    break;
                case "line":
                    line = k.lineText; explain = true; overBoard = true;
                    break;
                case "fill":
                    {
                        int r = ReadyHero(g);
                        if (r >= 0) { castSlot = r; stepDone = true; showing = false; return; }   // a bar is already full
                        line = k.fillText; free = true;
                        host.SetInputGate(null, null);
                        break;
                    }
                case "cast":
                    // over the board, so the boss health drop and the damage number above stay in view
                    overBoard = true;
                    if (g.lab.tapfire) { line = k.castTapText; fireSlot = castSlot; host.SetInputGate((a, b) => false, s => s == castSlot); }
                    else { line = k.castAutoText; explain = true; }
                    break;
                case "special":
                    if (FindSwap(g, 4, out wantA, out wantB)) { Mover(g, wantA, wantB, out handFrom, out handTo); line = k.specialSwapText; host.SetInputGate(PairOnly(wantA, wantB), s => false); }
                    else { wantA = wantB = -1; line = k.specialText; explain = true; }
                    break;
                case "break":
                    line = k.breakText; explain = true; overBoard = true;
                    break;
                default:
                    line = g.lab.wounded ? k.woundedText : k.downText; explain = true; overBoard = true;
                    break;
            }
            ov.ShowStep(TutorialTuning.Now(line), idx + 1, steps.Count, explain, last, overBoard);
            Point(id, g);
        }

        static System.Func<int, int, bool> PairOnly(int a, int b) => (x, y) => (x == a && y == b) || (x == b && y == a);

        /// <summary>Per frame while a step shows: keep the pointer on its subject (cards shove, the screen shakes) and see whether it is done.</summary>
        void Track(string id, Game g)
        {
            Point(id, g);
            ov.SetStepVisible(!host.Busy);   // a cutscene during the free step: let it be seen
            if (id == "fill") { int r = ReadyHero(g); if (r >= 0) { castSlot = r; stepDone = true; } }
        }

        /// <summary>Dim, hole and pointer for a step, from where its subject is on screen now.</summary>
        void Point(string id, Game g)
        {
            var k = K;
            Rect? hole = null; bool dim = true; Rect? ring = null; Rect? arrow = null; Vector2? hFrom = null, hTo = null;
            float holePad = k.holePad, ringPad = -1, ringThick = -1; bool breathe = true;
            switch (id)
            {
                case "swap":
                case "special":
                    if (wantA >= 0)
                    {
                        // one ring round both gems, and the hand swipes the gem that makes the line
                        var a = Part(FightPart.Cell, handFrom); var b = Part(FightPart.Cell, handTo);
                        if (a != null && b != null) { hole = TutorialOverlay.Union(a.Value, b.Value); ring = hole; ringPad = k.swapRingPad; hFrom = a.Value.center; hTo = b.Value.center; }
                    }
                    else { hole = Part(FightPart.Board, 0); ring = hole; }
                    break;
                case "hero":
                    hole = HeroPart(heroSlot); ring = hole; arrow = hole;
                    holePad = k.heroRing.x; ringPad = k.heroRing.y; ringThick = k.heroRing.z;
                    break;
                case "line": hole = Part(FightPart.BossLine, 0); ring = hole; arrow = hole; break;
                case "fill":
                    {
                        dim = false;
                        int best = MostCharged(g); if (best >= 0) ring = HeroPart(best);
                        ringPad = k.heroRing.y; ringThick = k.heroRing.z;
                        break;
                    }
                case "cast":
                    hole = HeroPart(castSlot); ring = hole; arrow = hole;   // the hole also lets the tap through, on the figure and on its strip
                    holePad = k.heroRing.x; ringPad = k.heroRing.y; ringThick = k.heroRing.z;
                    break;
                case "break":
                    {
                        // the daze meter with its icon and label, in a thin, still ring that stays off the health bar
                        var bar = Part(FightPart.BreakBar, 0);
                        if (bar != null)
                        {
                            var r = bar.Value; var m = k.dazeRoom;
                            hole = Rect.MinMaxRect(r.xMin - m.x, r.yMin - m.y, r.xMax + m.z, r.yMax + m.y); ring = hole; arrow = hole; holePad = 0;
                            ringPad = k.dazeRing.x; ringThick = k.dazeRing.y; breathe = false;
                        }
                        break;
                    }
                default:
                    {
                        Rect? all = null;
                        for (int i = 0; i < 5; i++) { var r = HeroPart(i); if (r != null) all = all == null ? r : TutorialOverlay.Union(all.Value, r.Value); }
                        hole = all; ring = all; arrow = all;
                        holePad = k.heroRing.x; ringPad = k.heroRing.y; ringThick = k.heroRing.z;
                        break;
                    }
            }
            ov.SetHole(hole != null ? TutorialOverlay.Grow(hole.Value, holePad) : (Rect?)null, dim);
            ov.SetRing(ring, ringPad, ringThick, breathe);
            ov.SetArrow(arrow, true);
            ov.SetHand(hFrom, hTo, ring == null);
        }

        Rect? Part(FightPart p, int i) => ov.Local(host.PartRect(p, i));

        /// <summary>A hero as the player sees it: the fight gives the body above the ledge; this adds the hair and bubble over it and the strip under it (name, health, charge, ability).</summary>
        Rect? HeroPart(int i)
        {
            var body = Part(FightPart.Hero, i); if (body == null) return null;
            var r = body.Value; return Rect.MinMaxRect(r.xMin, Mathf.Min(r.yMin, Tuning<HeroStageTuning>.I.ledgeY.x), r.xMax, r.yMax + K.heroRoomTop);
        }

        // ------------------------------------------------------------------ board reading (never writes the rules state)

        /// <summary>
        /// A legal swap whose match is at least minSize gems, found on the board as it is now: each neighbour pair is swapped
        /// in a copy of the gems and the copy is searched for groups. For the first step (minSize 3) the plainest swap wins
        /// (the smallest match, then the lowest on the board, where the hand is easy to see). False when there is none.
        /// </summary>
        public static bool FindSwap(Game g, int minSize, out int a, out int b)
        {
            a = b = -1;
            if (g == null || g.gems == null) return false;
            const int C = 5;
            int n = g.gems.Length, best = int.MaxValue;
            for (int j = 0; j < n; j++)
                for (int q = 0; q < 2; q++)
                {
                    int o = q == 0 ? j + 1 : j + C;
                    if (o >= n || (q == 0 && o % C == 0) || Rules.FixedCell(g, j) || Rules.FixedCell(g, o)) continue;
                    var gems = (int[])g.gems.Clone(); int t = gems[j]; gems[j] = gems[o]; gems[o] = t;
                    Piece[] piece = null;
                    if (g.piece != null) { piece = (Piece[])g.piece.Clone(); var p = piece[j]; piece[j] = piece[o]; piece[o] = p; }
                    var groups = Rules.FindGroups(g, gems, piece);
                    int size = 0; foreach (var gr in groups) size = Mathf.Max(size, gr.Cells.Count);
                    if (size < minSize) continue;
                    // minSize 3: the smallest match, low on the board first; minSize 4: the biggest match
                    int score = minSize <= 3 ? size * 100 - j / C : -size * 100 - j / C;
                    if (score < best) { best = score; a = j; b = o; }
                }
            return a >= 0;
        }

        /// <summary>
        /// Which gem of a swap the hand should move: the one that lands in the match. Swapping a and b in a copy of the gems, a
        /// match through cell a means the gem from b made it, so the swipe runs b to a. Otherwise a to b.
        /// </summary>
        static void Mover(Game g, int a, int b, out int from, out int to)
        {
            from = a; to = b;
            if (g == null || g.gems == null || a < 0 || b < 0) return;
            var gems = (int[])g.gems.Clone(); int t = gems[a]; gems[a] = gems[b]; gems[b] = t;
            Piece[] piece = null;
            if (g.piece != null) { piece = (Piece[])g.piece.Clone(); var p = piece[a]; piece[a] = piece[b]; piece[b] = p; }
            bool atA = false, atB = false;
            foreach (var gr in Rules.FindGroups(g, gems, piece)) { if (gr.Cells.Contains(a)) atA = true; if (gr.Cells.Contains(b)) atB = true; }
            if (atA && !atB) { from = b; to = a; }
        }

        /// <summary>The hero whose bar is full (queued to cast, held for a tap, or casting now), or -1.</summary>
        int ReadyHero(Game g)
        {
            if (readySlot >= 0) return readySlot;
            foreach (var h in g.team) if (h.Hp > 0 && (h.Queued || (g.lab.tapfire && h.Charge >= h.Need))) return h.Slot;
            if (g.cine != null) return g.cine.Slot;
            return -1;
        }

        static int MostCharged(Game g)
        {
            int best = -1; double share = -1;
            foreach (var h in g.team) { if (h.Hp <= 0 || h.Need <= 0) continue; double s = h.Charge / h.Need; if (s > share) { share = s; best = h.Slot; } }
            return best;
        }

        // ------------------------------------------------------------------ events

        void OnEvent(GameEvent e)
        {
            if (lessonLine != null && !lessonAwait)
            {
                if (e.T == "swap" && lessonUp) lessonMoved = true;
                if (e.T == "ready" && lessonPoint == "cast" && lessonSlot < 0) lessonSlot = e.Int("slot");
            }
            if (Running && !awaiting && host != null && ReferenceEquals(host.Game, bound))
            {
                string id = StepId;
                switch (e.T)
                {
                    case "swap":
                        if (showing && (id == "swap" || id == "special") && wantA >= 0) stepDone = true;
                        break;
                    case "match":
                        if (watchMatch) { heroSlot = e.Int("slot"); watchMatch = false; }
                        break;
                    case "ready":
                        if (readySlot < 0) readySlot = e.Int("slot");
                        break;
                    case "break":
                        BreakComesNext();
                        break;
                    case "cine":
                        if (showing && id == "cast" && fireSlot >= 0 && e.Int("slot") == fireSlot) stepDone = true;
                        break;
                }
            }
            if (e.T == "down" && host?.Game != null && host.Game.lab.wounded) { Hint("wounded"); return; }
            if (!hintsOn) return;
            switch (e.T)
            {
                case "born": Hint("special"); break;
                case "down": Hint("down"); break;
                case "break": Hint("break"); break;
            }
        }

        /// <summary>
        /// The boss broke before the break step: move that step up so it shows right after cast, or next if cast is past. The
        /// player then meets "Break!" and Open +50% with the step that explains them. After special it stays where it is.
        /// </summary>
        void BreakComesNext()
        {
            int at = steps.IndexOf("break"), cast = steps.IndexOf("cast"), special = steps.IndexOf("special");
            if (at < 0 || at <= idx || (special >= 0 && idx >= special)) return;
            int want = Mathf.Max(idx + 1, cast >= idx ? cast + 1 : idx + 1);
            if (want >= at) return;
            steps.RemoveAt(at); steps.Insert(want, "break");
        }

        void OnRefused(string msg) { if (hintsOn) Hint("blocked"); }

        // ------------------------------------------------------------------ the chapter's one line

        static ChapterTuning C => Tuning<ChapterTuning>.I;
        string lessonLine, lessonPoint; bool lessonAwait, lessonUp, lessonMoved; Game lessonGame, lessonBefore; float lessonLeft, lessonAge, lessonCalm; int lessonSlot = -1; System.Action lessonShown;

        /// <summary>True while a chapter fight's line and its ring are on screen.</summary>
        public bool LessonShowing => lessonUp;
        /// <summary>The line of the next fight still waiting for its moment, or on screen. Null: none.</summary>
        public string LessonLine => lessonLine;

        /// <summary>
        /// Call just before a chapter fight starts: that fight shows no hints, and this one line with one ring the first time
        /// its thing is on the board (ChapterFight.point). It never limits what the player may do. shown runs when it comes up.
        /// Null or empty line: a quiet fight.
        /// </summary>
        public void BeginLesson(string line, string point, System.Action shown)
        {
            EndLesson(); quietNext = true;
            if (string.IsNullOrEmpty(line) || string.IsNullOrEmpty(point)) return;
            lessonLine = line; lessonPoint = point; lessonShown = shown; lessonAwait = true; lessonBefore = host != null ? host.Game : null;
        }

        void EndLesson()
        {
            if (lessonUp && !Running) ov.HideStep();
            if (lessonUp) { host.CoverBoxes(null); ov.LowerHint(0); }
            lessonLine = lessonPoint = null; lessonShown = null; lessonAwait = lessonUp = lessonMoved = false; lessonGame = null; lessonSlot = -1; lessonCalm = 0;
        }

        void TickLesson(Game g, float dt)
        {
            if (lessonLine == null || lessonAwait) return;
            if (Running || g == null || g.over || !ReferenceEquals(g, lessonGame)) { EndLesson(); return; }
            Rect? at = LessonSpot(g, out Vector2? from, out Vector2? to);
            if (!lessonUp)
            {
                // it comes up on a calm board only, and after the boss's own banner for its huge attack
                lessonCalm = at == null || host.Busy || !host.Settled || host.MessageShowing ? 0 : lessonCalm + dt;
                if (lessonCalm < (lessonPoint == "marks" || lessonPoint == "wall" ? C.teachWait.y : C.teachWait.x)) return;
                lessonUp = true; ov.LowerHint(lessonPoint == "next" || lessonPoint == "veil" ? C.teachLower : 0); host.CoverBoxes(ov.HintBox); lessonAge = 0; lessonLeft = C.teachSeconds; lessonMoved = false; lessonShown?.Invoke();
            }
            lessonAge += dt;
            bool stay = lessonPoint == "swap" && !lessonMoved;                       // the first swap ever: it waits for the player
            if (!stay) lessonLeft -= dt;
            bool done = lessonMoved || (at == null && host.Settled);
            if (done && lessonAge >= C.teachLeast) lessonLeft = Mathf.Min(lessonLeft, K.hintFade);
            if (lessonLeft <= 0) { EndLesson(); return; }
            bool show = at != null && !lessonMoved && !host.Busy;
            ov.SetRing(show ? at : null, lessonPoint == "cast" ? K.heroRing.y : C.teachRing.x, C.teachRing.y);
            ov.SetHand(show ? from : null, show ? to : null, false);
        }

        /// <summary>Where the lesson's thing is on screen now, or null while there is none. A swap also gives the way of the hand.</summary>
        Rect? LessonSpot(Game g, out Vector2? from, out Vector2? to)
        {
            from = to = null;
            switch (lessonPoint)
            {
                case "swap":
                    {
                        if (!host.Settled) return null;
                        if (!FindSwap(g, 3, out int a, out int b)) return null;
                        Mover(g, a, b, out int f, out int t); var x = Part(FightPart.Cell, f); var y = Part(FightPart.Cell, t); if (x == null || y == null) return null;
                        from = x.Value.center; to = y.Value.center; return TutorialOverlay.Union(x.Value, y.Value);
                    }
                case "blast": case "prism":
                    { int j = System.Array.IndexOf(g.sg, lessonPoint == "blast" ? 1 : 2); return j < 0 ? null : Part(FightPart.Cell, j); }
                case "fuse":
                    for (int j = 0; j < g.sg.Length; j++)
                        foreach (int o in new[] { j + 1, j + 5 })
                            if (o < g.sg.Length && g.sg[j] != 0 && g.sg[o] != 0 && Rules.GemAdj(j, o) && !Rules.FixedCell(g, j) && !Rules.FixedCell(g, o)) return Cells(new[] { j, o });
                    return null;
                case "piece":
                    if (g.hpc != null) for (int j = 0; j < g.hpc.Length; j++) if (g.hpc[j] >= 0) return Part(FightPart.Cell, j);
                    return null;
                case "cast": return lessonSlot >= 0 ? HeroPart(lessonSlot) : null;
                case "marks": return g.boss != null && g.boss.Kind == "mega" && !g.boss.Broken && g.boss.Marks != null && g.boss.Marks.Count > 0 ? Cells(g.boss.Marks) : null;
                case "wall":
                    {
                        if (!Rules.WallUp(g)) return null;
                        var l = new List<int>(); for (int j = 0; j < g.gems.Length; j++) foreach (int o in new[] { j + 1, j + 5 }) if (o < g.gems.Length && Rules.Across(g.boss.Wall, j, o)) { l.Add(j); l.Add(o); }
                        return Cells(l);
                    }
                case "curtain":
                    {
                        if (!Rules.CurtainsUp(g)) return null;
                        var l = new List<int>(); for (int j = 0; j < g.gems.Length; j++) if (Rules.HeroAt(g, j) >= 0 && Rules.BehindCurtain(g, j)) l.Add(j);
                        return l.Count > 0 ? Cells(l) : null;
                    }
                case "weak": return g.lab.elements && g.boss != null ? Part(FightPart.BossElement, 0) : null;
                case "daze": return g.lab.@break && g.boss != null && g.boss.Brk > 0 ? Part(FightPart.BreakBar, 0) : null;   // once a cast put something in it
                case "next": return g.boss != null ? Part(FightPart.BossLine, 0) : null;
                case "veil": return g.boss != null && g.boss.Kind == "veil" ? Part(FightPart.BossLine, 0) : null;   // before it falls, while gems can still be saved
                case "silenced":
                    foreach (var h in Rules.Living(g)) if (h.Hush > 0) return HeroPart(h.Slot);
                    return null;
                case "iced":
                    for (int j = 0; j < g.ice.Length; j++) if (g.ice[j] > 0) return Part(FightPart.Cell, j);
                    return null;
                case "vault": return g.vault != null && g.vault.Area.Count > 0 && g.boss.Timer > 0 ? Cells(g.vault.Area) : null;
                case "cage": { int j = Rules.CageCell(g); return j >= 0 ? Part(FightPart.Cell, j) : null; }
                case "bosspiece":   // the line says "match beside it": true for these three, and one match is enough for the first two
                    foreach (var kind in new[] { "ember", "spike", "shell" }) for (int j = 0; j < g.piece.Length; j++) if (g.piece[j] != null && g.piece[j].K == kind) return Part(FightPart.Cell, j);
                    return null;
                case "bars":   // two neighbours whose bars could both be filled on one move, so the ring holds only those two; else the two fullest, once they are nearly there
                    {
                        Hero l = null, r = null; foreach (var h in Rules.Living(g)) foreach (var o in Rules.Living(g))
                            if (o.Slot == h.Slot + 1 && (l == null || System.Math.Min(Share(h), Share(o)) > System.Math.Min(Share(l), Share(r)))) { l = h; r = o; }
                        if (l != null && System.Math.Min(Share(l), Share(r)) >= C.teachBars) { var p = HeroPart(l.Slot); var q = HeroPart(r.Slot); if (p != null && q != null) return TutorialOverlay.Union(p.Value, q.Value); }
                        Hero a = null, b = null; foreach (var h in Rules.Living(g)) if (a == null || Share(h) > Share(a)) { b = a; a = h; } else if (b == null || Share(h) > Share(b)) b = h;
                        if (b == null || Share(b) < (1 + C.teachBars) / 2) return null;
                        var x = HeroPart(a.Slot); var y = HeroPart(b.Slot); return x == null || y == null ? null : (Rect?)TutorialOverlay.Union(x.Value, y.Value);
                    }
                case "hurt":
                    {
                        Hero low = null; foreach (var h in Rules.Living(g)) if (low == null || h.Hp / h.Max < low.Hp / low.Max) low = h;
                        return low == null || low.Hp / low.Max > C.teachHurt ? null : HeroPart(low.Slot);
                    }
                default: return null;
            }
        }

        static double Share(Hero h) => h.Need > 0 ? h.Charge / h.Need : 0;

        Rect? Cells(IEnumerable<int> cells)
        {
            Rect? all = null; foreach (int j in cells) { var r = Part(FightPart.Cell, j); if (r != null) all = all == null ? r : TutorialOverlay.Union(all.Value, r.Value); }
            return all;
        }

        // ------------------------------------------------------------------ hints

        // lateOn: the wounded hint comes in any fight, since heroes rarely fall in the first few
        bool hintsOn, lateOn, megaSeen, quietNext;
        readonly Queue<string> queue = new Queue<string>();
        readonly HashSet<string> hintsShown = new HashSet<string>();
        string hintLine; float hintT;

        /// <summary>True while this fight shows hints.</summary>
        public bool HintsOn => hintsOn;
        /// <summary>The hint line on screen, or null.</summary>
        public string HintShowing => hintLine;

        /// <summary>The next fight shows no hints (Fight Launcher fights are tools, not play).</summary>
        public void QuietNextFight() { quietNext = true; }

        /// <summary>Text of a hint by id.</summary>
        public static string HintText(string id)
        {
            var k = K;
            switch (id)
            {
                case "special": return TutorialTuning.Now(k.hintSpecial);
                case "mega": return TutorialTuning.Now(k.hintMega);
                case "marks": return "Mega soon! Clear the marked squares to stop it.";   // Lab 'counter'
                case "roots": return "Mega soon! Clear every root to stop it.";   // Lab 'roots', the Colossus
                case "lure": return "Mega soon! The swarm follows your swaps. Lead it into the water.";   // Lab 'lure'
                case "icewall": return "Mega soon! Swap gems across the ice to break it.";   // Lab 'icewall'
                case "curtain": return "Mega soon! Swap your heroes sideways, out of the dark.";   // Lab 'curtain'
                case "names": return "Mega soon! Swap the right gem onto each page.";   // Lab 'names'
                case "down": return TutorialTuning.Now(k.hintDown);
                case "wounded": return "Wounded! Match their colour to help them up.";   // Lab 'wounded'
                case "woundedlate": return "Wounded! Their colour now hits at half strength.";   // the boss is angry: matches raise nobody
                case "break": return TutorialTuning.Now(k.hintBreak);
                case "blocked": return TutorialTuning.Now(k.hintBlocked);
                default: return null;
            }
        }

        /// <summary>
        /// Shows a hint the first time its thing happens: once ever (PlayerPrefs), and only in a fight that shows hints. While
        /// a tutorial step is up the hint waits its turn. The events call this; a test may too, with again to show a hint that
        /// was seen before (screenshots).
        /// </summary>
        public void Hint(string id, bool again = false)
        {
            if (!(id == "wounded" ? lateOn : hintsOn) || HintText(id) == null || queue.Contains(id)) return;
            if (!again && (TutorialGate.HintSeen(id) || hintsShown.Contains(id))) return;
            hintsShown.Add(id);
            queue.Enqueue(id);
        }

        /// <summary>The hint for the mega that charges now, read from the fight and never from the player's switches: today's fight and the journey have their own. The Veil Tyrant with nobody to hide charges a plain one.</summary>
        public static string MegaHint(Game g) => Rules.LureOn(g.lab, g.boss.D) ? "lure" : Rules.WallOn(g.lab, g.boss.D) ? "icewall" : g.boss.Curtain != 0 ? "curtain" : g.boss.Pages != null ? "names" : g.boss.Marks != null && g.boss.Marks.Count > 0 ? Rules.RootsOn(g.lab, g.boss.D) ? "roots" : "marks" : "mega";

        string hintId, megaHint;
        void Say(string line, string id = null) { hintLine = line; hintId = id; hintT = K.hintSeconds; }

        void TickHints(Game g, float dt)
        {
            if (hintsOn && g != null && !g.over && g.boss != null && !megaSeen && g.boss.Kind == "mega") { var id = MegaHint(g); megaSeen = !(id == "mega" && Rules.CurtainOn(g.lab, g.boss.D)); if (id != megaHint) Hint(megaHint = id); }   // no curtain fell this time: the first one that does still gets its line
            if (hintLine != null)
            {
                hintT -= dt;
                if (hintT <= 0 || g == null || g.over) { hintLine = null; }
            }
            // a Rush puts its countdown box where the hint goes, so a hint waits the few seconds it lasts
            if (hintLine == null && queue.Count > 0 && !Showing && !lessonUp && g != null && !g.over && g.rush <= 0)
            {
                var id = queue.Dequeue();
                TutorialGate.MarkHint(id);
                Say(HintText(id == "wounded" && !Rules.CanRise(g) ? "woundedlate" : id), id);
            }
            var k = K;
            if (lessonUp) { ov.ShowHint(lessonLine, Mathf.Clamp01(lessonLeft / Mathf.Max(0.01f, k.hintFade)), Mathf.Clamp01(lessonLeft / Mathf.Max(0.01f, C.teachSeconds)), "lesson"); return; }
            ov.ShowHint(Showing ? null : hintLine, hintLine == null ? 0f : Mathf.Clamp01(hintT / Mathf.Max(0.01f, k.hintFade)), hintT / Mathf.Max(0.01f, k.hintSeconds), hintId);
        }
    }
}

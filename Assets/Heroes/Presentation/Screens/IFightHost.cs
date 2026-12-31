using System;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The only way the menu screens talk to the fight. HeroesApp never touches HeroesGame directly, so the fight can change
    /// (or be faked in a test) without the screens noticing.
    /// </summary>
    public interface IFightHost
    {
        /// <summary>Start a fresh fight from these options (seed, team, boss, lab, contracts, level, rank, mode).</summary>
        void StartFight(GameOptions options);
        /// <summary>True while the rules are held (menus open). Set it to hold or release the fight.</summary>
        bool Paused { get; set; }
        /// <summary>True while a boost offer or a cutscene is on screen: the boss info must not open over it.</summary>
        bool Busy { get; }
        /// <summary>The running fight, or null before the first one.</summary>
        Game Game { get; }
        /// <summary>Raised once per fight when Game.over becomes true.</summary>
        event Action<Game> FightOver;
        /// <summary>After a win: seconds the team has cheered so far, 0 while the boss still falls. Below 0 when nobody cheers.</summary>
        float CheerTime { get; }
        /// <summary>Play the cutscene for an ability kind on a stand-in hero, without touching the rules (Lab Dev tool). False if it cannot.</summary>
        bool PreviewCutscene(string kind);
        /// <summary>Queue every cutscene one after another on the current fight (Lab Dev tool). False if it cannot.</summary>
        bool PreviewAllCutscenes();
        /// <summary>Play a boss attack beat (strike, sweep, open, piece) on the current boss view, without touching the rules. False if it cannot.</summary>
        bool PreviewBossAttack(string kind);
        /// <summary>Start a quiet stand-in fight (default boss and team, nothing saved touched) so a Lab preview works from boss select. Does nothing if one is already up.</summary>
        void StartStandIn();
        /// <summary>Close the stand-in fight (the Lab closed or a real fight starts). Does nothing without one.</summary>
        void EndStandIn();
        /// <summary>True while a stand-in fight is up.</summary>
        bool StandIn { get; }
        /// <summary>True from a preview press until its cutscene or boss beat has finished.</summary>
        bool PreviewRunning { get; }

        // ---- the tutorial and hints (Screens/TutorialCoach.cs) ----
        /// <summary>Every rules event of the running fight, in order (not raised for a stand-in fight).</summary>
        event Action<GameEvent> FightEvent;
        /// <summary>A player swap the fight refused, with the message it showed (no match, iced gem, shell or lock).</summary>
        event Action<string> SwapRefused;
        /// <summary>A part of the fight screen, for a pointer to find on screen; null when it does not exist yet.</summary>
        UnityEngine.RectTransform PartRect(FightPart part, int index);
        /// <summary>Leave the boss's trait box out (chapter fights that have not come to it).</summary>
        bool HideTrait { get; set; }
        /// <summary>The place of the next fight (ChapterFight.place), or null for the boss's own. Set it before the fight starts.</summary>
        string Place { get; set; }
        /// <summary>A line shown over the fight: the boss boxes it would cut across are hidden while it is there. Null: none.</summary>
        void CoverBoxes(UnityEngine.RectTransform line);
        /// <summary>Limit what the player may do. swap(a, b) and fire(slot) return false to refuse it quietly. Null lets everything through.</summary>
        void SetInputGate(Func<int, int, bool> swap, Func<int, bool> fire);
        /// <summary>True when the board is still and a swap would be taken: no cascade, cutscene, offer or boss beat.</summary>
        bool Settled { get; }
        /// <summary>True while a tutorial panel is up: the message line ("Break!" and the like) is hidden and its time stops, and it
        /// shows once this is false again. Only the message line waits; the rules never do.</summary>
        bool MessagesWait { get; set; }
        /// <summary>True while the message line has a toast up or queued (the tutorial lets it play out before the next step).</summary>
        bool MessageShowing { get; }

        // ---- test buttons (Lab, Testing and the pause menu) ----
        /// <summary>Change the running fight for a test (FightCheats). False with no fight, a finished one or the Lab's stand-in.</summary>
        bool Cheat(FightCheat what);
    }

    /// <summary>What a test button can do to the running fight.</summary>
    public enum FightCheat { FillCharge, HealTeam, BossOneHealth, DazeBoss, MegaNext, TimerToOne, Win, Lose }

    /// <summary>
    /// The test buttons' changes to a fight. They write only state the rules already expose (charge, health, timer, kind) and
    /// add the same events the rules add, so the HUD and the effects follow as they do in play. The rules' own functions for
    /// these are private, so each case mirrors one of them and names it. Nothing here is used by normal play.
    /// </summary>
    public static class FightCheats
    {
        /// <summary>Every test button, in the order they are shown.</summary>
        public static readonly FightCheat[] All = { FightCheat.FillCharge, FightCheat.HealTeam, FightCheat.BossOneHealth, FightCheat.DazeBoss, FightCheat.MegaNext, FightCheat.TimerToOne, FightCheat.Win, FightCheat.Lose };

        /// <summary>The words on the button.</summary>
        public static string Label(FightCheat c)
        {
            switch (c)
            {
                case FightCheat.FillCharge: return "Fill charge";
                case FightCheat.HealTeam: return "Heal and revive";
                case FightCheat.BossOneHealth: return "Boss to 1 health";
                case FightCheat.DazeBoss: return "Daze boss";
                case FightCheat.MegaNext: return "Mega next";
                case FightCheat.TimerToOne: return "Boss timer to 1";
                case FightCheat.Win: return "Win now";
                default: return "Lose now";
            }
        }

        static void Ev(Game g, string t, System.Action<GameEvent> fill = null) { var e = new GameEvent(t); fill?.Invoke(e); g.ev.Add(e); }

        /// <summary>Does one test change. False when there is no fight or it is already over.</summary>
        public static bool Apply(Game g, FightCheat what)
        {
            if (g == null || g.over || g.boss == null || g.team == null) return false;
            var b = g.boss;
            switch (what)
            {
                case FightCheat.FillCharge:
                    // Rules.AddCharge with a full bar: held ready with Tap to fire, else queued to cast. A silenced hero is freed first.
                    foreach (var h in g.team)
                    {
                        if (h.Bench || h.Hp <= 0 || h.Queued) continue;
                        if (h.Hush > 0) { h.Hush = 0; Ev(g, "unhush", e => e.Add("c", h.C).Add("slot", h.Slot)); }
                        if (g.lab.tapfire)
                        {
                            if (h.Charge >= h.Need) continue;
                            h.Charge = h.Need; h.HeldAt = g.made; h.Trig = g.own[h.C];
                        }
                        else { h.Charge = 0; h.Queued = true; g.queue.Add(h.Slot); }
                        Ev(g, "ready", e => e.Add("c", h.C).Add("slot", h.Slot));
                    }
                    return true;
                case FightCheat.HealTeam:
                    // Rules.Raise for the fallen, full health for the rest. A benched hero stays out.
                    foreach (var h in g.team)
                    {
                        if (h.Bench) continue;
                        bool down = h.Hp <= 0; h.Hp = h.Max;
                        if (down) { h.Rev = 0; g.revives++; Ev(g, "revive", e => e.Add("c", h.C).Add("slot", h.Slot).Add("why", "test")); }
                    }
                    return true;
                case FightCheat.BossOneHealth:
                    b.Hp = System.Math.Min(b.Hp, 1);
                    return true;
                case FightCheat.DazeBoss:
                    // Rules.AddBreak with a full meter, also when the daze meter switch is off.
                    b.Brk = 0; g.vuln = Data.BrkMoves + 1; g.breaks++;
                    bool held = Rules.MarksLeft(g) > 0 || Rules.WallUp(g) || Rules.SwarmOut(g) || Rules.CurtainsUp(g) || Rules.PagesOut(g), told = Rules.PuzzleSolved(b); if (b.Kind == "mega" && !held) b.Broken = true; else b.Timer += b.D.Turns;
                    Ev(g, "break", e => e.Add("mega", b.Kind == "mega" && !held && !told));
                    return true;
                case FightCheat.MegaNext:
                    // The mega branch of Rules.PlanAttack, without drawing from the fight's random numbers: an aimed mega takes the first living hero.
                    b.Kind = "mega"; b.Alt = null; b.Frost = null; b.Mdmg = 0; b.Broken = false; g.spUsed = false;
                    b.Timer = System.Math.Max(1, (Rules.NamesOn(g.lab, b.D) ? Data.NameMoves : b.D.Mega.T) - (g.con.Contains("sooner") ? 1 : 0));
                    b.Target = -1;
                    if (Rules.Aimed(b)) foreach (var h in g.team) if (h.Hp > 0) { b.Target = h.Slot; break; }
                    b.Marks = null; b.Wall = -1; b.Fires = null; b.Swarm = b.Well = -1; Rules.MarkCounter(g); Rules.RaiseWall(g); Rules.LandSwarm(g);
                    b.Curtain = b.Behind = b.Freed = 0; Rules.DropCurtains(g); b.Pages = b.PageOf = null; Rules.LayPages(g); if (!Rules.WallUp(g) && !Rules.SwarmOut(g) && !Rules.CurtainsUp(g) && !Rules.PagesOut(g) && b.Marks == null) b.MegaNeed = Rules.PlainNeed(g);
                    return true;
                case FightCheat.TimerToOne:
                    b.Timer = 1;
                    return true;
                case FightCheat.Win:
                    b.Hp = 0; g.killer = -1; End(g, true);
                    return true;
                default:
                    // The team falls as in Rules.HurtHero, then the fight ends lost.
                    foreach (var h in g.team)
                    {
                        if (h.Bench || h.Hp <= 0) continue;
                        h.Hp = 0; h.Downs++; h.Rev = 0; h.Shield = 0; h.ShSrc = new System.Collections.Generic.List<ShieldSrc>(); h.Queued = false;
                        Ev(g, "down", e => e.Add("c", h.C).Add("slot", h.Slot));
                    }
                    g.fell = true; g.ramps.Clear(); End(g, false);
                    return true;
            }
        }

        // Rules.EndFight: stars, score, the fight closed and the "over" event.
        static void End(Game g, bool won)
        {
            g.stars = won ? 1 + (g.fell ? 0 : 1) + (g.made <= g.par ? 1 : 0) : 0;
            g.score = won ? System.Math.Floor(Data.ScoreBase / System.Math.Max(1, g.made) * (1 + 0.25 * g.nCon)) : 0;
            g.over = true; g.won = won; g.endT = g.t; g.res = null; g.queue.Clear(); g.offer = null; g.pendingOffers = 0;
            Ev(g, "over", e => e.Add("won", won));
        }
    }

    /// <summary>The parts of the fight screen a menu may point at.</summary>
    public enum FightPart { Cell, Hero, BossLine, BreakBar, Board, AbilityPanel, BossElement }
}

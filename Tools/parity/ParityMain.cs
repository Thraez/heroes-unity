// Runs the C# bot like `node heroes-bot.cjs fp` (same env: BOSS, LEVEL, RANK, LAB, CON) and, with a second argument,
// writes a per-event trace in the same text form as trace.cjs. Build and run with run-parity.sh.
using System; using System.IO; using System.Linq; using System.Text; using Heroes.Logic; using Heroes.Logic.Bots;
static class ParityMain {
  static string Hx(double v) => Js.NumStr(v);
  static int Main(string[] args) {
    var bot = new HeroesBot();
    string e(string k) => Environment.GetEnvironmentVariable(k);
    if (!string.IsNullOrEmpty(e("BOSS"))) bot.Boss = int.Parse(e("BOSS"));
    if (int.TryParse(e("LEVEL"), out var lv) && lv != 0) bot.Level = lv;
    if (int.TryParse(e("RANK"), out var rk)) bot.Rank = rk;
    bot.Lab = Lab.Parse(e("LAB")); bot.Contracts = (e("CON") ?? "").Split(new[]{','}, StringSplitOptions.RemoveEmptyEntries);
    var outp = new StringBuilder(); bot.Log = s => outp.Append(s).Append('\n');
    StreamWriter tr = args.Length > 0 ? new StreamWriter(args[0], false, new UTF8Encoding(false)) { NewLine = "\n" } : null;
    Game cur = null;
    void End() { if (cur == null || tr == null) return; var g = cur;
      tr.WriteLine("end made=" + g.made + " dealt=" + Hx(g.dealt) + " won=" + (g.won ? "true" : "false") + " over=" + (g.over ? "true" : "false") + " t=" + Hx(g.t) + " stage=" + g.stage + " bosshp=" + Hx(g.boss.Hp)
        + " hp=[" + string.Join(",", g.team.Select(h => Hx(h.Hp))) + "] charge=[" + string.Join(",", g.team.Select(h => Hx(h.Charge))) + "] score=" + Hx(g.score) + " stars=" + g.stars + " gems=[" + string.Join(",", g.gems) + "]"); }
    bot.AfterStep = g => { if (tr == null) return; if (g != cur) { End(); cur = g; tr.WriteLine("game seed=" + g.seed); } var sb = new StringBuilder(); foreach (var ev in g.ev) { sb.Clear(); Js.Write(sb, ev); tr.WriteLine(sb.ToString()); } };
    bot.Fingerprint(); End(); tr?.Dispose();
    Console.Out.Write(outp.ToString()); return 0;
  }
}

// Is fusing two touching specials worth it? (docs/iteration-plan.md, round 1, bet 0.)
// Replays play logs through the rules. On every board where the player swapped and two specials touched, it plays every legal
// swap on copies of the fight with the same many made-up refills, and compares the best fusion with the best other swap.
// The best swaps are picked on one half of the refills and scored on the other half, so luck in the picking does not count.
// Two scores: damage of the move itself (match, blasts, combo, casts it fills), and that plus the next AHEAD moves of a simple player
// who takes the swap SwapWorth likes most, because a fusion spends two specials that would still be there.
// Usage: dotnet fw.dll SEEDS AHEAD out.jsonl log.jsonl...
using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Threading;using System.Threading.Tasks;using System.Globalization;using Heroes.Logic;using Heroes.Logic.Bots;
static class P{
 class Opt{public int A,B;public string Kind;public double[] Now,Later;public double[] Links;}
 static string Kind(Game g,int a,int b){int x=g.sg[a],y=g.sg[b];return x==0||y==0?(x+y==0?"plain":"special"):x+y==2?"blast+blast":x+y==3?"blast+prism":"prism+prism";}
 static bool Rest(Game g)=>g.over||g.offer!=null||Rules.BoardFree(g);
 static void Settle(Game g,bool tick){for(int i=0;i<900&&!(tick?g.over||g.offer!=null||Rules.CanSwap(g):Rest(g));i++){Rules.Step(g,g.res!=null||g.cine!=null||g.queue.Count>0?3:1.0/60);g.ev.Clear();}}
 static IEnumerable<(int a,int b)> Pairs(Game g){int W=Data.Gemc;for(int j=0;j<g.gems.Length;j++){if((j+1)%W!=0)yield return(j,j+1);if(j+W<g.gems.Length)yield return(j,j+W);}}
 static void Ahead(Game g,int n){for(int m=0;m<n&&!g.over;m++){Settle(g,true);if(g.over||g.offer!=null)return;double best=-1;(int a,int b) at=(-1,-1);
   foreach(var(a,b)in Pairs(g)){var w=SwapWorth.Of(g,a,b);if(w.Ok&&w.Damage>best){best=w.Damage;at=(a,b);}}
   if(at.a<0||!Rules.SwapGems(g,at.a,at.b))return;Settle(g,false);}}
 static void Switch(Game g,bool on){var k=Environment.GetEnvironmentVariable("SWITCH");if(!string.IsNullOrEmpty(k))(typeof(Lab).GetField(k)??throw new Exception("no switch "+k)).SetValue(g.lab,on);}
 static double Avg(double[] x,int from)=>x.Where((_,i)=>i%2==from).Average();
 static string N(double x)=>x.ToString("0.###",CultureInfo.InvariantCulture);
 static void Main(string[] z){CultureInfo.DefaultThreadCurrentCulture=CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
  int seeds=int.Parse(z[0]),ahead=int.Parse(z[1]);using var o=new StreamWriter(z[2],true);
  foreach(var path in z.Skip(3)){
   var d=PlayReplay.Load(path);var chk=PlayReplay.Run(d);Console.WriteLine($"{Path.GetFileName(path)}: replay {(chk.Matches?"matches":"DIFFERS "+chk.Why)}");
   var g=Rules.NewGame(PlayReplay.Options(d.Head));double dt=(double)d.Head["dt"];int steps=0,turn=0,touch=0,frozen=0;int lastStep=d.Actions.Count>0?d.Actions[^1].Step:0;int ai=0;
   while(ai<d.Actions.Count){
    while(ai<d.Actions.Count&&d.Actions[ai].Step==steps){var a=d.Actions[ai++];
     if(a.Kind=="swap"&&a.Ok){turn++;Switch(g,true);
      bool any=false;foreach(var(p,q)in Pairs(g))if(g.sg[p]!=0&&g.sg[q]!=0)any=true;
      if(any){touch++;
       var ps=Pairs(g).ToList();var opts=new List<Opt>();
       foreach(var(p,q)in ps){var t=GameCopy.Of(g,new Rng(1));if(Rules.SwapGems(t,p,q))opts.Add(new Opt{A=p,B=q,Kind=Kind(g,p,q),Now=new double[seeds],Later=new double[seeds],Links=new double[seeds]});}
       if(!opts.Any(x=>x.Kind.Contains("+")))frozen++;
       else{
        var jobs=opts.SelectMany(x=>Enumerable.Range(0,seeds).Select(s=>(x,s))).ToList();
        Parallel.ForEach(jobs,j=>{var c=GameCopy.Of(g,new Rng(7919*j.s+31));c.boss.Hp+=1e7;double was=c.dealt;Rules.SwapGems(c,j.x.A,j.x.B);Settle(c,false);j.x.Now[j.s]=c.dealt-was;j.x.Links[j.s]=c.links;if(ahead>0)Ahead(c,ahead);j.x.Later[j.s]=c.dealt-was;});
        string Opts()=>string.Join(",",opts.Select(x=>{var w=SwapWorth.Of(g,x.A,x.B);return $"{{\"a\":{x.A},\"b\":{x.B},\"kind\":\"{x.Kind}\",\"now0\":{N(Avg(x.Now,0))},\"now1\":{N(Avg(x.Now,1))},\"later0\":{N(Avg(x.Later,0))},\"later1\":{N(Avg(x.Later,1))},\"links\":{N(x.Links.Average())},\"seen\":{N(w.Damage)},\"mine\":{((x.A==a.A&&x.B==a.B)||(x.A==a.B&&x.B==a.A)?"true":"false")}}}";}));
        o.WriteLine($"{{\"log\":\"{Path.GetFileNameWithoutExtension(path)}\",\"turn\":{turn},\"mega\":{(g.boss.Kind=="mega"?"true":"false")},\"specials\":{g.sg.Count(x=>x!=0)},\"opts\":[{Opts()}]}}");}}
     }
     Switch(g,false);
     switch(a.Kind){case "swap":Rules.SwapGems(g,a.A,a.B);break;case "places":Rules.SwapPlaces(g,a.A,a.B);break;case "fire":Rules.FireHero(g,a.A);break;case "stash":Rules.PlaceStash(g,a.A);break;case "boost":if(g.offer!=null)Rules.PickBoost(g,a.A);break;}}
    if(ai>=d.Actions.Count)break;Rules.Step(g,dt);g.ev.Clear();steps++;}
   Console.WriteLine($"  {turn} swaps, {touch} with two specials touching, {frozen} of those with no fusion the rules allow");o.Flush();}
 }}

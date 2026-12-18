using System;using System.Collections.Generic;using System.Linq;using System.Threading.Tasks;using System.Globalization;using Heroes.Logic;using Heroes.Logic.Bots;
static class P{
 // Today's defaults (HeroesSettings.Favourites plus LabOn): elements, teamup, break, pieces, fusion, heropieces, hpstart, combo.
 // EXTRA=a,b adds Lab switches for a trial.
 static Lab L(bool counter){var l=Lab.Parse("elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,"+(Environment.GetEnvironmentVariable("EXTRA")??""));l.counter=counter;return l;}
 class F{public int boss;public List<LuckRec> R=new List<LuckRec>();public bool won;public int made;}
 static char Lab_(LuckRec r){char p='S';for(int i=1;i<r.Links.Count;i++){char c=r.Links[i];if(c!='C')p=c;}return r.Links.Count<=1?'1':p;}
 static int Prefix(LuckRec r){int i=1;char p='S';for(;i<r.Links.Count;i++){char c=r.Links[i]=='C'?p:r.Links[i];if(c=='L')break;p=c;}return i;}
 static int Luck(LuckRec r){int n=0;char prev='S';for(int i=1;i<r.Links.Count;i++){char c=r.Links[i];if(c=='C')c=prev;if(c=='L')n++;prev=c;}return n;}
 static string Pc(List<LuckRec> S,Func<LuckRec,bool> f)=>S.Count>0?$"{100.0*S.Count(f)/S.Count:0}%":"-";
 static bool Mostly(LuckRec r)=>r.Links.Count>1&&Luck(r)*2>r.Links.Count-1;
 static void Main(string[] a){CultureInfo.DefaultThreadCurrentCulture=CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;int n=int.Parse(a[0]);
  var all=new List<(int c,int p)>();for(int c=0;c<5;c++)for(int p=0;p<Data.Heroes[c].Length;p++)all.Add((c,p));
  TeamPick[] Team(string s)=>s.Split(' ').Select(q=>{var x=all.First(z=>Data.Heroes[z.c][z.p].Name.StartsWith(q));return TeamPick.Pair(x.c,x.p);}).ToArray();
  var team=Team("Vessa Mirel Thorne Sola Wren");var po=new ParallelOptions{MaxDegreeOfParallelism=13};
  var map=new System.Runtime.CompilerServices.ConditionalWeakTable<Game,F>();
  ChainLuck.Done=(g,r)=>{if(map.TryGetValue(g,out var f))lock(f)f.R.Add(r);};
  foreach(var bot in a[1].Split(','))foreach(bool ctr in new[]{true,false}){
   var fs=new List<F>();
   Parallel.For(0,n*4,po,i=>{var f=new F{boss=i%4};int seed=i/4*7919+13+f.boss*101;
    Action<Game> after=g=>{map.GetValue(g,_=>f);var cur=ChainLuck.Current(g);foreach(var e in g.ev){bool mb=e.T=="megabreak",db=e.T=="break"&&e.Bool("mega");if(!mb&&!db)continue;var r=cur??new LuckRec();r.Break=true;if(mb&&e.Bool("counter"))r.CounterBreak=true;else if(mb)r.DmgBreak=true;else r.DazeBreak=true;if(cur==null)lock(f)f.R.Add(r);}};
    BotResult res;
    if(bot=="smart"){var b=new PlayerBot{Lab=L(ctr),Boss=f.boss,AfterStep=after};res=b.Run(seed,team,250);}
    else{var b=new HeroesBot{Lab=L(ctr),Boss=f.boss,AfterStep=after,Log=_=>{}};res=b.Run(seed,team,bot=="greedy");}
    ChainLuck.End(res.game);f.won=res.won;f.made=res.made;lock(fs)fs.Add(f);});
   Console.WriteLine($"\n### bot {bot}, Boss counter {(ctr?"on":"off")}, {n} fights a boss");
   Console.WriteLine("| boss | won | moves | resolves/fight | links 1/2/3/4/5-7/8+ % | 3+ /fight | 5+ /fight | 8+ /fight | 3+ mostly luck | 5+ mostly luck | 8+ mostly luck | 5+ no luck at all | 5+: links before first luck, median | 5+: special-fire links share | luck share of cascade links | 5+ per 100 moves |");
   Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
   for(int b=-1;b<4;b++){var F_=fs.Where(f=>b<0||f.boss==b).ToList();var R=F_.SelectMany(f=>f.R).Where(r=>r.Links.Count>0&&r.Swap).ToList();int nf=F_.Count;
    string P_(Func<LuckRec,bool> f)=>$"{100.0*R.Count(f)/Math.Max(1,R.Count):0.0}";
    string M(int k){var x=R.Where(r=>r.Links.Count>=k).ToList();return x.Count==0?"-":$"{100.0*x.Count(Mostly)/x.Count:0}% (n {x.Count})";}
    var big5=R.Where(r=>r.Links.Count>=5).ToList();double cl=R.Sum(r=>r.Links.Count-1);
    Console.WriteLine($"| {(b<0?"all":Data.Bosses[b].Name)} | {100.0*F_.Count(f=>f.won)/nf:0}% | {F_.Average(f=>f.made):0} | {1.0*R.Count/nf:0} | {P_(r=>r.Links.Count==1)}/{P_(r=>r.Links.Count==2)}/{P_(r=>r.Links.Count==3)}/{P_(r=>r.Links.Count==4)}/{P_(r=>r.Links.Count>=5&&r.Links.Count<8)}/{P_(r=>r.Links.Count>=8)} | {1.0*R.Count(r=>r.Links.Count>=3)/nf:0.0} | {1.0*R.Count(r=>r.Links.Count>=5)/nf:0.00} | {1.0*R.Count(r=>r.Links.Count>=8)/nf:0.00} | {M(3)} | {M(5)} | {M(8)} | {(big5.Count==0?"-":$"{100.0*big5.Count(r=>Luck(r)==0)/big5.Count:0}%")} | {(big5.Count==0?"-":big5.Select(Prefix).OrderBy(x=>x).ElementAt(big5.Count/2).ToString())} | {(big5.Count==0?"-":$"{100.0*big5.Sum(r=>r.Links.Count(c=>c=='C'))/big5.Sum(r=>r.Links.Count-1):0}%")} | {100.0*R.Sum(Luck)/Math.Max(1,cl):0}% | {100.0*big5.Count/Math.Max(1,R.Count):0.0} |");}
   Console.WriteLine("\nMega breaks (each counted on the move that finished it):");
   Console.WriteLine("| boss | breaks/fight | kind | during a swap move | landed on link 1 | on a later setup link | on a luck link | link it landed on, median | whole chain mostly luck |");Console.WriteLine("|---|---|---|---|---|---|---|---|---|");
   for(int b=-1;b<4;b++){var F_=fs.Where(f=>b<0||f.boss==b).ToList();var B=F_.SelectMany(f=>f.R).Where(r=>r.Break).ToList();var S=B.Where(r=>r.Links.Count>0&&r.Swap&&r.BreakAt>0).ToList();var ls=S.Select(r=>r.BreakAt).OrderBy(x=>x).ToList();
    string kind=$"counter {B.Count(r=>r.CounterBreak)}, damage {B.Count(r=>r.DmgBreak)}, daze {B.Count(r=>r.DazeBreak)}";
    Console.WriteLine($"| {(b<0?"all":Data.Bosses[b].Name)} | {1.0*B.Count/F_.Count:0.00} | {kind} | {S.Count} | {Pc(S,r=>r.BreakLab=='1')} | {Pc(S,r=>r.BreakLab=='S')} | {Pc(S,r=>r.BreakLab=='L')} | {(ls.Count>0?ls[ls.Count/2]:0)} | {Pc(S,Mostly)} |");}
  }}}

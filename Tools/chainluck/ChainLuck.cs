using System;using System.Collections.Generic;using System.Runtime.CompilerServices;using Heroes.Logic;
namespace Heroes.Logic{
public sealed class LuckRec{public List<char> Links=new List<char>();public bool Swap;public int BreakAt;public char BreakLab;public bool Break,CounterBreak,DmgBreak,DazeBreak;}
public static class ChainLuck{
 sealed class St{public bool WasBroken;public bool[] Fr;public List<int> Cells=new List<int>();public LuckRec Cur;}
 static readonly ConditionalWeakTable<Game,St> T=new ConditionalWeakTable<Game,St>();
 public static Action<Game,LuckRec> Done;
 public static bool NoLuck=Environment.GetEnvironmentVariable("NOLUCK")=="1";
 // would colour k at cell j finish a line of 3 with gems already settled below or to the left?
 public static bool Makes(Game g,int j,int k){var G=g.gems;int W=Data.Gemc,r=j/W,c=j%W;
  bool Is(int rr,int cc)=>rr>=0&&rr<g.GR&&cc>=0&&cc<W&&G[rr*W+cc]==k;
  return Is(r+1,c)&&Is(r+2,c)||Is(r,c-1)&&Is(r,c-2)||Is(r,c-1)&&Is(r,c+1)||Is(r,c+1)&&Is(r,c+2)||Is(r-1,c)&&Is(r+1,c);}
 public static bool Strict=Environment.GetEnvironmentVariable("STRICT")=="1";
 // does the group still hold a straight line of 3 old (not refilled) gems?
 static bool Stands(List<int> cells,bool[] fr){var h=new HashSet<int>();foreach(int j in cells)if(!fr[j])h.Add(j);int W=Data.Gemc;
  foreach(int j in h){int r=j/W,c=j%W;if(c+2<W&&h.Contains(j+1)&&h.Contains(j+2))return true;if(h.Contains(j+W)&&h.Contains(j+2*W))return true;}return false;}
 static St Of(Game g){var s=T.GetOrCreateValue(g);if(s.Fr==null||s.Fr.Length!=g.gems.Length)s.Fr=new bool[g.gems.Length];return s;}
 public static LuckRec Current(Game g)=>Of(g).Cur;
 public static void Step(Game g,List<Group> groups){var s=Of(g);
  if(g.res.Chain==0){Array.Clear(s.Fr,0,s.Fr.Length);s.Cur=new LuckRec{Swap=g.res.Swap||g.res.A>=0};s.WasBroken=g.boss.Broken;}
  if(s.Cur==null)s.Cur=new LuckRec();
  Broke(g,s);
  s.Cells.Clear();char c;
  if(groups.Count==0)c='C';else{bool anyF=false,allNeed=true;foreach(var gr in groups){bool gf=false;foreach(int j in gr.Cells){s.Cells.Add(j);if(s.Fr[j])gf=true;}if(gf)anyF=true;if(!gf||Stands(gr.Cells,s.Fr))allNeed=false;}
   c=Strict?(allNeed?'L':'S'):(anyF?'L':'S');}
  s.Cur.Links.Add(c);}
 public static void Grav(Game g){var s=Of(g);var G=g.gems;int W=Data.Gemc;
  foreach(int j in s.Cells)if(G[j]>=0)s.Fr[j]=false; // born specials
  var nf=new bool[G.Length];
  for(int c=0;c<W;c++){var col=new List<bool>();for(int r=g.GR-1;r>=0;r--){int j=r*W+c;if(G[j]>=0)col.Add(s.Fr[j]);}
   for(int r=g.GR-1,n=0;r>=0;r--,n++){int j=r*W+c;nf[j]=n<col.Count?col[n]:true;}}
  s.Fr=nf;}
 // the mega broke during the link just played: note which link and how it was labelled
 static void Broke(Game g,St s){if(g.boss.Broken&&!s.WasBroken&&s.Cur.BreakAt==0&&s.Cur.Links.Count>0){s.Cur.BreakAt=s.Cur.Links.Count;char p='S';for(int i=1;i<s.Cur.Links.Count;i++){char c=s.Cur.Links[i];if(c!='C')p=c;}s.Cur.BreakLab=s.Cur.Links.Count<=1?'1':p;}s.WasBroken=g.boss.Broken;}
 public static void End(Game g){var s=Of(g);if(s.Cur!=null)Broke(g,s);if(s.Cur!=null&&s.Cur.Links.Count>0)Done?.Invoke(g,s.Cur);s.Cur=null;}
}}

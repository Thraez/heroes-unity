"""Reads fw.dll's lines: is the best fusion better than the best other swap, by kind, now and with the next moves counted.
Half the refills (…0) pick each side's best swap, the other half (…1) scores it."""
import json, sys, statistics as st
from collections import Counter
rows=[json.loads(l) for l in open(sys.argv[1])]
def best(o,k): return max(o,key=lambda x:x[k])
def block(name,R):
    if not R: return
    out=[name,str(len(R))]
    for m in("now","later"):
        w=0;rat=[];F=0;B=0
        for r in R:
            f=best(r["f"],m+"0")[m+"1"]; b=best(r["n"],m+"0")[m+"1"] if r["n"] else 0
            w+=f>b; F+=f; B+=b; rat.append(f/max(1,b))
        out+=[f"{100*w/len(R):.0f}%",f"{F/len(R):.0f}",f"{B/len(R):.0f}",f"{st.median(rat):.2f}"]
    print("| "+" | ".join(out)+" |")
for r in rows:
    r["f"]=[o for o in r["opts"] if "+" in o["kind"]]; r["n"]=[o for o in r["opts"] if "+" not in o["kind"]]
print("| boards | n | fusion best, move only | fusion dmg | best other dmg | median ratio | fusion best, with next moves | fusion | best other | median ratio |\n|"+"---|"*10)
block("all",rows)
for k in("blast+blast","blast+prism","prism+prism"): block("best fusion is "+k,[r for r in rows if best(r["f"],"now0")["kind"]==k])
block("mega charging",[r for r in rows if r["mega"]]); block("no mega",[r for r in rows if not r["mega"]])
for lg in sorted({r["log"] for r in rows}): block(lg[:15],[r for r in rows if r["log"]==lg])
mine=[(next((o for o in r["opts"] if o["mine"]),None),r) for r in rows]; mine=[(m,r) for m,r in mine if m]
print("\nowner played:",Counter(m["kind"] for m,_ in mine))
for m_ in("now","later"):
    x=[(m[m_+"1"],best(r["f"],m_+"0")[m_+"1"]) for m,r in mine if "+" not in m["kind"]]
    print(f"{m_}: where the owner did not fuse, their swap was worth {st.mean(a for a,_ in x):.0f} on average, the best fusion {st.mean(b for _,b in x):.0f}; fusion better in {100*sum(b>a for a,b in x)/len(x):.0f}%")
    v=[(best(r["n"],"seen")[m_+"1"],best(r["f"],m_+"0")[m_+"1"]) for r in rows if r["n"]]
    print(f"{m_}: against the swap that shows most damage on the board: {st.mean(a for a,_ in v):.0f} vs fusion {st.mean(b for _,b in v):.0f}, fusion better in {100*sum(b>a for a,b in v)/len(v):.0f}%")
for k in("plain","special","blast+blast","blast+prism","prism+prism"):
    o=[x for r in rows for x in r["opts"] if x["kind"]==k]
    if o: print(f"{k}: {len(o)} options, move damage {st.mean(x['now1'] for x in o):.0f}, seen {st.mean(x['seen'] for x in o):.0f}, links {st.mean(x['links'] for x in o):.1f}")

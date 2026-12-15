// Shared data and builders for the fight screen mockups. One fight moment in all four layouts:
// Hollow Colossus, run boss 1 of 3, move 9. Sola just fired Quickstep (Rush running), Thorne is ready,
// Mirel is low and is the target of the next strike. Add #dazed to the URL for the dazed state.
const ART = "../../Assets/Heroes/Art/";
if (location.hash === "#dazed") document.body.classList.add("dazed");

const EL = {
  ember: { c: "#ff7a52", dark: "#5a1e12", name: "Ember" }, tide: { c: "#52aaff", dark: "#0f2c52", name: "Tide" },
  grove: { c: "#62d474", dark: "#14401d", name: "Grove" }, sun: { c: "#f4cc52", dark: "#4d3c0c", name: "Sun" },
  dusk: { c: "#b08cff", dark: "#2e1c52", name: "Dusk" },
};
const TEAM = [
  { slug: "vessa-coalheart", first: "Vessa", last: "Coalheart", el: "ember", hp: 88, max: 115, ch: 10, need: 16,
    ab: "Kiln Burst", fx: "One huge hit: 31x attack", long: "One huge hit for 31x this hero's attack." },
  { slug: "mirel-tidecall", first: "Mirel", last: "Tidecall", el: "tide", hp: 41, max: 135, ch: 6, need: 16,
    ab: "Undertow", fx: "Heal team 8% per Tide gem", long: "Heals the team 8% for every Tide gem on the board. Hits for 10x." },
  { slug: "thorne-mossback", first: "Thorne", last: "Mossback", el: "grove", hp: 162, max: 200, ch: 16, need: 16,
    ab: "Bark Ward", fx: "Shield every hero for 65", long: "Every hero gets a 65 point shield. Hits for 10x." },
  { slug: "sola-brightstep", first: "Sola", last: "Brightstep", el: "sun", hp: 104, max: 120, ch: 0, need: 16,
    ab: "Quickstep", fx: "6s free swaps, boss waits", long: "Rush: 6 seconds of free swaps that are not moves, so the boss cannot attack. Hits for 10x." },
  { slug: "wren-gloamweaver", first: "Wren", last: "Gloamweaver", el: "dusk", hp: 98, max: 125, ch: 13, need: 16,
    ab: "Eclipse", fx: "One colour stops for 8 swaps", long: "One colour stops falling for 8 swaps. Hits for 10x." },
];
const READY = 2, TARGET = 1;
const bust = h => ART + "Portraits/" + h.slug + ".png";
const figure = h => ART + "Cutscenes/" + h.slug + "/" + h.slug + "-figure.png";
const gem = n => "img/gem-" + n + ".png";

const ICON = {
  sword: '<svg viewBox="0 0 48 48" class="ico"><path d="M38 6l4 4-20 20-4-4z" fill="#ffd9d2" stroke="#3a0d0d" stroke-width="2"/><path d="M14 26l8 8-3 3-8-8z" fill="#ff7a6a" stroke="#3a0d0d" stroke-width="2"/><path d="M12 33l3 3-6 6-3-3z" fill="#c9a36a" stroke="#3a0d0d" stroke-width="2"/></svg>',
  spike: '<svg viewBox="0 0 48 48" class="ico"><path d="M24 3l5 14 13-6-7 13 10 6-14 3 2 13-9-9-9 9 2-13-14-3 10-6-7-13 13 6z" fill="#7b5a8f" stroke="#e7c9ff" stroke-width="2.5" stroke-linejoin="round"/><circle cx="24" cy="26" r="6" fill="#c25bff"/></svg>',
  daze: '<svg viewBox="0 0 48 48" class="ico"><path d="M24 8a16 16 0 1 1-15 21" fill="none" stroke="#f4cc52" stroke-width="4" stroke-linecap="round"/><path d="M24 16a8 8 0 1 1-7 11" fill="none" stroke="#f4cc52" stroke-width="4" stroke-linecap="round"/><path d="M9 6l2 5 5 1-4 3 1 5-4-3-4 3 1-5-4-3 5-1z" fill="#fff3b8"/></svg>',
  bolt: '<svg viewBox="0 0 48 48" class="ico"><path d="M28 3L9 27h13l-4 18 21-26H25z" fill="#fff0a0" stroke="#7a5a08" stroke-width="2.5" stroke-linejoin="round"/></svg>',
  pause: '<svg viewBox="0 0 24 24" width="22" height="22" style="vertical-align:-3px"><rect x="5" y="4" width="5" height="16" rx="1" fill="#f3e2b0"/><rect x="14" y="4" width="5" height="16" rx="1" fill="#f3e2b0"/></svg>',
  star: '<svg viewBox="0 0 48 48"><path d="M24 2l6 15 16 1-12 10 4 16-14-9-14 9 4-16L2 18l16-1z" fill="#ffe27a" stroke="#7a5408" stroke-width="2"/></svg>',
};

const hpColour = f => f > .5 ? "linear-gradient(180deg,#8ff08a,#4cbf4c 60%,#2f8f34)" : f > .25 ? "linear-gradient(180deg,#ffe07a,#f0b030 60%,#b67812)" : "linear-gradient(180deg,#ff8a7a,#ec3f35 60%,#a81c18)";

// hp bar with a big current number and a small max
function hpBar(h, height, font, opts = {}) {
  const f = h.hp / h.max;
  const txt = opts.noMax ? `${h.hp}` : `${h.hp}<small>/${h.max}</small>`;
  return `<div class="hp num" style="height:${height}px;font-size:${font}px"><b style="width:${f * 100}%;background:${hpColour(f)}"></b><span class="outline">${txt}</span></div>`;
}
// charge as segments: one segment per 2 charge, half-lit when odd
function segs(h, height, gap = 4) {
  const n = Math.ceil(h.need / 2), c = EL[h.el].c, ready = h.ch >= h.need;
  let s = "";
  for (let i = 0; i < n; i++) {
    const v = h.ch - i * 2;
    const cls = v >= 2 ? "on" : v === 1 ? "half" : "";
    const bg = cls === "on" ? `background:${ready ? "#fff" : c};${ready ? `box-shadow:0 0 10px ${c};background:linear-gradient(180deg,#fff,${c})` : ""}` : "";
    s += `<i class="${cls}" style="${bg}">${cls === "half" ? `<em style="position:absolute;left:0;top:0;bottom:0;width:50%;background:${c}"></em>` : ""}</i>`;
  }
  return `<div class="seg${ready ? " ready" : ""}" style="height:${height}px;gap:${gap}px;color:${c}">${s}</div>`;
}
// charge as a segmented ring (SVG), used by layout D
function ring(h, size, stroke) {
  const n = Math.ceil(h.need / 2), r = (size - stroke) / 2, C = 2 * Math.PI * r, gapLen = 6, segLen = C / n - gapLen;
  const c = EL[h.el].c, ready = h.ch >= h.need;
  let out = `<svg width="${size}" height="${size}" viewBox="0 0 ${size} ${size}" style="position:absolute;left:0;top:0;transform:rotate(-90deg)">`;
  for (let i = 0; i < n; i++) {
    const v = h.ch - i * 2, col = v >= 2 ? (ready ? "#fff" : c) : "rgba(255,255,255,.13)";
    out += `<circle cx="${size / 2}" cy="${size / 2}" r="${r}" fill="none" stroke="${col}" stroke-width="${stroke}" stroke-dasharray="${segLen} ${C - segLen}" stroke-dashoffset="${-i * (segLen + gapLen)}"${ready ? ` style="filter:drop-shadow(0 0 6px ${c})"` : ""}/>`;
    if (v === 1) out += `<circle cx="${size / 2}" cy="${size / 2}" r="${r}" fill="none" stroke="${c}" stroke-width="${stroke}" stroke-dasharray="${segLen / 2} ${C - segLen / 2}" stroke-dashoffset="${-i * (segLen + gapLen)}"/>`;
  }
  return out + "</svg>";
}

// stage line: element of the boss with what it means, and the run position
function stageLine() {
  return `<div class="stage-line"><span class="el"><img src="${gem("grove")}">Grove boss <small>weak to Ember</small></span>
    <span class="run">Boss 1 of 3 <i class="on"></i><i></i><i></i></span></div>`;
}
function bossPlate() {
  return `${stageLine()}
  <div class="bname-row"><span class="bname outline">The Hollow Colossus</span><span class="bhp num outline">7,140<small> / 10,500</small></span></div>
  <div class="bossbar"><div class="ghost" style="width:71%"></div><div class="fill" style="width:68%"></div><div class="ticks"></div></div>
  <div class="daze">${ICON.daze}<div class="track"><b style="width:70%"></b></div>
    <span class="lbl outline"><span class="only-normal">Daze <small>70%</small></span><span class="only-dazed">Dazed <small>2 moves</small></span></span></div>`;
}
function traitChip(stack) {
  return stack ? `<div class="chip" style="width:340px;align-items:flex-start;font-size:26px">${ICON.spike}<div><span class="tag">Spike</span><br>Clear it in 3 moves or the hero in its column takes a 1.5x hit</div></div>`
    : `<div class="chip">${ICON.spike}<div><span class="tag">Spike</span> &nbsp;Clear it in 3 moves or the hero in its column takes a 1.5x hit</div></div>`;
}
function intentChip() {
  const t = TEAM[TARGET];
  return `<div class="chip intent intent-normal">${ICON.sword}<span>Strike on <b>${t.first}</b></span><span class="who" style="background-image:url(${bust(t)})"></span>
      <span class="count"><i class="on"></i><i class="on"></i><i></i><i></i></span><span class="when">in 2 moves</span></div>
    <div class="chip intent intent-dazed" style="border-color:var(--sun);background:linear-gradient(90deg,rgba(60,46,6,.92),rgba(16,14,10,.86))">${ICON.daze}<span><b>Dazed 2 moves:</b> hits x1.5, skips its next attack</span></div>`;
}
function rushBar(secs = 3.7, frac = 0.62) {
  return `<div class="rush">${ICON.bolt}<span class="t1">Rush</span><span class="t2">free swaps, boss waits</span>
    <div class="track"><b style="width:${frac * 100}%"></b></div><span class="secs num">${secs}s</span></div>`;
}
const BOARD = [
  ["tide", "grove", "sun", "prism", "dusk"],
  ["grove", "sunbomb", "sun", "dusk", "sun"],
  ["dusk", "dusk", "ember", "emberbomb", "tide"],
  ["SPIKE", "ember", "prism", "sun", "tide"],
  ["grove", "grove", "dusk", "sun", "sun"],
];
function board(cell) {
  let s = "";
  for (const row of BOARD) for (const g of row) {
    if (g === "SPIKE") s += `<div class="cell" style="width:${cell}px;height:${cell}px;background:radial-gradient(circle at 50% 45%,#3a2246,#1b1428 75%)">${ICON.spike.replace('class="ico"', 'class="spike"')}<span class="fuse num">2</span></div>`;
    else s += `<div class="cell" style="width:${cell}px;height:${cell}px"><img src="${gem(g)}"></div>`;
  }
  return s;
}
function boardInto(el, cell) { el.style.gridTemplateColumns = `repeat(5, ${cell}px)`; el.innerHTML = board(cell); }
function starsHtml(size) { return `<span style="position:absolute;left:0;top:10px;width:${size}px">${ICON.star}</span><span style="position:absolute;left:${size * 2.2}px;top:0;width:${size * .8}px">${ICON.star}</span><span style="position:absolute;left:${size * 4.2}px;top:16px;width:${size * .9}px">${ICON.star}</span>`; }
function fill(id, html) { document.getElementById(id).innerHTML = html; }

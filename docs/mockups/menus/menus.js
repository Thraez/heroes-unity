// Data and builders for the menu mockups. Loaded after ../mockup.js, which gives EL, ICON, hpBar and segs.
// Names here start with M or m so they never clash with mockup.js (a redeclared const stops the whole script).
const MART = "../../../Assets/Heroes/Art/";
const mBust = slug => MART + "Portraits/" + slug + ".png";
const mBoss = (slug, kind) => MART + "Bosses/" + slug + "/" + slug + (kind ? "-" + kind : "") + ".png";
const mGem = n => "../img/gem-" + n + ".png";
const MELS = ["ember", "tide", "grove", "sun", "dusk"];
const MRAR = [{ n: "Common", c: "#a7b0c2", cost: 1 }, { n: "Rare", c: "#5fb4ff", cost: 2 }, { n: "Epic", c: "#c07bff", cost: 3 }, { n: "Legendary", c: "#ffb02e", cost: 4 }];

// Every hero, in Data.Heroes order. "say" is the one plain sentence the card shows (a new short-text field on HeroAsset).
const MHEROES = {
  ember: [
    { slug: "pyra-flint", name: "Pyra Flint", r: 0, hp: 100, atk: 28, need: 14, ab: "Kindle", hit: 8, say: "Hits, then burns the boss for 40x more over your next 4 moves.", feat: 0 },
    { slug: "vessa-coalheart", name: "Vessa Coalheart", r: 1, hp: 115, atk: 32, need: 16, ab: "Kiln Burst", hit: 31, say: "One huge hit, and nothing else.", feat: 1 },
    { slug: "brann-ashward", name: "Brann Ashward", r: 3, hp: 170, atk: 32, need: 17, ab: "Rekindle", hit: 13, say: "Brings fallen heroes back at 70% health and heals the rest 40%.", feat: 2 },
  ],
  tide: [
    { slug: "pell-shoreling", name: "Pell Shoreling", r: 0, hp: 120, atk: 24, need: 14, ab: "Siphon", hit: 16, say: "A heavy hit, and every hero heals a tenth of its damage." },
    { slug: "mirel-tidecall", name: "Mirel Tidecall", r: 1, hp: 135, atk: 26, need: 16, ab: "Undertow", hit: 10, say: "Heals the team 8% for every Tide gem on the board." },
    { slug: "oska-deepfang", name: "Oska Deepfang", r: 2, hp: 120, atk: 34, need: 16, ab: "Riptide", hit: 0, say: "Hits 5x per Tide gem on the board; the team heals 4% per gem." },
  ],
  grove: [
    { slug: "moss-tender", name: "Moss Tender", r: 0, hp: 170, atk: 20, need: 14, ab: "Rally", hit: 8, say: "Fills every other hero's charge by 30%." },
    { slug: "thorne-mossback", name: "Thorne Mossback", r: 1, hp: 200, atk: 22, need: 16, ab: "Bark Ward", hit: 10, say: "Gives every hero a 65 point shield." },
    { slug: "lio-briarshot", name: "Lio Briarshot", r: 2, hp: 120, atk: 30, need: 17, ab: "Overgrowth", hit: 10, say: "Turns the most common other colour into Grove gems." },
  ],
  sun: [
    { slug: "dawn-kestrel", name: "Dawn Kestrel", r: 0, hp: 115, atk: 26, need: 14, ab: "Glare", hit: 10, say: "The boss waits 2 more moves before its next attack." },
    { slug: "sola-brightstep", name: "Sola Brightstep", r: 1, hp: 120, atk: 28, need: 16, ab: "Quickstep", hit: 10, say: "6 seconds of free swaps. The boss can't attack meanwhile." },
    { slug: "garro-sunhammer", name: "Garro Sunhammer", r: 3, hp: 160, atk: 34, need: 17, ab: "Sunforge", hit: 18, say: "6 seconds of free swaps, and matches hit 50% harder." },
    { slug: "orrin-stonevow", name: "Orrin Stonevow", r: 1, hp: 210, atk: 18, need: 16, ab: "Bulwark", hit: 8, say: "Shields himself for 80. Takes hits aimed at a neighbour, at half damage." },
  ],
  dusk: [
    { slug: "vey-duskling", name: "Vey Duskling", r: 0, hp: 115, atk: 30, need: 14, ab: "Shade Mark", hit: 10, say: "The boss takes 50% more damage for 4 moves." },
    { slug: "wren-gloamweaver", name: "Wren Gloamweaver", r: 1, hp: 125, atk: 28, need: 16, ab: "Eclipse", hit: 10, say: "One colour stops falling for 8 swaps." },
    { slug: "ione-duskward", name: "Ione Duskward", r: 3, hp: 110, atk: 40, need: 17, ab: "Night Cut", hit: 21, say: "Hits harder the more health your team has lost, up to 80x more." },
    { slug: "quill-marrow", name: "Quill Marrow", r: 2, hp: 120, atk: 28, need: 15, ab: "Stash", hit: 10, say: "Lifts a Dusk gem into a slot. Drop it on any gem later as your move." },
  ],
};
const MFEATS = ["Win without this hero falling", "Fire this ability 3 times in a win", "Land the killing blow with this ability"];
// the team in every mockup: one per colour, pick 1 each (the tutorial team)
const MTEAM = [MHEROES.ember[1], MHEROES.tide[1], MHEROES.grove[1], MHEROES.sun[1], MHEROES.dusk[1]];

const MBOSSES = [
  { slug: "hollow-colossus", name: "The Hollow Colossus", el: "grove", weak: "ember", resist: "tide", hard: "One big strike every 4 moves, on whoever hurt it most.", mega: "Hollow Crush",
    best: { stars: 3, moves: 48 }, pos: "center 28%" },
  { slug: "rime-warden", name: "The Rime Warden", el: "tide", weak: "grove", resist: "ember", hard: "Freezes gems and whole columns so you can't swap them.", mega: "Whiteout",
    best: { stars: 2, moves: 77 }, pos: "center 30%" },
  { slug: "veil-tyrant", name: "The Veil Tyrant", el: "sun", weak: "dusk", resist: null, hard: "Silences a hero and drains 40% of every charge bar.", mega: "Void Verdict",
    best: null, pos: "center 26%" },
  { slug: "cinder-swarm", name: "The Cinder Swarm", el: "ember", weak: "tide", resist: "grove", hard: "Attacks every 2 moves. Its mega burns the whole team.", mega: "Wildfire",
    best: { stars: 1, moves: 81 }, pos: "center 45%" },
];

const MI = {
  gear: '<svg viewBox="0 0 48 48"><path d="M24 15a9 9 0 1 0 0 18 9 9 0 0 0 0-18zm0 5a4 4 0 1 1 0 8 4 4 0 0 1 0-8z" fill="#e9c877"/><path d="M21 4h6l1 6 4 2 5-4 4 4-4 5 2 4 6 1v6l-6 1-2 4 4 5-4 4-5-4-4 2-1 6h-6l-1-6-4-2-5 4-4-4 4-5-2-4-6-1v-6l6-1 2-4-4-5 4-4 5 4 4-2z" fill="none" stroke="#e9c877" stroke-width="3" stroke-linejoin="round"/></svg>',
  flask: '<svg viewBox="0 0 48 48"><path d="M18 5h12M20 5v13L8 39a4 4 0 0 0 3.5 6h25a4 4 0 0 0 3.5-6L28 18V5" fill="none" stroke="#e9c877" stroke-width="3.5" stroke-linejoin="round" stroke-linecap="round"/><path d="M13 32h22l4 8H9z" fill="#b08cff" opacity=".85"/><circle cx="21" cy="36" r="2" fill="#fff"/><circle cx="28" cy="34" r="1.5" fill="#fff"/></svg>',
  chev: '<svg viewBox="0 0 48 48" class="chev"><path d="M18 10l14 14-14 14" fill="none" stroke="#e9c877" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/></svg>',
  chevDown: '<svg viewBox="0 0 48 48" class="chev"><path d="M10 18l14 14 14-14" fill="none" stroke="#e9c877" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/></svg>',
  play: '<svg viewBox="0 0 48 48"><path d="M14 8l26 16-26 16z" fill="#1d1405"/></svg>',
  restart: '<svg viewBox="0 0 48 48"><path d="M38 24a14 14 0 1 1-4.1-9.9" fill="none" stroke="#ffb4a8" stroke-width="4.5" stroke-linecap="round"/><path d="M36 6v10H26" fill="none" stroke="#ffb4a8" stroke-width="4.5" stroke-linecap="round" stroke-linejoin="round"/></svg>',
  team: '<svg viewBox="0 0 48 48"><circle cx="16" cy="16" r="6" fill="#e9c877"/><circle cx="32" cy="16" r="6" fill="#e9c877"/><path d="M4 38c1-8 6-12 12-12s11 4 12 12zM22 38c1-8 5-12 10-12s10 4 12 12z" fill="#e9c877"/></svg>',
  check: '<svg viewBox="0 0 48 48"><circle cx="24" cy="24" r="20" fill="#2f6b3a"/><path d="M14 25l7 7 14-15" fill="none" stroke="#c9f5cf" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/></svg>',
  cross: '<svg viewBox="0 0 48 48"><circle cx="24" cy="24" r="20" fill="#5a2228"/><path d="M16 16l16 16M32 16L16 32" stroke="#ffb4a8" stroke-width="5" stroke-linecap="round"/></svg>',
  copy: '<svg viewBox="0 0 48 48"><rect x="14" y="14" width="26" height="28" rx="4" fill="none" stroke="#e9c877" stroke-width="3.5"/><path d="M10 34V10a4 4 0 0 1 4-4h18" fill="none" stroke="#e9c877" stroke-width="3.5" stroke-linecap="round"/></svg>',
  sweep: '<svg viewBox="0 0 48 48" class="ico"><path d="M6 30c8-14 28-14 36 0" fill="none" stroke="#ffd9d2" stroke-width="5" stroke-linecap="round"/><path d="M6 38c8-10 28-10 36 0" fill="none" stroke="#ff7a6a" stroke-width="4" stroke-linecap="round"/></svg>',
  mega: '<svg viewBox="0 0 48 48" class="ico"><path d="M24 3l6 13 14 2-10 10 3 15-13-7-13 7 3-15L4 18l14-2z" fill="#ff5a4a" stroke="#ffd0c0" stroke-width="2.5" stroke-linejoin="round"/></svg>',
  shell: '<svg viewBox="0 0 48 48" class="ico"><path d="M24 6c11 0 18 9 18 20 0 9-8 16-18 16S6 35 6 26C6 15 13 6 24 6z" fill="#3d6b7a" stroke="#cfefff" stroke-width="2.5"/><path d="M24 8v32M12 14l12 26M36 14L24 40" stroke="#cfefff" stroke-width="2" opacity=".7"/></svg>',
  info: '<svg viewBox="0 0 48 48"><circle cx="24" cy="24" r="20" fill="none" stroke="#e9c877" stroke-width="3.5"/><rect x="21.5" y="20" width="5" height="16" rx="2" fill="#e9c877"/><circle cx="24" cy="13" r="3" fill="#e9c877"/></svg>',
  skull: '<svg viewBox="0 0 48 48"><path d="M24 6c-10 0-16 7-16 15 0 5 2 8 5 10v6h22v-6c3-2 5-5 5-10 0-8-6-15-16-15z" fill="#8f8a80"/><circle cx="17" cy="22" r="4" fill="#151a2a"/><circle cx="31" cy="22" r="4" fill="#151a2a"/></svg>',
};
const mStar = on => `<span class="${on ? "" : "off"}">${ICON.star}</span>`;
const mStars = (n, cls = "mini-stars") => `<span class="${cls}">${[0, 1, 2].map(i => mStar(i < n)).join("")}</span>`;
const mPillEl = (el, text, small) => `<span class="pill" style="color:${EL[el].c};border-color:${EL[el].c}88;background:${EL[el].dark}cc"><img src="${mGem(el)}">${text}${small ? ` <small>${small}</small>` : ""}</span>`;
const mTog = on => `<span class="tog${on ? " on" : ""}"></span>`;
const mRow = (label, help, right, cls = "") => `<div class="row ${cls}"><div class="txt"><div class="lbl">${label}</div>${help ? `<div class="help">${help}</div>` : ""}</div>${right}</div>`;
const mToggleRow = (label, help, on, cls = "") => mRow(label, help, mTog(on), (on ? "on " : "off ") + cls);
const mStepRow = (label, help, v) => mRow(label, help, `<span class="step"><i>&minus;</i><b class="num">${v}</b><i>+</i></span>`);
const mFill = (id, html) => { document.getElementById(id).innerHTML = html; };

// #audit: lists text under 28 px, tap targets under 96 px tall, missing images and anything past the frame.
window.addEventListener("load", () => {
  if (!location.hash.includes("audit")) return;
  const out = [];
  for (const el of document.querySelectorAll("body *")) {
    if (el.closest("svg") || el.id === "audit") continue;
    const cs = getComputedStyle(el), r = el.getBoundingClientRect();
    if (cs.display === "none" || cs.visibility === "hidden" || r.width === 0) continue;
    const own = [...el.childNodes].some(n => n.nodeType === 3 && n.textContent.trim());
    if (own && parseFloat(cs.fontSize) < 28) out.push("SMALL " + cs.fontSize + " " + el.textContent.trim().slice(0, 40));
    if (el.matches(".btn,.row,.step i,.choice span,.tap") && r.height < 96) out.push("TAP " + Math.round(r.height) + " " + el.textContent.trim().slice(0, 40));
    if (own && r.bottom > 2400 && !el.closest(".clip")) out.push("PAST " + Math.round(r.bottom) + " " + el.textContent.trim().slice(0, 40));
  }
  for (const im of document.images) if (!im.naturalWidth) out.push("NOIMG " + im.getAttribute("src"));
  const bgs = [...document.querySelectorAll("[style*='url(']")].map(e => e.style.backgroundImage).filter(Boolean);
  const pre = document.createElement("pre"); pre.id = "audit"; pre.textContent = "AUDIT " + out.length + "\n" + out.join("\n") + "\nBG " + bgs.length; document.body.appendChild(pre);
});

// node trace.cjs <dir with heroes.html and heroes-bot.cjs> <trace file>   (env as heroes-bot.cjs: BOSS, LEVEL, RANK, LAB, CON)
// Runs the untouched heroes-bot.cjs in fp mode, prints its normal output, and writes every event of every fight to the trace
// file in the text form ParityMain.cs writes: whole numbers as decimals, other numbers as the hex of their 64 bits.
const fs = require('fs'), vm = require('vm'), path = require('path');
const dir = process.argv[2], out = fs.openSync(process.argv[3], 'w');
const f64 = new Float64Array(1), u64 = new BigUint64Array(f64.buffer);
const num = (v) => (Number.isInteger(v) && Math.abs(v) < 2 ** 53 ? String(v) : ((f64[0] = v), u64[0].toString(16)));
const val = (v) => v === null ? 'null' : typeof v === 'boolean' ? String(v) : typeof v === 'number' ? num(v) : typeof v === 'string' ? v : Array.isArray(v) ? '[' + v.map(num).join(',') + ']' : 'undefined';
let buf = []; const W = (s) => { buf.push(s); if (buf.length > 20000) { fs.writeSync(out, buf.join('\n') + '\n'); buf = []; } };
let cur = null;
const end = () => { if (!cur) return; const g = cur; W('end made=' + g.made + ' dealt=' + num(g.dealt) + ' won=' + g.won + ' over=' + g.over + ' t=' + num(g.t) + ' stage=' + g.stage + ' bosshp=' + num(g.boss.hp) + ' hp=[' + g.team.map((h) => num(h.hp)).join(',') + '] charge=[' + g.team.map((h) => num(h.charge)).join(',') + '] score=' + num(g.score) + ' stars=' + g.stars + ' gems=[' + g.gems.join(',') + ']'); };
const fakeVm = { runInNewContext(code, ctx) {
  vm.runInNewContext(code, ctx); const R = ctx.module.exports, st = R.step;
  R.step = (g, dt) => { st(g, dt); if (g !== cur) { end(); cur = g; W('game seed=' + g.seed); } for (const e of g.ev) W('t=' + e.t + Object.keys(e).filter((k) => k !== 't').map((k) => ' ' + k + '=' + val(e[k])).join('')); };
} };
const EXIT = {}; const lines = [];
const sandbox = { require: (n) => (n === 'vm' ? fakeVm : require(n)), __dirname: dir, console: { log: (s) => lines.push(String(s)) }, module: {},
  process: { argv: ['node', 'heroes-bot.cjs', 'fp'], env: process.env, exit: () => { throw EXIT; } } };
try { vm.runInNewContext(fs.readFileSync(path.join(dir, 'heroes-bot.cjs'), 'utf8'), sandbox); } catch (e) { if (e !== EXIT) throw e; }
end(); fs.writeSync(out, buf.join('\n') + (buf.length ? '\n' : '')); fs.closeSync(out);
process.stdout.write(lines.join('\n') + '\n');

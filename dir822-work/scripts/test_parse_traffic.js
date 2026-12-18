const fs = require('fs');
const app = fs.readFileSync('G:/impl/likej.hub/dir822-work/nexus/app.js', 'utf8');
const start = app.indexOf('function parseConntrack(text) {');
const end = app.indexOf('async function loadTraffic()');
const src = app.slice(start, end);
const parseConntrack = new Function(src + '; return parseConntrack;')();
const raw = fs.readFileSync('G:/impl/likej.hub/dir822-work/extracted/sample_traffic.txt', 'utf8');
const parsed = parseConntrack(raw);
console.log('connections', parsed.length);
for (const c of parsed.slice(0,5)) {
  console.log(c.key, 'tuples', c.tuples.map(t => t.src + '>' + t.dst + ':' + t.bytes).join(' | '));
}
const keys = new Set(parsed.map(c => c.key));
console.log('unique keys', keys.size, 'all tuple bytes numeric', parsed.every(c => c.tuples.every(t => typeof t.bytes === 'number')));

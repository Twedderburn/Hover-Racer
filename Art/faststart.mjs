// node faststart.mjs <folder> : moves each video's index to the front, so it starts before it has all arrived
import { readdirSync, readFileSync, writeFileSync } from 'node:fs';
const dir = process.argv[2];
for (const n of readdirSync(dir).filter((x) => x.endsWith('.mp4'))) {
  const d = readFileSync(`${dir}/${n}`), top = []; for (let o = 0; o < d.length;) { let s = d.readUInt32BE(o); if (s === 1) s = Number(d.readBigUInt64BE(o + 8)); if (s === 0) s = d.length - o; top.push({ k: d.toString('latin1', o + 4, o + 8), b: d.subarray(o, o + s) }); o += s; }
  const i = top.findIndex((x) => x.k === 'moov'), j = top.findIndex((x) => x.k === 'mdat'); if (i < j) { console.log(n, 'ready'); continue; }
  const moov = Buffer.from(top[i].b), add = moov.length;
  const walk = (a, e) => { for (let o = a; o + 8 <= e;) { const s = moov.readUInt32BE(o), k = moov.toString('latin1', o + 4, o + 8); if (['trak', 'mdia', 'minf', 'stbl'].includes(k)) walk(o + 8, o + s); if (k === 'stco') { const c = moov.readUInt32BE(o + 12); for (let q = 0; q < c; q++) moov.writeUInt32BE(moov.readUInt32BE(o + 16 + q * 4) + add, o + 16 + q * 4); } if (k === 'co64') { const c = moov.readUInt32BE(o + 12); for (let q = 0; q < c; q++) moov.writeBigUInt64BE(moov.readBigUInt64BE(o + 16 + q * 8) + BigInt(add), o + 16 + q * 8); } o += s || e; } };
  walk(8, moov.length); const rest = top.filter((_, q) => q !== i).map((x) => x.b); rest.splice(j, 0, moov); writeFileSync(`${dir}/${n}`, Buffer.concat(rest)); console.log(n, 'moved');
}

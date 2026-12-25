// node make_clips.mjs [clip names] : looping web videos from recorded frames, encoded by Chrome (VP9 in WebM).
// Reads Logs/clips.txt (see ClipMaker.cs): output, frames folder, first, count, cross-fade, width, height, kbit/s, half.
import { execSync } from 'node:child_process'; import { readFileSync, writeFileSync, createReadStream } from 'node:fs'; import http from 'node:http';
const root = execSync('npm root -g').toString().trim().replaceAll('\\', '/') + '/puppeteer-core/';
const { default: P } = await import('file:///' + root + JSON.parse(readFileSync(root + 'package.json')).main.replace('./', ''));
const only = process.argv.slice(2), jobs = readFileSync(new URL('../Logs/clips.txt', import.meta.url), 'utf8').split(/\r?\n/).filter((l) => l.trim()).map((l) => { const [out, dir, a, n, f, w, h, k, half] = l.split(',').map((x) => x.trim()); return { out: out.replace('.mp4', '.webm'), dir, first: +a, count: +n, fade: +f, w: +w, h: +h, rate: +k, half: half || '' }; }).filter((j) => !only.length || only.some((o) => j.out.endsWith('\\' + o + '.webm')));
const server = http.createServer((q, r) => { if (q.url === '/') { r.writeHead(200, { 'content-type': 'text/html' }); r.end('<canvas></canvas>'); return; } createReadStream(decodeURIComponent(q.url.slice(1))).on('error', () => r.destroy()).pipe(r); }).listen(0); const port = server.address().port;
const b = await P.launch({ executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe', headless: true, protocolTimeout: 600000 }), page = await b.newPage(); await page.goto(`http://localhost:${port}/`);
const size = (n) => { const o = Buffer.alloc(8); o.writeBigUInt64BE(BigInt(n) | (1n << 56n)); return o; }, el = (id, ...body) => { const d = Buffer.concat(body); return Buffer.concat([Buffer.from(id, 'hex'), size(d.length), d]); }, u = (n) => { let h = n.toString(16); if (h.length % 2) h = '0' + h; return Buffer.from(h, 'hex'); }, str = (s) => Buffer.from(s), f8 = (n) => { const o = Buffer.alloc(8); o.writeDoubleBE(n); return o; };
for (const j of jobs) {
  const t0 = Date.now(), got = await page.evaluate(async (j) => {
    const c = new OffscreenCanvas(j.w, j.h), g = c.getContext('2d'), out = []; g.imageSmoothingQuality = 'high'; let bad = null;
    const enc = new VideoEncoder({ output: (k) => { const d = new Uint8Array(k.byteLength); k.copyTo(d); let s = ''; for (let i = 0; i < d.length; i += 32768) s += String.fromCharCode(...d.subarray(i, i + 32768)); out.push([k.type === 'key', btoa(s)]); }, error: (e) => { bad = e.message; } });
    enc.configure({ codec: 'vp09.00.31.08', width: j.w, height: j.h, bitrate: j.rate * 1000, framerate: 30, latencyMode: 'quality', bitrateMode: 'variable' });
    const load = async (n) => createImageBitmap(await (await fetch('/' + encodeURIComponent(`${j.dir}/${String(n).padStart(4, '0')}.jpg`))).blob()), put = (im, a) => { const h = j.half ? im.height / 2 : im.height; g.globalAlpha = a; g.drawImage(im, 0, j.half === 'bottom' ? h : 0, im.width, h, 0, 0, j.w, j.h); im.close(); };
    for (let i = 0; i < j.count && !bad; i++) { const left = j.count - i, [a, b] = await Promise.all([load(j.first + i), left <= j.fade ? load(j.first - left) : null]); put(a, 1); if (b) put(b, 1 - left / (j.fade + 1)); const v = new VideoFrame(c, { timestamp: Math.round((i * 1e6) / 30), duration: 33333 }); enc.encode(v, { keyFrame: i % (j.fade ? 90 : 96) === 0 }); v.close(); while (enc.encodeQueueSize > 4) await new Promise((r) => setTimeout(r, 2)); }
    await enc.flush(); return bad || out;
  }, j);
  if (typeof got === 'string') { console.log(j.out, 'FAILED', got); continue; }
  const clusters = []; got.forEach(([key, d], i) => { const t = Math.round((i * 1000) / 30); if (key) clusters.push({ t, b: [] }); const q = clusters.at(-1), h = Buffer.alloc(4); h[0] = 0x81; h.writeInt16BE(t - q.t, 1); h[3] = key ? 0x80 : 0; q.b.push(el('a3', h, Buffer.from(d, 'base64'))); });
  const info = el('1549a966', el('2ad7b1', u(1000000)), el('4489', f8((got.length * 1000) / 30)), el('4d80', str('hover')), el('5741', str('hover'))), tracks = el('1654ae6b', el('ae', el('d7', u(1)), el('73c5', u(1)), el('9c', u(0)), el('83', u(1)), el('86', str('V_VP9')), el('23e383', u(33333333)), el('e0', el('b0', u(j.w)), el('ba', u(j.h))))), body = clusters.map((q) => el('1f43b675', el('e7', u(q.t)), ...q.b));
  const cues = (off) => el('1c53bb6b', ...clusters.map((q, i) => el('bb', el('b3', u(q.t)), el('b7', el('f7', u(1)), el('f1', f64(off + body.slice(0, i).reduce((a, x) => a + x.length, 0))))))), f64 = (n) => { const o = Buffer.alloc(8); o.writeBigUInt64BE(BigInt(n)); return o; }, lead = info.length + tracks.length, cue = cues(lead + cues(0).length);
  const file = Buffer.concat([el('1a45dfa3', el('4286', u(1)), el('42f7', u(1)), el('42f2', u(4)), el('42f3', u(8)), el('4282', str('webm')), el('4287', u(4)), el('4285', u(2))), el('18538067', info, tracks, cue, ...body)]);
  writeFileSync(j.out, file); console.log(j.out.split('\\').pop(), Math.round(file.length / 1024) + ' KB', ((Date.now() - t0) / 1000).toFixed(1) + ' s');
}
await b.close(); server.close(); process.exit();

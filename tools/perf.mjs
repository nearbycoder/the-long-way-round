#!/usr/bin/env node
// Frame times of a web build on several pretend machines, one table:   node tools/perf.mjs <build folder or https://...> <out prefix> [--test "<script>"] [--seconds 20] [--only laptop,phone] [--ready "<js>"]
// desktop 1920x1080; laptop 1536x864 with the processor 3 times slower; phone 844x390 at 2.6x pixels, touch, 5 times slower; free = desktop without a frame cap, to see the headroom.
// Only the processor is slowed. The graphics card is this machine's own: a real phone's is far weaker, so read "graphics MB", canvas size and page-code times, not just fps.
import { spawnSync } from 'child_process'; import fs from 'fs'; import path from 'path';
const a = process.argv.slice(2), opt = n => { const i = a.indexOf('--' + n); return i < 0 ? null : a[i + 1]; }; if (a.length < 2) { console.log('node tools/perf.mjs <build or url> <out prefix> [--test script] [--seconds 20] [--only desktop,laptop,phone,free]'); process.exit(2); }
const S = opt('seconds') ?? '20', all = { desktop: ['--size', '1920x1080'], laptop: ['--size', '1536x864', '--cpu', '3'], phone: ['--phone', '--size', '844x390', '--dsf', '2.6', '--cpu', '5'], free: ['--size', '1920x1080', '--free'] }, only = opt('only')?.split(',') ?? Object.keys(all), rows = []; let bad = 0;
for (const n of only) {
  const out = `${a[1]}_${n}`, r = spawnSync('node', [new URL('./webtest.mjs', import.meta.url).pathname, a[0], out, ...all[n], ...(opt('test') ? ['--test', opt('test')] : ['--at', S]), ...(opt('ready') ? ['--ready', opt('ready')] : []), '--warm', '5'], { encoding: 'utf8' }); let j; try { j = JSON.parse(fs.readFileSync(path.resolve(out + '.json'))); } catch { console.log(n + ' failed\n' + r.stdout + r.stderr); bad = 1; continue; }
  const v = j.visits[0], f = v.frames; rows.push({ machine: n, canvas: v.canvas, fps: f.fps, 'gap p95': f.gap95, 'gap p99': f.gap99, 'code p50': f.code50, 'code p95': f.code95, 'graphics MB': v.graphicsMB, 'heap MB': v.wasmHeapMB, 'first frame s': f.first, 'download MB': v.downloadedMB, errors: j.errors.length }); if (j.errors.length) bad = 1;
}
console.table(rows); fs.writeFileSync(a[1] + '_perf.json', JSON.stringify(rows, null, 1)); process.exit(bad);

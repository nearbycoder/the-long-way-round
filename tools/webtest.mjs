#!/usr/bin/env node
// Plays a web build, or a live address, in a private headless Chrome with the real GPU: times it, photographs it, checks it.
//   node tools/webtest.mjs <build folder or https://...> <out prefix> [options]
//   node tools/webtest.mjs build/web shots/web --test "until ready; click 0.5 0.6; wait 2; shot start; state; quit" --reload
// Looks    --size 1920x1080   --dsf 1 (pixel ratio)   --phone (touch and a phone's name)   --turn 12 (seconds at which the phone is turned)
// Pictures --at 5,10,20 (seconds)            Every "shot name" in a --test script makes <prefix>_name.png too
// Input    --keys 8:Enter,9:KeyW:1.5  second:code:seconds held          --click 6:0.5:0.6   mouse, at fractions of the window
//          --tap 6:0.5:0.6:0.3  finger        --drag 7:0.2:0.7:0.6:0.7:1.5  second:x:y:x2:y2:seconds (finger with --phone, else mouse)
//          --pad 8:0:0.2,14:a0=1:3   pretend Xbox pad: second:button:seconds, or second:a<axis>=<value>:seconds (0 A, 1 B, 9 Start, 12-15 d-pad)
// Network  --mbps 20 --latency 40 --cpu 4 (slow the processor)   --sub my-game/play (serve below a folder, as Pages does)
// Page     --test "<autopilot script>"   --query "a=1&b=2"   --free (no frame cap)   --hush (sound waits for a touch)   --mask s3tc,bptc   --nogl
//          --hide 10:3 (tab hidden for 3 s)   --lose 12 (WebGL context lost and given back)
// Saves    --reload (visit again, same storage; must keep what was stored)   --then "<script for the second visit>"   --saved (list the storage)
// Limits   --timeout 180   --warm 2 (seconds ignored before frame times count)   --allow "text,text" (console errors that are fine)   --ready "<js that is true once the game runs>" (the kit's games tell it themselves)
//          --after   all the times above count from the moment the game runs, not from opening the page: use it on a busy machine or a slow line
// Writes <prefix>.json (everything) and <prefix>.log (console). Exit 0 if there were no errors, 1 if there were, 2 if a script never finished, 3 if the GPU was not real.
import fs from 'fs'; import path from 'path'; import { execSync } from 'child_process'; import { chrome, serve, sleep, PHONE_UA, GPU, isSoft, TEXTURES, mask } from './chrome.mjs';
const argv = process.argv.slice(2), opt = n => { const i = argv.indexOf('--' + n); return i < 0 ? null : (argv[i + 1] ?? ''); }, has = n => argv.includes('--' + n);
if (argv.length < 2) { console.log(fs.readFileSync(new URL(import.meta.url), 'utf8').split('\n').filter(l => l.startsWith('//')).map(l => l.slice(3)).join('\n')); process.exit(2); }
const src = argv[0], out = path.resolve(argv[1]), phone = has('phone'), [W, H] = (opt('size') ?? (phone ? '844x390' : '1920x1080')).split('x').map(Number), dsf = +(opt('dsf') ?? (phone ? 2 : 1)), LIMIT = +(opt('timeout') ?? 180), WARM = +(opt('warm') ?? 2);
fs.mkdirSync(path.dirname(out), { recursive: true });
const list = n => (opt(n) ?? '').split(',').filter(Boolean).map(k => k.split(':')), srv = /^https?:/.test(src) ? null : await serve(src, opt('sub') ?? ''), base = srv?.url ?? src;
const C = await chrome({ width: W, height: H, free: has('free'), hush: has('hush') }), { send, js } = C;
const logs = [], errors = [], shots = [], tests = []; let t0 = Date.now(), visit = 1, got = 0, done = null; const now = () => (Date.now() - t0) / 1000, allow = (opt('allow') ?? '').split(',').filter(Boolean).concat('favicon.ico');
const pending = new Set(), log = (kind, text) => { logs.push(`${visit} ${now().toFixed(2).padStart(7)} ${kind}: ${text.slice(0, 4000)}`); if (/error|exception|assert/i.test(kind) && !allow.some(a => text.includes(a))) errors.push(`${kind}: ${text.slice(0, 600)}`); };
const snap = async name => { const f = `${out}${visit > 1 ? '_again' : ''}_${name}.png`; const p = C.shot(f).then(ok => { if (ok) { shots.push(f); console.log(`${now().toFixed(1)} s picture ${f}`); } }); pending.add(p); await p; pending.delete(p); };
C.on('Runtime.consoleAPICalled', d => {
  const t = d.args.map(a => a.value ?? a.description ?? '').join(' '); log(d.type, t);
  const m = /^TEST (\w+) ?(.*)/s.exec(t); if (!m) return;
  if (m[1] === 'shot') { snap(m[2].trim().split('\n')[0]); } else if (m[1] === 'report') { try { tests.push(JSON.parse(m[2].split('\n')[0])); } catch (e) { errors.push('unreadable test report: ' + e); } } else if (m[1] === 'done') done = m[2].split('\n')[0]; else console.log(`${now().toFixed(1)} s ${t.split('\n')[0].slice(0, 400)}`);
});
C.on('Runtime.exceptionThrown', d => log('EXCEPTION', d.exceptionDetails.exception?.description ?? d.exceptionDetails.text));
C.on('Log.entryAdded', d => log('browser ' + d.entry.level, d.entry.text + ' ' + (d.entry.url ?? '')));
C.on('Network.loadingFinished', d => got += d.encodedDataLength);
C.on('Network.loadingFailed', d => { if (!d.canceled) log('network', d.errorText); });
C.on('Inspector.targetCrashed', () => log('EXCEPTION', 'the page crashed'));
C.on('Page.javascriptDialogOpening', d => { log('dialog', d.message); send('Page.handleJavaScriptDialog', { accept: true }); });
const size = (w, h) => send('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: dsf, mobile: phone, screenOrientation: { type: w > h ? 'landscapePrimary' : 'portraitPrimary', angle: w > h ? 90 : 0 } });
await size(W, H); if (phone) { await send('Network.setUserAgentOverride', { userAgent: PHONE_UA, platform: 'Android' }); await send('Emulation.setTouchEmulationEnabled', { enabled: true, maxTouchPoints: 5 }); }
if (opt('mbps')) await send('Network.emulateNetworkConditions', { offline: false, latency: +(opt('latency') ?? 40), downloadThroughput: +opt('mbps') * 125000, uploadThroughput: 1e6 });
if (opt('cpu')) await send('Emulation.setCPUThrottlingRate', { rate: +opt('cpu') });
if (has('nogl')) await C.early('HTMLCanvasElement.prototype.getContext=function(){return null}'); if (opt('mask')) await C.early(mask(opt('mask')));
await C.early(TEXTURES);
// One long-lived reference to the game's context, for --lose, and frame times: gap between frames and how long the page's own code ran in each.
await C.early(`(()=>{const g=HTMLCanvasElement.prototype.getContext;HTMLCanvasElement.prototype.getContext=function(t,...a){const c=g.call(this,t,...a);if(c&&/webgl/.test(t)&&this.isConnected)window.__gl=c;return c};
const F=window.__f={gap:[],run:[],at:[]},real=window.requestAnimationFrame.bind(window);let last=0,cur=0;window.requestAnimationFrame=cb=>real(t=>{const a=performance.now();cb(t);const b=performance.now();if(!window.__gl)return;if(t!==cur){if(last){F.gap.push(t-last);F.run.push(0);F.at.push(t)}last=cur=t}if(F.run.length)F.run[F.run.length-1]+=b-a})})()`);
if (opt('pad')) await C.early(`(()=>{const plan=${JSON.stringify(list('pad'))},t0=performance.now(),first=Math.min(...plan.map(p=>+p[0]));let told=false;const look=()=>{const t=(performance.now()-t0)/1000,b=Array.from({length:17},()=>({pressed:false,touched:false,value:0})),a=[0,0,0,0];for(const[s,k,d]of plan)if(t>=+s&&t<+s+ +(d??.15)){if(k[0]==='a'){const[i,v]=k.slice(1).split('=');a[+i]=+v}else b[+k]={pressed:true,touched:true,value:1}}return{id:'Xbox 360 Controller (XInput STANDARD GAMEPAD)',index:0,connected:true,mapping:'standard',timestamp:performance.now(),axes:a,buttons:b,vibrationActuator:null}};
navigator.getGamepads=()=>told?[look(),null,null,null]:[null,null,null,null];setInterval(()=>{if(!told&&(performance.now()-t0)/1000>first-1){told=true;const e=new Event('gamepadconnected');Object.defineProperty(e,'gamepad',{value:look()});window.dispatchEvent(e)}},100)})()`);
const mouse = (type, x, y, buttons = 0) => send('Input.dispatchMouseEvent', { type, x, y, button: type === 'mouseMoved' ? 'none' : 'left', buttons, clickCount: 1 }), finger = (type, x, y) => send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x, y, id: 1 }] });
const KEY = c => ({ code: c, key: /^Key/.test(c) ? c[3].toLowerCase() : /^Digit/.test(c) ? c[5] : c === 'Space' ? ' ' : c, windowsVirtualKeyCode: /^Key|^Digit/.test(c) ? c.charCodeAt(c.length - 1) : { Enter: 13, Escape: 27, Space: 32, Tab: 9, ArrowLeft: 37, ArrowUp: 38, ArrowRight: 39, ArrowDown: 40, ShiftLeft: 16, Backspace: 8 }[c] ?? 0 });
function plan() {
  const P = []; const add = (t, f) => P.push([+t, f]);
  for (const [s, c, d] of list('keys')) add(s, async () => { await send('Input.dispatchKeyEvent', { type: 'keyDown', ...KEY(c) }); await sleep((d ?? .12) * 1000); await send('Input.dispatchKeyEvent', { type: 'keyUp', ...KEY(c) }); });
  for (const [s, x, y, d] of list('click')) add(s, async () => { await mouse('mouseMoved', x * W, y * H); await sleep(60); await mouse('mousePressed', x * W, y * H, 1); await sleep((d ?? .1) * 1000); await mouse('mouseReleased', x * W, y * H); });
  for (const [s, x, y, d] of list('tap')) add(s, async () => { await finger('touchStart', x * W, y * H); await sleep((d ?? .1) * 1000); await finger('touchEnd'); });
  for (const [s, x, y, x2, y2, d] of list('drag')) add(s, async () => { const D = +(d ?? 1), n = Math.max(4, Math.round(D * 40)), at = i => [(+x + (x2 - x) * i / n) * W, (+y + (y2 - y) * i / n) * H]; if (!phone) await mouse('mouseMoved', ...at(0)); await (phone ? finger('touchStart', ...at(0)) : mouse('mousePressed', ...at(0), 1)); for (let i = 1; i <= n; i++) { await sleep(D * 1000 / n); await (phone ? finger('touchMove', ...at(i)) : mouse('mouseMoved', ...at(i), 1)); } await (phone ? finger('touchEnd') : mouse('mouseReleased', ...at(n))); });
  if (opt('turn')) add(opt('turn'), () => size(H, W));
  if (opt('hide')) { const [s, d] = opt('hide').split(':'); add(s, () => js(`(()=>{Object.defineProperty(document,'hidden',{value:true,configurable:true});Object.defineProperty(document,'visibilityState',{value:'hidden',configurable:true});document.dispatchEvent(new Event('visibilitychange'));window.dispatchEvent(new Event('blur'));setTimeout(()=>{delete document.hidden;delete document.visibilityState;document.dispatchEvent(new Event('visibilitychange'));window.dispatchEvent(new Event('focus'))},${(d ?? 3) * 1000})})()`)); }
  if (opt('lose')) add(opt('lose'), () => js(`(()=>{const x=window.__gl&&__gl.getExtension('WEBGL_lose_context');if(!x)return;x.loseContext();setTimeout(()=>x.restoreContext(),800)})()`));
  return P;
}
const STAT = `(()=>{const q=(a,p)=>{a=[...a].sort((x,y)=>x-y);return a.length?+a[Math.min(a.length-1,Math.floor(a.length*p))].toFixed(2):0},F=window.__f,from=(F.at[0]??0)+${WARM * 1000},k=F.at.findIndex(t=>t>=from),g=k<0?[]:F.gap.slice(k),r=k<0?[]:F.run.slice(k),s=g.reduce((a,b)=>a+b,0);return{frames:g.length,fps:s?+(1000*g.length/s).toFixed(1):0,gap50:q(g,.5),gap95:q(g,.95),gap99:q(g,.99),worst:q(g,1),late:g.filter(x=>x>20).length,code50:q(r,.5),code95:q(r,.95),code99:q(r,.99),first:F.at[0]?+(F.at[0]/1000).toFixed(2):null}})()`;
const STORE = `(async()=>{const o={};for(const d of await indexedDB.databases()){const db=await new Promise((r,j)=>{const q=indexedDB.open(d.name);q.onsuccess=()=>r(q.result);q.onerror=j});for(const st of db.objectStoreNames){const S=db.transaction(st).objectStore(st),ks=await new Promise(r=>{const q=S.getAllKeys();q.onsuccess=()=>r(q.result)}),vs=await new Promise(r=>{const q=S.getAll();q.onsuccess=()=>r(q.result)});ks.forEach((k,i)=>{const c=vs[i]&&vs[i].contents;if(c)o[d.name+' '+k]=[c.length,new TextDecoder().decode(c).replace(/[^ -~]+/g,' ').slice(0,300)]})}db.close()}for(let i=0;i<localStorage.length;i++){const k=localStorage.key(i);o['localStorage '+k]=[localStorage[k].length,localStorage[k].slice(0,300)]}return o})()`;
async function go(script, at) {
  done = null; got = 0; const q = [opt('query'), script && 'test=' + encodeURIComponent(script)].filter(Boolean).join('&'), url = base + (q ? (base.includes('?') ? '&' : '?') + q : '');
  t0 = Date.now(); await send('Page.navigate', { url }); const P = plan(); for (const s of at) P.push([s, () => snap(s)]); P.sort((a, b) => a[0] - b[0]); const end = (P.at(-1)?.[0] ?? 0) + (P.length ? 1.5 : 0), running = [];
  let ready = null, i = 0, timedOut = false; const late = has('after');
  for (; ;) {
    const t = now(), u = late ? (ready === null ? -1 : t - ready) : t; while (i < P.length && P[i][0] <= u) running.push(Promise.resolve(P[i++][1]()).catch(e => log('tool', '' + e)));
    if (ready === null && await js(`!!(window.__kitTest&&__kitTest.ready||(${opt('ready') || 'false'}))`) === true) { ready = +t.toFixed(2); console.log(`${ready} s ready`); }
    if (script ? done !== null && i >= P.length : u > end) break; if (t > LIMIT) { timedOut = !!script || late; console.log(`stopped after ${LIMIT} s`); break; } await sleep(40);
  }
  await Promise.race([Promise.all(running), sleep(5000)]); await Promise.race([Promise.all([...pending]), sleep(10000)]);
  const m = Object.fromEntries((await send('Performance.enable'), await send('Performance.getMetrics')).metrics.map(x => [x.name, x.value]));
  const rss = {}; for (const l of execSync('ps -eo rss= -o args=', { maxBuffer: 1 << 26 }).toString().split('\n')) if (l.includes(C.prof)) { const k = /--type=(\S+)/.exec(l)?.[1] ?? 'browser'; if (/renderer|gpu/.test(k)) rss[k] = (rss[k] ?? 0) + (parseInt(l) / 1024 | 0); }
  if (ready === null && (late || has('ready'))) errors.push(`the game never got going in ${now().toFixed(0)} s`);
  const r = { visit, url, ready, seconds: +now().toFixed(1), downloadedMB: +(got / 1048576).toFixed(1), gpu: await js(GPU), frames: await js(STAT), canvas: await js(`(()=>{const c=document.querySelector('canvas');return c?c.width+'x'+c.height:null})()`), wasmHeapMB: await js('window.__kitTest?.heap?.()??null'), jsHeapMB: +(m.JSHeapUsedSize / 1048576).toFixed(1), texturesMB: await js(`Object.fromEntries(Object.entries(window.__tex??{}).map(([k,v])=>[k,+(v/1048576).toFixed(1)]).filter(x=>x[1]>.5).sort((a,b)=>b[1]-a[1]))`), processMB: rss, result: done, timedOut, stored: await js(STORE) };
  r.graphicsMB = +Object.values(r.texturesMB ?? {}).reduce((a, b) => a + b, 0).toFixed(1); return r;
}
const visits = []; const at = (opt('at') ?? (opt('test') ? '' : '10')).split(',').filter(Boolean).map(Number); visits.push(await go(opt('test'), at));
if (has('reload') || has('then')) { await sleep(1500); visits[0].stored = await js(STORE); visit = 2; await send('Page.navigate', { url: 'about:blank' }); await sleep(300); const v = await go(opt('then') ?? opt('test'), at); visits.push(v); const lost = Object.keys(visits[0].stored ?? {}).filter(k => !(k in (v.stored ?? {}))); if (lost.length) errors.push('storage lost on reload: ' + lost.join(', ')); else console.log(`storage kept: ${Object.keys(v.stored ?? {}).length} entries`); }
for (const v of visits) { const f = v.frames ?? {}; console.log(`visit ${v.visit}: ready ${v.ready ?? '?'} s, downloaded ${v.downloadedMB} MB, canvas ${v.canvas}, ${f.fps} fps over ${f.frames} frames (gap p50 ${f.gap50} p95 ${f.gap95} p99 ${f.gap99} worst ${f.worst} ms, late ${f.late}; page code p50 ${f.code50} p95 ${f.code95} ms)`); console.log(`  memory: graphics ${v.graphicsMB} MB asked for, wasm heap ${v.wasmHeapMB ?? '?'} MB, js ${v.jsHeapMB} MB, processes ${JSON.stringify(v.processMB)}\n  gpu ${v.gpu}${v.result ? '\n  script: ' + v.result : ''}`); if (has('saved')) for (const [k, [n, s]] of Object.entries(v.stored ?? {})) console.log(`  stored ${k} (${n} bytes) ${s}`); }
if (srv?.outside.length) errors.push('asked for files outside its folder: ' + [...new Set(srv.outside)].join(', ')); if (srv?.missing.length) errors.push(...[...new Set(srv.missing)].filter(m => !allow.some(a => m.includes(a))).map(m => 'missing file ' + m));
for (const t of tests) if (t.ok === false) errors.push(`the game's own report says it failed: ${t.errors} errors, ${t.failed?.join('; ')}`);
const soft = isSoft(visits[0].gpu), slow = visits.some(v => v.timedOut), uniq = [...new Set(errors)]; fs.writeFileSync(out + '.log', logs.join('\n')); fs.writeFileSync(out + '.json', JSON.stringify({ src, size: `${W}x${H}`, dsf, phone, ok: !uniq.length && !slow, errors: uniq, visits, tests, shots }, null, 1));
console.log(`${uniq.length} different errors in ${logs.length} console lines`); for (const e of uniq.slice(0, 20)) console.log('  ' + e.split('\n').slice(0, 4).join('\n    ')); if (soft) console.log('NOT THE REAL GPU: frame times mean nothing (try ANGLE=gl)');
await C.close(); srv?.close(); process.exit(slow ? 2 : uniq.length ? 1 : soft ? 3 : 0);

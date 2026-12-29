// A private headless Chrome with the real GPU, driven over the DevTools protocol. Used by webtest, perf and sitecheck. No packages needed (Node 22 or newer).
import http from 'http'; import fs from 'fs'; import os from 'os'; import path from 'path'; import { spawn } from 'child_process';
export const sleep = ms => new Promise(r => setTimeout(r, ms));
const TYPES = { '.html': 'text/html; charset=utf-8', '.js': 'application/javascript', '.mjs': 'application/javascript', '.css': 'text/css', '.json': 'application/json', '.webmanifest': 'application/manifest+json', '.wasm': 'application/wasm', '.woff2': 'font/woff2', '.png': 'image/png', '.jpg': 'image/jpeg', '.jpeg': 'image/jpeg', '.webp': 'image/webp', '.avif': 'image/avif', '.svg': 'image/svg+xml', '.ico': 'image/x-icon', '.mp4': 'video/mp4', '.webm': 'video/webm', '.m4a': 'audio/mp4', '.ogg': 'audio/ogg', '.mp3': 'audio/mpeg', '.txt': 'text/plain' };

/** Serves a folder as GitHub Pages does: below a subfolder, with ranges, without any special compression headers. */
export function serve(dir, sub = '') {
  dir = path.resolve(dir); sub = '/' + (sub ? sub.replace(/^\/|\/$/g, '') + '/' : '');
  const S = { sent: 0, outside: [], missing: [] };
  return new Promise(ok => {
    const srv = http.createServer((q, r) => {
      const u = decodeURIComponent(q.url.split('?')[0]);
      if (!u.startsWith(sub)) { S.outside.push(u); r.writeHead(404); return r.end(); }
      let p = path.join(dir, u.slice(sub.length)); if (fs.existsSync(p) && fs.statSync(p).isDirectory()) p = path.join(p, 'index.html');
      if (!path.resolve(p).startsWith(dir) || !fs.existsSync(p)) { S.missing.push(u); r.writeHead(404); return r.end(); }
      const n = fs.statSync(p).size, h = { 'Content-Type': TYPES[path.extname(p)] || 'application/octet-stream', 'Accept-Ranges': 'bytes' }, m = /bytes=(\d+)-(\d*)/.exec(q.headers.range ?? '');
      if (m) { const a = +m[1], z = m[2] ? Math.min(+m[2], n - 1) : n - 1; S.sent += z - a + 1; r.writeHead(206, { ...h, 'Content-Range': `bytes ${a}-${z}/${n}`, 'Content-Length': z - a + 1 }); fs.createReadStream(p, { start: a, end: z }).pipe(r); }
      else { S.sent += n; r.writeHead(200, { ...h, 'Content-Length': n }); if (q.method === 'HEAD') r.end(); else fs.createReadStream(p).pipe(r); }
    }).listen(0, '127.0.0.1', () => { S.url = `http://127.0.0.1:${srv.address().port}${sub}`; S.close = () => { srv.closeAllConnections?.(); srv.close(); }; ok(S); });
  });
}

/** opts: width, height, hush (keep the autoplay rule), free (no frame cap), sound (do not mute), angle (vulkan or gl) */
export async function chrome(o = {}) {
  const prof = fs.mkdtempSync(path.join(process.env.XDG_RUNTIME_DIR && 0 ? process.env.XDG_RUNTIME_DIR : os.tmpdir(), 'kit-chrome-'));
  const mac = process.platform === 'darwin', angle = o.angle ?? process.env.ANGLE ?? (mac ? 'metal' : 'vulkan');
  // headless=new + ANGLE on Vulkan gives the real GPU with no display at all; ANGLE=gl is the fallback (EGL).
  const flags = ['--headless=new', '--no-first-run', '--no-default-browser-check', '--disable-background-networking', '--disable-component-update', '--disable-sync', '--disable-backgrounding-occluded-windows', '--disable-renderer-backgrounding', '--ignore-gpu-blocklist', '--enable-gpu', '--password-store=basic',
    ...(mac ? ['--use-mock-keychain', '--use-angle=' + angle] : angle === 'gl' ? ['--use-gl=angle', '--use-angle=gl-egl'] : ['--use-angle=vulkan', '--enable-features=Vulkan']), ...(o.sound ? [] : ['--mute-audio']), ...(o.hush ? [] : ['--autoplay-policy=no-user-gesture-required']), ...(o.free ? ['--disable-frame-rate-limit', '--disable-gpu-vsync'] : []),
    `--user-data-dir=${prof}`, '--remote-debugging-port=0', `--window-size=${o.width ?? 1280},${o.height ?? 720}`];
  const env = { ...process.env }; delete env.WAYLAND_DISPLAY; delete env.DISPLAY;
  const bin = process.env.CHROME ?? ['/usr/bin/google-chrome-stable', '/usr/bin/chromium', '/opt/google/chrome/chrome', '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'].find(fs.existsSync), ch = spawn(bin, [...flags, 'about:blank'], { stdio: 'ignore', env, detached: true });
  let port; for (let i = 0; i < 150 && !port; i++) { await sleep(100); try { port = +fs.readFileSync(path.join(prof, 'DevToolsActivePort'), 'utf8').split('\n')[0]; } catch { } }
  if (!port) throw new Error('Chrome did not start');
  let tgt; for (let i = 0; i < 100 && !tgt; i++) { try { tgt = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(t => t.type === 'page'); } catch { } if (!tgt) await sleep(100); }
  const ws = new WebSocket(tgt.webSocketDebuggerUrl); await new Promise(r => ws.onopen = r);
  let id = 0; const wait = new Map(), on = {}, C = {
    prof, on: (m, f) => (on[m] ??= []).push(f),
    send: (method, params = {}) => new Promise(r => { wait.set(++id, r); ws.send(JSON.stringify({ id, method, params })); }),
    js: async e => { const r = await C.send('Runtime.evaluate', { expression: e, returnByValue: true, awaitPromise: true }); if (r.exceptionDetails) return { error: r.exceptionDetails.exception?.description ?? r.exceptionDetails.text }; return r.result?.value; },
    shot: async (file, p = {}) => { const r = await C.send('Page.captureScreenshot', { format: file.endsWith('.jpg') ? 'jpeg' : 'png', ...p }); if (r.data) fs.writeFileSync(file, Buffer.from(r.data, 'base64')); return !!r.data; },
    early: source => C.send('Page.addScriptToEvaluateOnNewDocument', { source }),
    close: async () => { try { ws.close(); } catch { } try { process.kill(-ch.pid, 'SIGTERM'); } catch { } await sleep(500); try { process.kill(-ch.pid, 'SIGKILL'); } catch { } for (let i = 0; i < 10; i++) try { fs.rmSync(prof, { recursive: true, force: true }); break; } catch { await sleep(200); } }
  };
  ws.onmessage = m => { const d = JSON.parse(m.data); if (d.id) { wait.get(d.id)?.(d.error ? { error: d.error } : d.result); wait.delete(d.id); } else for (const f of on[d.method] ?? []) f(d.params); };
  for (const d of ['Runtime', 'Log', 'Page', 'Network']) await C.send(d + '.enable');
  return C;
}
export const PHONE_UA = 'Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36';
export const GPU = `(()=>{try{const g=document.createElement('canvas').getContext('webgl2'),e=g.getExtension('WEBGL_debug_renderer_info');return g.getParameter(e.UNMASKED_RENDERER_WEBGL)}catch(e){return 'no WebGL 2: '+e}})()`;
export const isSoft = s => /swiftshader|llvmpipe|softpipe|no WebGL/i.test(s ?? '');
/** Counts every texture and render buffer the page asks for, by format, in window.__tex (bytes). */
export const TEXTURES = `(()=>{const P=WebGL2RenderingContext.prototype,own=new WeakMap(),T=window.__tex={},B=[[4,4],[5,4],[5,5],[6,5],[6,6],[8,5],[8,6],[8,8],[10,5],[10,6],[10,8],[10,10],[12,10],[12,12]];
const K={0x8058:['RGBA8',4],0x8C43:['RGBA8',4],0x1908:['RGBA8',4],0x8051:['RGB8',4],0x8C41:['RGB8',4],0x1907:['RGB8',4],0x822B:['RG8',2],0x8229:['R8',1],0x1903:['R8',1],0x881A:['RGBA16F',8],0x8C3A:['R11G11B10F',4],0x822F:['RG16F',4],0x822D:['R16F',2],0x8814:['RGBA32F',16],0x822E:['R32F',4],0x83F0:['DXT1',.5],0x83F1:['DXT1',.5],0x8C4C:['DXT1',.5],0x8C4D:['DXT1',.5],0x83F3:['DXT5',1],0x8C4F:['DXT5',1],0x8E8C:['BC7',1],0x8E8D:['BC7',1],0x8DBD:['BC5',1],0x88F0:['depth',4],0x8CAD:['depth',8],0x81A6:['depth',4],0x81A5:['depth',2],0x8CAC:['depth',4]};
const kind=f=>{if(K[f])return K[f];for(const b of [0x93B0,0x93D0])if(f>=b&&f<b+14){const[x,y]=B[f-b];return['ASTC'+x+'x'+y,16/(x*y)]}return['0x'+f.toString(16),4]};
const cube=t=>t===0x8513||(t>=0x8515&&t<=0x851A),cur=(g,t)=>g.getParameter(t===0x8D41?0x8CA7:cube(t)?0x8514:t===0x8C1A?0x8C1D:t===0x806F?0x806A:0x8069);
const add=(g,t,key,f,n)=>{const o=cur(g,t);if(!o)return;let m=own.get(o);if(!m)own.set(o,m=new Map());const w=m.get(key),k=(t===0x8D41?'buffer ':'')+kind(f)[0];if(w)T[w[0]]-=w[1];n*=kind(f)[1];m.set(key,[k,n]);T[k]=(T[k]||0)+n};
const area=(w,h,l,d)=>{let n=0;for(let i=0;i<l;i++)n+=Math.max(1,w>>i)*Math.max(1,h>>i)*(d||1);return n},wrap=(n,fn)=>{const r=P[n];P[n]=function(...a){try{fn(this,a)}catch(e){console.warn('tally '+n+' '+e)}return r.apply(this,a)}};
wrap('texStorage2D',(g,[t,l,f,w,h])=>add(g,t,'all',f,area(w,h,l)*(cube(t)?6:1)));wrap('texStorage3D',(g,[t,l,f,w,h,d])=>add(g,t,'all',f,area(w,h,l,d)));wrap('texImage2D',(g,a)=>{if(a.length>6)add(g,a[0],a[0]+'.'+a[1],a[2],a[3]*a[4])});wrap('compressedTexImage2D',(g,a)=>add(g,a[0],a[0]+'.'+a[1],a[2],a[3]*a[4]));
wrap('renderbufferStorage',(g,[t,f,w,h])=>add(g,t,'all',f,w*h));wrap('renderbufferStorageMultisample',(g,[t,s,f,w,h])=>add(g,t,'all',f,w*h*Math.max(1,s)));for(const n of ['deleteTexture','deleteRenderbuffer'])wrap(n,(g,[o])=>{const m=o&&own.get(o);if(m)for(const[k,v]of m.values())T[k]-=v;own.delete(o)})})()`;
/** Hides WebGL extensions by name, to be a phone's chip or an old laptop's. */
export const mask = list => `(()=>{const no=new RegExp(${JSON.stringify(list.split(',').join('|'))});for(const C of [WebGL2RenderingContext,WebGLRenderingContext]){const g=C.prototype.getExtension,l=C.prototype.getSupportedExtensions;C.prototype.getExtension=function(n){return no.test(n)?null:g.call(this,n)};C.prototype.getSupportedExtensions=function(){return l.call(this).filter(n=>!no.test(n))}}})()`;

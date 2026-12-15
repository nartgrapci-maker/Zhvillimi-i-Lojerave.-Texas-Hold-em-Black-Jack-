// The soak test (Assets/Scripts/View3D/Game3D.DevSoak.cs) in a real browser: serves the diagnostic build on this computer only,
// opens it in headless Chrome, prints the [soak] lines and exits with 0 (PASS) or 1 (FAIL).
//   1. Unity: Demo > Ndërto për shfletues (diagnostikë)      -> Builds/WebGLDiag (the public build ignores ?devsoak)
//   2. node tools/soak-web.mjs [log file]                    needs Node 22+ and Chrome; CHROME=<path> if it is installed elsewhere
import http from 'node:http';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawn } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const build = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../Builds/WebGLDiag');
const logFile = process.argv[2];
const maxMinutes = 60;
const sleep = ms => new Promise(r => setTimeout(r, ms));
if (!fs.existsSync(path.join(build, 'index.html'))) { console.error('No build in ' + build); process.exit(1); }

const server = http.createServer((req, res) => {
  const f = path.join(build, decodeURIComponent(req.url.split('?')[0]).replace(/\/$/, '/index.html'));
  if (!f.startsWith(build + path.sep) || !fs.existsSync(f)) { res.writeHead(404); res.end(); return; }
  const type = { '.html': 'text/html', '.js': 'application/javascript' }[path.extname(f)] || 'application/octet-stream';
  res.writeHead(200, { 'Content-Type': type, 'Cache-Control': 'no-store' });
  fs.createReadStream(f).pipe(res);
});
await new Promise(r => server.listen(0, '127.0.0.1', r));

const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'soak-chrome-'));       // a fresh browser: no cache, no saved tour
const chrome = spawn(process.env.CHROME || 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  ['--headless=new', '--remote-debugging-port=0', '--window-size=1280,757', '--no-first-run', '--user-data-dir=' + profile, 'about:blank']);
chrome.on('error', e => { console.error('Chrome did not start: ' + e.message); process.exit(1); });

function finish(ok) {
  server.close();
  chrome.once('exit', () => { try { fs.rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 300 }); } catch { } process.exit(ok ? 0 : 1); });
  chrome.kill();
}

const portFile = path.join(profile, 'DevToolsActivePort');
for (let i = 0; i < 60 && !fs.existsSync(portFile); i++) await sleep(500);
const port = fs.readFileSync(portFile, 'utf8').split('\n')[0];
const page = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(t => t.type === 'page');
const ws = new WebSocket(page.webSocketDebuggerUrl);
await new Promise(r => ws.onopen = r);
let id = 0;
const send = (method, params = {}) => ws.send(JSON.stringify({ id: ++id, method, params }));
ws.onmessage = e => {
  const m = JSON.parse(e.data);
  let text = null;
  if (m.method === 'Runtime.consoleAPICalled') text = m.params.args.map(a => a.value ?? a.description ?? '').join(' ');
  if (m.method === 'Runtime.exceptionThrown') text = '[exception] ' + (m.params.exceptionDetails.exception?.description ?? m.params.exceptionDetails.text);
  if (m.method === 'Inspector.targetCrashed') { console.log('FAIL: the tab crashed (out of memory?)'); finish(false); }
  if (text === null || /Collider' doesn't exist|variant FOG_LINEAR/.test(text)) return;      // known, harmless, hundreds of thousands of lines
  if (logFile) fs.appendFileSync(logFile, text + '\n');
  if (text.includes('[soak]') || text.startsWith('[exception]')) console.log(text.split('\n')[0]);
  if (text.includes('[soak] DONE')) finish(text.includes('DONE PASS'));
};
send('Runtime.enable'); send('Inspector.enable'); send('Page.enable');
send('Page.navigate', { url: `http://127.0.0.1:${server.address().port}/?devsoak` });
setTimeout(() => { console.log(`FAIL: not finished after ${maxMinutes} minutes`); finish(false); }, maxMinutes * 60000);

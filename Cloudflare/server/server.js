// Serve only the generated website and this game's two-guard WebSocket API.
// Run on loopback by default. Optional exact PUBLIC_ORIGIN is for TLS proxies.
import http from 'node:http';
import { realpathSync, createReadStream, statSync } from 'node:fs';
import { pipeline } from 'node:stream/promises';
import { resolve, sep } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { WebSocketServer } from 'ws';
import { Relay, MAX_PACKET } from './relay.js';
import { assetHeaders, assetPath, cacheHeaders, checkOrigin, HEALTH, unchanged } from './assets.js';
import packs from './packs.json' with { type: 'json' };

const defaultRoot = fileURLToPath(new URL('../public/', import.meta.url));
const reply = (res, status, body, type = 'text/plain; charset=utf-8') => {
  res.writeHead(status, { 'Content-Type': type, 'Cache-Control': 'no-store' });
  res.end(body);
};

function publicFile(root, uri) {
  const file = realpathSync(resolve(root, '.' + uri));
  if (!file.startsWith(root + sep)) return null;
  const stat = statSync(file);
  return stat.isFile() ? { file, size: stat.size } : null;
}

async function* concatenate(files) {
  for (const source of files) yield* createReadStream(source.file);
}

async function serve(req, res, root) {
  if (req.method !== 'GET' && req.method !== 'HEAD') return reply(res, 405, 'GET or HEAD required');
  const path = assetPath(new URL(req.url, 'http://localhost'));
  if (!path) return reply(res, 400, 'Invalid path');
  if (path === '/ws') return reply(res, 426, 'Upgrade to WebSocket');
  if (path === '/api/health') return reply(res, 200, HEALTH, 'application/json');
  if (path.startsWith('/api/')) return reply(res, 404, 'Not found');
  const pack = Object.hasOwn(packs, path) ? packs[path] : null;
  const sources = (pack ? pack.parts : [path]).map(p => publicFile(root, p));
  if (sources.some(s => !s)) return reply(res, 404, 'Not found');
  const size = sources.reduce((sum, s) => sum + s.size, 0);
  if (pack && size !== pack.bytes) return reply(res, 503, 'Build incomplete');
  if (pack && unchanged(req.headers['if-none-match'], pack)) {
    res.writeHead(304, cacheHeaders(pack));
    return res.end();
  }
  res.writeHead(200, assetHeaders(path, size, pack));
  if (req.method === 'HEAD') return res.end();
  await pipeline(concatenate(sources), res);
}

export function createServer({ host = '127.0.0.1', webRoot = defaultRoot, publicOrigin = '' } = {}) {
  const root = realpathSync(webRoot);
  const local = ['127.0.0.1', '::1', 'localhost'].includes(host);
  const pinned = publicOrigin && new URL(publicOrigin);
  if (pinned && (pinned.origin !== publicOrigin || pinned.protocol !== 'https:'))
    throw new Error('PUBLIC_ORIGIN must be an exact HTTPS origin, without a path.');
  if (!local && !pinned) throw new Error('Non-loopback binding needs PUBLIC_ORIGIN and a TLS reverse proxy.');
  const relay = new Relay({ maxRooms: 48 });
  const server = http.createServer((req, res) => {
    serve(req, res, root).catch(err => {
      if (res.headersSent) return res.destroy();
      if (err.code === 'ENOENT' || err.code === 'ENOTDIR') return reply(res, 404, 'Not found');
      if (err.code === 'ERR_INVALID_URL') return reply(res, 400, 'Invalid URL');
      console.error('Unable to read the requested build asset:', err.code ?? err.name);
      reply(res, 500, 'Cannot load game file');
    });
  });
  const websocket = new WebSocketServer({ noServer: true, perMessageDeflate: false, maxPayload: MAX_PACKET });
  server.on('upgrade', (req, socket, head) => {
    const reject = status => socket.end('HTTP/1.1 ' + status + '\r\nConnection: close\r\nContent-Length: 0\r\n\r\n');
    if (req.url !== '/ws') return reject('404 Not Found');
    let url;
    try { url = pinned || new URL('http://' + req.headers.host); }
    catch { return reject('400 Bad Request'); }
    if (!pinned && !['127.0.0.1', '[::1]', 'localhost'].includes(url.hostname)) return reject('403 Forbidden');
    if (!checkOrigin(req.headers.origin, url, local && !pinned)) return reject('403 Forbidden');
    if (!relay.canAccept()) return reject('503 Service Unavailable');
    websocket.handleUpgrade(req, socket, head, ws => {
      if (!relay.attach(ws, req.socket.remoteAddress ?? 'local')) return;
      ws.on('message', (frame, binary) => relay.receive(ws, binary ? null : frame.toString('utf8')));
      ws.on('close', () => relay.disconnect(ws));
      ws.on('error', () => { relay.disconnect(ws, 'CONNECTION_LOST'); ws.terminate(); });
    });
  });
  const timer = setInterval(() => relay.tick(), 1000);
  timer.unref();
  server.on('close', () => clearInterval(timer));
  function shutdown() {
    clearInterval(timer);
    for (const ws of websocket.clients) ws.terminate();
    websocket.close();
    server.close();
  }
  return { server, shutdown };
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
  const port = Number(process.env.PORT || 8080);
  const host = process.env.HOST || '127.0.0.1';
  const { server, shutdown } = createServer({
    host, webRoot: process.env.WEB_ROOT || defaultRoot, publicOrigin: process.env.PUBLIC_ORIGIN
  });
  server.listen(port, host, () => {
    console.log('Twin Wings • HTTP + /ws ready on ' + host + ':' + server.address().port);
  });
  process.once('SIGINT', shutdown);
  process.once('SIGTERM', shutdown);
}

// The opt-in trusted Wi-Fi launcher reuses this exact static/packed asset policy.
export { serve as serveGameAssets };

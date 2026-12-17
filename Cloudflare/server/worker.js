import { DurableObject } from 'cloudflare:workers';
import { Relay } from './relay.js';
import { assetHeaders, assetPath, cacheHeaders, checkOrigin, HEALTH, unchanged } from './assets.js';
import packs from './packs.json';

function reply(status, body, type = 'text/plain; charset=utf-8') {
  return new Response(body, { status, headers: { 'Content-Type': type, 'Cache-Control': 'no-store' } });
}

/**
 * The browser connects before it has a code. One small rendezvous instance
 * serializes seat assignment, privately routing only to the paired socket.
 * Standard WebSockets keep it alive during play. No game data is persisted;
 * the clock runs only while sockets or a 30-second reservation exist.
 */
export class GuardPosts extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env);
    this.relay = new Relay();
    this.timer = null;
  }

  runHeartbeat() {
    if (this.timer || (!this.relay.clients.size && !this.relay.rooms.size)) return;
    this.timer = setTimeout(() => {
      this.timer = null;
      this.relay.tick();
      this.runHeartbeat();
    }, 1000);
  }

  fetch(request) {
    if (!this.relay.canAccept()) return reply(503, 'All guard posts are occupied');
    const [client, server] = Object.values(new WebSocketPair());
    server.accept();
    this.relay.attach(server, request.headers.get('CF-Connecting-IP') || 'dev');
    const closed = () => {
      this.relay.disconnect(server);
      if (!this.relay.clients.size && !this.relay.rooms.size) {
        clearTimeout(this.timer);
        this.timer = null;
      }
    };
    server.addEventListener('message', ({ data }) => this.relay.receive(server, data));
    server.addEventListener('close', closed);
    server.addEventListener('error', closed);
    this.runHeartbeat();
    return new Response(null, { status: 101, webSocket: client });
  }
}

async function packedResponse(request, env, path, pack) {
  if (unchanged(request.headers.get('If-None-Match'), pack))
    return new Response(null, { status: 304, headers: cacheHeaders(pack) });
  const headers = assetHeaders(path, pack.bytes, pack);
  // These are gzip/Brotli bytes as emitted by Unity, not a second HTTP
  // compression pass. Stream one piece at a time with backpressure.
  const init = { headers, encodeBody: 'manual' };
  if (request.method === 'HEAD') return new Response(null, init);
  const part = name => env.ASSETS.fetch(new URL(name, request.url), { headers: { 'Accept-Encoding': 'identity' } });
  const first = await part(pack.parts[0]);
  if (!first.ok || !first.body) return reply(503, 'Missing build data');
  const { readable, writable } = new FixedLengthStream(pack.bytes);
  async function assemble() {
    for (const [index, name] of pack.parts.entries()) {
      const source = index === 0 ? first : await part(name);
      if (!source.ok || !source.body) throw new Error('Missing build piece');
      await source.body.pipeTo(writable, { preventClose: index + 1 < pack.parts.length });
    }
  }
  assemble().catch(err => writable.abort(err));
  return new Response(readable, init);
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    if (request.method !== 'GET' && request.method !== 'HEAD') return reply(405, 'GET or HEAD required');
    if (url.pathname === '/api/health') return reply(200, HEALTH, 'application/json');
    if (url.pathname === '/ws') {
      if (request.method !== 'GET' || request.headers.get('Upgrade')?.toLowerCase() !== 'websocket')
        return reply(426, 'Upgrade to WebSocket');
      if (url.search || !checkOrigin(request.headers.get('Origin'), url)) return reply(403, 'Same-origin socket required');
      if (url.protocol !== 'https:' && !['localhost', '127.0.0.1', '[::1]'].includes(url.hostname))
        return reply(403, 'Secure socket required');
      return env.POSTS.getByName('twin-wings-v1').fetch(request);
    }
    const path = assetPath(url);
    if (path && Object.hasOwn(packs, path)) return packedResponse(request, env, path, packs[path]);
    return reply(404, 'Not found');
  }
};

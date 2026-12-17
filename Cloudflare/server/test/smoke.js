// Same host/guest transcripts run against both the actual Node ws adapter
// and Wrangler's local Durable Object runtime. No public site is contacted.
import assert from 'node:assert/strict';
import http from 'node:http';
import { createHash } from 'node:crypto';
import { once } from 'node:events';
import WebSocket from 'ws';
import { assetHeaders } from '../assets.js';
import { ROOM_BUILD } from '../relay.js';
import packs from '../packs.json' with { type: 'json' };

export function stamped(type, fields = {}) {
  const checkIn = type === 'CREATE_ROOM' || type === 'JOIN_ROOM' || type === 'RESUME_SHIFT';
  return checkIn ? { type, build: ROOM_BUILD, lobbyBuild: ROOM_BUILD, ...fields } : { type, ...fields };
}

function guardURL(origin) {
  const url = new URL(origin);
  assert.ok(url.protocol === 'http:' && ['127.0.0.1', 'localhost', '[::1]'].includes(url.hostname),
    'Run against a local test instance only');
  return 'ws://' + url.host + '/ws';
}

export async function open(origin, clients) {
  const ws = new WebSocket(guardURL(origin), { origin });
  const inbox = [];
  let next = null;
  const client = {
    ws,
    write(data) { ws.send(typeof data === 'string' ? data : JSON.stringify(data)); },
    send(type, fields = {}) { this.write(stamped(type, fields)); },
    relay(payload) { this.send('RELAY', { payload }); },
    async read(type, reason, deadline = 5000) {
      assert.equal(next, null, 'One outstanding read per guard');
      const msg = inbox.length ? inbox.shift() : await new Promise((resolve, reject) => {
        const timer = setTimeout(() => { next = null; reject(new Error('Timeout waiting for ' + type)); }, deadline);
        next = value => { clearTimeout(timer); next = null; resolve(value); };
      });
      assert.equal(msg.type, type, JSON.stringify(msg));
      if (reason) assert.equal(msg.reason, reason);
      return msg;
    }
  };
  clients.push(ws);
  ws.on('message', raw => {
    const msg = JSON.parse(String(raw));
    if (msg.type === 'PING') client.send('PONG');
    if (client.onPacket) return client.onPacket(msg);
    if (next) next(msg);
    else inbox.push(msg);
  });
  await once(ws, 'open');
  return client;
}

export async function verifyAssets(origin) {
  guardURL(origin);
  const response = await fetch(origin + '/api/health');
  assert.equal(response.status, 200);
  assert.equal((await response.json()).protocol, 1);
  assert.equal((await fetch(origin + '/ws')).status, 426);
  assert.equal((await fetch(origin + '/api/missing')).status, 404);
  for (const [path, pack] of Object.entries(packs)) {
    const url = new URL(origin);
    url.pathname = path;
    const expected = assetHeaders(path, pack.bytes);
    const result = await new Promise((resolve, reject) => {
      http.get(url, { headers: { 'Accept-Encoding': 'gzip, br' } }, resolve).on('error', reject);
    });
    assert.equal(result.statusCode, 200, path);
    assert.equal(result.headers['content-type'].split(';')[0], expected['Content-Type'].split(';')[0], path);
    assert.equal(result.headers['content-encoding'], expected['Content-Encoding'], path);
    const digest = createHash('sha256');
    let bytes = 0;
    for await (const block of result) { bytes += block.length; digest.update(block); }
    assert.equal(bytes, pack.bytes, path);
    assert.equal(digest.digest('hex'), pack.sha256, path);
    const head = await fetch(url, { method: 'HEAD' });
    assert.equal(head.status, 200);
    assert.equal(head.headers.get('content-type').split(';')[0], expected['Content-Type'].split(';')[0]);
    const tag = head.headers.get('etag');
    assert.ok(tag && tag.includes(pack.sha256), path + ' revalidation tag');
    const cached = await fetch(url, { headers: { 'If-None-Match': tag } });
    assert.equal(cached.status, 304, path + ' unchanged build');
    console.log('Verified', path, bytes, 'bytes from', pack.parts.length, 'part(s), plus 304 revalidation');
  }
}

export async function pair(host, guest) {
  host.send('CREATE_ROOM');
  const { code, role } = await host.read('ROOM_CREATED');
  assert.equal(role, 'host');
  assert.match(code, /^[A-HJ-NP-Z2-9]{4}$/);
  guest.send('JOIN_ROOM', { code: code.toLowerCase() });
  const [a, b] = await Promise.all([host.read('ROOM_READY'), guest.read('ROOM_READY')]);
  assert.deepEqual(a, { type:'ROOM_READY', code, seed: a.seed, role:'host', build:ROOM_BUILD });
  assert.deepEqual(b, { ...a, role:'guest' });
  assert.ok(Number.isInteger(a.seed) && a.seed > 0 && a.seed <= 2147483647);
  return a;
}

export async function start(host, guest, seed) {
  host.send('CLIENT_READY', { seed });
  host.send('START_SHIFT');
  await host.read('WAITING_READY');
  guest.send('CLIENT_READY', { seed });
  const started = { type: 'START_SHIFT', seed };
  assert.deepEqual(await host.read('START_SHIFT'), started);
  assert.deepEqual(await guest.read('START_SHIFT'), started);
}

const P = { type:'P', seq:1, x:1.125, y:0, z:-7, yaw:180, pitch:22, flags:34 };
const G = { type:'G', seq:1, x:-5, y:4, z:30.52, yaw:-30, state:4, target:1, speed:4.5 };
const A = { type:'A', seq:1, actionType:'digit', targetId:2, extra:1 };
const E = { type:'E', rev:1, data:JSON.stringify({ installed:1, trapped:[false, true], seconds:44.5 }) };

export async function verifyRelay(origin) {
  const sockets = [];
  try {
    const wrongOrigin = new WebSocket(guardURL(origin), { origin:'http://localhost:1' });
    await assert.rejects(once(wrongOrigin, 'open'), /403/);
    const [host, guest, spare, partner] = await Promise.all(Array.from({ length:4 }, () => open(origin, sockets)));
    spare.write('{');
    await spare.read('ERROR', 'BAD_JSON');
    spare.send('JOIN_ROOM', { code:'O0I1' });
    await spare.read('ERROR', 'INVALID_CODE');
    const { code, seed } = await pair(host, guest);
    spare.send('JOIN_ROOM', { code });
    await spare.read('ERROR', 'ROOM_FULL');
    guest.send('START_SHIFT');
    await guest.read('ERROR', 'HOST_ONLY');
    guest.send('CLIENT_READY', { seed: 0 });
    await guest.read('ERROR', 'SEED_MISMATCH');
    host.relay(P);
    await host.read('ERROR', 'NOT_STARTED');
    await start(host, guest, seed);
    const other = await pair(spare, partner);
    assert.notEqual(other.code, code);
    await start(spare, partner, other.seed);
    // The second pair must only see their own packets. A leak fails the next read.
    for (const [a, b, p] of [[host,guest,G],[guest,host,A],[host,guest,E],[guest,host,P],
                              [host,guest,P],[spare,partner,{ ...P, x:11.75 }],[partner,spare,{ ...P, z:55 }]]) {
      a.relay(p);
      assert.deepEqual(await b.read('RELAY'), { type:'RELAY', payload:p });
    }
    for (const [sender, p, reason] of [[guest,G,'HOST_ONLY'],[guest,E,'HOST_ONLY'],[host,A,'GUEST_ONLY'],
        [host,E,'STALE_PACKET'],[guest,A,'STALE_PACKET'],[guest,{ ...P, seq:2, pitch:150 },'BAD_PACKET'],
        [guest,{ ...A, seq:2, actionType:'invalid' },'BAD_PACKET'],
        [host,{ ...E, rev:2, data:'not JSON' },'BAD_PACKET']]) {
      sender.relay(p);
      await sender.read('ERROR', reason);
    }
    guest.send('REMATCH');
    await guest.read('ERROR', 'HOST_ONLY');
    host.send('REMATCH');
    const a = await host.read('ROOM_READY');
    assert.equal(a.code, code);
    assert.notEqual(a.seed, seed);
    assert.deepEqual(await guest.read('ROOM_READY'), { ...a, role:'guest' });
    await start(host, guest, a.seed);
    host.relay(E);
    assert.deepEqual((await guest.read('RELAY')).payload, E);
    guest.ws.close();
    await host.read('PEER_DISCONNECTED');
    host.send('JOIN_ROOM', { code });
    await host.read('ERROR', 'ROOM_NOT_FOUND');
    host.send('CREATE_ROOM');
    const again = await host.read('ROOM_CREATED');
    assert.equal(again.role, 'host');
    spare.send('LEAVE_ROOM');
    await spare.read('ROOM_LEFT');
    await partner.read('PEER_DISCONNECTED');
    partner.send('JOIN_ROOM', { code:again.code });
    await partner.read('ROOM_READY');
    await host.read('ROOM_READY');
    host.ws.close();
    await partner.read('PEER_DISCONNECTED');
  } finally {
    for (const ws of sockets) ws.close();
  }
}

export async function verifyHeartbeat(origin) {
  const sockets = [];
  try {
    const player = await open(origin, sockets);
    player.send('PING');
    await player.read('PONG');
    const start = Date.now();
    await player.read('PING', null, 20_000);
    const first = Date.now();
    await player.read('PING', null, 20_000);
    const second = Date.now();
    assert.ok(second - first > 13500 && second - first < 18000, 'Heartbeat interval');
    player.send('CREATE_ROOM');
    await player.read('ROOM_CREATED');
    console.log('Two heartbeats; interval', second - first, 'ms, first after', first - start, 'ms');
  } finally {
    for (const ws of sockets) ws.close();
  }
}

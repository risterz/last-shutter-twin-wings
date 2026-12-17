import { test } from 'node:test';
import { once } from 'node:events';
import assert from 'node:assert/strict';
import { createServer } from '../server.js';
import { Relay, HEARTBEAT_MS } from '../relay.js';
import { verifyAssets, verifyRelay, verifyHeartbeat, stamped } from './smoke.js';
import { verifyBuilds } from './versions.js';

test('Node ws: incompatible windows cannot reserve, pair or resume a shift', async t => {
  const { server, shutdown } = createServer();
  t.after(shutdown);
  server.listen(0, '127.0.0.1');
  await once(server, 'listening');
  await verifyBuilds('http://127.0.0.1:' + server.address().port);
});

test('Node ws: HTTP, two simultaneous private shifts and role/lifecycle boundaries', async t => {
  const { server, shutdown } = createServer();
  t.after(shutdown);
  server.listen(0, '127.0.0.1');
  await once(server, 'listening');
  const origin = 'http://127.0.0.1:' + server.address().port;
  await verifyAssets(origin);
  await verifyRelay(origin);
});

test('Node ws: two actual heartbeat intervals keep the session usable', { timeout: 45_000 }, async t => {
  const { server, shutdown } = createServer();
  t.after(shutdown);
  server.listen(0, '127.0.0.1');
  await once(server, 'listening');
  await verifyHeartbeat('http://127.0.0.1:' + server.address().port);
});

test('Clock boundaries: stale peer evicted, responsive partner released, abandoned rooms reclaimed', () => {
  let now = 0;
  const relay = new Relay({ now: () => now, maxRooms: 1 });
  function connect() {
    const ws = { readyState:1, messages:[],
      send(s) { this.messages.push(JSON.parse(s)); },
      close(code) { this.closed = code; this.readyState = 3; },
      sendToServer(type, extra = {}) { relay.receive(this, JSON.stringify(stamped(type, extra))); }
    };
    relay.attach(ws, 'loopback');
    return ws;
  }
  const host = connect(), guest = connect(), extra = connect();
  host.sendToServer('CREATE_ROOM');
  guest.sendToServer('JOIN_ROOM', { code:host.messages[0].code });
  extra.sendToServer('CREATE_ROOM');
  assert.equal(extra.messages.at(-1).reason, 'SERVER_BUSY');
  for (let i = 0; i < 5; i++) {
    now += HEARTBEAT_MS;
    host.sendToServer('PONG');
    relay.tick();
  }
  assert.equal(guest.closed, 4000);
  assert.equal(relay.rooms.size, 0);
  assert.equal(relay.clients.size, 1);
  assert.ok(host.messages.some(m => m.type === 'PEER_DISCONNECTED'));
  host.sendToServer('CREATE_ROOM');
  now += 600_000;
  host.sendToServer('PONG');
  relay.tick();
  assert.equal(host.closed, 4001);
  assert.equal(relay.rooms.size, 0);
  assert.equal(relay.clients.size, 0);
  assert.equal(relay.addresses.size, 0);
});

// Optional real-time local transport exercise, not a gameplay simulation.
// Use a running Wrangler or Node instance on this computer, never a live site.
import assert from 'node:assert/strict';
import { setTimeout as delay } from 'node:timers/promises';
import { open, pair, start } from './smoke.js';

const duration = Number(process.argv[2] || 900);
assert.ok(Number.isInteger(duration) && duration >= 10 && duration <= 3600, 'Use 10 to 3600 seconds');
const origin = process.env.TEST_ORIGIN || 'http://127.0.0.1:8787';
const sockets = [];
const waiting = new Map();
const latency = [];
const last = { host:{}, guest:{} };
const zeros = () => ({P:0, G:0, A:0, E:0});
const sent = zeros(), received = zeros();
let pings = 0;

function key(role, packet) { return role + ':' + packet.type + ':' + (packet.seq ?? packet.rev); }

function send(sender, destination, packet) {
  waiting.set(key(destination, packet), performance.now());
  sent[packet.type]++;
  sender.relay(packet);
}

function receiver(role) {
  return message => {
    if (message.type === 'PING') { pings++; return; }
    assert.equal(message.type, 'RELAY', JSON.stringify(message));
    const p = message.payload;
    const id = key(role, p);
    assert.ok(waiting.has(id), 'Unexpected or duplicate relay: ' + id);
    latency.push(performance.now() - waiting.get(id));
    waiting.delete(id);
    const seq = p.seq ?? p.rev;
    assert.equal(seq, (last[role][p.type] || 0) + 1, 'Per-type ordering');
    last[role][p.type] = seq;
    received[p.type]++;
  };
}

let host, guest;
try {
  [host, guest] = await Promise.all([open(origin, sockets), open(origin, sockets)]);
  const { seed } = await pair(host, guest);
  await start(host, guest, seed);
  host.onPacket = receiver('host');
  guest.onPacket = receiver('guest');
  const begin = performance.now();
  let action = 0, event = 0;
  for (let i = 1; i <= duration * 15; i++) {
    const due = begin + i * (1000 / 15);
    await delay(Math.max(0, due - performance.now()));
    const x = Math.sin(i / 100) * 11;
    const z = 15 + 22 * Math.cos(i / 100);
    const player = { type:'P', seq:i, x, y:0, z, yaw:(i * 2) % 360, pitch:2, flags:2 };
    send(host, 'guest', player);
    send(guest, 'host', { ...player, x:-x, flags:3 });
    send(host, 'guest', { type:'G', seq:i, x:x - 3, y:0, z:z + 4,
                          yaw:player.yaw, state:2, target:i % 2, speed:1.625 });
    if (i % 5 === 0) {
      const state = { seed, clock:i/15, down:0, step:1, fuses:3, memos:7, rescues:2,
        pingX:x, pingY:0, pingZ:z, gate:false, breach:false, installed:false };
      // Match the approximate payload weight of a complete Unity snapshot.
      for (let j = 0; j < 47; j++) state['sample' + j] = 0.1 * j;
      send(host, 'guest', { type:'E', rev:++event, data: JSON.stringify(state) });
    }
    if (i % 30 === 0) send(guest, 'host', { type:'A', seq:++action, actionType:'ping', targetId:-1, extra:0 });
    assert.ok(waiting.size < 250, 'More than five seconds of traffic buffered');
    if (i % 900 === 0) console.log('Elapsed', i/15, 'seconds;', latency.length, 'delivered');
  }
  for (let i = 0; i < 100 && waiting.size; i++) await delay(20);
  assert.deepEqual(sent, received);
  assert.equal(waiting.size, 0);
  assert.ok(pings >= 2 * (Math.floor(duration / 15) - 1), 'Missing heartbeats');
  // The remaining peer should be notified when the host intentionally leaves.
  // Keep validating every relay and heartbeat until the socket closes.
  let departure = null;
  const onTraffic = guest.onPacket;
  guest.onPacket = msg => {
    if (msg.type !== 'PEER_DISCONNECTED') return onTraffic(msg);
    assert.equal(departure, null, 'Duplicate departure');
    departure = msg;
  };
  host.ws.close(1000, 'Soak complete');
  for (let i = 0; i < 250 && !departure; i++) await delay(20);
  assert.deepEqual(departure, { type:'PEER_DISCONNECTED', reason:'LEFT' });
  latency.sort((a,b) => a-b);
  console.log(JSON.stringify({ duration, sent, received, packets:latency.length, pings, departure:departure.reason,
    elapsedMs:Math.round(performance.now()-begin), localP95Ms:+latency[Math.floor(latency.length * .95)].toFixed(2) }));
} finally {
  if (host) host.onPacket = null;
  if (guest) guest.onPacket = null;
  for (const ws of sockets) ws.close();
}

// Same loopback lifecycle on the Node host and a local Worker Durable Object.
import assert from 'node:assert/strict';
import { ROOM_BUILD } from '../relay.js';
import { open } from './smoke.js';

const stale = ROOM_BUILD - 1;
async function refused(client, packet) {
  client.write(packet); // preserve the actual older envelope, without helper stamps
  const error = await client.read('ERROR', 'BUILD_MISMATCH');
  assert.match(error.message, /Reload both tabs/i);
}

export async function verifyBuilds(origin) {
  const sockets = [];
  try {
    const [host, guest, old] = await Promise.all([0, 1, 2].map(() => open(origin, sockets)));
    await refused(old, { type: 'CHECK_BUILD', lobbyBuild: stale });
    for (const c of [host, guest]) {
      c.send('CHECK_BUILD', { lobbyBuild: ROOM_BUILD });
      assert.deepEqual(await c.read('BUILD_OK'), { type: 'BUILD_OK', build: ROOM_BUILD });
    }
    // v5 has no recovery flag, v6 has the flag but no revision. Also verify
    // independently cached player / page combinations, in both directions.
    const staleCopies = [{}, { resume: true },
      { build: ROOM_BUILD }, { lobbyBuild: ROOM_BUILD },
      { build: stale, lobbyBuild: ROOM_BUILD }, { build: ROOM_BUILD, lobbyBuild: stale },
      { build: ROOM_BUILD + 1, lobbyBuild: ROOM_BUILD + 1 }];
    for (const fields of staleCopies) await refused(old, { type: 'CREATE_ROOM', ...fields });
    host.send('CREATE_ROOM', { resume: true });
    const { code, build } = await host.read('ROOM_CREATED');
    assert.equal(build, ROOM_BUILD);
    for (const fields of staleCopies) await refused(old, { type: 'JOIN_ROOM', code, ...fields });
    // Neither a phantom roster nor a readiness event can reach the live host.
    host.send('PING');
    await host.read('PONG');
    guest.send('JOIN_ROOM', { code, resume: true });
    const a = await host.read('ROOM_READY'), b = await guest.read('ROOM_READY');
    assert.deepEqual(b, { ...a, role: 'guest' });
    assert.equal(a.build, ROOM_BUILD);
    const { seed } = a;
    host.send('CLIENT_READY', { seed });
    guest.send('CLIENT_READY', { seed });
    guest.send('PING');
    await guest.read('PONG');
    host.send('START_SHIFT', { seed });
    assert.equal((await host.read('START_SHIFT')).seed, seed);
    const { ticket } = await guest.read('START_SHIFT');
    assert.ok(typeof ticket === 'string' && ticket.length === 32);
    guest.ws.terminate();
    await host.read('SHIFT_HOLD');
    // Incompatible clients must not consume an otherwise valid reservation.
    for (const fields of [{}, { build: stale, lobbyBuild: ROOM_BUILD }, { build: ROOM_BUILD, lobbyBuild: stale }])
      await refused(old, { type: 'RESUME_SHIFT', code, seed, ticket, ...fields });
    const retry = await open(origin, sockets);
    retry.send('RESUME_SHIFT', { code, seed, ticket });
    const sync = await host.read('SHIFT_SYNC');
    assert.equal(sync.seed, seed);
    assert.deepEqual(await retry.read('SHIFT_SYNC'), sync);
    // Complete a real recovery before ending this test, not just a reservation.
    const pose = { type:'P', seq:1, x:1, y:0, z:0, yaw:1, pitch:0, flags:0 };
    host.relay(pose);
    retry.relay(pose);
    host.relay({ type:'E', rev:1, data:JSON.stringify({ seed, pingKind:4, fuses:3 }) });
    assert.equal((await host.read('RELAY')).payload.type, 'P');
    assert.equal((await retry.read('RELAY')).payload.type, 'P');
    assert.equal((await retry.read('RELAY')).payload.type, 'E');
    for (const c of [host, retry]) c.send('SYNC_READY', { seed, generation:sync.generation });
    for (const c of [host, retry]) assert.equal((await c.read('SHIFT_RESUMED')).seed, seed);
    retry.send('LEAVE_ROOM');
    await retry.read('ROOM_LEFT');
    await host.read('PEER_DISCONNECTED', 'LEFT');
  } finally {
    for (const ws of sockets) ws.close();
  }
}

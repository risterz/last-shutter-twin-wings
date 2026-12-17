// Run the same projected-profile scenarios on Node and Wrangler.
import assert from 'node:assert/strict';
import { open, start } from './smoke.js';

export async function verifyProfiles(origin) {
  const sockets = [];
  try {
    const [host, guest, outsider, legacy] = await Promise.all(
      Array.from({ length:4 }, () => open(origin, sockets))
    );
    const initial = { name:"Élodie D'Souza", character:'female', endingCount:3 };
    const guard = { name:'阿明 22', character:'male', endingCount:1 };
    const renamed = { name:'Noor-Zahra', character:'male', endingCount:3 };
    const guestRenamed = { name:'Guard 2', character:'female', endingCount:1 };
    const project = profile => profile && { endingCount:0, ...profile };
    const profileFrame = (host, guest = null) => ({
      type:'ROOM_PROFILES', host:project(host), guest:project(guest)
    });
    async function expect(client, h, g = null) {
      assert.deepEqual(await client.read('ROOM_PROFILES'), profileFrame(h,g));
    }
    async function both(h, g) { await Promise.all([expect(host,h,g), expect(guest,h,g)]); }

    host.send('CREATE_ROOM', { profile:{ name:"  E\u0005\u0301lodie  D'Souza\u0007\u202e  ", character:'female', endingCount:3 } });
    const { code } = await host.read('ROOM_CREATED');
    await expect(host,initial);
    outsider.send('CREATE_ROOM', { profile:{ name:'X'.repeat(40), character:'female' } });
    const other = (await outsider.read('ROOM_CREATED')).code;
    assert.notEqual(other, code);
    await expect(outsider, { name:'X'.repeat(24), character:'female' });

    guest.send('JOIN_ROOM', { code, profile:{ name:'阿\u0000明   22', character:'male', endingCount:1 } });
    const a = await host.read('ROOM_READY');
    assert.deepEqual(await guest.read('ROOM_READY'), { ...a, role:'guest' });
    await both(initial,guard);

    host.send('SET_PROFILE', renamed);
    await both(renamed,guard);
    guest.send('SET_PROFILE', { name:' \u202e <> \u0001 ', character:'female', endingCount:1 });
    await both(renamed,guestRenamed);
    host.send('SET_PROFILE',renamed);
    await expect(host,renamed,guestRenamed); // Accepted same-value saves still acknowledge the sender.
    guest.send('PING');
    await guest.read('PONG');
    outsider.send('PING');
    await outsider.read('PONG'); // Profile changes in another room must not be in its inbox.
    outsider.send('SET_PROFILE', { name:'Private Guard', character:'female', endingCount:'2' });
    await expect(outsider, { name:'Private Guard', character:'female', endingCount:0 });
    host.send('PING');
    await host.read('PONG');

    guest.send('SET_PROFILE', { name:'Incorrect enum', character:'robot' });
    await guest.read('ERROR','BAD_PROFILE');
    guest.send('SET_PROFILE', { name:'Changing someone else', character:'male', role:'host' });
    await guest.read('ERROR','BAD_PROFILE');
    guest.send('SET_PROFILE', { name:'Too many edits', character:'male' });
    await guest.read('ERROR','PROFILE_RATE_LIMIT');

    guest.send('START_SHIFT');
    await guest.read('ERROR','HOST_ONLY');
    await start(host, guest, a.seed);
    host.send('SET_PROFILE', { name:'Locked mid-shift', character:'female' });
    await host.read('ERROR','PROFILE_LOCKED');
    guest.send('PING');
    await guest.read('PONG');

    host.send('REMATCH');
    const b = await host.read('ROOM_READY');
    assert.equal(b.code, code);
    assert.notEqual(b.seed, a.seed);
    assert.deepEqual(await guest.read('ROOM_READY'), { ...b, role:'guest' });
    await both(renamed,guestRenamed);
    host.send('SET_PROFILE', { name:'𝔘'.repeat(30), character:'female', endingCount:3 });
    await both({ name:'𝔘'.repeat(24), character:'female', endingCount:3 },guestRenamed);
    await start(host, guest, b.seed);

    guest.ws.close(1000,'Profile test refresh');
    await host.read('PEER_DISCONNECTED');
    const reconnected = await open(origin, sockets);
    reconnected.send('JOIN_ROOM', { code, profile:guard });
    await reconnected.read('ERROR','ROOM_NOT_FOUND');
    host.send('CREATE_ROOM');
    const newCode = (await host.read('ROOM_CREATED')).code;
    await expect(host,{ name:'𝔘'.repeat(24), character:'female', endingCount:3 });
    reconnected.send('JOIN_ROOM', { code:newCode, profile:guard });
    const c = await host.read('ROOM_READY');
    assert.deepEqual(await reconnected.read('ROOM_READY'), { ...c, role:'guest' });
    const carried = { name:'𝔘'.repeat(24), character:'female', endingCount:3 };
    await Promise.all([expect(host,carried,guard), expect(reconnected,carried,guard)]);
    reconnected.send('SET_PROFILE', { ...guard, endingCount:3 });
    await Promise.all([expect(host,carried,{ ...guard, endingCount:3 }),
                       expect(reconnected,carried,{ ...guard, endingCount:3 })]);

    legacy.send('JOIN_ROOM', { code:other });
    await legacy.read('ROOM_READY');
    await outsider.read('ROOM_READY');
    const privateGuard = { name:'Private Guard', character:'female' };
    await expect(outsider,privateGuard,{ ...guestRenamed, endingCount:0 });
    legacy.send('PING');
    await legacy.read('PONG'); // Legacy socket did not opt into a roster frame.
    legacy.send('SET_PROFILE', { name:'Now Opted In', character:'male' });
    await Promise.all([expect(legacy,privateGuard,{ name:'Now Opted In', character:'male' }),
                       expect(outsider,privateGuard,{ name:'Now Opted In', character:'male' })]);
    outsider.send('LEAVE_ROOM');
    await outsider.read('ROOM_LEFT');
    await legacy.read('PEER_DISCONNECTED');
  } finally {
    for (const ws of sockets) ws.close();
  }
}

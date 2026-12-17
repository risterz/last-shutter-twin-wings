// Exercise the two real same-origin transports with only loopback guard posts.
// No application traces include either seat's reconnect capability.
import assert from 'node:assert/strict';
import { open } from './smoke.js';

const player = (seq, x) => ({ type:'P',seq,x,y:0,z:26,yaw:179,pitch:1,flags:2 });
const ghost = seq => ({ type:'G',seq,x:-6,y:4,z:30,yaw:-30,state:4,target:1,speed:3.5 });
const ping = (seq,extra) => ({type:'A',seq,actionType:'ping',targetId:-1,extra});

export async function verifyRecovery(origin) {
  const sockets = [];
  try {
    let [host,guest,other] = await Promise.all([0,1,2].map(() => open(origin,sockets)));
    const profiles = { host:{name:'Hana',character:'female',endingCount:1},guest:{name:'Imran',character:'male',endingCount:3} };
    host.send('CREATE_ROOM',{resume:true,profile:profiles.host});
    const { code } = await host.read('ROOM_CREATED');
    await host.read('ROOM_PROFILES');
    guest.send('JOIN_ROOM',{code,resume:true,profile:profiles.guest});
    const start = async () => {
      const post = await host.read('ROOM_READY');
      assert.equal(post.role,'host');
      assert.deepEqual(await guest.read('ROOM_READY'),{...post,role:'guest'});
      for (const seat of [host,guest]) {
        assert.deepEqual(await seat.read('ROOM_PROFILES'),{type:'ROOM_PROFILES',...profiles});
        seat.send('CLIENT_READY',{seed:post.seed});
      }
      // Wait on an ordered round-trip from the guest before the host begins.
      guest.send('PING');
      await guest.read('PONG');
      host.send('START_SHIFT',{seed:post.seed});
      const a=await host.read('START_SHIFT'), b=await guest.read('START_SHIFT');
      assert.ok(/^[a-f0-9]{32}$/.test(a.ticket) && /^[a-f0-9]{32}$/.test(b.ticket));
      assert.ok(a.ticket!==b.ticket);
      assert.equal(a.seed,post.seed); assert.equal(b.seed,post.seed);
      return {seed:post.seed,a:a.ticket,b:b.ticket};
    };
    const {a,b,seed} = await start();
    const snap = rev => ({
      type:'E', rev, data:JSON.stringify({seed,clock:58.2,down:2,deadline:87.2,rescue:.2,
        step:2,fuses:7,memos:7,gate:false,alarm:0,pingKind:4,pingBy:0,doorMask:6})
    });
    async function checkPair(seq) {
      for (const [from,to,p] of [[host,guest,player(seq,-3)],[guest,host,player(seq,6)],
            [host,guest,ghost(seq)],[host,guest,snap(seq)]]) {
        from.relay(p);
        assert.deepEqual((await to.read('RELAY')).payload,p);
      }
    }
    async function sync(seq) {
      const h=await host.read('SHIFT_SYNC'), g=await guest.read('SHIFT_SYNC');
      assert.equal(h.generation,g.generation);
      assert.equal(h.seed,seed); assert.equal(g.seed,seed);
      assert.ok(h.remaining>0 && h.remaining<=30000);
      const ack={seed,generation:h.generation};
      // Delayed interactions cannot jump across the pause barrier. An early
      // ACK must not release the guards until their sync packets exist.
      host.send('SYNC_READY',ack); guest.send('SYNC_READY',ack);
      guest.relay(ping(seq,4));
      await checkPair(seq);
      host.send('SYNC_READY',ack);
      guest.send('SYNC_READY',ack);
      for (const c of [host,guest]) assert.deepEqual(await c.read('SHIFT_RESUMED'),{type:'SHIFT_RESUMED',...ack});
      host.relay(snap(seq)); await host.read('ERROR','STALE_PACKET');
      guest.relay(ghost(seq+1)); await guest.read('ERROR','HOST_ONLY');
      guest.relay(ping(seq,5)); assert.deepEqual((await host.read('RELAY')).payload,ping(seq,5));
      await checkPair(seq+1);
    }
    await checkPair(1);
    guest.ws.terminate();
    const held = await host.read('SHIFT_HOLD');
    assert.equal(held.seed,seed); assert.ok(!Object.hasOwn(held,'ticket'));
    other.send('JOIN_ROOM',{code});await other.read('ERROR','ROOM_FULL');
    other.send('RESUME_SHIFT',{code,seed,ticket:'invalid'});await other.read('ERROR','RESUME_EXPIRED');
    host.send('REMATCH');
    await new Promise(resolve=>setTimeout(resolve,120));
    guest=await open(origin,sockets); guest.send('RESUME_SHIFT',{code,seed,ticket:b});
    await sync(2);
    host.ws.terminate(); await guest.read('SHIFT_HOLD');
    host=await open(origin,sockets); host.send('RESUME_SHIFT',{code,seed,ticket:a});
    await sync(4);
    // Even when BOTH sockets are gone, the original reservation survives.
    host.ws.terminate();await guest.read('SHIFT_HOLD');guest.ws.terminate();
    await new Promise(resolve=>setTimeout(resolve,150));
    guest=await open(origin,sockets);guest.send('RESUME_SHIFT',{code,seed,ticket:b});
    await guest.read('SHIFT_HOLD');
    host=await open(origin,sockets);host.send('RESUME_SHIFT',{code,seed,ticket:a});
    await sync(6);
    host.send('REMATCH');
    const next=await start();
    assert.notEqual(next.seed,seed);
    assert.ok(next.a!==a && next.b!==b);
    other.send('RESUME_SHIFT',{code,seed,ticket:b});await other.read('ERROR','RESUME_EXPIRED');
    host.send('LEAVE_ROOM');await host.read('ROOM_LEFT');
    await guest.read('PEER_DISCONNECTED','LEFT');
    other.send('RESUME_SHIFT',{code,seed:next.seed,ticket:next.a});await other.read('ERROR','RESUME_EXPIRED');
  } finally {
    for (const ws of sockets) ws.close();
  }
}

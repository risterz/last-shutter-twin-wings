import { test } from 'node:test';
import { once } from 'node:events';
import assert from 'node:assert/strict';
import { createServer } from '../server.js';
import { Relay, REJOIN_MS } from '../relay.js';
import { verifyRecovery } from './recovery.js';
import { stamped } from './smoke.js';

test('Real Node sockets: guest, host and simultaneous outages preserve roles, state and packet order', async t=>{
  const {server,shutdown}=createServer();
  t.after(shutdown);
  server.listen(0,'127.0.0.1');
  await once(server,'listening');
  await verifyRecovery('http://127.0.0.1:'+server.address().port);
});

// Inject only wall-clock time and the send/close boundary into the actual
// reducer. Network integration runs separately above and on the local DO.
function activeRoom() {
  let now=1000;
  const relay=new Relay({now:()=>now,maxRooms:1});
  const attach=()=>{
    const ws={readyState:1,log:[],send(text){this.log.push(JSON.parse(text));},
      close(){this.readyState=3;},request(type,fields={}){relay.receive(this,JSON.stringify(stamped(type,fields)));}};
    assert.ok(relay.attach(ws,'loopback'));return ws;
  };
  const h=attach(),g=attach();
  h.request('CREATE_ROOM',{resume:true});
  const code=h.log.at(-1).code;
  g.request('JOIN_ROOM',{resume:true,code});
  const seed=g.log.at(-1).seed;
  h.request('CLIENT_READY',{seed});g.request('CLIENT_READY',{seed});h.request('START_SHIFT',{seed});
  return {h,g,relay,code,seed,attach,advance:ms=>now+=ms};
}

test('Drop + second outage has one hard 30-second deadline, no free seat, no retained room',()=>{
  assert.equal(REJOIN_MS,30000);
  const {h,g,relay,code,seed,attach,advance}=activeRoom();
  const ticket=g.log.at(-1).ticket;
  relay.disconnect(g);
  advance(REJOIN_MS-1);
  relay.disconnect(h);
  const retry=attach();
  retry.request('RESUME_SHIFT',{code,seed,ticket});
  assert.equal(retry.log.at(-1).remaining,1);
  advance(1);relay.tick();
  assert.ok(retry.log.some(m=>m.type==='PEER_DISCONNECTED' && m.reason==='RESUME_EXPIRED'));
  assert.equal(relay.rooms.size,0);
  retry.request('RESUME_SHIFT',{code,seed,ticket});
  assert.equal(retry.log.at(-1).reason,'RESUME_EXPIRED');
  retry.request('CREATE_ROOM');
  assert.equal(retry.log.at(-1).type,'ROOM_CREATED');
});

test('Complete silence expires both reservations; a missing resync ACK cannot leave a stuck room',()=>{
  for (const retry of [false,true]) {
    const {h,g,relay,code,seed,attach,advance}=activeRoom();
    const ticket=h.log.at(-1).ticket;
    advance(7000); g.request('PONG');relay.tick();
    assert.ok(g.log.some(m=>m.type==='SHIFT_HOLD'));
    let other;
    if (retry) {
      other=attach();other.request('RESUME_SHIFT',{code,seed,ticket});
      assert.equal(other.log.at(-1).type,'SHIFT_SYNC');
    } else relay.disconnect(g);
    advance(REJOIN_MS); g.request('PONG');other?.request('PONG');relay.tick();
    assert.equal(relay.rooms.size,0);
    if (retry) for (const a of [g,other]) assert.ok(a.log.some(m=>m.reason==='RESUME_EXPIRED'));
  }
});

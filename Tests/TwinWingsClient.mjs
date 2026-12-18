// From the Unity project root: npm ci --prefix Cloudflare
// Then: node --test Tests/TwinWingsClient.mjs
// This isolates the browser adapter + .jslib against real Node /ws sockets.
// It does not pretend to start Unity or replace the WebGL playthrough.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';
import { once } from 'node:events';
import { createServer } from '../Cloudflare/server/server.js';
import { ROOM_BUILD } from '../Cloudflare/server/relay.js';

const read = rel => fs.readFileSync(new URL(rel, import.meta.url), 'utf8');
const html = read('../Cloudflare/public/index.html');
const lobby = read('../Cloudflare/public/lobby.js');
const plugin = read('../Assets/Plugins/WebGL/LastShutterNet.jslib');
const ids = Array.from(html.matchAll(/\bid="([^"]+)"/g), match => match[1]);
const startLocal = async t => {
  const {server, shutdown} = createServer();
  server.listen(0, '127.0.0.1');
  await once(server, 'listening');
  t.after(shutdown);
  return 'http://127.0.0.1:' + server.address().port;
};

function client(address, query = '') {
  const location = new URL(address + '/' + query);
  const endpoint = 'ws://' + location.host + '/ws';
  const nodes = Object.fromEntries(ids.map(id => [id, {
    value: '', hidden: false, textContent: '', style: {setProperty(){}},
    classList: {toggle(){}}, addEventListener(){}, setAttribute(){}, focus(){}
  }]));
  const api = {};
  const doc = {
    body: {classList: {toggle(){}}}, getElementById: key => nodes[key],
    addEventListener(){}
  };
  const callbacks = [];
  const receivers = [];
  const notify = (object, method, value) => {
    assert.equal(object, 'LastShutterNet');
    const next = receivers.shift();
    const packet = [method, value];
    if (next) next(packet);
    else callbacks.push(packet);
  };
  // Use identity string conversions at the Emscripten boundary. All packets
  // after that boundary are the actual plugin, lobby and room relay code.
  let latestSocket;
  class TestSocket extends WebSocket {
    constructor(url) { super(url); latestSocket = this; }
  }
  const context = vm.createContext({
    URL, location, document: doc, window: {addEventListener(){}},
    // This suite checks literal English messages; the BM default has its own suite.
    localStorage: {getItem: key => key === 'last-shutter.language.v1' ? 'en' : null},
    LibraryManager: {library: api}, mergeInto: Object.assign, UTF8ToString: x => x,
    SendMessage: notify, console, queueMicrotask, setTimeout, clearTimeout, setInterval,
    clearInterval, WebSocket: TestSocket
  });
  vm.runInContext(lobby, context, {filename:'lobby.js'});
  vm.runInContext(plugin, context, {filename:'LastShutterNet.jslib'});
  assert.equal(api.LSNet_HasLobby(), 1);
  const next = async expected => {
    const [method, arg] = callbacks.shift() || await new Promise((resolve,reject) => {
      const deadline = setTimeout(() => reject(Error('No callback: ' + expected)), 3000);
      receivers.push(evt => { clearTimeout(deadline); resolve(evt); });
    });
    assert.equal(method, expected);
    return arg;
  };
  const message = async type => {
    const msg = JSON.parse(await next('OnNetMessage'));
    assert.equal(msg.type, type, JSON.stringify(msg));
    return msg;
  };
  return {
    api, nodes, endpoint, next, message,
    interrupt() { latestSocket.close(4000,'Temporary link interruption'); },
    connect: async () => {
      api.LSNet_Connect(endpoint);
      assert.equal(await next('OnNetOpen'), '');
    },
    send: packet => api.LSNet_Send(JSON.stringify(packet)),
    close: () => api.LSNet_Close()
  };
}

test('Lobby assets and invite validation; no third-party socket from query parameters', async t => {
  const url = await startLocal(t);
  assert.equal(new Set(ids).size, ids.length, 'duplicate lobby ID');
  for (const [path, type] of [['/', 'text/html'],['/lift-04.png','image/png'],['/last-shutter.png','image/png'],
    ['/lobby.css','text/css'],['/lobby.js','application/javascript']]) {
    const response = await fetch(url + path);
    assert.equal(response.status, 200);
    assert.ok(response.headers.get('content-type').startsWith(type));
    assert.ok((await response.arrayBuffer()).byteLength > 512);
  }
  const a = client(url, '?room=k7mp&ws=wss%3A%2F%2Finvalid.example%2Fws&role=host');
  assert.equal(a.nodes.code.value,'K7MP');
  a.api.LSNet_Connect('wss://invalid.example/ws');
  assert.match(await a.next('OnNetClose'), /Invalid room address/);
  const b = client(url,'?room=IO01');
  assert.equal(b.nodes.code.value, '');
  assert.match(b.nodes.status.textContent,/Invalid invite/);
  a.api.LSNet_State('room','K7MP');
  assert.equal(a.nodes.invite.value, url+'/?room=K7MP');
  assert.equal(a.nodes.start.hidden, true);
  a.api.LSNet_State('ready','K7MP');
  assert.equal(a.nodes.start.hidden, false);
  a.api.LSNet_State('playing','');
  assert.equal(a.nodes.lobby.hidden,true);
  a.api.LSNet_State('left','Partner disconnected.');
  assert.equal(a.nodes.lobby.hidden,false);
  assert.equal(a.nodes.status.textContent, 'Partner disconnected.');
});

test('A fresh lobby never vouches for an older player and offers a real reload action', async t => {
  const url = await startLocal(t);
  const old = client(url);
  t.after(old.close);
  await old.connect();
  old.send({type:'CREATE_ROOM',build:6});
  const reason = await old.next('OnNetClose');
  assert.match(reason, /Reload both tabs/);
  old.api.LSNet_State('left', reason);
  assert.equal(old.nodes['reload-build'].hidden, false);
  assert.equal(old.nodes.lobby.hidden, false);
  assert.equal(old.nodes.private.hidden, true);
  assert.equal(old.nodes.status.textContent, reason);
  old.api.LSNet_State('left', 'Partner disconnected.');
  assert.equal(old.nodes['reload-build'].hidden, true);
});

test('Two isolated plugins: real socket, four packets, late-ready barrier, rematch and disconnect', async t => {
  const url = await startLocal(t);
  const host = client(url), guest = client(url), other = client(url);
  t.after(() => { host.close(); guest.close(); other.close(); });
  await Promise.all([host.connect(),guest.connect(),other.connect()]);
  host.send({type:'CREATE_ROOM',build:ROOM_BUILD});
  const {code, role} = await host.message('ROOM_CREATED');
  assert.match(code,/^[A-HJ-NP-Z2-9]{4}$/);
  assert.equal(role, 'host');
  guest.send({type:'JOIN_ROOM', code,build:ROOM_BUILD});
  let seed;
  for (let game=0; game<2; ++game) {
    if (game) host.send({type:'REMATCH'});
    const h = await host.message('ROOM_READY'), g = await guest.message('ROOM_READY');
    assert.equal(h.role, 'host'); assert.equal(g.role, 'guest');
    assert.equal(g.seed,h.seed); assert.ok(h.seed > 0); assert.notEqual(seed,h.seed);
    assert.equal(h.code,code); assert.equal(g.code,code);
    seed = h.seed;
    host.send({type:'CLIENT_READY',seed});
    host.send({type:'START_SHIFT',seed});
    await host.message('WAITING_READY');
    guest.send({type:'CLIENT_READY',seed});
    assert.equal((await guest.message('START_SHIFT')).seed,seed);
    assert.equal((await host.message('START_SHIFT')).seed,seed);
    const data = JSON.stringify({seed, notes:3, memos:7, echo:1, doorMask:12, clock:38.5});
    for (const [from,to,payload] of [
      [host,guest,{type:'P',seq:1,x:-5,y:4,z:31.8,yaw:359.85,pitch:-17,flags:3}],
      [guest,host,{type:'P',seq:1,x:11.3,y:-6,z:12.5,yaw:4.65,pitch:12,flags:34}],
      [guest,host,{type:'A',seq:1,actionType:'use',targetId:8,extra:0}],
      [host,guest,{type:'G',seq:1,state:2,speed:3.8,target:1,x:-5,y:4,z:29.4,yaw:0}],
      [host,guest,{type:'E',rev:1,data}]
    ]) {
      from.send({type:'RELAY',payload});
      assert.deepEqual((await to.message('RELAY')).payload,payload);
    }
    other.send({type:'JOIN_ROOM',code,build:ROOM_BUILD});
    assert.equal((await other.message('ERROR')).reason,'ROOM_FULL');
    guest.send({type:'RELAY',payload:{type:'E',rev:2,data}});
    assert.equal((await guest.message('ERROR')).reason,'HOST_ONLY');
  }
  guest.close();
  await host.message('PEER_DISCONNECTED');
  host.send({type:'CREATE_ROOM',build:ROOM_BUILD});
  await host.message('ROOM_CREATED');
  host.close();
});

test('Same-tab reconnect passes a fresh state barrier through the real wrapper and WebGL plugin', async t=>{
  const url=await startLocal(t);
  const host=client(url),guest=client(url);
  t.after(()=>{host.close();guest.close();});
  await Promise.all([host.connect(),guest.connect()]);
  host.send({type:'CREATE_ROOM',build:ROOM_BUILD});
  const {code}=await host.message('ROOM_CREATED');
  guest.send({type:'JOIN_ROOM',code,build:ROOM_BUILD});
  const {seed}=await host.message('ROOM_READY');
  assert.equal((await guest.message('ROOM_READY')).seed,seed);
  host.send({type:'CLIENT_READY',seed});
  host.send({type:'START_SHIFT',seed});
  await host.message('WAITING_READY');
  guest.send({type:'CLIENT_READY',seed});
  for (const c of [host,guest]) {
    assert.deepEqual(await c.message('START_SHIFT'),{type:'START_SHIFT',seed});
    c.api.LSNet_State('playing','');
  }
  let seq=0;
  for (const interrupted of [guest,host]) {
    interrupted.interrupt();
    for (const c of [host,guest]) {
      assert.equal((await c.message('SHIFT_HOLD')).seed,seed);
      assert.equal(c.nodes['link-hold'].hidden,false);
      assert.equal(c.nodes.lobby.hidden,true);
      assert.match(c.nodes['link-seconds'].textContent,/^[0-3]\ds$/);
    }
    const a=await host.message('SHIFT_SYNC'),b=await guest.message('SHIFT_SYNC');
    assert.equal(a.generation,++seq);assert.equal(b.generation,seq);
    const pose = {type:'P',seq,x:-5,y:3,z:28,yaw:20,pitch:1,flags:2};
    const snap = {type:'E',rev:seq,data:JSON.stringify({seed,down:2,deadline:130,clock:102,step:3})};
    // An attempted interaction before the barrier cannot leak into play.
    guest.send({type:'RELAY',payload:{type:'A',seq,actionType:'ping',targetId:-1,extra:4}});
    host.send({type:'RELAY',payload:pose});guest.send({type:'RELAY',payload:pose});
    host.send({type:'RELAY',payload:snap});
    assert.deepEqual((await host.message('RELAY')).payload,pose);
    assert.deepEqual((await guest.message('RELAY')).payload,pose);
    assert.deepEqual((await guest.message('RELAY')).payload,snap);
    for (const c of [host,guest]) c.send({type:'SYNC_READY',seed,generation:seq});
    for (const c of [host,guest]) {
      assert.equal((await c.message('SHIFT_RESUMED')).generation,seq);
      assert.equal(c.nodes['link-hold'].hidden,true);
      assert.equal(c.nodes.lobby.hidden,true);
    }
  }
  guest.close();
  assert.equal((await host.message('PEER_DISCONNECTED')).reason,'LEFT');
});

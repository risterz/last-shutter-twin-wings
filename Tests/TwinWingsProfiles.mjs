// This focused integration runs the actual webpage and .jslib transport code
// against the real relay. A small Unity receiver double isolates this from
// expensive player rendering; full scene/Rig/Chrome verification is separate.
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { once } from 'node:events';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import vm from 'node:vm';

import {createServer} from '../Cloudflare/server/server.js';
import {ROOM_BUILD} from '../Cloudflare/server/relay.js';
const raw = name=>readFileSync(new URL('../'+name,import.meta.url),'utf8');
const html = raw('Cloudflare/public/index.html');
const lobby = raw('Cloudflare/public/lobby.js');
const plugin = raw('Assets/Plugins/WebGL/LastShutterNet.jslib');
const ids = Array.from(html.matchAll(/\bid="([^"]+)"/g), match => match[1]);
const testStorage = keyValue => ({
  getItem: key => keyValue.get(key) || null,
  setItem: (key,value) => keyValue.set(key,value)
});
const storageKey = 'last-shutter.profile.v1';

function client(origin, query = '', data = new Map()) {
  // Keep this original English output contract while BM runs separately.
  data.set('last-shutter.language.v1', 'en');
  const location = new URL(origin + '/' + query);
  const nodes = Object.fromEntries(ids.map(id => {
    const listeners = new Map();
    return [id, {
      value: '', hidden: false, textContent: '', checked: id === 'character-male',
      style: {setProperty(){}}, classList: {toggle(){}}, setAttribute(){}, focus(){},
      set innerHTML(_) { throw Error('Users must never be rendered as HTML.'); },
      addEventListener(name,fn){listeners.set(name,fn);},
      fire(name,event={}) { return listeners.get(name)?.({ target:this, preventDefault(){}, ...event }); }
    }];
  }));
  const callbacks = {};
  const observed = [];
  const api = {};
  const state = (name, value = '') => api.LSNet_State(name,value);
  let session = {}, started = 0;
  const send = msg => api.LSNet_Send(JSON.stringify(msg));
  const methods = {
    OnNetOpen() {
      const host = session.role==='host';
      send({type:host?'CREATE_ROOM':'JOIN_ROOM',code:host?'':session.room,profile:session.profile,build:ROOM_BUILD});
    },
    OnNetMessage(raw) {
      const msg = JSON.parse(raw);
      observed.push(msg);
      if (msg.type === 'ROOM_CREATED') state('room', msg.code);
      if (msg.type === 'ROOM_READY') {session.seed=msg.seed;state('ready',msg.code);send({type:'CLIENT_READY',seed:msg.seed});}
      if (msg.type === 'ROOM_PROFILES') state('profiles', raw);
      if (msg.type === 'START_SHIFT') {++started;state('playing');}
      if (msg.type === 'PEER_DISCONNECTED') state('left','Partner disconnected.');
      if (msg.type === 'ERROR') state('profile-error', msg.reason);
    },
    OnNetClose() { state('left','Socket closed.'); }
  };
  const engine = {
    SendMessage(receiver, method, raw) {
      assert.equal(receiver, 'LastShutterNet');
      if (method === 'InitSession') {
        session = JSON.parse(raw);
        if (session.role === 'solo') state('solo');
        else api.LSNet_Connect(session.ws);
      } else if (method === 'UpdateProfile') {
        send({type:'SET_PROFILE',...JSON.parse(raw)});
      } else if (method === 'BeginShift') {
        send({type:'START_SHIFT',seed:session.seed});
      } else if (method === 'ExitSession') state('left');
      else throw Error(method);
    }
  };
  const doc = {
    body:{classList:{toggle(){}}}, getElementById:key=>nodes[key],
    addEventListener(k,cb){callbacks[k]=cb;},
    head: {append(script){script.onload();}}, createElement(){return {};}
  };
  const ctx = vm.createContext({
    URL, location, document:doc, window:{addEventListener(){}},
    LibraryManager:{library:api}, mergeInto:Object.assign, UTF8ToString:x=>x,
    SendMessage(object,method,value) {
      assert.equal(object,'LastShutterNet');
      methods[method](value);
    },
    createUnityInstance() { state('boot'); return engine; },
    setTimeout, clearTimeout, setInterval, clearInterval, queueMicrotask,
    localStorage:testStorage(data), console, WebSocket, performance
  });
  vm.runInContext(lobby,ctx,{filename:'lobby.js'});
  vm.runInContext(plugin,ctx,{filename:'LastShutterNet.jslib'});
  function select(ch) {
    nodes['character-male'].checked = ch === 'male';
    nodes['character-female'].checked = ch === 'female';
    nodes['character-' + ch].fire('change');
  }
  return {nodes,data,observed,select,startCount:()=>started,close:()=>api.LSNet_Close()};
}
const until = async (name,check,ms=4000) => {
  const deadline=Date.now()+ms;
  while(Date.now()<deadline){
    if (check()) return;
    await new Promise(r=>setTimeout(r,15));
  }
  throw Error('Timeout: ' + name);
};

test('Actual lobby/plugin: two local profiles, persistence, live edits, and ready start ordering',async t=>{
  const {server,shutdown}=createServer();
  server.listen(0,'127.0.0.1');
  await once(server,'listening');
  t.after(shutdown);
  const address='http://127.0.0.1:'+server.address().port;
  const host=client(address);
  t.after(host.close);
  host.nodes.username.value="  Farah\u00a0D'Azri  ";
  host.select('female');
  await host.nodes.create.fire('click');
  await until('host listed',()=>host.nodes['host-name'].textContent==="Farah D'Azri");
  assert.equal(host.nodes['host-character'].textContent,'Female');
  assert.equal(host.nodes['guest-name'].textContent,'Waiting for partner');
  assert.equal(host.nodes['host-you'].hidden,false);
  assert.equal(host.nodes['guest-you'].hidden,true);
  assert.deepEqual(JSON.parse(host.data.get(storageKey)),{name:"Farah D'Azri",character:'female'});
  const refreshed=client(address,'',host.data);
  assert.equal(refreshed.nodes.username.value,"Farah D'Azri");
  assert.equal(refreshed.nodes['character-female'].checked,true);
  assert.equal(refreshed.nodes['room-code'].value,'');
  const code=host.nodes['room-code'].textContent;
  assert.match(code,/^[A-HJ-NP-Z2-9]{4}$/);
  const guest=client(address,'?room='+code.toLowerCase());
  t.after(guest.close);
  assert.equal(guest.nodes.code.value,code);
  guest.nodes.username.value="  貞 e\u200b\u0301  <em>Li</em>  ";
  guest.select('female');
  await guest.nodes['join-form'].fire('submit');
  const desired='貞 é emLiem';
  await until('two equal Female choices and both names',()=>[host,guest].every(p=>
    p.nodes['host-name'].textContent==="Farah D'Azri" && p.nodes['guest-name'].textContent===desired &&
    p.nodes['host-character'].textContent==='Female' && p.nodes['guest-character'].textContent==='Female'));
  assert.equal(guest.nodes['host-you'].hidden,true);
  assert.equal(guest.nodes['guest-you'].hidden,false);
  assert.equal(host.nodes.start.hidden,false);
  assert.equal(guest.nodes.start.hidden,true);
  assert.equal(host.nodes.copy.hidden,false);
  guest.nodes.username.fire('compositionstart');
  guest.nodes.username.value="王美嬌";
  guest.nodes.username.fire('input',{isComposing:true});
  await new Promise(r=>setTimeout(r,560));
  assert.equal(host.nodes['guest-name'].textContent,desired,'Do not transmit half an IME composition.');
  guest.nodes.username.fire('compositionend');
  await until('live IME final name',()=>[host,guest].every(p=>p.nodes['guest-name'].textContent==='王美嬌'));
  guest.select('male');
  await until('live male choice without role swap',()=>[host,guest].every(p=>p.nodes['guest-character'].textContent==='Male'));
  host.nodes.username.value='Revision final';
  host.nodes.username.fire('input');
  host.nodes.start.fire('click');
  await until('both start',()=>host.startCount()===1&&guest.startCount()===1);
  for (const view of [host,guest]) {
    const last=view.observed.findLastIndex(x=>x.type==='ROOM_PROFILES');
    const start=view.observed.findLastIndex(x=>x.type==='START_SHIFT');
    assert.ok(last>=0&&last<start);
    assert.deepEqual(view.observed[last].host,{name:'Revision final',character:'female',endingCount:0});
    assert.deepEqual(view.observed[last].guest,{name:'王美嬌',character:'male',endingCount:0});
    assert.equal(view.nodes.username.disabled,true);
    assert.equal(view.nodes.lobby.hidden,true);
  }
  guest.close();
  await until('partner disconnect restores editable lobby',()=>!host.nodes.lobby.hidden && host.nodes.username.disabled===false);
  assert.equal(host.nodes['guest-name'].textContent,'Waiting for partner');
  assert.equal(host.nodes.username.value,'Revision final');
});

test('Production pointer-lock guard and Unity startup settings retained',()=>{
  // SHA-256 of the 2,975-byte Emscripten focus guard (with v19 touch check) in the shipping release.
  // Pin this block directly so the test also runs away from the build machine.
  const from=lobby.indexOf('  // Emscripten also requests');
  const to=lobby.indexOf('  function lobby(');
  assert.ok(from>=0 && to>from,'Missing or reordered focus-guard markers');
  const focus=lobby.slice(from,to);
  assert.equal(Buffer.byteLength(focus,'utf8'),2975);
  assert.equal(createHash('sha256').update(focus,'utf8').digest('hex'),
    '4a3a7a2184bbd61eb1b918a6598d7f1b0c095f86e54912b1a72968adfe89b8fb');
  assert.match(lobby,/autoSyncPersistentDataPath: true/);
  assert.match(lobby,/cacheControl: \(\) => "no-store"/);
  assert.equal(new Set(ids).size,ids.length);
});


// Real browser adapter, real local relay, and the shipped Unity .jslib.
// The C# completion call is tested separately in the installed WebGL build.
import assert from 'node:assert/strict';
import { once } from 'node:events';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import vm from 'node:vm';
import { createServer } from '../Cloudflare/server/server.js';
import { ROOM_BUILD } from '../Cloudflare/server/relay.js';

const read = name => readFileSync(new URL('../' + name, import.meta.url), 'utf8');
const html = read('Cloudflare/public/index.html');
const browserJS = read('Cloudflare/public/lobby.js');
const plugin = read('Assets/Plugins/WebGL/LastShutterNet.jslib');
const key = 'last-shutter.twin-wings.endings.v1';
const storageKeyLanguage = 'last-shutter.language.v1';
const storageKeyProfile = 'last-shutter.profile.v1';

const origin = async t => {
  const {server, shutdown} = createServer();
  server.listen(0, '127.0.0.1');
  await once(server, 'listening');
  t.after(shutdown);
  return 'http://127.0.0.1:' + server.address().port + '/';
};

function tab(location, storage = new Map()) {
  const api = {}, nodes = Object.fromEntries(Array.from(html.matchAll(/\bid="([^"]+)"/g), m => [m[1], {
    textContent:'', value:'', checked:m[1] === 'character-male', hidden:true,
    set innerHTML(_) { throw Error('Use plain text only.'); },
    style:{setProperty(){}}, classList:{toggle(){}}, setAttribute(){}, focus(){}, addEventListener(){}
  }]));
  const document = {
    body:{classList:{toggle(){}}}, documentElement:{}, getElementById:id => nodes[id], addEventListener(){}
  };
  const deliveries = [], requests = [], packets = [], windowHandlers = {};
  const emit = (...args) => {
    if(requests.length) requests.shift()(...args);
    else deliveries.push(args);
  };
  class BrowserSocket extends WebSocket {
    send(packet) { packets.push(JSON.parse(packet)); super.send(packet); }
  }
  const context = vm.createContext({
    document, URL, location:new URL(location),
    window:{addEventListener(kind, callback){windowHandlers[kind]=callback;}},
    LibraryManager:{library:api}, mergeInto:Object.assign, UTF8ToString:value => value,
    setTimeout, clearTimeout, setInterval, clearInterval, queueMicrotask, WebSocket:BrowserSocket,
    SendMessage(receiver, method, value) {
      assert.equal(receiver, 'LastShutterNet');
      if (method === 'OnNetMessage' || method === 'OnNetClose') emit(method, value);
      if (method === 'OnNetOpen') emit(method, value);
    },
    localStorage:{
      getItem(name){if (!storage) throw Error('Storage denied');return storage.get(name) ?? null;},
      setItem(name,value){if (!storage) throw Error('Storage denied');storage.set(name,value);}
    }
  });
  vm.runInContext(browserJS, context);
  vm.runInContext(plugin, context);
  async function response(method, type) {
    let cancel;
    const item = deliveries.shift() ?? await new Promise((resolve, reject) => {
      cancel=setTimeout(()=>reject(Error('No '+method+' '+(type??''))), 2500);
      requests.push((...args)=>resolve(args));
    });
    clearTimeout(cancel);
    assert.equal(item[0], method, item.join(' '));
    if (!type) return item[1];
    const message=JSON.parse(item[1]);
    assert.equal(message.type, type, item[1]);
    return message;
  }
  return {
    storage, nodes, packets,
    value:id => nodes[id].textContent,
    state:(kind,value='') => api.LSNet_State(kind,value),
    connect:async () => {
      api.LSNet_Connect(location.replace(/^http/,'ws')+'ws');
      assert.equal(await response('OnNetOpen'),'');
    },
    send:pack => api.LSNet_Send(JSON.stringify(pack)), receive:type => response('OnNetMessage',type),
    acceptProfiles:async () => {
      const result=await response('OnNetMessage','ROOM_PROFILES');
      // JsonUtility's regular profile class never reads endingCount. Mirror
      // the shipped Unity filter so the browser must retrieve count itself.
      const original = ({name,character}) => ({name,character});
      api.LSNet_State('profiles',JSON.stringify({
        host:original(result.host), guest:result.guest && original(result.guest)
      }));
      return result;
    },
    close:() => api.LSNet_Close(),
    storageChange:event => windowHandlers.storage(event)
  };
}

const serial = (a, kind, profile, code) => a.send({type:kind, build:ROOM_BUILD, profile, ...(code?{code}:{})});

test('Progress is unique, numeric, independent in each seat, and shares only a count',async t => {
  const address = await origin(t);
  const ks = new Map([[key,'2'],[storageKeyProfile,JSON.stringify({name:'Nūr Aina',character:'female'})],[storageKeyLanguage,'ms']]);
  const es = new Map([[key,'0'],[storageKeyLanguage,'en']]);
  const host=tab(address,ks), guest=tab(address,es);
  t.after(()=>{host.close();guest.close()});
  assert.equal(host.value('local-endings'),'1/4');
  assert.equal(guest.value('local-endings'),'0/4');
  assert.equal(guest.value('guest-endings'),'—');
  host.state('ending-earned','1'); // no real round yet
  assert.equal(ks.get(key),'2');
  await Promise.all([host.connect(),guest.connect()]);
  const h={name:'Nūr Aina',character:'female'}, g={name:'Faiz',character:'male'};
  serial(host,'CREATE_ROOM',h);
  const room=await host.receive('ROOM_CREATED');
  host.state('room',room.code);
  let q=await host.acceptProfiles();
  assert.deepEqual(q.host,{...h,endingCount:1});
  assert.equal(q.guest,null);
  assert.equal(host.value('host-endings'),'1/4');
  assert.equal(host.value('guest-endings'),'—');
  serial(guest,'JOIN_ROOM',g,room.code);
  const r=await host.receive('ROOM_READY');
  const rg=await guest.receive('ROOM_READY');
  assert.equal(r.seed,rg.seed);
  host.state('ready',room.code);
  // Browser checkIn would set currentRole = guest before the connection.
  // The real browser integration exercises that path; remote roster counts
  // are still correct without claiming the seat in this isolated fixture.
  guest.state('ready',room.code);
  q=await host.acceptProfiles();
  assert.deepEqual(q.host,{...h,endingCount:1});
  assert.deepEqual(q.guest,{...g,endingCount:0});
  await guest.acceptProfiles();
  for(const a of [host,guest]){
    assert.equal(a.value('host-endings'),'1/4');
    assert.equal(a.value('guest-endings'),'0/4');
    assert.equal(a.value('host-name'),'Nūr Aina');
    assert.equal(a.value('guest-name'),'Faiz');
  }
  host.send({type:'CLIENT_READY',seed:r.seed});
  host.send({type:'START_SHIFT',seed:r.seed});
  await host.receive('WAITING_READY');
  guest.send({type:'CLIENT_READY',seed:r.seed});
  for (const a of [host,guest]) {
    const accepted=await a.receive('START_SHIFT');
    assert.deepEqual(accepted,{type:'START_SHIFT',seed:r.seed}); // no private ticket
    a.state('playing');
  }
  const packetCount=host.packets.length+guest.packets.length;
  for(const a of [host,guest]){
    a.state('ending-earned','1');
    a.state('ending-earned','1');
    a.state('ending-earned','5');
    a.state('ending-earned','5');
    a.state('ending-earned','4');
    a.state('ending-earned','7');
    a.state('ending-earned','3');
    a.state('ending-earned','01');
    a.state('ending-earned','ending-two');
  }
  assert.equal(host.packets.length+guest.packets.length,packetCount,'completion does not broadcast a mask or identifier');
  assert.equal(host.value('local-endings'),'3/4');
  assert.equal(guest.value('local-endings'),'2/4');
  assert.equal(ks.get(key),'7');
  assert.equal(es.get(key),'5');
  assert.deepEqual(JSON.parse(ks.get(storageKeyProfile)),h);
  assert.equal(ks.get(storageKeyLanguage),'ms');
  assert.equal(es.get(storageKeyLanguage),'en');
  assert.equal(tab(address,ks).value('local-endings'),'3/4');
  assert.equal(tab(address,es).value('local-endings'),'2/4');
  host.state('left');
  assert.equal(host.value('guest-endings'),'—');
  assert.equal(host.value('local-endings'),'3/4');
  assert.equal(guest.value('local-endings'),'2/4');
  assert.ok(host.packets.filter(x=>x.profile).every(x=>Object.keys(x.profile).sort().join(',')==='character,endingCount,name'));
  assert.ok(guest.packets.filter(x=>x.profile).every(x=>Object.keys(x.profile).sort().join(',')==='character,endingCount,name'));
});

test('Solo entry, malformed or unavailable browser storage, and arbitrary URL data cannot grant progress',()=>{
  for (const input of [null,'not a number','3.1','16','-1','"2"','true','{"south":true}']) {
    const store=input===null?null:new Map([[key,input]]);
    const player=tab('http://127.0.0.1:41278/?endingCount=2&earned=3',store);
    assert.equal(player.value('local-endings'),'0/4');
    player.state('solo');
    player.state('ending-earned','2');
    assert.equal(player.value('local-endings'),'0/4');
  }
});

test('Simultaneous writes from two views of one local profile converge without leaking to another profile',()=>{
  const base='http://127.0.0.1:41278/';
  const shared=new Map([[key,'1']]);
  const first=tab(base,shared);
  const other=tab(base);
  shared.set(key,'6'); // update raced with a prior older read in the other tab
  const second=tab(base,shared);
  first.storageChange({key,newValue:'6'});
  assert.equal(shared.get(key),'7');
  // The previous write event may arrive out of order; don't lose either part.
  second.storageChange({key,newValue:'1'});
  assert.equal(shared.get(key),'7');
  assert.equal(first.value('local-endings'),'3/4');
  assert.equal(second.value('local-endings'),'3/4');
  assert.equal(other.value('local-endings'),'0/4');
});

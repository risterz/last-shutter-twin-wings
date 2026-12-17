// Run from the Unity project root: node --test Tests/TwinWingsLanguage.mjs
// Production browser adapter + WebGL bridge. Visual, pointer-lock and live
// two-player checks are intentionally separate from these language contracts.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import vm from 'node:vm';

const read = path => readFileSync(new URL('../' + path, import.meta.url), 'utf8');
const html = read('Cloudflare/public/index.html');
const js = read('Cloudflare/public/lobby.js');
const plugin = read('Assets/Plugins/WebGL/LastShutterNet.jslib');
const language = 'last-shutter.language.v1';
const profile = 'last-shutter.profile.v1';

function open(data, query = '') {
  const api = {}, nodes = {};
  for (const [,id] of html.matchAll(/\bid="([^"]+)"/g)) {
    const listeners = {};
    nodes[id] = {
      textContent:'', value:'', checked:id === 'character-male', hidden:true,
      set innerHTML(_) { throw Error('Render messages as plain text.'); },
      style:{setProperty(){}}, classList:{toggle(){}}, setAttribute(){}, focus(){},
      addEventListener(name, callback){listeners[name]=callback;},
      fire(name) { listeners[name]?.({ target:this, preventDefault(){} }); }
    };
  }
  nodes['focus-note'].textContent = 'P · Pause controls';
  const document = {
    body:{classList:{toggle(){}}}, documentElement:{}, getElementById:id=>nodes[id], addEventListener(){}
  };
  const context = vm.createContext({
    document, URL, location:new URL('http://127.0.0.1:41278/' + query),
    window:{addEventListener(){}}, LibraryManager:{library:api}, mergeInto:Object.assign,
    UTF8ToString:v=>v, setTimeout, clearTimeout, setInterval, clearInterval, queueMicrotask,
    localStorage:{
      getItem(key){if(!data)throw Error('Storage disabled');return data.get(key) ?? null;},
      setItem(key,value){if(!data)throw Error('Storage disabled');data.set(key,value);}
    }
  });
  vm.runInContext(plugin,context);
  assert.equal(api.LSNet_IsMalay(),1,'No host falls back to Bahasa Malaysia.');
  vm.runInContext(js,context);
  return {
    api, nodes, document,
    select(value){nodes.language.value=value;nodes.language.fire('change');},
    lang:()=>context.window.LastShutterRooms.language(),
    state:(kind,value='')=>api.LSNet_State(kind,value)
  };
}

test('BM by default; explicit English survives new tabs; invites and names never set the language',()=>{
  const data = new Map([[profile,JSON.stringify({name:'Female', character:'female'})]]);
  const a=open(data,'?room=k7mp&lang=en');
  assert.equal(a.lang(),'ms');
  assert.equal(a.document.documentElement.lang,'ms-MY');
  assert.equal(a.nodes.code.value,'K7MP');
  assert.match(a.nodes.status.textContent,/Anda dijemput/);
  a.select('en');
  assert.equal(a.api.LSNet_IsMalay(),0);
  assert.equal(a.nodes.code.value,'K7MP');
  assert.equal(a.nodes.username.value,'Female');
  assert.equal(a.nodes['character-female'].checked,true);
  assert.match(a.nodes.status.textContent,/You have an invite/);
  assert.equal(data.get(language),'en');
  const b=open(data,'?room=IO01&language=ms');
  assert.equal(b.lang(),'en');
  assert.match(b.nodes.status.textContent,/Invalid invite/);
  b.state('language','ms');
  assert.equal(data.get(language),'ms');
  assert.equal(b.api.LSNet_IsMalay(),1);
  assert.match(b.nodes.status.textContent,/Jemputan tidak sah/);
  assert.equal(a.lang(),'en','One open tab cannot change another.');
  assert.equal(data.size,2);
  assert.deepEqual(JSON.parse(data.get(profile)),{name:'Female',character:'female'});
});

test('Storage denial and invalid settings leave the current tab usable',()=>{
  for(const data of [null,new Map([[language,'xx']])]){
    const c=open(data);
    assert.equal(c.lang(),'ms');
    c.select('en');
    assert.equal(c.lang(),'en');
    c.state('language','not-a-locale');
    assert.equal(c.lang(),'en');
    c.select('ms');
    assert.equal(c.api.LSNet_IsMalay(),1);
  }
});

test('In-room language lock keeps names, invite and seats stable; errors are translated on display only',()=>{
  const a=open(new Map());
  a.state('room','K7MP');
  a.state('profiles',JSON.stringify({
    host:{name:'Male',character:'female'}, guest:{name:'Female',character:'male'}
  }));
  a.state('ready','K7MP');
  assert.equal(a.nodes.language.disabled,true);
  a.state('language','en');
  a.select('en');
  assert.equal(a.lang(),'ms');
  assert.equal(a.nodes['host-name'].textContent,'Male');
  assert.equal(a.nodes['guest-name'].textContent,'Female');
  assert.equal(a.nodes['host-character'].textContent,'Wanita');
  assert.equal(a.nodes['guest-character'].textContent,'Lelaki');
  assert.equal(a.nodes.invite.value,'http://127.0.0.1:41278/?room=K7MP');
  assert.equal(a.nodes.start.hidden,false);
  a.state('profile-error','BAD_PROFILE');
  assert.match(a.nodes['profile-feedback'].textContent,/nama dan watak/);
  a.state('waiting');
  assert.match(a.nodes.status.textContent,/kedua-dua pemain/);
  a.state('left','Game versions don’t match. Reload both tabs and create a new shift.');
  assert.equal(a.nodes.language.disabled,false);
  assert.match(a.nodes.status.textContent,/Muat semula kedua-dua tab/);
  assert.equal(a.nodes['reload-build'].hidden,false);
  a.select('en');
  assert.match(a.nodes.status.textContent,/Reload both tabs/);
  assert.equal(a.nodes['reload-build'].hidden,false);
  a.select('ms');
  a.state('left','No open shift with that code.');
  assert.match(a.nodes.status.textContent,/Tiada bilik/);
  assert.equal(a.nodes['reload-build'].hidden,true);
  a.state('left','Reconnect window expired. Create a new shift.');
  assert.match(a.nodes.status.textContent,/menyambung semula/);
});

test('Every documented room-relay error has an explicit BM translation',()=>{
  const relay=read('Cloudflare/server/relay.js');
  const errors=Array.from(relay.matchAll(/\berror\(\w+,\s*'[A-Z_]+',\s*'([^']+)'\)/g),m=>m[1]);
  assert.ok(errors.length>=30,'Room relay contract changed');
  const a=open(new Map());
  for(const message of errors){
    a.state('left',message);
    const rendered=a.nodes.status.textContent;
    assert.ok(rendered && rendered!==message && !rendered.startsWith('Permainan terganggu.'),message);
  }
});

// Run from the project: node --test Tests/TwinWingsPointer.mjs
// Exercise the actual production wrapper, including Emscripten's fire-and-forget call.
import {test} from 'node:test';
import {strict as check} from 'node:assert';
import {readFileSync} from 'node:fs';
import vm from 'node:vm';
const file = name => readFileSync(new URL('../Cloudflare/public/'+name, import.meta.url),'utf8');
const scripts = file('lobby.js'), ids = Array.from(file('index.html').matchAll(/\bid="([^"]+)"/g), match => match[1]);
function boot() {
  const all = Object.fromEntries(ids.map(id=>[id,{
    hidden:false,value:'',textContent:'Capture',classList:{toggle(){}},focus(){},addEventListener(){},setAttribute(){}
  }]));
  const canvas = all['unity-canvas'], changes = [];
  let calls=0, focused=false, request, cause;
  const doc = {getElementById:key=>all[key],body:{classList:{toggle(){}}},hidden:false,
    hasFocus:()=>focused,addEventListener(type,fn){if(type==='pointerlockchange')changes.push(fn)}};
  canvas.isConnected=true;
  canvas.requestPointerLock = function() {
    check.equal(this,canvas);
    ++calls;
    if (cause) throw cause;
    return request();
  };
  vm.runInNewContext(scripts,{window:{addEventListener(){}},document:doc,URL,
    localStorage:{getItem:key=>key==='last-shutter.language.v1'?'en':null},
    location:new URL('http://127.0.0.1:8080/'),clearTimeout,setTimeout,clearInterval,setInterval,queueMicrotask});
  return {all,canvas,doc,calls:()=>calls,focus:value=>focused=value,send:fn=>request=fn,
    thrown:value=>cause=value,change:()=>changes.forEach(fn=>fn())};
}
test('Unity cannot capture a hidden, inactive or detached canvas',()=>{
  const c=boot();
  c.canvas.requestPointerLock();
  c.focus(true); c.doc.hidden=true; c.canvas.requestPointerLock();
  c.doc.hidden=false; c.canvas.isConnected=false; c.canvas.requestPointerLock();
  check.equal(c.calls(),0);
  check.match(c.all['focus-note'].textContent,/front/);
});
test('Rejected Edge requests do not leak a rejected Promise into Unity',async()=>{
  const c=boot(); c.focus(true);
  const denied=new DOMException('The root document of this element is not valid for pointer lock.','WrongDocumentError');
  c.send(()=>Promise.reject(denied));
  c.canvas.requestPointerLock(); // Unity does not retain or await this Promise.
  await new Promise(resolve=>setImmediate(resolve));
  check.equal(c.calls(),1);
  check.match(c.all['focus-note'].textContent,/front/);
  c.thrown(denied); check.doesNotThrow(()=>c.canvas.requestPointerLock());
  check.equal(c.calls(),2);
});
test('A later focused gesture is accepted and coalesced, without auto-retrying',async()=>{
  const c=boot(); c.canvas.requestPointerLock();
  let finish;
  c.focus(true); c.send(()=>new Promise(resolve=>{finish=resolve}));
  check.equal(c.calls(),0);
  const gesture=c.canvas.requestPointerLock();
  check.equal(gesture,c.canvas.requestPointerLock());
  check.equal(c.calls(),1);
  finish(); await gesture;
  c.send(()=>Promise.resolve()); await c.canvas.requestPointerLock();
  check.equal(c.calls(),2);
  c.doc.pointerLockElement=c.canvas;
  c.canvas.requestPointerLock();
  check.equal(c.calls(),2);
});

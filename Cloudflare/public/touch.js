/* Last Shutter: Twin Wings | phone controller. Local input, never game state. */
(function(w,d){
 "use strict";
 const keys=['E','I','F','Shift','J','M','P','G','X','B','Q','R','T','Space','1','2','3','4','Left','Right','[',']','Tab','Enter','Escape','V','H','N','C','Leave'];
 const bit=Object.fromEntries(keys.map((k,i)=>[k,1<<i]));
 const names=['waiting','title','play','cctv','map','record','pause','trapped','movie','end','epilogue','hidden'];
 const STORE='LastShutter.TouchMode19';
 // Sampling runs each Unity frame. Reuse one media query, including for the
 // change listener, instead of constructing a new MediaQueryList per poll.
 const coarseQuery=w.matchMedia?w.matchMedia('(pointer: coarse)'):null;
 const tablet=navigator.maxTouchPoints>1&&navigator.platform==='MacIntel';
 let coarse=!!(coarseQuery&&coarseQuery.matches);
 const auto=()=>coarse||tablet;
 let pref=null;try{let p=w.localStorage.getItem(STORE);pref=p==='on'?true:p==='off'?false:null;}catch(_){}
 const active=()=>pref===null?auto():pref;
 let playing=false,mode=0,flags=0,lang='ms',expanded=false,visible=false,wasActive=active(),sprint=false;
 let held=0,down=0,mx=0,mz=0,dyaw=0,dpitch=0;
 let leaveConfirm=0;
 let stickId=null,lookId=null,originX=0,originY=0,radius=1,lastX=0,lastY=0;
 let lookGain=1,nubX=0,nubY=0,nubFrame=null,paintX=NaN,paintY=NaN;
 let root,stick,nub,look,dock,more,tray,tag;const ptrs=new Map(), counts=new Map(), labels=new Map();
 const snapshot={enabled:0,held:0,down:0,x:0,z:0,yaw:0,pitch:0};
 const tr=(en,ms)=>lang==='ms'?ms:en;
 function press(k){
  let c=counts.get(k)||0;if(!c){held|=bit[k];down|=bit[k];}
  counts.set(k,c+1);
 }
 function lift(k){
  let c=counts.get(k)||0;if(c<=1){held&=~bit[k];counts.delete(k);}else counts.set(k,c-1);
 }
 function setSprint(v){if(sprint===v)return;sprint=v;if(v)press('Shift');else lift('Shift');mark();}
 function mark(){if(!root)return;for(let b of root.querySelectorAll('button[data-key]')){
  let on=!!(held&bit[b.dataset.key]);b.classList.toggle('tw-pressed',on);
  if(b.dataset.key==='Shift')b.setAttribute('aria-pressed',String(on));
 }}
 // Input state is immediate. Only the decorative thumb paint is coalesced.
 // Do not put sampling, button actions or camera deltas behind this RAF.
 function paintNub(){
  nubFrame=null;if(!nub||(paintX===nubX&&paintY===nubY))return;
  paintX=nubX;paintY=nubY;
  nub.style.transform=(nubX===0&&nubY===0)?'translate(-50%, -50%)':
   'translate3d(calc(-50% + '+nubX+'px),calc(-50% + '+nubY+'px),0)';
 }
 function center(){
  mx=mz=nubX=nubY=0;if(nubFrame!==null){w.cancelAnimationFrame(nubFrame);nubFrame=null;}
  paintNub();
 }
 function reset(){
  ptrs.clear();counts.clear();held=down=0;leaveConfirm=0;stickId=lookId=null;center();
  dyaw=dpitch=0;sprint=false;mark();
 }
 function sample(){
  let a=active();if(a!==wasActive){wasActive=a;render();}
  let live=a&&playing&&visible&&!d.hidden;
  snapshot.enabled=a?1:0;snapshot.held=live?held:0;snapshot.down=live?down:0;snapshot.x=live?mx:0;snapshot.z=live?mz:0;
  snapshot.yaw=live?dyaw:0;snapshot.pitch=live?dpitch:0;down=0;dyaw=dpitch=0;return snapshot;
 }
 function spec(k,en,ms,tip,tipMs){return [k,tr(en,ms),tr(tip||en,tipMs||ms)];}
 function sets(){
  let a=[],b=[];
  const use=spec('E','Use','Guna','Use or hold for a mechanism','Guna atau tahan untuk mekanisme'),inspect=spec('I','Inspect','Periksa','Inspect a case item or open notebook','Periksa barang kes atau buka buku nota'),
   light=spec('F','Light','Suluh','Toggle flashlight','Hidupkan atau matikan lampu suluh'),run=spec('Shift','Run','Lari','Toggle sprint while moving','Tukar mod lari ketika bergerak'),pin=spec('G','Pin','Tanda','Pin your location','Tanda lokasi anda'),
   pause=spec('P','Pause','Jeda'),map=spec('M','Map','Peta'),journal=spec('J','Journal','Jurnal'),next=spec('Right','Next','Seterus'),prev=spec('Left','Back','Sebelum'),
   sound=spec('V','Sound','Bunyi'),comfort=spec('H','Motion','Gerakan'),route=spec('Q','Route','Laluan'),warning=spec('X','Ghost here','Hantu di sini'),wait=spec('B','Stay back','Jangan dekat'),
   four=['1','2','3','4'].map(k=>spec(k,k,k)),exit=spec('Escape','Close','Tutup'),host=flags&2,paired=flags&1;
  switch(mode){
   case 1:a=[spec('Enter','Begin shift','Mula syif')];if(flags&4)a.push(spec('N','Night shift','Syif malam'));b=[sound,comfort];break;
   case 2:
    a=[use,inspect,light,run];b=[map,journal,pause,spec('Tab','Next page','Hal. berikut')];
    if(paired)b.push(pin,warning,wait,route,spec('T','Radio lure','Umpan radio'),spec('Space','Call out','Beritahu'));
    if(flags&128){a=[use,...four.slice(0,paired?4:3)];b.unshift(inspect,light,run);}
    if(flags&256){a=[inspect,spec('[','◀ Claim','◀ Tuntutan'),spec(']','Claim ▶','Tuntutan ▶'),use];b.unshift(light,run);}
    if(flags&64){a=[spec('I','Close notes','Tutup nota'),spec('Tab','Next page','Hal. berikut')];b=[map,journal,pause];}
    break;
   case 3:a=[prev,next,spec('R','Radio','Radio'),spec('E','Exit CCTV','Keluar CCTV')];b=[inspect];
    if(paired)b.push(spec('Space','Call code','Sebut kod'),warning,wait);break;
   case 4:a=[spec('M','Close map','Tutup peta')];if(paired)a.push(route);b=[pause];break;
   case 5:a=[prev,next,spec('J','Close file','Tutup fail')];b=[pause];break;
   case 6:a=[spec('Enter','Resume','Sambung'),sound,comfort];if(paired)b=[spec('Leave',leaveConfirm>Date.now()?'Confirm leave':'Leave room',leaveConfirm>Date.now()?'Sahkan keluar':'Keluar bilik')];else if(flags&32)b=[spec('R','Restart','Mula semula')];break;
   case 7:a=[spec('Space','Knock','Ketuk'),spec('R','All clear','Selamat'),map];b=[warning,wait,pause];break;
   case 8:a=[spec('Space','Skip scene','Langkau')];break;
   case 9:
    if(paired){if(host)a.push(spec('R','Rematch','Main lagi'));a.push(spec('Escape','Leave','Keluar'));}
    else{a.push(spec('R','Restart','Mula semula'));if(flags&8)a.push(spec('C','Retry','Cuba lagi'));}
    if(flags&16)a.push(spec('J','Visitor File','Fail Pelawat'));break;
   case 10:a=[spec('Space','Skip','Langkau'),spec('P','Pause / play','Jeda / main'),spec('Enter','Continue','Teruskan')];break;
   case 11:a=[spec('E','Leave locker','Keluar loker'),pause];if(paired)b=[warning,wait];break;
  }
  return [a,b];
 }
 function make(name,cl,id){let n=d.createElement(name);if(cl)n.className=cl;if(id)n.id=id;return n;}
 function init(){
  if(root||!d.body)return;
  root=make('div','tw-touch','tw-touch');root.hidden=true;root.setAttribute('aria-label',tr('Touch controls','Kawalan sentuh'));
  look=make('div','tw-look','tw-look');look.setAttribute('aria-hidden','true');root.append(look);
  stick=make('div','tw-stick','tw-stick');stick.setAttribute('aria-hidden','true');nub=make('i','tw-nub');stick.append(nub);root.append(stick);
  dock=make('div','tw-dock','tw-dock');dock.setAttribute('role','group');root.append(dock);tray=make('div','tw-tools','tw-tools');tray.setAttribute('role','group');root.append(tray);
  more=make('button','tw-more','tw-more');more.type='button';more.setAttribute('aria-controls','tw-tools');root.append(more);
  tag=make('div','tw-touch-tip','tw-touch-tip');tag.setAttribute('aria-hidden','true');root.append(tag);
  d.body.append(root);
  root.addEventListener('pointerdown',start,{passive:false});
  root.addEventListener('pointermove',move,{passive:false});
  for(let type of ['pointerup','pointercancel','lostpointercapture'])root.addEventListener(type,end,{passive:false});
  root.addEventListener('contextmenu',e=>e.preventDefault());
  root.addEventListener('click',e=>{
    // Physical taps have already been received as pointer events. Keyboard or
    // assistive technology activation has zero detail; support it without a fake key event.
    e.stopPropagation();e.preventDefault();if(e.detail!==0||!visible)return;
    if(e.target===more){toggleMore();return;}
    let b=e.target.closest('button[data-key]');if(!b||b.hidden)return;let k=b.dataset.key;if(!confirmLeave(k))return;if(k==='Shift')setSprint(!sprint);else {press(k);lift(k);}
  });
 }
 function populate(panel,list){
  const need=new Map(list.map(v=>[v[0],v]));
  for(let el of [...panel.children])if(!need.has(el.dataset.key))el.remove();
  let order=0;for(let [key,name,help] of list){
   let b=[...panel.children].find(el=>el.dataset.key===key);
   if(!b){b=make('button','tw-action');b.type='button';b.dataset.key=key;panel.append(b);}
   // Style order maintains fixed action slots across notes/selector views
   // without moving an element that might currently own pointer capture.
   b.style.order=String(order++);
   if(b.textContent!==name)b.textContent=name;
   if(b.getAttribute('aria-label')!==help){b.setAttribute('aria-label',help);b.title=help;}
  }
 }
 function toggleMore(){expanded=!expanded;leaveConfirm=0;render();}
 function confirmLeave(k){if(k!=='Leave')return true;let now=Date.now();if(leaveConfirm>now){leaveConfirm=0;return true;}leaveConfirm=now+2800;render();w.setTimeout(()=>{if(leaveConfirm&&Date.now()>=leaveConfirm){leaveConfirm=0;render();}},2850);return false;}
 function render(){
  init();if(!root)return;
  const show=active()&&playing&&mode>0;
  if(visible&&!show)reset();visible=show;root.hidden=!show;
  root.dataset.mode=names[mode]||'waiting';root.dataset.paired=flags&1?'true':'false';
  if(!show){expanded=false;return;}
  let [a,b]=sets();root.dataset.menu=expanded?'open':'closed';populate(dock,a);populate(tray,b);
  dock.setAttribute('aria-label',tr('Shift controls','Kawalan syif'));tray.setAttribute('aria-label',tr('Additional controls','Kawalan tambahan'));
  tray.hidden=!expanded||!b.length;more.hidden=!b.length;more.textContent=expanded?tr('Close ×','Tutup ×'):tr('Tools','Alat');
  more.setAttribute('aria-expanded',String(expanded));more.setAttribute('aria-label',expanded?tr('Close tools','Tutup alat'):tr('More controls','Kawalan lain'));
  let travel=mode===2 && !(flags&64);stick.hidden=look.hidden=!travel;tag.hidden=!travel;
  tag.textContent=tr('DRAG TO LOOK','LERET UNTUK LIHAT');mark();
 }
 function start(e){
  if(!visible||e.button>0||ptrs.has(e.pointerId))return;
  e.preventDefault();e.stopPropagation();let el=e.target.closest('button,.tw-stick,.tw-look');if(!el)return;
  if(el===more){toggleMore();return;}
  if(el===stick && stickId===null){
   let r=stick.getBoundingClientRect();originX=r.left+r.width*.5;originY=r.top+r.height*.5;radius=Math.max(18,r.width*.39);
   stickId=e.pointerId;ptrs.set(stickId,'stick');stickMove(e);
  }else if(el===look&&lookId===null){
   // Orientation/mode changes cancel the gesture. Within one gesture the
   // viewport gain is constant: never read layout in the move hot path.
   lookGain=125/Math.max(320,Math.min(1000,root.clientWidth));
   lookId=e.pointerId;lastX=e.clientX;lastY=e.clientY;ptrs.set(lookId,'look');
  }else if(el.dataset.key){
   let k=el.dataset.key;if(!confirmLeave(k))return;
   if(k==='Shift'){setSprint(!sprint);ptrs.set(e.pointerId,'switch');}
   else{press(k);ptrs.set(e.pointerId,k);mark();}
  }else return;
  try{el.setPointerCapture(e.pointerId);}catch(_){}
 }
 function stickMove(e){
  let x=(e.clientX-originX)/radius,y=(e.clientY-originY)/radius,m=Math.hypot(x,y);
  if(m>1){x/=m;y/=m;m=1;}let gain=m<.105?0:(m-.105)/(.895*Math.max(.0001,m));
  mx=x*gain;mz=-y*gain;
  nubX=Math.round(x*radius*56)*.01;nubY=Math.round(y*radius*56)*.01;
  if(nubFrame===null&&(nubX!==paintX||nubY!==paintY))nubFrame=w.requestAnimationFrame(paintNub);
 }
 // Use the received endpoint, never extrapolation. Intermediate coalesced events
 // telescope to the same net displacement. The sum is drained exactly once by
 // the next Unity frame, including at low FPS and across multiple short swipes.
 function lookMove(e){
  let x=e.clientX,y=e.clientY;if(!Number.isFinite(x)||!Number.isFinite(y))return;
  dyaw+=(x-lastX)*lookGain;dpitch+=(y-lastY)*lookGain;lastX=x;lastY=y;
 }
 function move(e){
  let kind=ptrs.get(e.pointerId);if(!kind)return;e.preventDefault();e.stopPropagation();
  if(kind==='stick')stickMove(e);
  if(kind==='look')lookMove(e);
 }
 function end(e){
  let p=ptrs.get(e.pointerId);if(!p)return;e.preventDefault();e.stopPropagation();ptrs.delete(e.pointerId);
  if(p==='stick'){stickId=null;center();setSprint(false);}else if(p==='look'){
   // Some platforms deliver the final coordinate only with pointerup.
   if(e.type==='pointerup')lookMove(e);
   else dyaw=dpitch=0;
   lookId=null;
  }
  else if(p!=='switch'){lift(p);if(e.type==='pointercancel')down&=~bit[p];mark();}
 }
 function releaseOnLostFocus(){reset();expanded=false;render();}
 function setView(m,f){
  m=(m|0);f=(f|0);if(m===mode&&f===flags)return;
  // Crossing a mode boundary must not carry a held action into the next view.
  // Non-modal changes (e.g. walking within reach of a register) keep joystick ownership.
  if(m!==mode||((f^flags)&64)){reset();expanded=false;}
  mode=m>=0&&m<names.length?m:0;flags=f;render();
 }
 const api={active,setView,sample,
  setPlaying(on){on=!!on;if(on===playing)return;playing=on;reset();expanded=false;render();},
  setLanguage(value){lang=String(value).toLowerCase().startsWith('en')?'en':'ms';render();},
  setEnabled(v){pref=v==='auto'||v===null||v===undefined?null:!!v;try{if(pref===null)w.localStorage.removeItem(STORE);else w.localStorage.setItem(STORE,pref?'on':'off');}catch(_){}
   reset();expanded=false;wasActive=active();render();}, reset:releaseOnLostFocus};
 w.TW19Touch=api;
 if(d.readyState==='loading')d.addEventListener('DOMContentLoaded',render,{once:true});else render();
 d.addEventListener('visibilitychange',()=>{if(d.hidden)releaseOnLostFocus();});
 w.addEventListener('blur',releaseOnLostFocus);w.addEventListener('pagehide',releaseOnLostFocus);w.addEventListener('orientationchange',releaseOnLostFocus);
 if(coarseQuery){const changed=e=>{coarse=!!e.matches;if(pref===null)releaseOnLostFocus();};
  if(coarseQuery.addEventListener)coarseQuery.addEventListener('change',changed);
  else if(coarseQuery.addListener)coarseQuery.addListener(changed);
 }
})(window,document);

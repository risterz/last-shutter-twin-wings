/* Separate input lane: screen coordinates only, never object IDs or game commands. */
(function(w,d){
'use strict';
let pid=null,serial=0,ox=0,oy=0,nx=0,ny=0,when=0,pending=0,tapX=0,tapY=0,rx=0,ry=0,rw=1,rh=1;
const HOLD=230, SLOP=9, AGE=900;
const live=()=>{const r=d.getElementById('tw-touch');return !!(r&&!r.hidden&&r.dataset.mode==='play'&&r.dataset.menu!=='open'&&d.getElementById('tw-look')&&!d.getElementById('tw-look').hidden&&!d.hidden);};
function clear(){pid=null;pending=0;}
function start(e){if(e.target.id!=='tw-look'||e.pointerType==='mouse'||e.button>0||pid!==null||!live())return;
 const hud=d.getElementById('tw21-objective-body');if(hud&&!hud.hidden){const h=hud.getBoundingClientRect();if(h.width>0&&h.height>0&&e.clientX>=h.left&&e.clientX<=h.right&&e.clientY>=h.top&&e.clientY<=h.bottom)return;}
 const canvas=d.getElementById('unity-canvas');if(!canvas)return;
 const r=canvas.getBoundingClientRect();if(r.width<2||r.height<2||e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom)return;
 rx=r.left;ry=r.top;rw=r.width;rh=r.height;ox=e.clientX;oy=e.clientY;nx=(ox-rx)/rw;ny=1-(oy-ry)/rh;
 pid=e.pointerId;serial=(serial+1)&0x3fffffff;if(!serial)serial=1;when=performance.now();pending=0;
}
function move(e){if(e.pointerId!==pid)return;
 const beyond=(q)=>Math.hypot(q.clientX-ox,q.clientY-oy)>SLOP;
 const samples=e.getCoalescedEvents&&e.getCoalescedEvents();if(beyond(e)||(samples&&samples.some(beyond))){clear();return;}
 nx=(e.clientX-rx)/rw;ny=1-(e.clientY-ry)/rh;
}
function end(e){if(e.pointerId!==pid)return;
 if(e.type!=='pointerup'){clear();return;}move(e);if(e.pointerId!==pid||!live()){clear();return;}
 pending=performance.now()+AGE;tapX=nx;tapY=ny;pid=null;
}
const noCapture={capture:true,passive:true};
d.addEventListener('pointerdown',start,noCapture);d.addEventListener('pointermove',move,noCapture);
for(const k of ['pointerup','pointercancel','lostpointercapture'])d.addEventListener(k,end,noCapture);
for(const k of ['blur','pagehide','orientationchange','resize'])w.addEventListener(k,clear);
d.addEventListener('visibilitychange',clear);
const frame={state:0,id:0,x:0,y:0};
w.TW21WorldTap={clear,sample(){frame.state=0;if(pid===null&&!pending)return frame;
 if(!live()){clear();return frame;}const t=performance.now();frame.id=serial;
 if(pending){if(t<=pending){frame.x=tapX;frame.y=tapY;frame.state=1;}pending=0;}
 else {frame.x=nx;frame.y=ny;frame.state=t-when>=HOLD?2:3;}
 return frame;}};
})(window,document);

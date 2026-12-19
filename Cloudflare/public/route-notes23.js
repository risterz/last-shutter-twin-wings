/* The solo directory's optional reading page. All task text comes from the current
   Unity simulation; the sole outgoing action is a request to turn this page. */
(() => {
  'use strict';
  let root,button,panel,title,destination,lead,detail,trip,mode=0,pending=0;
  const canvas=document.getElementById('unity-canvas');
  let notebookOwnsTab=false;
  // Prevent only plain Tab's browser focus traversal, without consuming the key from Unity.
  // This listener is attached to the game canvas, never the document or an accessible control.
  if(canvas)canvas.addEventListener('keydown',e=>{
    if(notebookOwnsTab && e.key==='Tab' && !e.shiftKey && !e.altKey && !e.ctrlKey && !e.metaKey &&
       document.activeElement===canvas && document.pointerLockElement===canvas && document.hasFocus() &&
       document.body.classList.contains('playing') && !document.hidden)e.preventDefault();
  },true);
  const eligible=()=>!!root&&!root.hidden&&root.dataset.mode==='map'&&root.dataset.paired==='false'&&root.dataset.menu!=='open'&&!document.hidden&&mode>0;
  const label=(el,msg)=>{if(el.textContent!==msg)el.textContent=msg;};
  function line(tag,cls,parent){const n=document.createElement(tag);n.className=cls;parent.append(n);return n;}
  function init(){
    const r=document.getElementById('tw-touch');if(!r)return false;if(root===r)return true;
    root=r;pending=0;
    button=line('button','tw23-notes-toggle',r);button.id='tw23-notes-toggle';button.type='button';button.hidden=true;
    panel=line('section','tw23-notes-page',r);panel.id='tw23-notes-page';panel.hidden=true;
    button.setAttribute('aria-controls',panel.id);panel.setAttribute('aria-labelledby','tw23-notes-title');
    title=line('h2','tw23-notes-title',panel);title.id='tw23-notes-title';destination=line('h3','tw23-notes-place',panel);
    lead=line('p','tw23-notes-lead',panel);detail=line('p','tw23-notes-detail',panel);trip=line('p','tw23-notes-trip',panel);
    for(const kind of ['pointerdown','pointermove','pointerup','pointercancel','click'])panel.addEventListener(kind,e=>e.stopPropagation());
    for(const kind of ['pointerdown','pointermove','pointerup','pointercancel'])button.addEventListener(kind,e=>e.stopPropagation());
    button.addEventListener('click',e=>{e.preventDefault();e.stopPropagation();if(eligible())pending=1;});
    return true;
  }
  function paint(next,bm,place,clue,extra,recovery){
    mode=next|0;
    if(!mode&&!root)return;
    if(!init())return;
    if(!mode)pending=0;
    const open=mode===2;
    root.dataset.route23=open?'open':mode?'ready':'off';
    button.hidden=!mode;panel.hidden=!open;
    button.setAttribute('aria-expanded',String(open));
    label(button,open?(bm?'Kembali ke peta':'Back to map'):(bm?'Nota rondaan':'Field notes'));
    label(title,bm?'SOLO / NOTA RONDAAN':'SOLO / FIELD NOTES');
    label(destination,place);label(lead,clue);label(detail,extra);label(trip,recovery);detail.hidden=!extra;trip.hidden=!recovery;
  }
  document.addEventListener('visibilitychange',()=>{pending=0;});
  window.addEventListener('pagehide',()=>{pending=0;});
  window.TWRouteNotes23=Object.freeze({notebook(owned){notebookOwnsTab=owned===true;},paint,take(){const out=eligible()?pending:0;pending=0;return out;}});
})();

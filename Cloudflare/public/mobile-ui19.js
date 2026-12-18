/* Twin Wings phone shell. No network calls and no changes to keyboard defaults. */
(() => {
  'use strict';
  const d=document, el=id=>d.getElementById(id), html=d.documentElement;
  const input=()=>window.TW19Touch, active=()=>!!input()?.active?.();
  const mq=q=>window.matchMedia?.(q)?.matches||false;
  const en=()=>html.lang.toLowerCase().startsWith('en');
  let locked=false, queued=false, wakeAudio=null, rotateDismissed=false;
  let mode, card, detail, hint, clearHint, footer, tip, rotate, description, copyText, label, guide, guideItems;
  const text=(n,t)=>{if(n&&n.textContent!==t)n.textContent=t;};
  function node(tag,cls,parent){const x=d.createElement(tag);if(cls)x.className=cls;if(parent)parent.appendChild(x);return x;}
  function capDpr(w,h,dpr,on=active()){
    const base=Math.min(1.5,Math.max(.5,Number(dpr)||1));
    if(!on)return base;
    // CSS-pixel text/UI stays crisp on typical phones. A large tablet still
    // has a hard initial framebuffer budget separate from Unity's scene LOD.
    return Math.min(base,1,Math.sqrt(860160/Math.max(1,(Number(w)||1)*(Number(h)||1))));
  }
  function paint(){
    const isMobile=active(),english=en();
    html.classList.toggle('tw19-mobile',isMobile);
    html.classList.toggle('tw19-can-touch',(navigator.maxTouchPoints||0)>0||mq('(any-pointer:coarse)')||isMobile);
    if(!card)return;
    const showConfig=html.classList.contains('tw19-can-touch');
    card.hidden=!showConfig;
    mode.disabled=locked;
    const curr=input()?.preference?.();
    if(['auto','touch','desktop','keyboard'].includes(curr)) mode.value=curr==='desktop'?'keyboard':curr;
    text(label,english?'Controls':'Kawalan');
    text(mode.options[0],english?'Automatic':'Automatik');
    text(mode.options[1],english?'Touch':'Sentuh');
    text(mode.options[2],english?'Keyboard + mouse':'Papan kekunci + tetikus');
    text(detail,locked?(english?'Reload the lobby to change the control setup.':'Muat semula lobi untuk menukar tetapan kawalan.'):(isMobile?(english?'Touch enabled · Low graphics':'Sentuhan aktif · Grafik rendah'):(english?'Keyboard controls enabled':'Kawalan papan kekunci aktif')));
    text(guide,english?'Phone field guide':'Panduan telefon');
    text(guideItems,english?'Left thumb: move. Swipe the view: look. Hold Use for cranks and doors. Open Tools for the map, casebook and radio. Play sideways for the widest view.':'Ibu jari kiri: bergerak. Leret paparan: pandang. Tahan Guna untuk engkol dan pintu. Buka Alat untuk peta, buku kes dan radio. Pegang melintang untuk paparan luas.');
    if(footer)text(footer,isMobile?(english?'Touch controls':'Kawalan sentuh'):(english?'Keyboard + mouse':'Papan kekunci + tetikus'));
    if(tip)text(tip,isMobile?(english?'Same Wi-Fi co-op: open the phone link supplied by the host, then enter the room code.':'Ko-op Wi-Fi sama: buka pautan telefon daripada hos, kemudian masukkan kod bilik.'):(english?tip.dataset.en:tip.dataset.tw19Bm));
    text(description,english?'Turn your phone sideways for a wider view.':'Pusing telefon melintang untuk paparan lebih luas.');
    text(clearHint,english?'Dismiss':'Tutup');
    rotate.hidden=!isMobile||!d.body.classList.contains('playing')||!mq('(orientation: portrait)')||rotateDismissed;
    if(!mq('(orientation: portrait)'))rotateDismissed=false;
    const viewport=window.visualViewport;
    // Avoid resizing the whole lobby while a software keyboard edits a code.
    if(d.body.classList.contains('playing')&&isMobile&&(viewport?.scale??1)===1){
      const hh=Math.floor(viewport?.height||window.innerHeight);
      const ww=Math.floor(viewport?.width||window.innerWidth);
      html.style.setProperty('--tw19-h',hh+'px');html.style.setProperty('--tw19-w',ww+'px');
    }
  }
  function schedule(){if(!queued){queued=true;requestAnimationFrame(()=>{queued=false;paint();});}}
  function mount(){
    const profile=el('profile-form'), desk=d.querySelector('.desk');
    if(!desk||!profile)return;
    card=node('section','tw19-brief',null);card.id='tw19-device';card.hidden=true;profile.after(card);
    const row=node('div','tw19-setup-row',card);label=node('label','',row);label.htmlFor='tw19-control-mode';
    mode=node('select','',row);mode.id='tw19-control-mode';mode.setAttribute('aria-describedby','tw19-mode-detail');
    for(const v of ['auto','touch','keyboard']){const o=node('option','',mode);o.value=v;}
    try{const v=localStorage.getItem('tw19.shell-input-choice');if(['auto','touch','keyboard'].includes(v))mode.value=v;}catch{}
    mode.addEventListener('change',()=>{const v=mode.value;input()?.setEnabled?.(v==='auto'?null:v==='touch');try{localStorage.setItem('tw19.shell-input-choice',v);}catch{}paint();});
    detail=node('span','tw19-mode-detail',card);detail.id='tw19-mode-detail';
    const book=node('details','tw19-guide',card);guide=node('summary','',book);guideItems=node('p','',book);
    rotate=node('div','tw19-rotate',d.body);rotate.id='tw19-rotate';rotate.hidden=true;hint=node('div','',rotate);
    const icon=node('span','tw19-orientation-icon',hint);icon.setAttribute('aria-hidden','true');text(icon,'↻');
    description=node('span','',hint);clearHint=node('button','',rotate);clearHint.type='button';clearHint.onclick=()=>{rotateDismissed=true;paint();};
    footer=d.querySelector('footer [data-en="Keyboard + mouse"]');tip=d.querySelector('#lobby .tip');
    if(tip)tip.dataset.tw19Bm='Isyarat: X · Hantu di sini    /    B · Jangan datang dulu    /    G · Tanda lokasi';
    new MutationObserver(schedule).observe(html,{attributes:true,attributeFilter:['lang']});
    new MutationObserver(schedule).observe(d.body,{attributes:true,attributeFilter:['class']});
    window.addEventListener('resize',schedule);window.addEventListener('orientationchange',schedule);
    window.visualViewport?.addEventListener('resize',schedule);
    for(const e of ['pointerdown','touchend','click'])d.addEventListener(e,ev=>{if(ev.isTrusted&&active()&&!d.hidden&&wakeAudio)wakeAudio();},{capture:true,passive:true});
    paint();
  }
  window.TW19MobileUI=Object.freeze({active,refresh:schedule,
    lock:()=>{locked=true;paint();},
    bindAudio:fn=>{if(typeof fn==='function')wakeAudio=fn;},
    dpr:()=>capDpr(innerWidth,innerHeight,devicePixelRatio),capDpr});
  if(d.readyState==='loading')d.addEventListener('DOMContentLoaded',mount,{once:true});else mount();
})();

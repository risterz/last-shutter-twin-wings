mergeInto(LibraryManager.library,{
  TW21_UIObjective:function(task,meta,stamina){
    var u=window.TW21Objective;if(u)u.update(UTF8ToString(task),UTF8ToString(meta),stamina|0);
  },
  TW19_UIReadMode:function(){
    return window.TW19MobileUI && window.TW19MobileUI.active() ? 1 : 0;
  },
  TW19_UIArmAudio:function(){
    if(!window.TW19MobileUI)return;
    window.TW19MobileUI.bindAudio(function(){
      // Use the one Unity audio mixer. Never allocate an extra AudioContext,
      // override mute settings, or resume sound while the tab is hidden.
      if(typeof WEBAudio==="undefined" || !WEBAudio.audioContext)return;
      var c=WEBAudio.audioContext;
      if(c.state!=="suspended" && c.state!=="interrupted")return;
      try{var p=c.resume();if(p&&p.catch)p.catch(function(){});}catch(e){}
    });
  }
});

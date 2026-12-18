mergeInto(LibraryManager.library,{
 TW19_ReadInput:function(p){
  var t=window.TW19Touch, s=t&&t.sample(),i=p>>2;
  HEAP32[i]=s&&s.enabled?1:0;
  HEAP32[i+1]=s?s.held:0;HEAP32[i+2]=s?s.down:0;
  HEAPF32[i+3]=s?s.x:0;HEAPF32[i+4]=s?s.z:0;
  HEAPF32[i+5]=s?s.yaw:0;HEAPF32[i+6]=s?s.pitch:0;
 },
 TW19_SetView:function(mode,flags){var t=window.TW19Touch;if(t)t.setView(mode,flags);}
});

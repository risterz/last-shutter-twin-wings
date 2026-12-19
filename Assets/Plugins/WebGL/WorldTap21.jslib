mergeInto(LibraryManager.library,{
 TW21_ReadTap:function(p){var a=window.TW21WorldTap,s=a&&a.sample(),i=p>>2;HEAP32[i]=s?s.state:0;HEAP32[i+1]=s?s.id:0;HEAPF32[i+2]=s?s.x:0;HEAPF32[i+3]=s?s.y:0;}
});

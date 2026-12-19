mergeInto(LibraryManager.library,{
  // The UI owns this cached local preference. Do not read storage, use DOM
  // geometry or dispatch game events on a Unity frame. Missing/invalid = v21.
  TW22_QualityRead:function(){
    try{
      var q=window.TwinWingsQuality22;
      var value=q && typeof q.get==="function" ? q.get() : 1;
      return value===0 || value===2 ? value : 1;
    }catch(_){return 1;}
  }
});

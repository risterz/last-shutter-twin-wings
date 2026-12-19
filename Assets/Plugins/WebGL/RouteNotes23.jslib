mergeInto(LibraryManager.library,{
 TW23_NotebookTab:function(owned){if(window.TWRouteNotes23)window.TWRouteNotes23.notebook(owned!==0);},
 TW23_RouteCommand:function(){return window.TWRouteNotes23?window.TWRouteNotes23.take():0;},
 TW23_RouteView:function(mode,bm,p,l,d,t){
   if(window.TWRouteNotes23)window.TWRouteNotes23.paint(mode,bm,UTF8ToString(p),UTF8ToString(l),UTF8ToString(d),UTF8ToString(t));
 }
});

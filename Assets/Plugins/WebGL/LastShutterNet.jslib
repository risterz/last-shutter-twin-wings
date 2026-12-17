// Compiled into Unity's WebGL module. The surrounding page owns the socket
// and supplies a same-origin endpoint. No global Unity instance is required.
mergeInto(LibraryManager.library, {
  LSNet_Connect: function(urlPtr) {
    var url = UTF8ToString(urlPtr);
    if (!window.LastShutterRooms) {
      setTimeout(function() { SendMessage("LastShutterNet", "OnNetClose", "Room page unavailable."); }, 0);
      return;
    }
    window.LastShutterRooms.connect(url,
      function() { SendMessage("LastShutterNet", "OnNetOpen", ""); },
      function(s) { SendMessage("LastShutterNet", "OnNetMessage", s); },
      function(s) { SendMessage("LastShutterNet", "OnNetClose", s); });
  },
  LSNet_Send: function(msgPtr) {
    if (window.LastShutterRooms) window.LastShutterRooms.send(UTF8ToString(msgPtr));
  },
  LSNet_Close: function() {
    if (window.LastShutterRooms) window.LastShutterRooms.close();
  },
  LSNet_State: function(kindPtr, valuePtr) {
    if (window.LastShutterRooms)
      window.LastShutterRooms.state(UTF8ToString(kindPtr), UTF8ToString(valuePtr));
  },
  // Local presentation only. No room, profile, or relay data is consulted.
  LSNet_IsMalay: function() {
    var lobby = window.LastShutterRooms;
    return lobby && typeof lobby.language === "function" && lobby.language() === "en" ? 0 : 1;
  },
  LSNet_HasLobby: function() {
    return window.LastShutterRooms ? 1 : 0;
  }
});

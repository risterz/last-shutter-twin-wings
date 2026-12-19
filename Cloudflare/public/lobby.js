(() => {
  "use strict";

  const $ = id => document.getElementById(id);
  const canvas = $("unity-canvas");
  const codeValid = s => /^[A-HJ-NP-Z2-9]{4}$/.test(s);
  const incoming = (new URL(location.href).searchParams.get("room") || "").trim().toUpperCase();
  const wsURL = (location.protocol === "https:" ? "wss://" : "ws://") + location.host + "/ws";
  const receiver = "LastShutterNet";
  // The lobby and the Unity player are cached and updated independently.
  const lobbyBuild = 22;
  const reloadMessage = "Game versions don’t match. Reload both tabs and create a new shift.";
  const reloadButton = $("reload-build");
  reloadButton?.addEventListener("click", () => location.reload());
  let engine, loading, socket, heartbeat, handshake, currentCode = "", currentRole = "";
  let attempt = 0, connected = false, inGame = false, wantsPointer = false, entered = false;
  let booted = false, configured = false, unlockTimer, pendingStart = false, progressValue = 0;
  const unity = (method, arg = "") => engine && engine.SendMessage(receiver, method, arg);
  const visible = (id, on) => { $(id).hidden = !on; };
  // The three co-op escape routes and the separate unlockable ending are
  // recorded once per browser profile. Bits stay local and never leave this
  // page over the network. Codes below come from Unity, not room results.
  const endingsKey = "last-shutter.twin-wings.endings.v1";
  const endingTotal = 4;
  const allEndingBits = (1 << endingTotal) - 1;
  function validBits(value) {
    return Number.isInteger(value) && value >= 0 && value <= allEndingBits ? value : 0;
  }
  function storedEndings() {
    try {
      const stored = localStorage.getItem(endingsKey);
      return stored === null ? 0 : validBits(JSON.parse(stored));
    } catch { return 0; }
  }
  let endingBits = storedEndings();
  function countEndings() {
    let count = 0;
    for (let bits = endingBits; bits; bits &= bits - 1) ++count;
    return count;
  }
  function paintEnding(id, value) {
    const entry = $(id);
    if (!entry) return; // cached HTML shell
    const tally = Number.isInteger(value) && value >= 0 && value <= endingTotal
      ? String(value) + "/" + endingTotal : "—";
    if (entry.textContent !== tally) entry.textContent = tally;
    entry.parentElement?.style.setProperty("--collected", tally !== "—" ? value / endingTotal : 0);
  }
  function paintLocalEndings() {
    paintEnding("local-endings", countEndings());
    if (currentRole === "host" || currentRole === "guest")
      paintEnding(currentRole + "-endings", countEndings());
  }
  function mergeEndings(bits) {
    const stored = storedEndings();
    endingBits |= stored | bits;
    if (endingBits !== stored) {
      try { localStorage.setItem(endingsKey, JSON.stringify(endingBits)); } catch { /* tab only */ }
    }
    paintLocalEndings();
  }
  // Unity passes a whole award in one callback, never a raw room result.
  // Exactly one route bit is always present, with an optional unlock bit.
  function recordEnding(award) {
    if (!inGame || !link?.admission ||
        (award !== "1" && award !== "2" && award !== "5" && award !== "6" && award !== "8" && award !== "12")) return;
    mergeEndings(Number(award));
  }
  // Another tab using the same browser profile may finish a shift. A tab with
  // its own storage or room reservation maintains its own independent history.
  window.addEventListener("storage", event => {
    if (event.key !== endingsKey || event.newValue === null) return;
    // Merge the event's snapshot as well as the latest value: another tab
    // may already have overwritten the intermediate write. Set only on
    // change, so concurrent awards converge without write/event loops.
    try { mergeEndings(validBits(JSON.parse(event.newValue))); }
    catch { /* ignore a corrupted storage event */ }
  });

  // Keep language local to this browser, never on an invite, profile or relay.
  // Each open tab owns its choice so a second player can play in English.
  const languageKey = "last-shutter.language.v1";
  const picker = $("language");
  let language = "ms";
  let languageLocked = false;
  let returnToLobby = null;
  try {
    if (localStorage.getItem(languageKey) === "en") language = "en";
  } catch { /* In private browsing the current tab still has a choice. */ }
  // A previously loaded Unity scene has baked-in signs. After leaving a room,
  // changing language reloads that scene, never an active session. Carry only
  // this tab's draft fields through that one reload, even with storage denied.
  try {
    const prior = window.history?.state;
    if (prior?.twinWingsLanguageChange) {
      const { twinWingsLanguageChange: pending, ...rest } = prior;
      window.history.replaceState(rest, "");
      if (pending.language === "ms" || pending.language === "en") {
        language = pending.language;
        returnToLobby = pending;
        endingBits |= validBits(pending.endingBits);
      }
    }
  } catch { /* localStorage alone suffices on most browsers. */ }

  // Match canonical messages only when drawing them. The error callback and
  // build-mismatch/reconnect decisions continue to use the original values.
  const ms = new Map(Object.entries({
    "You have an invite. Join Shift to check in.": "Anda dijemput. Pilih Sertai bilik untuk masuk.",
    "Invalid invite. Ask your partner for a four-character code.": "Jemputan tidak sah. Minta kod empat aksara daripada rakan.",
    "Enter the four characters shown by your partner.": "Masukkan kod empat aksara daripada rakan. Jangan gunakan I, O, 0 atau 1.",
    "Enter a valid display name and select a character.": "Masukkan nama pemain yang sah dan pilih watak.",
    "Choose a name and character again.": "Pilih nama dan watak sekali lagi.",
    "Updating your profile…": "Mengemas kini profil…",
    "The roster could not be updated.": "Senarai pengawal tidak dapat dikemas kini.",
    "You can edit your profile in the lobby.": "Anda boleh ubah profil di lobi.",
    "Wait a moment before changing your profile again.": "Tunggu sebentar sebelum mengubah profil lagi.",
    "Guard 1": "Pengawal 1",
    "Guard 2": "Pengawal 2",
    "Male": "Lelaki",
    "Female": "Wanita",
    "Guard 01 · Host": "Pengawal 01 · Hos",
    "Guard 02 · Guest": "Pengawal 02 · Rakan",
    "Copy Invite Link": "Salin pautan jemputan",
    "Invite copied ✓": "Pautan disalin ✓",
    "Copy the selected link and send it to your partner.": "Salin pautan yang dipilih dan hantar kepada rakan.",
    "Waiting for partner": "Menunggu rakan",
    "Waiting for partner…": "Menunggu rakan…",
    "Waiting for your partner": "Menunggu rakan",
    "Waiting for your partner.": "Menunggu rakan.",
    "Both guards checked in.": "Kedua-dua pengawal sudah mendaftar masuk.",
    "2/2 Ready · Waiting for the host to start.": "2/2 bersedia · Menunggu hos memulakan syif.",
    "Waiting for both malls to load…": "Menunggu permainan dimuatkan untuk kedua-dua pemain…",
    "Loading Galeri Seri": "Memuatkan Galeri Seri",
    "Opening Galeri Seri…": "Membuka Galeri Seri…",
    "Opening a new shift…": "Memulakan syif baharu…",
    "Waking server…": "Menyambung ke pelayan…",
    "Click to Resume": "Klik untuk sambung",
    "Click to Enter Mall": "Klik untuk masuk ke Galeri Seri",
    "Bring this window to the front, then click to capture the mouse.": "Aktifkan tetingkap ini, kemudian klik untuk mengunci tetikus.",
    "Use a desktop browser with mouse capture enabled.": "Gunakan pelayar komputer yang membenarkan kuncian tetikus.",
    "Leave the shift to change language.": "Keluar dari syif untuk menukar bahasa.",
    "Changing language reloads the game.": "Menukar bahasa akan memuatkan semula permainan.",
    "Reconnecting your radio": "Menyambung semula radio",
    "Syncing both guard posts": "Menyelaraskan kedua-dua pos pengawal",
    "Reconnect window expired. Create a new shift.": "Masa untuk menyambung semula sudah tamat. Cipta bilik baharu.",
    "This shift is no longer available. Create a new shift.": "Syif ini sudah tamat. Cipta bilik baharu.",
    "Your partner left the shift. Create or join a new shift.": "Rakan telah keluar. Cipta atau sertai bilik baharu.",
    "Partner disconnected.": "Sambungan rakan terputus.",
    "The shift ended. Create a new room.": "Syif tamat. Cipta bilik baharu.",
    "Waiting for the previous link to close.": "Menunggu sambungan terdahulu ditutup.",
    "Game versions don’t match. Reload both tabs and create a new shift.": "Versi permainan berbeza. Muat semula kedua-dua tab dan cipta bilik baharu.",
    "The game files are unavailable. Reload and try again.": "Fail permainan tidak tersedia. Muat semula dan cuba lagi.",
    "The game could not load. Reload and try again.": "Permainan gagal dimuatkan. Muat semula dan cuba lagi.",
    "The mall did not finish starting. Reload to try again.": "Galeri Seri gagal dimuatkan sepenuhnya. Muat semula untuk mencuba lagi.",
    "Could not start the mall. Reload to try again.": "Galeri Seri tidak dapat dibuka. Muat semula untuk mencuba lagi.",
    "Timed out. Check your connection and try again.": "Masa menunggu tamat. Semak sambungan dan cuba lagi.",
    "Connection lost. Create or join another shift.": "Sambungan terputus. Cipta atau sertai bilik lain.",
    "Connection lost.": "Sambungan terputus.",
    "Connection timed out.": "Masa sambungan tamat.",
    "The connection fell behind. Rejoin the shift.": "Sambungan terlalu perlahan. Sertai semula syif.",
    "The shift could not synchronise. Join again.": "Syif tidak dapat diselaraskan. Sertai semula.",
    "Online shifts are available on the web.": "Syif dalam talian tersedia di web.",
    "Room page unavailable.": "Halaman bilik tidak tersedia.",
    "Room unavailable.": "Bilik tidak tersedia.",
    "Invalid session.": "Sesi tidak sah.",
    "Invalid room address.": "Alamat bilik tidak sah.",
    "Invalid room response. Start a new shift.": "Respons bilik tidak sah. Mulakan syif baharu.",
    "Invalid invite. Check the four-character room code.": "Jemputan tidak sah. Semak kod bilik empat aksara.",
    "Use four letters or digits, excluding I, O, 0 and 1.": "Gunakan empat huruf atau angka, kecuali I, O, 0 dan 1.",
    "No open shift with that code.": "Tiada bilik dibuka dengan kod itu.",
    "Both posts are occupied.": "Bilik sudah penuh.",
    "All guard posts are occupied. Try later.": "Semua pos pengawal penuh. Cuba lagi nanti.",
    "Already on duty.": "Anda sudah bertugas.",
    "Leave this shift before joining another.": "Keluar dari syif ini sebelum menyertai syif lain.",
    "Create or join a shift first.": "Cipta atau sertai bilik dahulu.",
    "Wait a moment and try again.": "Tunggu sebentar dan cuba lagi.",
    "Please wait before retrying.": "Sila tunggu sebentar sebelum mencuba lagi.",
    "That shift has ended.": "Syif itu sudah tamat.",
    "Only the host can start a shift.": "Hanya hos boleh memulakan syif.",
    "The shift has started.": "Syif sudah bermula.",
    "Only the host can start a rematch.": "Hanya hos boleh memulakan permainan semula.",
    "Start this shift first.": "Mulakan syif ini dahulu.",
    "Wait before another rematch.": "Tunggu sebentar sebelum bermain semula.",
    "Wait for both players to start.": "Tunggu kedua-dua pemain bermula.",
    "Expected a JSON message.": "Mesej mestilah dalam format JSON.",
    "Invalid message.": "Mesej tidak sah.",
    "Unknown message.": "Mesej tidak dikenali.",
    "Invalid gameplay packet.": "Data permainan tidak sah.",
    "Host state only.": "Hanya hos boleh menghantar status ini.",
    "Guest action only.": "Hanya rakan boleh melakukan tindakan ini.",
    "Already handled this packet.": "Data ini sudah diproses."
  }));
  const tr = text => language === "ms" && text ? ms.get(text) ?? text : text;
  const fields = [];
  for (const [key, attribute] of [["data-en", ""], ["data-en-aria", "aria-label"],
    ["data-en-placeholder", "placeholder"], ["data-en-title", "title"]]) {
    for (const node of document.querySelectorAll?.("[" + key + "]") ?? []) {
      const bm = attribute ? node.getAttribute(attribute) : node.textContent;
      fields.push({ node, attribute, bm, en: node.getAttribute(key) });
    }
  }
  let statusMessage = "", statusError = false, statusSuffix = "";
  function paintStatus() {
    const translated = language === "ms" && statusError && statusMessage && !ms.has(statusMessage)
      ? "Permainan terganggu. Muat semula dan cuba lagi." : tr(statusMessage);
    $("status").textContent = translated + statusSuffix;
  }
  function lockLanguage(locked) {
    languageLocked = locked;
    if (!picker) return;
    picker.disabled = locked;
    const note = $("language-note");
    note.hidden = !locked && !loading;
    note.textContent = note.hidden ? "" : tr(locked ? "Leave the shift to change language."
      : "Changing language reloads the game.");
  }
  function paintLanguage() {
    window.TW19Touch?.setLanguage(language); window.TW19MobileUI?.refresh();
    if (document.documentElement) document.documentElement.lang = language === "ms" ? "ms-MY" : "en";
    document.title = "Last Shutter: Twin Wings · " + (language === "ms" ? "Karya" : "Made by") + " Risterz";
    if (picker) picker.value = language;
    for (const { node, attribute, bm, en } of fields) {
      const text = language === "ms" ? bm : en;
      if (attribute) node.setAttribute(attribute, text);
      else node.textContent = text;
    }
    $("copy").textContent = tr("Copy Invite Link");
    $("resume").textContent = tr("Click to Enter Mall");
    $("link-message").textContent = tr("Reconnecting your radio");
    paintStatus();
    paintLocalEndings();
    showRoster(null);
    lockLanguage(false);
    paintFocusNote();
  }
  function changeLanguage(next) {
    if (picker) picker.value = language;
    if (languageLocked || (next !== "ms" && next !== "en") || next === language) return;
    language = next;
    try { localStorage.setItem(languageKey, language); } catch { /* tab-only preference */ }
    if (loading) {
      const profile = flushProfile({ finalize: true });
      try {
        window.history.replaceState({ ...window.history.state,
          twinWingsLanguageChange: { language, profile, draft: $("code").value, endingBits } }, "");
      } catch { /* storage or the original invite URL is still available */ }
      location.reload();
      return;
    }
    paintLanguage();
  }

  const status = (message, error = false, suffix = "") => {
    $("status").classList.toggle("error", error);
    statusMessage = message;
    statusError = error;
    statusSuffix = suffix;
    paintStatus();
    // A tab with an older HTML shell may not have the button. Keep the text.
    if (reloadButton) reloadButton.hidden = message !== reloadMessage;
  };
  let phonePairOrigin = null;
  if(location.hostname==="127.0.0.1" && location.port==="41278" && new URL(location.href).searchParams.get("wifi")==="1") {
    fetch("/api/phone-session",{cache:"no-store",credentials:"same-origin",redirect:"error"}).then(async response=>{
      if(!response.ok)return;const entry=await response.json(),url=new URL(entry.phoneOrigin);
      const fields=url.hostname.split(".").map(Number);
      if(url.protocol!=="http:"||url.origin!==entry.phoneOrigin||url.port!=="41278"||url.username||url.password||
         fields.length!==4 || fields.some(x=>!Number.isInteger(x)||x<0||x>255) ||
         !(fields[0]===10||(fields[0]===172&&fields[1]>=16&&fields[1]<=31)||(fields[0]===192&&fields[1]===168)))return;
      phonePairOrigin=url.origin;if(currentCode) $("invite").value=inviteURL();
    }).catch(()=>{/* Desktop localhost still works; host console also displays the phone address. */});
  }
  const inviteURL = () => {
    const url = new URL(location.pathname, phonePairOrigin || location.origin);
    url.searchParams.set("room", currentCode);
    return url.href;
  };

  // The browser remembers a convenience preference, not the room code or
  // the partner's profile. Storage can be unavailable in private/embed modes.
  const profileKey = "last-shutter.profile.v1";
  const username = $("username");
  const characterMale = $("character-male");
  const characterFemale = $("character-female");
  let profileTimer, profileRetry, profileSentAt = -Infinity, lastSentProfile = "";
  let editable = true, composing = false;
  const canonical = value => ({
    name: Array.from(String(value?.name ?? "")
      .replace(/\p{C}/gu, "").replace(/\p{Z}+/gu, " ").replace(/[^\p{L}\p{N}\p{M} ._'-]/gu, "")
      .trim().replace(/ +/g, " ").normalize("NFC")).slice(0, 24).join("").trimEnd(),
    character: value?.character === "female" ? "female" : "male"
  });
  const readProfile = () => canonical({
    name: username.value, character: characterFemale.checked ? "female" : "male"
  });
  let savedProfile = "";
  try {
    const saved = canonical(JSON.parse(localStorage.getItem(profileKey) || "null"));
    username.value = saved.name;
    characterMale.checked = saved.character === "male";
    characterFemale.checked = saved.character === "female";
    savedProfile = JSON.stringify(saved);
  } catch { /* optional browser storage */ }

  function profileFeedback(message) {
    const note = $("profile-feedback");
    note.textContent = tr(message);
    note.hidden = !message;
  }
  function setProfileEditable(enabled) {
    editable = enabled;
    username.disabled = characterMale.disabled = characterFemale.disabled = !enabled;
    if (!enabled) {
      clearTimeout(profileTimer);
      clearTimeout(profileRetry);
      profileFeedback("");
    }
  }
  function showRoster(roster) {
    for (const [role, data] of [["host", roster?.host], ["guest", roster?.guest]]) {
      const model = canonical(data);
      // The server may return a player's actual chosen name. Never translate it.
      $(role + "-name").textContent = model.name || tr(role === "host" ? "Guard 1" :
        data ? "Guard 2" : "Waiting for partner");
      $(role + "-character").textContent = data ? tr(model.character === "female" ? "Female" : "Male") : "";
      paintEnding(role + "-endings", currentRole === role ? countEndings() :
        data ? link?.endingCounts?.[role] : null);
    }
  }
  function flushProfile({ immediate = false, finalize = false } = {}) {
    clearTimeout(profileTimer);
    const next = readProfile();
    const json = JSON.stringify(next);
    if (finalize) username.value = next.name;
    if (json !== savedProfile) {
      try { localStorage.setItem(profileKey, json); } catch { /* optional browser storage */ }
      savedProfile = json;
    }
    if (editable && !composing && currentCode && connected && !inGame && lastSentProfile !== json) {
      const now = performance.now();
      // Coalesce typing and rapid radio edits; leave burst headroom for start.
      if (!immediate && now - profileSentAt < 1000) {
        profileTimer = setTimeout(flushProfile, 1000 - (now - profileSentAt));
      } else {
        profileSentAt = now;
        lastSentProfile = json;
        unity("UpdateProfile", json);
      }
    }
    return next;
  }
  username.addEventListener("input", e => {
    if (composing || e.isComposing) return;
    clearTimeout(profileTimer);
    profileTimer = setTimeout(flushProfile, 500);
  });
  username.addEventListener("compositionstart", () => { composing = true; clearTimeout(profileTimer); });
  username.addEventListener("compositionend", () => {
    composing = false;
    clearTimeout(profileTimer);
    profileTimer = setTimeout(flushProfile, 500);
  });
  username.addEventListener("blur", () => { if (!composing && editable) flushProfile({ finalize: true }); });
  characterMale.addEventListener("change", () => flushProfile());
  characterFemale.addEventListener("change", () => flushProfile());
  $("profile-form").addEventListener("submit", e => {
    e.preventDefault();
    if (!composing && editable) flushProfile({ finalize: true });
  });


  if (codeValid(incoming)) {
    $("code").value = incoming;
    status("You have an invite. Join Shift to check in.");
  } else if (incoming) {
    status("Invalid invite. Ask your partner for a four-character code.", true);
  }
  if (returnToLobby) {
    const saved = canonical(returnToLobby.profile);
    username.value = saved.name;
    characterMale.checked = saved.character === "male";
    characterFemale.checked = saved.character === "female";
    $("code").value = String(returnToLobby.draft ?? "").slice(0, 4).toUpperCase().replace(/[^A-Z0-9]/g, "");
    if ($("code").value !== incoming) status("");
    returnToLobby = null;
  }
  $("code").addEventListener("input", e => {
    e.target.setAttribute("aria-invalid", "false");
    e.target.value = e.target.value.toUpperCase().replace(/[^A-Z0-9]/g, "");
    status("");
  });
  $("code").addEventListener("paste", e => {
    const copied = e.clipboardData?.getData("text")?.trim() || "";
    if (!copied.startsWith("http")) return;
    try {
      const room = (new URL(copied).searchParams.get("room") || "").toUpperCase();
      if (codeValid(room)) { e.preventDefault(); $("code").value = room; $("code").setAttribute("aria-invalid", "false"); status(""); }
    } catch { status("Enter the four characters shown by your partner.", true); }
  });

  function controls(on) {
    visible("lobby", !on);
    document.body.classList.toggle("playing", on);
    canvas.tabIndex = on ? 0 : -1;
    canvas.setAttribute("aria-hidden", on ? "false" : "true");
    inGame = on;
    window.TW19Touch?.setPlaying(on && !link?.until);
    if (on) {
      canvas.focus({ preventScroll: true });
      showFocusPrompt();
    } else {
      wantsPointer = entered = false;
      clearTimeout(unlockTimer);
      visible("focus", false);
      if (document.pointerLockElement === canvas) document.exitPointerLock();
    }
  }

  function showFocusPrompt() {
    clearTimeout(unlockTimer);
    if (window.TW19Touch?.active() || !inGame || !wantsPointer || document.pointerLockElement === canvas) {
      visible("focus", false);
      return;
    }
    // Unity also asks for lock during a player gesture. Let its change event arrive first.
    unlockTimer = setTimeout(() => {
      if (window.TW19Touch?.active() || !inGame || !wantsPointer || document.pointerLockElement === canvas) return;
      $("resume").textContent = tr(entered ? "Click to Resume" : "Click to Enter Mall");
      visible("focus", true);
    }, 160);
  }

  // Emscripten also requests pointer lock directly during input. A background
  // tab, or a click before the window has focus, can reject that promise.
  // Handle only this canvas's requests here, before Unity sees an unhandled
  // rejection. Never retry without a fresh player gesture.
  const normalFocusNote = $("focus-note").textContent;
  const nativePointerLock = canvas.requestPointerLock;
  let capturePending = null;
  function captureRefused() {
    if (document.pointerLockElement === canvas) return;
    $("focus-note").textContent = "Bring this window to the front, then click to capture the mouse.";
    showFocusPrompt();
  }
  if (typeof nativePointerLock === "function") {
    canvas.requestPointerLock = function (...args) {
      if(window.TW19Touch?.active()) return;
      if (document.pointerLockElement === canvas) return;
      if (capturePending) return capturePending;
      if (canvas.isConnected === false || document.hidden || (typeof document.hasFocus === "function" && !document.hasFocus())) {
        captureRefused();
        return;
      }
      try {
        const attempt = nativePointerLock.apply(canvas, args);
        if (attempt && typeof attempt.then === "function") {
          capturePending = Promise.resolve(attempt).then(
            () => { capturePending = null; },
            () => { capturePending = null; captureRefused(); }
          );
          return capturePending;
        }
      } catch { captureRefused(); }
    };
  }
  document.addEventListener("pointerlockchange", () => {
    if (document.pointerLockElement === canvas) $("focus-note").textContent = normalFocusNote;
  });

  function requestFocus() {
    if (window.TW19Touch?.active()) { visible("focus",false); return; }
    if ((!inGame && !pendingStart) || document.pointerLockElement === canvas) return;
    canvas.focus({ preventScroll: true });
    if (typeof canvas.requestPointerLock !== "function") {
      $("focus-note").textContent = "Use a desktop browser with mouse capture enabled.";
      return;
    }
    try {
      const lock = canvas.requestPointerLock();
      if (lock && lock.catch) lock.catch(showFocusPrompt);
    } catch { showFocusPrompt(); }
  }

  document.addEventListener("pointerlockchange", () => {
    if (document.pointerLockElement === canvas) {
      if (!inGame && !pendingStart) { document.exitPointerLock(); return; }
      entered = true;
      visible("focus", false);
    } else showFocusPrompt();
  });
  document.addEventListener("pointerlockerror", showFocusPrompt);
  $("resume").addEventListener("click", requestFocus);
  canvas.addEventListener("click", () => { if (wantsPointer) requestFocus(); });
  canvas.addEventListener("contextmenu", e => e.preventDefault());
  canvas.addEventListener("mousedown", e => { if (e.button === 1) e.preventDefault(); });
  window.addEventListener("pagehide", () => closeSocket());
  window.addEventListener("pageshow", e => { if (e.persisted) location.reload(); });

  function lobby(message, error) {
    ++attempt;
    clearTimeout(handshake);
    pendingStart = false;
    closeSocket();
    controls(false);
    currentCode = currentRole = "";
    lastSentProfile = "";
    clearTimeout(profileTimer);
    clearTimeout(profileRetry);
    setProfileEditable(true);
    showRoster(null);
    paintLocalEndings();
    visible("choose", true);
    visible("loading", false);
    visible("leave", false);
    visible("private", false);
    visible("invite", false);
    $("start").disabled = false;
    lockLanguage(false);
    $("copy").textContent = tr("Copy Invite Link");
    status(message || "", error);
  }

  function waiting(code, role, ready) {
    clearTimeout(handshake);
    controls(false);
    lockLanguage(true);
    currentCode = code;
    currentRole = role;
    paintLocalEndings();
    const host = role === "host";
    setProfileEditable(true);
    visible("host-you", host);
    visible("guest-you", !host);
    $("private").style.setProperty("--vest", host ? "#e1c452" : "#7cdde4");
    $("role").textContent = tr(host ? "Guard 01 · Host" : "Guard 02 · Guest");
    $("room-code").textContent = code;
    $("invite").value = inviteURL();
    $("start").disabled = false;
    visible("loading", false);
    visible("choose", false);
    visible("private", true);
    visible("copy", host);
    visible("invite", false);
    visible("leave", true);
    visible("start", ready && host);
    status(!ready ? "Waiting for partner…" : host ?
      "Both guards checked in." : "2/2 Ready · Waiting for the host to start.");
  }

  // The reservation never leaves this tab. Refresh, intentional exit and a
  // rematch invalidate it. Recovery always uses this page's own /ws endpoint.
  let link = null;
  const graceMs = 30000;
  const expired = "Reconnect window expired. Create a new shift.";

  function detachSocket(leaving = false) {
    clearInterval(heartbeat);
    const old = socket;
    socket = null;
    connected = false;
    if (!old) return;
    old.onclose = old.onopen = old.onmessage = old.onerror = null;
    if (old.readyState === WebSocket.OPEN && leaving) old.send('{"type":"LEAVE_ROOM"}');
    if (old.readyState === WebSocket.OPEN || old.readyState === WebSocket.CONNECTING)
      old.close(leaving ? 1000 : 4000, leaving ? "Left shift" : "Radio link lost");
  }

  function clearHold(c) {
    clearInterval(c.countdown);
    clearTimeout(c.retry);
    clearTimeout(c.dialTimeout);
    c.until = c.generation = c.tries = 0;
    visible("link-hold", false);
    window.TW19Touch?.setPlaying(inGame);
  }

  function closeSocket() {
    if (link) clearHold(link);
    link = null;
    detachSocket(true);
  }

  function failLink(c, message) {
    if (link !== c) return;
    closeSocket();
    c.closed(message);
  }

  function hold(c, label, remaining = graceMs) {
    if (link !== c || !c.admission) return;
    const until = Date.now() + Math.min(graceMs, Math.max(0, remaining));
    $("link-message").textContent = tr(label);
    if (c.until) { c.until = Math.min(c.until, until); return; }
    c.until = until;
    c.received(JSON.stringify({ type: "SHIFT_HOLD", seed: c.admission.seed }));
    visible("link-hold", true);
    window.TW19Touch?.setPlaying(false);
    const update = () => {
      if (link !== c || !c.until) return;
      const left = Math.ceil((c.until - Date.now()) / 1000);
      if (left <= 0) return failLink(c, expired);
      $("link-seconds").textContent = String(left).padStart(2, "0") + "s";
    };
    c.countdown = setInterval(update, 250);
    update();
  }

  function interrupt(c) {
    if (link !== c) return;
    detachSocket();
    clearTimeout(c.dialTimeout);
    if (!c.admission) return failLink(c, "Connection lost. Create or join another shift.");
    c.generation = 0;
    hold(c, "Reconnecting your radio");
    if (link !== c) return;
    clearTimeout(c.retry);
    // Keep reconnect attempts bounded even if the browser is still offline.
    const delay = Math.min(2500, 350 * (2 ** Math.min(3, c.tries++)));
    c.retry = setTimeout(() => dial(c), delay);
  }

  function dial(c) {
    if (link !== c) return;
    if (c.until && Date.now() >= c.until) return failLink(c, expired);
    let peer;
    try { peer = socket = new WebSocket(wsURL); }
    catch { interrupt(c); return; }
    let lastPacket = Date.now(), lastPing = 0;
    if (c.admission) c.dialTimeout = setTimeout(() => {
      if (socket === peer) interrupt(c);
    }, 4500);
    peer.onopen = () => {
      if (socket !== peer || link !== c) return;
      lastPacket = Date.now();
      heartbeat = setInterval(() => {
        if (socket !== peer || link !== c) return;
        const now = Date.now();
        if (now - lastPacket >= (c.admission ? 6000 : 50000)) return interrupt(c);
        if (c.admission && now - lastPing >= 1800) {
          lastPing = now;
          send('{"type":"PING"}');
        }
      }, 1000);
      // Require the same relay before sending an invite code, profile or
      // reservation. Older relays reply with an ordinary unknown-command error.
      peer.send(JSON.stringify({ type: "CHECK_BUILD", lobbyBuild }));
    };
    peer.onmessage = e => {
      if (socket !== peer || link !== c || typeof e.data !== "string" || e.data.length > 16384) return;
      lastPacket = Date.now();
      // Gameplay is by far the common case; do not parse the full snapshot twice.
      if (connected && e.data.startsWith('{"type":"RELAY"')) {
        if (!c.until || c.generation) c.received(e.data);
        return;
      }
      let m;
      try { m = JSON.parse(e.data); }
      catch { failLink(c, "Invalid room response. Start a new shift."); return; }
      if (m.type === "PING") return send('{"type":"PONG"}');
      if (m.type === "PONG") return;
      if (!connected) {
        if (m.type !== "BUILD_OK" || m.build !== lobbyBuild) return failLink(c, reloadMessage);
        connected = true;
        if (!c.admission) return c.opened();
        // No replay of CREATE/JOIN. A reservation exists only after a checked
        // Unity player and browser both matched this same build.
        peer.send(JSON.stringify({ type: "RESUME_SHIFT", ...c.admission, build: lobbyBuild, lobbyBuild }));
        return;
      }
      switch (m.type) {
        case "ROOM_READY":
          c.admission = null;
          clearHold(c);
          c.code = m.code;
          break;
        case "ROOM_PROFILES":
          // Content is presentation-only. Unity still receives the same JSON
          // and parses its usual names/characters. Paint both rows when its
          // ordered "profiles" callback arrives, never before seat assignment.
          c.endingCounts = { host: m.host?.endingCount, guest: m.guest?.endingCount };
          break;
        case "START_SHIFT":
          if (codeValid(c.code) && /^[a-f0-9]{32}$/.test(m.ticket)) {
            c.admission = { code: c.code, seed: m.seed, ticket: m.ticket };
            // Never expose the transport capability to Unity, roster or UI.
            c.received(JSON.stringify({ type: m.type, seed: m.seed }));
            return;
          }
          break;
        case "SHIFT_HOLD":
        case "SHIFT_SYNC":
          if (!c.admission || c.admission.seed !== m.seed) return;
          clearTimeout(c.dialTimeout);
          c.generation = m.type === "SHIFT_SYNC" ? m.generation : 0;
          hold(c, c.generation ? "Syncing both guard posts" : "Waiting for your partner", m.remaining);
          if (c.generation && link === c) c.received(e.data);
          return;
        case "SHIFT_RESUMED":
          if (!c.until || !c.generation || c.admission?.seed !== m.seed || c.generation !== m.generation) return;
          clearHold(c);
          showFocusPrompt();
          break;
        case "PEER_DISCONNECTED":
          clearHold(c);
          c.admission = null;
          break;
        case "ERROR":
          if (m.reason === "BUILD_MISMATCH") return failLink(c, reloadMessage);
          if (c.until && (m.reason === "RESUME_WAIT" || m.reason === "RATE_LIMIT")) return interrupt(c);
          if (m.reason === "RESUME_EXPIRED") return failLink(c, m.message || expired);
          break;
      }
      c.received(e.data);
    };
    peer.onclose = e => {
      if (socket !== peer || link !== c) return;
      if (e.code === 4001) return failLink(c, "The shift ended. Create a new room.");
      interrupt(c);
    };
  }

  function connect(url, opened, received, closed) {
    closeSocket();
    if (url !== wsURL) { queueMicrotask(() => closed("Invalid room address.")); return; }
    link = { opened, received, closed, code: "", admission: null, until: 0, generation: 0, tries: 0 };
    dial(link);
  }

  window.addEventListener("offline", () => { if (link?.admission && socket) interrupt(link); });
  window.addEventListener("online", () => {
    if (!link?.until || socket) return;
    clearTimeout(link.retry);
    dial(link);
  });

  function send(message) {
    if (!socket || socket.readyState !== WebSocket.OPEN) return;
    // The tab's link layer, not a room invite or client profile, opts in.
    if (/^\{"type":"(?:CREATE_ROOM|JOIN_ROOM)"/.test(message)) {
      // Keep Unity’s own build field intact; do not upgrade a stale player
      // just because the surrounding page was freshly loaded.
      const checkIn = JSON.parse(message);
      if (checkIn.profile) {
        endingBits |= storedEndings();
        checkIn.profile = { ...checkIn.profile, endingCount: countEndings() };
      }
      message = JSON.stringify({ ...checkIn, lobbyBuild, resume: true });
    } else if (message.startsWith('{"type":"SET_PROFILE"')) {
      endingBits |= storedEndings();
      message = JSON.stringify({ ...JSON.parse(message), endingCount: countEndings() });
    }
    if (link?.until && !/^\{"type":"(?:PING|PONG)"/.test(message)) {
      if (!link.generation) return;
      if (!/^\{"type":"SYNC_READY"/.test(message) &&
          !/^\{"type":"RELAY","payload":\{"type":"[PGE]"/.test(message)) return;
    }
    // Never queue seconds of obsolete transforms behind a slow connection.
    if (socket.bufferedAmount > 524288) { interrupt(link); return; }
    if (!link?.until && socket.bufferedAmount > 65536 && /"type"\s*:\s*"[PG]"/.test(message)) return;
    socket.send(message);
  }

  function state(kind, value) {
    switch (kind) {
      case "boot": booted = true; break;
      case "language": changeLanguage(value); break;
      case "ending-earned": recordEnding(value); break;
      case "room": waiting(value, "host", false); break;
      case "ready": waiting(value, currentRole, true); break;
      case "profiles":
        try {
          const roster = JSON.parse(value);
          showRoster(roster);
          profileFeedback("");
        } catch { profileFeedback("The roster could not be updated."); }
        break;
      case "profile-error":
        if (!inGame && value === "PROFILE_RATE_LIMIT") {
          lastSentProfile = "";
          clearTimeout(profileRetry);
          profileFeedback("Updating your profile…");
          profileRetry = setTimeout(() => flushProfile(), 1300);
        } else if (!inGame && value === "BAD_PROFILE") {
          lastSentProfile = "";
          profileFeedback("Choose a name and character again.");
        }
        break;
      case "waiting":
        setProfileEditable(false);
        pendingStart = false;
        if (document.pointerLockElement === canvas) document.exitPointerLock();
        status("Waiting for both malls to load…");
        $("start").disabled = true;
        break;
      case "rematch":
        setProfileEditable(false);
        pendingStart = false;
        controls(false);
        visible("private", false);
        visible("leave", true);
        status("Opening a new shift…");
        break;
      case "playing":
      case "solo":
        setProfileEditable(false);
        clearTimeout(handshake);
        pendingStart = false;
        controls(true);
        break;
      case "pointer": wantsPointer = value === "on"; showFocusPrompt(); break;
      case "left": lobby(value, !!value); break;
    }
  }

  // Only the plugin has access to the Unity callback functions.
  window.LastShutterRooms = Object.freeze({ connect, send, close: closeSocket, state, language: () => language });

  function loadingProgress(value) {
    progressValue = Math.max(progressValue, Math.min(1, value));
    $("progress").value = progressValue;
    if (!$("loading").hidden)
      status("Loading Galeri Seri", false, " · " + Math.floor(progressValue * 100) + "%");
  }

  // Mesa llvmpipe returns NaN for an anisotropic lookup on a constant-UV
  // triangle. This turns glove panels black, blows out shelf edges and can
  // saturate bloom. Decline just that optional extension on our game context
  // before Unity enumerates it. Keep trilinear mipmaps and all other features.
  function prepareTextureSampling(target) {
    const getContext = target.getContext;
    if (typeof getContext !== "function") return;
    let checked;
    function gameContext(kind, ...options) {
      const gl = getContext.call(this, kind, ...options);
      if (!gl || kind !== "webgl2" || this !== target || checked === gl) return gl;
      checked = gl;
      try {
        const debug = gl.getExtension("WEBGL_debug_renderer_info");
        if (!debug || !/\bllvmpipe\b/i.test(gl.getParameter(debug.UNMASKED_RENDERER_WEBGL))) return gl;
        const list = gl.getSupportedExtensions.bind(gl);
        const get = gl.getExtension.bind(gl);
        const affected = name => /^(?:(?:WEBKIT|MOZ)_)?EXT_texture_filter_anisotropic$/i.test(name);
        if (!(list() || []).some(affected) || !Object.isExtensible(gl)) return gl;
        if (["getSupportedExtensions", "getExtension"].some(key =>
          Object.getOwnPropertyDescriptor(gl, key)?.configurable === false)) return gl;
        Object.defineProperties(gl, {
          getSupportedExtensions: { configurable: true, writable: true, value: () => {
            const names = list();
            return names && names.filter(name => !affected(name));
          }},
          getExtension: { configurable: true, writable: true, value: name => affected(name) ? null : get(name) }
        });
        console.info("GS_TEX llvmpipe trilinear sampling");
      } catch {
        // Masked renderer information or a read-only context: leave browser defaults.
      }
      return gl;
    }
    if (Object.isExtensible(target)) Reflect.set(target, "getContext", gameContext);
  }


  async function startEngine() {
    window.TW19MobileUI?.lock();
    await new Promise((resolve, reject) => {
      const tag = document.createElement("script");
      tag.src = "Build/WebGL.loader.js";
      tag.onload = resolve;
      tag.onerror = () => reject(Error("The game files are unavailable. Reload and try again."));
      document.head.append(tag);
    });
    prepareTextureSampling(canvas);
    const instance = await createUnityInstance(canvas, {
      dataUrl: "Build/WebGL.data.gz",
      frameworkUrl: "Build/WebGL.framework.js.gz",
      codeUrl: "Build/WebGL.wasm.gz",
      streamingAssetsUrl: "StreamingAssets",
      companyName: "Risterz",
      productName: "Last Shutter",
      productVersion: "1.0",
      // The HTTP host validates packed assets with native ETags. Don't copy
      // those responses into UnityCache as well.
      cacheControl: () => "no-store",
      autoSyncPersistentDataPath: true,
      devicePixelRatio: window.TW19MobileUI?.dpr() ?? Math.min(1.5, window.devicePixelRatio || 1),
      showBanner: (message, type) => {
        if (type === "error") status("Could not start the mall. Reload to try again.", true);
        console[type === "error" ? "error" : "warn"](message);
      }
    }, loadingProgress);
    engine = instance;
    const start = performance.now();
    while (!booted && performance.now() - start < 45000)
      await new Promise(resolve => setTimeout(resolve, 100));
    if (!booted) throw Error("The mall did not finish starting. Reload to try again.");
    configured = true;
  }

  async function checkIn(role) {
    const code = role === "guest" ? $("code").value.trim().toUpperCase() : "";
    if (role === "guest" && !codeValid(code)) {
      $("code").setAttribute("aria-invalid", "true");
      $("code").focus();
      status("Enter the four characters shown by your partner.", true);
      return;
    }
    $("code").setAttribute("aria-invalid", "false");
    lockLanguage(true);
    const profile = flushProfile({ finalize: true });
    const token = ++attempt;
    currentRole = role;
    setProfileEditable(false);
    visible("choose", false);
    visible("leave", true);
    visible("loading", !configured);
    loadingProgress(progressValue);
    try {
      if (!loading) loading = startEngine();
      await loading;
      if (token !== attempt) return;
      visible("loading", false);
      status(role === "solo" ? "Opening Galeri Seri…" : "Waking server…");
      handshake = setTimeout(() => {
        if (token !== attempt) return;
        unity("ExitSession");
        lobby("Timed out. Check your connection and try again.", true);
      }, 35000);
      lastSentProfile = JSON.stringify(profile);
      unity("InitSession", JSON.stringify({ role, room: code, ws: wsURL, profile }));
    } catch (e) {
      console.error(e);
      if (!engine) loading = null;
      if (token === attempt) lobby(e.message || "The game could not load. Reload and try again.", true);
    }
  }

  function leave() {
    if (configured) unity("ExitSession");
    lobby("");
  }
  $("leave").addEventListener("click", leave);
  $("exit").addEventListener("click", leave);
  $("create").addEventListener("click", () => checkIn("host"));
  $("solo").addEventListener("click", () => checkIn("solo"));
  $("join-form").addEventListener("submit", e => { e.preventDefault(); checkIn("guest"); });
  $("start").addEventListener("click", () => {
    if (currentRole !== "host" || !connected) return;
    // Same ordered socket: submit any final host edit before the shift start.
    flushProfile({ immediate: true, finalize: true });
    setProfileEditable(false);
    $("start").disabled = true;
    pendingStart = true;
    unity("BeginShift");
    requestFocus();
  });
  $("copy").addEventListener("click", async () => {
    const link = inviteURL();
    try {
      await navigator.clipboard.writeText(link);
      $("copy").textContent = tr("Invite copied ✓");
      setTimeout(() => { $("copy").textContent = tr("Copy Invite Link"); }, 2200);
    } catch {
      visible("invite", true);
      $("invite").select();
      status("Copy the selected link and send it to your partner.");
    }
  });
  // Preserve the tested pointer-lock guard byte-for-byte. It owns these three
  // messages; localize just this one text node, before the next browser paint.
  ms.set(normalFocusNote, "P · Jeda   /   F · Lampu suluh   /   E · Interaksi");
  let focusSource = normalFocusNote;
  function paintFocusNote() {
    const node = $("focus-note");
    if (ms.has(node.textContent)) focusSource = node.textContent;
    const display = tr(focusSource);
    if (display !== node.textContent) node.textContent = display;
  }
  if (window.MutationObserver)
    new window.MutationObserver(paintFocusNote).observe($("focus-note"), { childList: true });
  picker?.addEventListener("change", event => changeLanguage(event.target.value));
  paintLanguage();
  controls(false);
})();

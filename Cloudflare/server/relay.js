/**
 * Transport-independent Twin Wings relay. Only the host simulates the Shopper
 * and quest; the server chooses both roles and never accepts an address, room
 * or sender identity on a gameplay packet. A room has exactly two seats.
 */
const ALPHABET = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
export const HEARTBEAT_MS = 15_000;
export const REJOIN_MS = 30_000;
// Wire compatibility, not identity or authorization. Neither an old tab nor a
// partially updated site may enter a room with a different simulation schema.
export const ROOM_BUILD = 22;
const buildMismatch = client => error(client, 'BUILD_MISMATCH',
  'Game versions don’t match. Reload both tabs and create a new shift.');
const compatible = msg => msg.build === ROOM_BUILD && msg.lobbyBuild === ROOM_BUILD;
// In-game tabs also ping every two seconds. Bound one-sided outages before
// a stale pose can leave a player unattended for a whole rescue window.
const LINK_IDLE_MS = 6500;
const newTicket = () => Array.from(crypto.getRandomValues(new Uint8Array(16)),
  x => x.toString(16).padStart(2, '0')).join('');
export const MAX_PACKET = 8192;
const MAX_INT = 2147483647;
const IDLE_MS = 75_000;
const LOBBY_MS = 10 * 60_000;
const SHIFT_MS = 2 * 60 * 60_000;
const COMMANDS = new Set(['use', 'digit', 'ping', 'lure', 'skip', 'tool', 'rescue', 'radio', 'watch']);
const bytes = new TextEncoder();
const finite = (v, lo, hi) => Number.isFinite(v) && v >= lo && v <= hi;
const integer = (v, lo, hi) => Number.isInteger(v) && finite(v, lo, hi);
const record = x => x !== null && typeof x === 'object' && !Array.isArray(x);
const shape = (o, keys) => Object.keys(o).length === keys.length && keys.every(k => Object.hasOwn(o, k));
// A self-reported browser-local progress badge, not room authority.
// Never transmit which exits were earned or store these badges beyond the roster.
const MAX_ENDINGS = 4;
const endingCount = value => integer(value, 0, MAX_ENDINGS) ? value : 0;
const DEFAULT_HOST = Object.freeze({ name: 'Guard 1', character: 'male', endingCount: 0 });
const DEFAULT_GUEST = Object.freeze({ name: 'Guard 2', character: 'female', endingCount: 0 });
const profileError = client => error(client, 'BAD_PROFILE', 'Enter a valid display name and select a character.');

function normalizeProfile(name, character, unlocked) {
  if (typeof name !== 'string' || name.length > 256 ||
      (character !== 'male' && character !== 'female')) return null;
  // Strip controls and all non-name characters, then allow at most 24 code
  // points (not UTF-16 units). Untrusted names are only shared within a room.
  const clean = Array.from(name
    .replace(/[\p{C}]/gu, '')
    .replace(/[\p{Z}]+/gu, ' ')
    .replace(/[^\p{L}\p{N}\p{M} ._'-]/gu, '')
    .replace(/ +/g, ' ').trim().normalize('NFC'))
    .slice(0, 24).join('').trim();
  return { name: clean, character, endingCount: endingCount(unlocked) };
}

function publicProfile(client, fallback) {
  if (!client.profile) return fallback;
  return { name: client.profile.name || fallback.name, character: client.profile.character,
    endingCount: client.profile.endingCount };
}

function randomCode() {
  const values = crypto.getRandomValues(new Uint8Array(4));
  return Array.from(values, b => ALPHABET[b & 31]).join('');
}

function randomSeed(previous) {
  const value = new Uint32Array(1);
  let next;
  do { next = crypto.getRandomValues(value)[0] & MAX_INT; } while (!next || next === previous);
  return next;
}

function validState(v, depth = 0) {
  if (depth > 5) return false;
  if (Array.isArray(v)) return v.length <= 64 && v.every(x => validState(x, depth + 1));
  if (record(v)) return Object.entries(v).every(([key, x]) =>
    /^[a-zA-Z_][a-zA-Z_\d]{0,47}$/.test(key) &&
    !['__proto__', 'prototype', 'constructor'].includes(key) && validState(x, depth + 1));
  return v === null || typeof v === 'boolean' || finite(v, -4294967296, 4294967296) ||
    (typeof v === 'string' && v.length <= 384);
}

function isEvent(p) {
  if (!shape(p, ['type', 'rev', 'data']) || !integer(p.rev, 1, MAX_INT) ||
      typeof p.data !== 'string' || p.data.length > 3840) return false;
  let data;
  try { data = JSON.parse(p.data); } catch { return false; }
  return record(data) && validState(data);
}

function validPacket(p) {
  if (p.type === 'E') return isEvent(p);
  if (!integer(p.seq, 1, MAX_INT)) return false;
  switch (p.type) {
    case 'P':
      return shape(p, ['type', 'seq', 'x', 'y', 'z', 'yaw', 'pitch', 'flags']) &&
        [p.x,p.y,p.z].every(v => finite(v, -300, 300)) && finite(p.yaw, 0, 360) &&
        finite(p.pitch, -90, 90) && integer(p.flags, 0, 63);
    case 'G':
      return shape(p, ['type', 'seq', 'x', 'y', 'z', 'yaw', 'state', 'target', 'speed']) &&
        [p.x,p.y,p.z].every(v => finite(v, -128, 128)) && finite(p.yaw, -360, 360) &&
        integer(p.state, 0, 32) && integer(p.target, -1, 1) && finite(p.speed, 0, 30);
    case 'A':
      return shape(p, ['type', 'seq', 'actionType', 'targetId', 'extra']) &&
        COMMANDS.has(p.actionType) && integer(p.targetId, -1, 255) && integer(p.extra, -1, 1023) &&
        (p.actionType !== 'watch' || (p.targetId === 17 && integer(p.extra, -1, 11)));
    default: return false;
  }
}

function transmit(client, message) {
  try {
    if (client.ws.readyState !== 1 || client.ws.bufferedAmount > 262144) return false;
    client.ws.send(JSON.stringify(message));
    return true;
  } catch { return false; } // socket was closed while sending
}

function error(client, reason, message) {
  transmit(client, { type: 'ERROR', reason, message });
}

function fillBucket(client, now, key, burst, rate) {
  const bucket = client[key] ??= { remaining: burst, updated: now };
  bucket.remaining = Math.min(burst, bucket.remaining + rate * Math.max(0, now - bucket.updated) / 1000);
  bucket.updated = now;
  if (bucket.remaining < 1) return false;
  bucket.remaining--;
  return true;
}

/** Single-threaded operations: no await between a membership check and mutation. */
export class Relay {
  constructor({ now = Date.now, maxRooms = 12, maxConnections = maxRooms * 3 } = {}) {
    this.now = now;
    this.maxRooms = maxRooms;
    this.maxConnections = maxConnections;
    this.rooms = new Map();
    this.clients = new Map();
    this.addresses = new Map();
    this.lastHeartbeat = this.now();
  }

  canAccept() { return this.clients.size < this.maxConnections; }

  attach(ws, address) {
    if (!this.canAccept()) {
      ws.close(1013, 'All guard posts occupied');
      return false;
    }
    const now = this.now();
    this.clients.set(ws, { ws, address, since: now, seen: now, room: null, ready: false });
    return true;
  }

  send(client, message) {
    if (!transmit(client, message)) {
      this.drop(client, 1011, 'Connection interrupted');
      return false;
    }
    return true;
  }

  broadcast(room, message) {
    if (this.send(room.host, message) && room.guest?.room === room) this.send(room.guest, message);
  }

  publishProfiles(room, only = null) {
    const msg = { type: 'ROOM_PROFILES',
      host: publicProfile(room.host, DEFAULT_HOST),
      guest: room.guest ? publicProfile(room.guest, DEFAULT_GUEST) : null };
    for (const guard of only ? [only] : [room.host, room.guest]) {
      if (guard?.profile && guard.room === room) this.send(guard, msg);
    }
  }

  editProfile(client, msg, now) {
    const room = client.room;
    if (room?.started) return error(client, 'PROFILE_LOCKED', 'You can edit your profile in the lobby.');
    if (!fillBucket(client, now, 'profileEdits', 3, 1))
      return error(client, 'PROFILE_RATE_LIMIT', 'Wait a moment before changing your profile again.');
    if (!shape(msg, ['type', 'name', 'character']) &&
        !shape(msg, ['type', 'name', 'character', 'endingCount'])) return profileError(client);
    const profile = normalizeProfile(msg.name, msg.character, msg.endingCount);
    if (!profile) return profileError(client);
    const unchanged = client.profile?.name === profile.name && client.profile.character === profile.character &&
      client.profile.endingCount === profile.endingCount;
    client.profile = profile;
    if (room) this.publishProfiles(room, unchanged ? client : null);
  }

  unseat(client, reason) {
    const room = client.room;
    if (!room) return;
    this.rooms.delete(room.code);
    const peer = room.host === client ? room.guest : room.host;
    for (const guard of [client, peer]) {
      if (!guard) continue;
      guard.room = null;
      guard.ready = false;
      guard.since = this.now();
      guard.seq = guard.ticket = null;
      guard.missing = guard.canResume = false;
    }
    if (peer && this.clients.has(peer.ws)) this.send(peer, { type: 'PEER_DISCONNECTED', reason });
  }

  disconnect(ws, reason = 'LEFT', recover = true) {
    const client = this.clients.get(ws);
    if (!client) return;
    this.clients.delete(ws);
    const room = client.room;
    if (!recover || !room?.started || !client.ticket) return this.unseat(client, reason);
    // Preserve both role objects, profiles, sequence numbers and seed. Losing
    // a second socket during recovery never extends the original deadline.
    client.missing = true;
    room.syncing = false;
    room.deadline ||= this.now() + REJOIN_MS;
    const peer = room.host === client ? room.guest : room.host;
    if (!peer.missing) this.tellHold(peer);
  }

  tellHold(client) {
    const room = client.room;
    this.send(client, { type: 'SHIFT_HOLD', seed: room.seed,
      remaining: Math.max(0, room.deadline - this.now()) });
  }

  expire(room, now) {
    if (!room.deadline || now < room.deadline) return false;
    const missing = room.host.missing ? room.host : room.guest.missing ? room.guest : null;
    this.unseat(missing || room.host, 'RESUME_EXPIRED');
    if (!missing) this.send(room.host, { type: 'PEER_DISCONNECTED', reason: 'RESUME_EXPIRED' });
    return true;
  }

  resume(fresh, msg, now) {
    if (fresh.room) return error(fresh, 'ALREADY_IN_ROOM', 'Already on duty.');
    if (!this.controlAllowed(fresh, now)) return error(fresh, 'RATE_LIMIT', 'Please wait before retrying.');
    const room = this.rooms.get(msg.code);
    const unavailable = () => error(fresh, 'RESUME_EXPIRED', 'This shift is no longer available. Create a new shift.');
    if (room && room.build !== ROOM_BUILD) return buildMismatch(fresh);
    if (!room?.started || this.expire(room, now) || msg.seed !== room.seed ||
        !shape(msg, ['type', 'code', 'seed', 'ticket', 'build', 'lobbyBuild']) ||
        typeof msg.ticket !== 'string' || !/^[a-f0-9]{32}$/.test(msg.ticket)) return unavailable();
    // The ticket is sent privately at START_SHIFT only, never in an invite,
    // profile, trace or relay packet. It identifies exactly one guard.
    const seat = [room.host, room.guest].find(a => a.ticket === msg.ticket);
    if (!seat) return unavailable();
    if (!seat.missing) {
      if (seat.ws.readyState === 1 && now - seat.seen < LINK_IDLE_MS)
        return error(fresh, 'RESUME_WAIT', 'Waiting for the previous link to close.');
      this.drop(seat, 4000, 'Replacing inactive link');
    }
    if (!seat.room || !seat.missing) return unavailable();
    seat.ws = fresh.ws;
    seat.address = fresh.address;
    seat.seen = now;
    seat.missing = false;
    this.clients.set(seat.ws, seat);
    if (room.host.missing || room.guest.missing) return this.tellHold(seat);
    // Ordered resync barrier. Unity must provide a fresh pose from each guard
    // and a full host snapshot, including a terminal outcome, before unfreeze.
    room.syncing = true;
    room.generation++;
    for (const guard of [room.host, room.guest]) {
      guard.syncPose = guard.syncState = guard.syncAck = false;
    }
    const msgSync = { type: 'SHIFT_SYNC', seed: room.seed, generation: room.generation,
      remaining: room.deadline - now };
    this.broadcast(room, msgSync);
  }

  syncReady(client, msg) {
    const room = client.room;
    if (!room.syncing || msg.seed !== room.seed || msg.generation !== room.generation) return;
    if (!client.syncPose || (client === room.host && !client.syncState)) return;
    client.syncAck = true;
    if (!room.host.syncAck || !room.guest.syncAck) return;
    room.deadline = 0;
    room.syncing = false;
    this.broadcast(room, { type: 'SHIFT_RESUMED', seed: room.seed, generation: room.generation });
  }

  drop(client, code, reason) {
    this.disconnect(client.ws, reason, code === 4000 || code === 1011);
    if (client.ws.readyState < 2) client.ws.close(code, reason);
  }

  tick() {
    const now = this.now();
    const heartbeat = now - this.lastHeartbeat >= HEARTBEAT_MS;
    if (heartbeat) this.lastHeartbeat = now;
    for (const room of this.rooms.values()) this.expire(room, now);
    for (const [address, budget] of this.addresses)
      if (now - budget.last > 60_000) this.addresses.delete(address);
    for (const client of this.clients.values()) {
      const room = client.room;
      const idle = room?.started && client.ticket ? LINK_IDLE_MS : IDLE_MS;
      if (now - client.seen >= idle || client.ws.readyState !== 1) {
        this.drop(client, 4000, 'Heartbeat lost');
      } else if ((!room && now - client.since >= LOBBY_MS) ||
                 (room && now - room.since >= (room.started ? SHIFT_MS : LOBBY_MS))) {
        this.drop(client, 4001, room?.started ? 'Shift expired' : 'Lobby expired');
      } else if (heartbeat) {
        this.send(client, { type: 'PING' });
      }
    }
  }

  controlAllowed(client, now) {
    // Bound abandoned address entries until tick() reclaims them. A small
    // per-address allowance survives reconnects; no address is logged or stored.
    let budget = this.addresses.get(client.address);
    if (!budget) {
      if (this.addresses.size >= 512) return false;
      budget = {};
      this.addresses.set(client.address, budget);
    }
    budget.last = now;
    return fillBucket(client, now, 'commands', 8, 1) &&
      fillBucket(budget, now, 'commands', 32, 1);
  }

  receive(ws, text) {
    const client = this.clients.get(ws);
    if (!client) return;
    const now = this.now();
    if (typeof text !== 'string') return this.drop(client, 1003, 'Text JSON only');
    if (text.length > MAX_PACKET || bytes.encode(text).length > MAX_PACKET)
      return this.drop(client, 1009, 'Message too long');
    if (!fillBucket(client, now, 'traffic', 144, 96)) return this.drop(client, 1008, 'Please slow down');
    let msg;
    try { msg = JSON.parse(text); }
    catch { return error(client, 'BAD_JSON', 'Expected a JSON message.'); }
    if (!record(msg) || typeof msg.type !== 'string') return error(client, 'BAD_MESSAGE', 'Invalid message.');
    client.seen = now;
    if (msg.type === 'PING') return this.send(client, { type: 'PONG' });
    if (msg.type === 'PONG') return;
    if (msg.type === 'LEAVE_ROOM') {
      this.unseat(client, 'LEFT');
      return this.send(client, { type: 'ROOM_LEFT' });
    }
    // Check before looking up a room, allocating a seat or changing any
    // existing reservation. Old clients display the ERROR message verbatim.
    if (msg.type === 'CHECK_BUILD') {
      if (msg.lobbyBuild !== ROOM_BUILD) return buildMismatch(client);
      return this.send(client, { type: 'BUILD_OK', build: ROOM_BUILD });
    }
    if ((msg.type === 'CREATE_ROOM' || msg.type === 'JOIN_ROOM' || msg.type === 'RESUME_SHIFT') &&
        !compatible(msg)) return buildMismatch(client);
    if (msg.type === 'RESUME_SHIFT') return this.resume(client, msg, now);
    if (msg.type === 'SET_PROFILE') return this.editProfile(client, msg, now);
    const room = client.room;
    if (msg.type === 'CREATE_ROOM' || msg.type === 'JOIN_ROOM') {
      if (room) return error(client, 'ALREADY_IN_ROOM', 'Leave this shift before joining another.');
      if (!this.controlAllowed(client, now)) return error(client, 'RATE_LIMIT', 'Wait a moment and try again.');
      client.canResume = msg.resume === true;
      let profile = client.profile;
      if (Object.hasOwn(msg, 'profile')) {
        if (!record(msg.profile) ||
            (!shape(msg.profile, ['name', 'character']) && !shape(msg.profile, ['name', 'character', 'endingCount'])))
          return profileError(client);
        profile = normalizeProfile(msg.profile.name, msg.profile.character, msg.profile.endingCount);
        if (!profile) return profileError(client);
      }
      if (msg.type === 'JOIN_ROOM') return this.join(client, msg.code, profile);
      if (this.rooms.size >= this.maxRooms) return error(client, 'SERVER_BUSY', 'All guard posts are occupied. Try later.');
      client.profile = profile;
      let code;
      do { code = randomCode(); } while (this.rooms.has(code));
      client.room = { code, build: ROOM_BUILD, host: client, guest: null, seed: 0, started: false, since: now };
      this.rooms.set(code, client.room);
      if (this.send(client, { type: 'ROOM_CREATED', code, role: 'host', build: ROOM_BUILD })) this.publishProfiles(client.room);
      return;
    }
    if (!room) return error(client, 'NOT_IN_ROOM', 'Create or join a shift first.');
    if (!room.guest) return error(client, 'NOT_READY', 'Waiting for your partner.');
    if (this.expire(room, now)) return;
    if (msg.type === 'SYNC_READY') return this.syncReady(client, msg);
    // No queued gestures, rematches or delayed interactions survive a dropout.
    if (room.deadline && (!room.syncing || msg.type !== 'RELAY' || msg.payload?.type === 'A')) return;
    switch (msg.type) {
      case 'CLIENT_READY':
        if (msg.seed !== room.seed) return error(client, 'SEED_MISMATCH', 'That shift has ended.');
        client.ready = true;
        return this.tryStart(room);
      case 'START_SHIFT':
        if (room.host !== client) return error(client, 'HOST_ONLY', 'Only the host can start a shift.');
        if (room.started) return error(client, 'ALREADY_STARTED', 'The shift has started.');
        if (msg.seed !== undefined && msg.seed !== room.seed) return error(client, 'SEED_MISMATCH', 'That shift has ended.');
        room.wantsStart = true;
        if (!this.tryStart(room)) this.send(client, { type: 'WAITING_READY', seed: room.seed });
        return;
      case 'REMATCH':
        if (room.host !== client) return error(client, 'HOST_ONLY', 'Only the host can start a rematch.');
        if (!room.started) return error(client, 'NOT_STARTED', 'Start this shift first.');
        if (!fillBucket(client, now, 'rematches', 2, 0.2)) return error(client, 'RATE_LIMIT', 'Wait before another rematch.');
        return this.prepare(room);
      case 'RELAY':
        if (!room.started) return error(client, 'NOT_STARTED', 'Wait for both players to start.');
        return this.forward(room, client, msg.payload);
      default: return error(client, 'BAD_MESSAGE', 'Unknown message.');
    }
  }

  join(client, code, profile) {
    if (typeof code !== 'string' || !/^[A-HJ-NP-Z2-9]{4}$/i.test(code))
      return error(client, 'INVALID_CODE', 'Use four letters or digits, excluding I, O, 0 and 1.');
    const room = this.rooms.get(code.toUpperCase());
    if (!room) return error(client, 'ROOM_NOT_FOUND', 'No open shift with that code.');
    if (room.build !== ROOM_BUILD) return buildMismatch(client);
    if (room.guest) return error(client, 'ROOM_FULL', 'Both posts are occupied.');
    room.guest = client;
    client.profile = profile;
    client.room = room;
    this.prepare(room);
  }

  prepare(room) {
    room.seed = randomSeed(room.seed);
    room.since = this.now();
    room.started = room.wantsStart = room.syncing = false;
    room.deadline = room.generation = 0;
    for (const [role, guard] of [['host', room.host], ['guest', room.guest]]) {
      guard.ready = guard.missing = false;
      guard.ticket = null;
      guard.seq = { P: 0, G: 0, A: 0, E: 0 };
      if (!this.send(guard, { type: 'ROOM_READY', code: room.code, role, seed: room.seed, build: room.build })) return;
    }
    this.publishProfiles(room);
  }

  tryStart(room) {
    if (room.started || !room.wantsStart || !room.host.ready || !room.guest.ready) return false;
    room.started = true;
    room.since = this.now();
    const start = { type: 'START_SHIFT', seed: room.seed };
    if (room.host.canResume && room.guest.canResume) {
      // Lobby wait is not a lost in-game heartbeat. Start both clocks at admission.
      room.host.seen = room.guest.seen = room.since;
      room.host.ticket = newTicket();
      room.guest.ticket = newTicket();
      // A failed initial handshake must not leave a held shift whose other
      // participant never received a ticket or started the Unity scene.
      if (!transmit(room.host, { ...start, ticket: room.host.ticket }) ||
          !transmit(room.guest, { ...start, ticket: room.guest.ticket })) {
        const guards = [room.host, room.guest];
        this.unseat(room.host, 'CONNECTION_LOST');
        this.send(guards[0], { type: 'PEER_DISCONNECTED', reason: 'CONNECTION_LOST' });
      }
    } else this.broadcast(room, start);
    return true;
  }

  forward(room, client, p) {
    if (!record(p) || !validPacket(p)) return error(client, 'BAD_PACKET', 'Invalid gameplay packet.');
    const isHost = room.host === client;
    if (!isHost && (p.type === 'G' || p.type === 'E')) return error(client, 'HOST_ONLY', 'Host state only.');
    if (isHost && p.type === 'A') return error(client, 'GUEST_ONLY', 'Guest action only.');
    const seq = p.type === 'E' ? p.rev : p.seq;
    if (seq <= client.seq[p.type]) return error(client, 'STALE_PACKET', 'Already handled this packet.');
    client.seq[p.type] = seq;
    if (!this.send(isHost ? room.guest : room.host, { type: 'RELAY', payload: p })) return;
    if (room.syncing) {
      if (p.type === 'P') client.syncPose = true;
      if (p.type === 'E' && isHost) client.syncState = true;
    }
  }
}

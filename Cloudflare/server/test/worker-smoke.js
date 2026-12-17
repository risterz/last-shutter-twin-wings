import { verifyRecovery } from './recovery.js';
import { verifyBuilds } from './versions.js';
import { verifyAssets, verifyRelay, verifyHeartbeat } from './smoke.js';

import { verifyProfiles } from './profile-scenarios.js';

const origin = process.env.TEST_ORIGIN || 'http://127.0.0.1:8787';
await verifyAssets(origin);
console.log('HTTP and packed assets passed');
await verifyRelay(origin);
console.log('Two rooms, authority, ready sync, rematch and disconnects passed');
await verifyProfiles(origin);
console.log('Private profiles, character selection, rename, rematch and fresh reconnect passed');
await verifyRecovery(origin);
console.log("Rejoined both seats and preserved host authority after interrupted shifts");
await verifyBuilds(origin);
console.log('Incompatible windows rejected before create, join and resume; current seats preserved');
await verifyHeartbeat(origin);
console.log('Heartbeat passed');

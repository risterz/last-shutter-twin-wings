import { test } from 'node:test';
import { once } from 'node:events';
import { createServer } from '../server.js';
import { verifyProfiles } from './profile-scenarios.js';

test('Node ws: Unicode guard profiles stay private, independent and consistent across shifts', async t => {
  const { server, shutdown } = createServer();
  t.after(shutdown);
  server.listen(0, '127.0.0.1');
  await once(server, 'listening');
  await verifyProfiles('http://127.0.0.1:' + server.address().port);
});

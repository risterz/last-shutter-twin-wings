/**
 * Publish a *website copy*, never the original Unity output. Keep Unity's loader
 * URLs unchanged, even when gzip files or wasm exceed the single-asset cap.
 * Only replace input copies after writing and verifying the new manifest.
 */
import { createHash } from 'node:crypto';
import { closeSync, existsSync, lstatSync, mkdirSync, openSync, readdirSync, readFileSync, readSync,
         renameSync, statSync, unlinkSync, writeFileSync } from 'node:fs';
import { join, relative, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../public/', import.meta.url));
const manifest = fileURLToPath(new URL('./packs.json', import.meta.url));
const pieceSize = 8 * 1024 * 1024;
const safeLimit = 24 * 1024 * 1024;
const dir = join(root, '__packs');
if (lstatSync(root).isSymbolicLink() || (existsSync(dir) && lstatSync(dir).isSymbolicLink()))
  throw new Error('The generated website and pack directory must be real directories, not symlinks.');
const old = existsSync(dir) && existsSync(manifest) ? JSON.parse(readFileSync(manifest, 'utf8')) : {};
const next = Object.create(null);
const originals = [];
const hashBytes = data => createHash('sha256').update(data).digest('hex');

function* walk(dir) {
  for (const item of readdirSync(dir, { withFileTypes: true })) {
    if (item.name === '__packs' && dir === root) continue;
    const file = join(dir, item.name);
    if (item.isSymbolicLink()) throw new Error('Refusing a symlink inside the public build: ' + file);
    if (item.isDirectory()) yield* walk(file);
    if (item.isFile()) yield file;
  }
}

function verify(pack) {
  const digest = createHash('sha256');
  let size = 0;
  for (const name of pack.parts) {
    if (!/^\/__packs\/[a-f0-9]{64}\.\d+\.bin$/.test(name)) throw new Error('Invalid packed asset name');
    const piece = readFileSync(join(root, name));
    if (piece.length > pieceSize || hashBytes(piece) !== name.split('/').pop().split('.')[0]) throw new Error('Bad piece: ' + name);
    digest.update(piece);
    size += piece.length;
  }
  if (digest.digest('hex') !== pack.sha256 || size !== pack.bytes) throw new Error('Reassembly check failed');
}

function pack(file) {
  const descriptor = openSync(file, 'r');
  const buffer = Buffer.allocUnsafe(pieceSize);
  const parts = [];
  const digest = createHash('sha256');
  let bytes = 0;
  try {
    let n;
    while ((n = readSync(descriptor, buffer, 0, pieceSize, null)) > 0) {
      const piece = buffer.subarray(0, n);
      digest.update(piece);
      const name = '/__packs/' + hashBytes(piece) + '.' + parts.length + '.bin';
      mkdirSync(dir, { recursive: true });
      writeFileSync(join(root, name), piece);
      parts.push(name);
      bytes += n;
    }
  } finally { closeSync(descriptor); }
  if (!bytes || bytes !== statSync(file).size) throw new Error('Empty or changing build asset: ' + file);
  return { bytes, sha256: digest.digest('hex'), parts };
}

const paths = Array.from(walk(root)).sort();
const inputs = new Map(paths.map(file => ['/' + relative(root, file).split(sep).join('/'), file]));
for (const [path, entry] of Object.entries(old)) {
  if (inputs.has(path)) continue;
  verify(entry);
  next[path] = entry;
}
for (const [path, file] of inputs) {
  if (!/\.(gz|br)$/i.test(file) && statSync(file).size <= safeLimit) continue;
  const entry = pack(file);
  verify(entry);
  next[path] = entry;
  originals.push(file);
  console.log(path, entry.bytes, 'bytes in', entry.parts.length, 'verified piece(s)');
}

writeFileSync(manifest + '.tmp', JSON.stringify(next, null, 2) + '\n');
renameSync(manifest + '.tmp', manifest);
for (const file of originals) unlinkSync(file);
const active = new Set(Object.values(next).flatMap(entry => entry.parts));
for (const name of new Set(Object.values(old).flatMap(entry => entry.parts))) {
  if (!active.has(name) && /^\/__packs\/[a-f0-9]{64}\.\d+\.bin$/.test(name) && existsSync(join(root, name))) {
    unlinkSync(join(root, name));
  }
}
console.log('Packed paths:', Object.keys(next).length, '• unique parts:', active.size);

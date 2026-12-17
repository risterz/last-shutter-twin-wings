// Shared static response policy for Workers and the local Node host.
const TYPES = {
  html: 'text/html; charset=utf-8', css: 'text/css; charset=utf-8',
  js: 'application/javascript; charset=utf-8', mjs: 'application/javascript; charset=utf-8',
  wasm: 'application/wasm', json: 'application/json', txt: 'text/plain; charset=utf-8',
  webmanifest: 'application/manifest+json', svg: 'image/svg+xml', jpg:'image/jpeg', jpeg:'image/jpeg',
  png: 'image/png', webp:'image/webp', ico: 'image/x-icon', avif: 'image/avif',
  woff:'font/woff', woff2:'font/woff2', mp4: 'video/mp4', ogg: 'audio/ogg', mp3: 'audio/mpeg'
};

export function cacheHeaders(pack) {
  return { 'Cache-Control': 'no-cache, no-transform', ETag: '"' + pack.sha256 + '"' };
}

export function unchanged(value, pack) {
  return !!value && value.split(',').some(s => {
    const tag = s.trim().replace(/^W\//, '');
    return tag === '*' || tag === '"' + pack.sha256 + '"';
  });
}

export function assetHeaders(path, size, pack = null) {
  const suffix = path.toLowerCase().split('.').pop();
  const encoding = suffix === 'gz' ? 'gzip' : suffix === 'br' ? 'br' : '';
  const ext = path.toLowerCase().replace(/\.(gz|br)$/, '').split('.').pop();
  const type = Object.hasOwn(TYPES, ext) ? TYPES[ext] : 'application/octet-stream';
  return {
    'Content-Type': type,
    'Content-Length': String(size),
    ...(encoding ? { 'Content-Encoding': encoding } : {}),
    ...(pack ? cacheHeaders(pack) : { 'Cache-Control': 'no-cache, no-transform' }),
    'Referrer-Policy': 'no-referrer',
    'X-Content-Type-Options': 'nosniff',
    'Cross-Origin-Resource-Policy': 'same-origin'
  };
}

export function assetPath(url) {
  let path;
  try { path = decodeURIComponent(url.pathname); }
  catch { return null; }
  if (!path.startsWith('/') || path.includes('\\') || /[\x00-\x1f]/.test(path) ||
      path.split('/').some(s => s.startsWith('.') || s === '_headers' || s === '_redirects')) return null;
  return path.endsWith('/') ? path + 'index.html' : path;
}

export function checkOrigin(origin, url, allowEditor = false) {
  if (!origin) return allowEditor;
  if (origin === url.origin) return true;
  // Wrangler can rewrite localhost to 127.0.0.1 (or the reverse).
  const loopback = h => h === 'localhost' || h === '127.0.0.1' || h === '[::1]';
  try {
    const other = new URL(origin);
    return loopback(url.hostname) && loopback(other.hostname) && other.origin === origin &&
      url.protocol === other.protocol && url.port === other.port;
  } catch { return false; }
}

export const HEALTH = JSON.stringify({ ok: true, service: 'Twin Wings', protocol: 1 });

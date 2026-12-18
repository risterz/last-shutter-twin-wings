// Optional Wi-Fi transport. Default server and Worker are independent of this module.
import http from 'node:http';
import { randomBytes, randomInt, timingSafeEqual } from 'node:crypto';
import { realpathSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { isIPv4 } from 'node:net';
import { WebSocketServer } from 'ws';
import { Relay, MAX_PACKET } from './relay.js';
import { serveGameAssets } from './server.js';

export const PORT=41278;
const cookieName='TwinWingsPhone';
const roomSafe=s=>/^[A-HJ-NP-Z2-9]{4}$/.test(s||'')?s:'';
const ipU=s=>s.split('.').reduce((x,b)=>((x<<8)|Number(b))>>>0,0);
export function isPrivate4(s) {
  return typeof s==='string' && isIPv4(s) && (/^10\./.test(s)||/^192\.168\./.test(s)||/^172\.(1[6-9]|2\d|3[01])\./.test(s));
}
export function network(address,prefix) {
  if(!isPrivate4(address)||!Number.isInteger(prefix)||prefix<8||prefix>30) throw Error('A usable private IPv4 Wi-Fi subnet is required.');
  const mask=(0xffffffff<<(32-prefix))>>>0,base=(ipU(address)&mask)>>>0,end=(base|~mask)>>>0;
  return {address,prefix,accept(peer){if(!isPrivate4(peer))return false;const n=ipU(peer);return ((n&mask)>>>0)===base && n>base && n<end;}};
}
const reply=(res,status,body,extra={})=>{
  res.writeHead(status,{'Content-Type':'text/plain; charset=utf-8','Cache-Control':'no-store','Referrer-Policy':'no-referrer','X-Content-Type-Options':'nosniff','Cross-Origin-Resource-Policy':'same-origin',...extra});res.end(body);
};
function gatePage(room,invalid=false) {
  return '<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><title>Twin Wings · Pair phone</title><style>html{color-scheme:dark;background:#0a1015;color:#ecf4f0;font:17px system-ui}body{min-height:90svh;display:grid;place-content:center;margin:1rem}main{max-width:23rem;border-top:3px solid #8bd0b0;padding:1rem;background:#141e24}small{color:#a3c1b2}label,input,button{display:block;margin:.75rem 0}input,button{box-sizing:border-box;width:100%;font:inherit;padding:.65rem}button{font-weight:650;color:#0b1715;background:#a1ddbf;border:0}strong{color:#ffbe95}</style></head><body><main><small>GALERI SERI · PRIVATE WI-FI</small><h1>Pair this phone</h1><p>Enter the 8-digit Wi-Fi code shown on the host PC. This is not the 4-character co-op room code.</p><p lang="ms">Masukkan kod Wi-Fi 8 angka pada PC hos, bukan kod bilik 4 aksara.</p>'+(invalid?'<strong role="alert">Code not accepted / Kod tidak diterima.</strong>':'')+'<form action="/_phone/pair" method="post"><label>Wi-Fi code / Kod Wi-Fi<input autofocus name="code" inputmode="numeric" pattern="[0-9]{8}" minlength="8" maxlength="8" required autocomplete="off"></label><input type="hidden" name="room" value="'+room+'"><button>Open Twin Wings / Buka permainan</button></form></main></body></html>';
}
// A same-origin HTML form must retain its origin on the POST. no-referrer makes Chromium send Origin: null.
const pageHeaders={'Referrer-Policy':'same-origin','Content-Type':'text/html; charset=utf-8','Content-Security-Policy':"default-src 'none'; style-src 'unsafe-inline'; form-action 'self'; frame-ancestors 'none'; base-uri 'none'"};
export function makeSession({address,prefix,port=PORT,root=fileURLToPath(new URL('../public/',import.meta.url))}) {
  const net=network(address,prefix);if(!Number.isInteger(port)||port<1||port>65535)throw Error('Invalid port.');
  const pc='127.0.0.1:'+port,phone=address+':'+port;
  const passcode=String(randomInt(100000000)).padStart(8,'0');
  const expected=Buffer.from(passcode),tokens=new Map(),tries=new Map();
  let globalTries=0,bucketStart=Date.now(); const relay=new Relay({maxRooms:48});
  const ws=new WebSocketServer({noServer:true,perMessageDeflate:false,maxPayload:MAX_PACKET});
  const rootPath=realpathSync(root);
  const timer=setInterval(()=>relay.tick(),1000);timer.unref();
  const servers=[],sockets=new Set();
  function allowed(req,kind,peer,upgrade=false) {
    const host=kind==='pc'?pc:phone;
    if(req.headers.host!==host || !(kind==='pc'?peer==='127.0.0.1':net.accept(peer)))return false;
    const origin=req.headers.origin;
    if((origin!==undefined||upgrade||req.method==='POST')&&origin!=='http://'+host)return false;
    if(req.headers['sec-fetch-site']==='cross-site' && !(req.method==='GET'&&req.headers['sec-fetch-mode']==='navigate'))return false;
    return true;
  }
  function admitted(req,peer) {
    const values=(req.headers.cookie||'').split(';').map(p=>p.trim()).filter(p=>p.startsWith(cookieName+'='));
    return values.length===1 && tokens.get(values[0].slice(cookieName.length+1))===peer;
  }
  async function pair(req,res,peer){
    if(req.method!=='POST')return reply(res,405,'POST required');
    if((req.headers['content-type']||'').split(';')[0]!=='application/x-www-form-urlencoded')return reply(res,415,'Form required.');
    if(Number(req.headers['content-length']||0)>160)return reply(res,413,'Form too large.');
    const now=Date.now();if(now-bucketStart>=60_000){bucketStart=now;globalTries=0;tries.clear();}
    if((tries.get(peer)||0)>=8||globalTries>=48)return reply(res,429,'Wait a minute before trying again.',{'Retry-After':'60'});
    const parts=[];let length=0;for await(const part of req){length+=part.length;if(length>160)return reply(res,413,'Form too large.');parts.push(part);}
    const fields=new URLSearchParams(Buffer.concat(parts).toString('utf8')), room=roomSafe(fields.get('room'));
    const val=Buffer.from(fields.get('code')||'');
    if(val.length!==expected.length||!timingSafeEqual(val,expected)){
      tries.set(peer,1+(tries.get(peer)||0));globalTries++;return reply(res,403,gatePage(room,true),pageHeaders);
    }
    if(tokens.size>=128)return reply(res,503,'Pairing session full. Restart the Wi-Fi launcher.');
    const token=randomBytes(24).toString('base64url');tokens.set(token,peer);
    return reply(res,303,'Opening Twin Wings.',{'Set-Cookie':cookieName+'='+token+'; HttpOnly; SameSite=Strict; Path=/','Location':room?'/?room='+room:'/'});
  }
  async function request(kind,req,res,peer=req.socket.remoteAddress) {
    if(!allowed(req,kind,peer))return reply(res,403,'This game is available only from its selected local address.');
    if(!req.url.startsWith('/')||req.url.startsWith('//'))return reply(res,400,'Invalid local path.');
    const url=new URL(req.url,'http://'+(kind==='pc'?pc:phone));
    if(kind==='phone'){
      if(url.pathname==='/_phone/pair')return pair(req,res,peer);
      if(!admitted(req,peer)){
        if((req.method==='GET'||req.method==='HEAD') && (url.pathname==='/'||url.pathname==='/index.html'))return reply(res,200,gatePage(roomSafe(url.searchParams.get('room'))),pageHeaders);
        return reply(res,403,'Pair this phone at the address displayed on the host PC.');
      }
    }
    if(url.pathname==='/api/phone-session' && kind==='pc' && req.method==='GET')return reply(res,200,JSON.stringify({phoneOrigin:'http://'+phone}),{'Content-Type':'application/json'});
    try{await serveGameAssets(req,res,rootPath);}catch(e){if(res.headersSent)return res.destroy();return reply(res,['ENOENT','ENOTDIR'].includes(e.code)?404:500,'Game asset unavailable.');}
  }
  function upgrade(kind,req,socket,head,peer=req.socket.remoteAddress){
    const reject=(s)=>socket.end('HTTP/1.1 '+s+'\r\nConnection: close\r\nContent-Length: 0\r\n\r\n');
    if(req.url!=='/ws')return reject('404 Not Found');
    if(!allowed(req,kind,peer,true)||(kind==='phone'&&!admitted(req,peer)))return reject('403 Forbidden');
    if(!relay.canAccept())return reject('503 Service Unavailable');
    ws.handleUpgrade(req,socket,head,s=>{if(!relay.attach(s,peer))return;s.on('message',(f,b)=>relay.receive(s,b?null:f.toString('utf8')));s.on('close',()=>relay.disconnect(s));s.on('error',()=>{relay.disconnect(s,'CONNECTION_LOST');s.terminate();});});
  }
  function serverFor(kind){
    const srv=http.createServer({headersTimeout:15000,requestTimeout:20000},(req,res)=>{request(kind,req,res).catch(()=>{if(res.headersSent)res.destroy();else reply(res,400,'Request could not be read.');});});
    srv.maxConnections=96;srv.on('upgrade',(req,s,h)=>upgrade(kind,req,s,h));srv.on('connection',s=>{sockets.add(s);s.once('close',()=>sockets.delete(s));});servers.push(srv);return srv;
  }
  async function start(){for(const [kind,addr] of [['pc','127.0.0.1'],['phone',address]]){const s=serverFor(kind);try{await new Promise((ok,no)=>{const fail=e=>{s.removeListener('listening',yes);no(e);},yes=()=>{s.removeListener('error',fail);ok();};s.once('error',fail);s.once('listening',yes);s.listen({host:addr,port,exclusive:true});});}catch(e){stop();throw e;}}}
  function stop(){clearInterval(timer);for(const s of ws.clients)s.terminate();for(const s of servers)if(s.listening)s.close();for(const socket of sockets)socket.destroy();tokens.clear();tries.clear();ws.close();}
  // request/upgrade also allow dependency-isolated cloud tests of the exact boundary; CLI never accepts peer identity from headers.
  return {passcode,phoneOrigin:'http://'+phone,pcOrigin:'http://'+pc,request,upgrade,start,stop};
}

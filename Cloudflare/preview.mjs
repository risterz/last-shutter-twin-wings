// Local preview only. Never bind to the LAN or request firewall exceptions.
import { createServer } from './server/server.js';
import { spawn } from 'node:child_process';
import { access, readFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';

const quiet = process.argv.includes('--check');
const noOpen = process.argv.includes('--no-open') || quiet;
const at = name => fileURLToPath(new URL('./'+name,import.meta.url));
await access(at('public/index.html'));
await access(at('public/Build/WebGL.loader.js'));
const packs = JSON.parse(await readFile(at('server/packs.json'), 'utf8'));
if(!JSON.stringify(packs).includes('WebGL.wasm.gz')) throw new Error("Fail permainan tiada. Rujuk START-HERE.md.\nThe compiled game isn't staged. Run the WebGL export and packaging steps in START-HERE.md.");
const {server, shutdown}=createServer();
const stop=()=>shutdown();
process.once('SIGINT',stop);
process.once('SIGTERM',stop);
// localStorage belongs to the exact origin (including port). Reuse the
// same loopback origin when possible so a new launch still knows the guard.
// If another application has the port, start a private, fresh origin instead.
// Never connect to that other server or bind the preview on public interfaces.
let canRetry=!quiet;
server.on('error', err=>{
    if(canRetry && (err.code==='EADDRINUSE'||err.code==='EACCES')){
        canRetry=false;
        console.log('Port biasa sedang digunakan. Pilihan profil dan bahasa mungkin berbeza di alamat baharu ini.');
        console.log('Preferred port in use. Using a new address; your previous guard profile stays on the usual one.');
        server.listen(0,'127.0.0.1');
        return;
    }
    console.error(err.message);process.exitCode=1;stop();
});
server.once('listening', async ()=>{
    canRetry=false;
    const address='http://127.0.0.1:'+server.address().port+'/';
    console.log('\nLAST SHUTTER: TWIN WINGS  /  PRATONTON TEMPATAN  /  LOCAL PREVIEW\n');
    console.log(address+'\n');
    try {
        for(const path of ['', 'api/health','Build/WebGL.loader.js','Build/WebGL.framework.js.gz','Build/WebGL.data.gz','Build/WebGL.wasm.gz']) {
            const response=await fetch(address+path,{ method: path.startsWith('Build/')?'HEAD':'GET' });
            if(!response.ok) throw new Error(path+' unavailable. Status '+response.status);
            if(path.endsWith('.gz') && response.headers.get('content-encoding')!=='gzip') throw new Error(path+' missing gzip header');
            if(path.endsWith('wasm.gz')&&!response.headers.get('content-type')?.includes('application/wasm')) throw new Error('Incorrect WebAssembly type.');
            if(response.body) await response.body.cancel();
        }
        if(quiet){console.log("PREVIEW_OK");stop();return;}
    }catch(error){console.error(error.message);process.exitCode=1;stop();return;}
    console.log('Biarkan tetingkap ini terbuka semasa bermain. Tekan Ctrl+C untuk berhenti.');
    console.log('Pilih Bahasa Malaysia atau English di lobi sebelum masuk ke bilik.');
    console.log('Untuk bermain berdua, buka pautan jemputan dalam tetingkap kedua pada komputer yang sama.\n');
    console.log('Keep this window open while playing. Press Ctrl+C when you finish.');
    console.log('Testing co-op here? Create a shift and paste the invite into a second browser window on THIS computer.');
    console.log('For friends on separate computers, use the HTTPS address of the deployed Worker instead.\n');
    if(!noOpen&&process.platform==='win32'){
        const win=spawn('explorer.exe',[address],{stdio:'ignore',windowsHide:true});
        win.once('error',()=>console.log('Open the URL above in your browser.'));
        win.unref();
    }
});
server.listen(quiet ? 0 : 41278,'127.0.0.1');

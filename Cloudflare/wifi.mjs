import { execFile, spawn } from 'node:child_process';
import { networkInterfaces } from 'node:os';
import { createInterface } from 'node:readline/promises';
import { stdin, stdout } from 'node:process';
import { isPrivate4,makeSession,PORT } from './server/private-wifi.js';
import { readFile } from 'node:fs/promises';

import { promisify } from 'node:util';
const run=promisify(execFile);
async function privateWifi(){
  const script="$ErrorActionPreference='Stop'; [Console]::OutputEncoding=[System.Text.UTF8Encoding]::new($false); $rows=@(Get-NetAdapter -Physical | Where-Object {$_.Status -eq 'Up' -and ([int]$_.NdisPhysicalMedium -in 1,9)} | ForEach-Object { $a=$_; $p=@(Get-NetConnectionProfile -InterfaceIndex $a.ifIndex -ErrorAction SilentlyContinue | Where-Object {[string]$_.NetworkCategory -eq 'Private'}); if($p.Count -gt 0){Get-NetIPAddress -InterfaceIndex $a.ifIndex -AddressFamily IPv4 -ErrorAction SilentlyContinue | Where-Object {$_.AddressState -eq 'Preferred'} | ForEach-Object {[pscustomobject]@{name=[string]$a.Name;address=[string]$_.IPAddress;prefix=[int]$_.PrefixLength}}}}); ConvertTo-Json -InputObject $rows -Compress";
  const {stdout:bytes}=await run('powershell.exe',['-NoProfile','-NonInteractive','-Command',script],{encoding:'utf8',timeout:15000,windowsHide:true});
  const json=bytes.replace(/^\uFEFF/,'').trim();
  const rows=JSON.parse(json);const active=Object.values(networkInterfaces()).flat().filter(Boolean);
  return rows.filter(r=>isPrivate4(r.address)&&r.prefix>=8&&r.prefix<=30&&active.some(n=>!n.internal&&n.family==='IPv4'&&n.address===r.address&&n.cidr===r.address+'/'+r.prefix));
}
let session;
try{
  if(process.platform!=='win32')throw Error('Use the Windows launcher on the host PC.');
  if(!stdin.isTTY||!stdout.isTTY)throw Error('Open the Wi-Fi launcher interactively on the host PC.');
  const packs=JSON.parse(await readFile(new URL('./server/packs.json',import.meta.url),'utf8'));
  if(!Object.hasOwn(packs,'/Build/WebGL.wasm.gz'))throw Error('The browser game is not installed.');
  const rows=await privateWifi();if(!rows.length)throw Error('No connected private Wi-Fi adapter with a usable local IPv4 address was found. Connect the PC and phone to your trusted home Wi-Fi. No network settings were changed.');
  console.log('\nTWIN WINGS · PHONE WI-FI / WI-FI TELEFON\nUse only on a trusted private home Wi-Fi. No encryption on the local link. Never use public Wi-Fi or forward a router port.\nPilih Wi-Fi rumah yang dipercayai. Tekan Enter untuk batal.\n');
  rows.forEach((r,i)=>console.log((i+1)+'. '+r.name+' ('+r.address+')'));
  const rl=createInterface({input:stdin,output:stdout});let choice;
  try{choice=(await rl.question('\nAdapter number to host on (Enter cancels) / Pilih nombor: ')).trim();}finally{rl.close();}
  if(!choice){console.log('Cancelled / Dibatalkan.');process.exit(0);}
  if(!/^[1-9]\d*$/.test(choice)||!rows[Number(choice)-1])throw Error('No valid adapter selected.');
  const chosen=rows[Number(choice)-1];session=makeSession(chosen);await session.start();
  let stopping=false,busy=false;const quit=()=>{if(stopping)return;stopping=true;clearInterval(check);session.stop();};
  const check=setInterval(async()=>{if(busy||stopping)return;busy=true;try{const present=(await privateWifi()).some(n=>n.name===chosen.name&&n.address===chosen.address&&n.prefix===chosen.prefix);if(!present){console.log('Private Wi-Fi changed; closing the session.');quit();}}catch{console.log('Could not verify current private Wi-Fi; closing the session.');quit();}finally{busy=false;}},20000);check.unref();
  process.once('SIGINT',quit);process.once('SIGTERM',quit);
  console.log('\nPC (same saves): '+session.pcOrigin+'/?wifi=1');
  console.log('Phone / Telefon: '+session.phoneOrigin+'/\nWi-Fi pairing code / Kod Wi-Fi: '+session.passcode+'\n');
  console.log('Open the phone address on the same home Wi-Fi, then enter the 8-digit code. For co-op, use the separate 4-character room code in the game.\nBuka alamat telefon pada Wi-Fi yang sama. Kod bilik 4 aksara berbeza daripada kod Wi-Fi.\nKeep this window open. Press Ctrl+C to stop sharing. No router or firewall settings changed.');
  const open=spawn('explorer.exe',[session.pcOrigin+'/?wifi=1'],{stdio:'ignore',windowsHide:true});open.once('error',()=>console.log('Open the PC address above.'));open.unref();
}catch(e){if(session)session.stop();console.error(e.code==='EADDRINUSE'?'The usual game port '+PORT+' is already in use. Finish your current session and close its launcher first; it has not been stopped.':e.message);process.exitCode=1;}

"""Original Twin Wings artwork, time slips and archival English phone voice. All generation is local."""
from pathlib import Path
import subprocess, tempfile, math, wave, hashlib, re
import numpy as np
from scipy.signal import butter,sosfilt
from PIL import Image,ImageDraw,ImageFont
out=Path(__file__).resolve().parents[2]/'Assets/Resources/LastCall23'
out.mkdir(parents=True,exist_ok=True)
fdir=Path("/usr/share/fonts/truetype/dejavu")
def font(n,face='DejaVuSansMono'):return ImageFont.truetype(str(fdir/(face+'.ttf')),n)
for idx,title in enumerate(['ClockRoll','RelayTest']):
    rng=np.random.default_rng(2304+idx); W,H=512,384
    rgb=np.array((244,230,192) if idx==0 else (222,234,225))
    noise=rng.normal(0,1.5,(H,W,1))
    paper=np.clip(rgb[None,None,:]+noise,0,255).astype('uint8');im=Image.fromarray(paper);d=ImageDraw.Draw(im)
    ink=('#533a2c','#203f49')[idx];stamp=('#973829','#21656c')[idx]
    d.rectangle((7,7,W-8,H-8),outline=ink,width=2);d.rectangle((12,13,W-13,54),fill=ink)
    d.text((24,20),'GALERI SERI  /  GS-89',font=font(23),fill='#f1ecd7')
    d.text((23,66),('SHIFT RECORD','SERVICE TEST')[idx],font=font(49,'DejaVuSansCondensed-Bold'),fill=ink)
    d.text((25,128),('REKOD SYIF    /    CLOCK-OUT','UJIAN TALIAN    /    LINE 04')[idx],font=font(21),fill=ink)
    for y in [161,231,301]:d.line((22,y,490,y),fill=ink,width=2)
    d.text((26,174),('OPERATOR   LIN','PLAYBACK   AUTO')[idx],font=font(26),fill=ink)
    d.text((26,251),('OUT','PLAY')[idx],font=font(29),fill=ink)
    d.text((191,229),('02:11','02:17')[idx],font=font(61,'DejaVuSansMono-Bold'),fill=stamp)
    d.text((25,324),('OFF DUTY / TAMAT SYIF','TIMER / PEMASA')[idx],font=font(24,'DejaVuSansMono-Bold'),fill=stamp)
    im.save(out/(title+'.png'),optimize=True)
rate=16000
def write(name,samples):
    with wave.open(str(out/(name+'.wav')),'wb') as w:
        w.setparams((1,2,rate,0,'NONE','not compressed'));w.writeframes(np.int16(np.clip(samples,-.90,.90)*32767).tobytes())
def tone(hz,t,vol=.16):
    a=np.arange(round(t*rate))/rate
    return np.sin(2*np.pi*hz*a)*np.maximum(0,np.minimum(1,np.minimum(a,t-a)*90))*vol
def dwell(t):return np.zeros(round(rate*t))
rng=np.random.default_rng(23083)
ring=(tone(470,.33,.095)+tone(610,.33,.072))*(.82+.18*np.sin(np.arange(round(.33*rate))*.006))
write('Ring',np.concatenate([ring,dwell(.10),ring,dwell(.31)]))
lines={
    'BrokenLine':['Lift four.','Check both slips on the west gallery benches.','If the bell rings after I clock off'],
    'RecoveredLine':['I recorded this for the timer.','When my voice comes back, the lift is empty.']
}
for name,phrases in lines.items():
    parts=[tone(820,.08),dwell(.1)]; cues=[]
    for line in phrases:
        with tempfile.TemporaryDirectory() as temp:
            tmp=Path(temp);(tmp/'voice.txt').write_text(line)
            subprocess.run(['ffmpeg','-v','error','-f','lavfi','-i',f'flite=textfile={tmp}/voice.txt:voice=slt','-ar',str(rate),'-ac','1','-f','s16le',str(tmp/'voice.pcm')],check=True)
            wav=np.fromfile(tmp/'voice.pcm',dtype='<i2')/32768
        wav=sosfilt(butter(3,[330,2750],fs=rate,btype='bandpass',output='sos'),wav)
        idx=np.where(abs(wav)>.012)[0];wav=wav[max(0,idx[0]-320):min(len(wav),idx[-1]+160)]
        onset=sum(len(x) for x in parts)/rate;cues.append(round(onset,3))
        # Leave reading space between phrases, especially on small displays; interruption
        # ends the sentence after 'clock off' rather than cutting intelligible phonemes.
        parts.extend([np.tanh(wav*2.9)*.7,dwell(.28 if line!=phrases[-1] else .01)])
    tail=rng.normal(0,.064,round(.21*rate));tail*=np.linspace(1,0,len(tail))**2
    parts.append(tail if name=='BrokenLine' else tone(720,.09,.08))
    wave_data=np.concatenate(parts);write(name,wave_data);print(name,'caption cue starts:',cues,'duration:',round(len(wave_data)/rate,3))

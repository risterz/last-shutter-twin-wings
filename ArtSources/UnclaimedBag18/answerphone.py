"""Rebuild original concierge voicemail, 2 takes. Synthetic local voice, no remote service."""
from pathlib import Path
import wave, subprocess, tempfile, numpy as np
from scipy.signal import butter,sosfilt
out=Path(__file__).resolve().parents[1]/'overlay/Assets/Resources/Bag18'
rate=22050
for idx,word in enumerate(('circle','star')):
    line=f"Hello. I left my bag on the bench. My claim stub has a {word} punched in it. Please leave the bag at Dispatch. I'll come back tomorrow. Thank you."
    with tempfile.TemporaryDirectory() as d:
        temp=Path(d); (temp/'script.txt').write_text(line)
        subprocess.run(['ffmpeg','-v','error','-f','lavfi','-i',f'flite=textfile={temp}/script.txt:voice=slt','-ar',str(rate),'-ac','1','-f','s16le',str(temp/'out.raw')],check=True)
        voice=np.fromfile(temp/'out.raw',dtype='<i2')/32768
    rng=np.random.default_rng(18013); t=np.arange(int(.17*rate))/rate
    beep=.18*np.sin(t*2*np.pi*845)*np.minimum(1,np.minimum(t,.17-t)*130)
    voice=sosfilt(butter(3,[310,3000],btype='bandpass',fs=rate,output='sos'),voice)*1.4
    voice=np.tanh(voice*1.3)*.85; voice+=rng.normal(0,.001,len(voice))
    a=np.concatenate([np.zeros(int(.04*rate)),beep,np.zeros(int(.13*rate)),voice,np.zeros(int(.12*rate)),beep*.44])
    with wave.open(str(out/('Message'+str(idx)+'.wav')),'wb') as f:
        f.setparams((1,2,rate,0,'NONE','not compressed'));f.writeframes(np.int16(a.clip(-.95,.95)*32767).tobytes())
    print(word,len(a)/rate,abs(a).max(),np.sqrt((a*a).mean()))

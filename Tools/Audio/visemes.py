"""Generate 30 Hz A/E/I/O/U weights from 42 voice lines. Requires NumPy and FFmpeg.
Spectral estimates, not forced alignment. The first 43 uint32s delimit each clip.
"""
import os
from pathlib import Path
import struct
import subprocess
import numpy as np

root=Path(__file__).resolve().parents[2]/'Assets'/'Resources'
rate=12000
def analyze(index):
    pcm=subprocess.check_output([os.getenv('FFMPEG','ffmpeg'),'-v','error','-i',
        str(root/f'{index}.mp3'),'-ac','1','-ar',str(rate),'-f','f32le','-'])
    signal=np.frombuffer(pcm,'<f4')
    wave=np.pad(signal,(100,700))
    frames=np.lib.stride_tricks.sliding_window_view(wave,600)[::400]
    rms=np.sqrt(np.mean(frames**2,axis=1))
    volume=np.clip((rms-.009)/max(.025,np.percentile(rms,90)),0,1)**.7
    spectrum=abs(np.fft.rfft(frames*np.hanning(600)))
    freq=np.fft.rfftfreq(600,1/rate)
    # Approximate first and second formants for the five shapes.
    def band(f,width):
        return spectrum@np.exp(-.5*((freq-f)/width)**2)
    scores=np.array([band(a,150)*band(b,270) for a,b in
        [(830,1450),(530,2150),(320,2560),(540,960),(340,780)]]).T
    scores=(scores+1e-8)**1.5
    weights=scores/scores.sum(axis=1,keepdims=True)
    return np.rint(weights*volume[:,None]*92).astype('u1').tobytes()

data=bytearray()
offsets=[]
for i in range(42):
    offsets.append(43*4+len(data))
    data.extend(analyze(i))
offsets.append(43*4+len(data))
assert all(a<b and (b-a)%5==0 and max(data[a-172:b-172])>0 for a,b in zip(offsets,offsets[1:]))
(root/'Speech.bytes').write_bytes(struct.pack('<43I',*offsets)+data)
print('42 lines,',len(data)//5,'frames')

import wave
import numpy as np
from pathlib import Path
for path in [*Path("assets/audio").glob("*.wav"),*Path("unity/OreMonitorAssetProject/Assets/Ridas/Audio").glob("*.wav")]:
 with wave.open(str(path)) as w:
    width=w.getsampwidth()
    print(path.name,w.getparams())
    buf=w.readframes(w.getnframes())
    if width==3:
        x=np.frombuffer(buf,dtype="u1").reshape(-1,3)
        v=np.column_stack([np.zeros(len(x),dtype="u1"),x]).view("<i4").ravel()/2**31
    else: v=np.frombuffer(buf,dtype="<i"+str(width))/2**(8*width-1)
    a=v.reshape(-1,w.getnchannels()).mean(1)
    y=np.abs(np.fft.rfft(a))**2
    hz=np.fft.rfftfreq(len(a),1/w.getframerate())
    print("peak=%.5f rmsDb=%.2f mainHz=%.1f below200Hz=%.3f"%(np.max(abs(a)),10*np.log10(np.mean(a*a)),hz[y.argmax()],y[hz<200].sum()/y.sum()))

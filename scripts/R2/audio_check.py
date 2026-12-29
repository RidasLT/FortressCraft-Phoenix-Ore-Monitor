# Read-only analysis of the owner's WAV files: mono compatibility, level, silence, loop seam.
import wave,numpy as np,glob,os
db=lambda x:20*np.log10(max(float(x),1e-9))
for f in sorted(glob.glob("assets/audio/*.wav")):
    w=wave.open(f); sr=w.getframerate(); a=np.frombuffer(w.readframes(w.getnframes()),"<i2").reshape(-1,w.getnchannels())/32768.
    L,R=a[:,0],a[:,1]; m=a.mean(1); rms=lambda x:np.sqrt((x**2).mean())
    c=np.corrcoef(L,R)[0,1]; k=sr//50
    env=np.array([rms(m[i:i+k]) for i in range(0,len(m)-k,k)])
    loud=np.where(env>10**(-60/20))[0]
    print(f"\n{os.path.basename(f)} {len(m)/sr:.3f}s peak {db(abs(a).max()):.1f} dBFS, RMS L {db(rms(L)):.1f} R {db(rms(R)):.1f}, mono {db(rms(m)):.1f} dBFS, L/R corr {c:.3f}, mono loss {db(rms(m))-db(np.sqrt((rms(L)**2+rms(R)**2)/2)):.1f} dB, DC {m.mean():+.5f}, clipped {int((abs(a)>=.9999).sum())}")
    print(f"   sound from {loud[0]*.02:.2f}s to {loud[-1]*.02+.02:.2f}s; first 5 ms RMS {db(rms(m[:sr//200])):.1f}, last 5 ms RMS {db(rms(m[-sr//200:])):.1f} dBFS")
    # loop seam: sample jump against normal sample-to-sample movement, plus envelope and spectrum change across the seam
    step=np.abs(np.diff(m)); jump=abs(m[0]-m[-1]); slope=abs((m[1]-m[0])-(m[-1]-m[-2]))
    n=sr//4; h=np.hanning(n); S=lambda x:np.abs(np.fft.rfft(x*h))
    A,B=S(m[-n:]),S(m[:n]); bands=[(20,120),(120,500),(500,2000),(2000,8000),(8000,20000)]; fr=np.fft.rfftfreq(n,1/sr)
    d=[db(np.sqrt((B[(fr>=lo)&(fr<hi)]**2).sum()))-db(np.sqrt((A[(fr>=lo)&(fr<hi)]**2).sum())) for lo,hi in bands]
    # reference: how much do bands normally vary between adjacent windows inside the clip
    ref=[]
    for i in range(0,len(m)-2*n,n):
        X,Y=S(m[i:i+n]),S(m[i+n:i+2*n]); ref.append([abs(db(np.sqrt((Y[(fr>=lo)&(fr<hi)]**2).sum()))-db(np.sqrt((X[(fr>=lo)&(fr<hi)]**2).sum()))) for lo,hi in bands])
    ref=np.array(ref) if ref else np.zeros((1,5))
    print(f"   seam jump {jump:.5f} (typical step median {np.median(step):.5f}, p99 {np.percentile(step,99):.5f}, max {step.max():.5f}); band change at seam dB {np.round(d,1)}; inside clip p95 {np.round(np.percentile(ref,95,axis=0),1)}")
    e=np.array([db(rms(m[i:i+sr//2])) for i in range(0,len(m)-sr//2+1,sr//2)]); print("   0.5 s envelope dBFS",np.round(e,1))

"""Extend the existing Ignis roar with stereo waveform-similarity overlap-add."""
import wave,math,array
from pathlib import Path
src=next(Path('Tools/DragonSounds').glob('*2.4*.wav'))
with wave.open(str(src)) as f:
 params=f.getparams()
 assert f.getframerate()==48000 and f.getnchannels()==2 and f.getsampwidth()==2
 x=array.array('h',f.readframes(f.getnframes()))
n=len(x)//2
hop=2400
out=192000
y=array.array('h',[0])*(2*out)
mono=[x[2*i]+x[2*i+1] for i in range(n)]
y[:hop*2]=x[:hop*2]
for pos in range(hop,out,hop):
 u=pos/out
 ref=round((pos if u<.09 else n-(out-pos) if u>.91 else out*.09+(u-.09)/.82*(n-.18*out)))
 ref=max(hop,min(n-hop,ref))
 if u<.09 or u>.91:best=ref
 else:
  def similarity(j):
   a=mono[j-hop:j:16]
   return sum(l*r for l,r in zip(previous,a))/math.sqrt(1+sum(v*v for v in a))
  previous=[y[k*2]+y[k*2+1] for k in range(pos-hop,pos,16)]
  best=max(range(ref-390,ref+391,7),key=similarity)
  best=max(range(best-6,best+7),key=similarity)
 for i in range(hop):
  w=.5-.5*math.cos(math.pi*i/hop)
  for c in (0,1):
   k=2*(pos-hop+i)+c
   y[k]=round((1-w)*y[k]+w*x[2*(best-hop+i)+c])
 y[pos*2:(pos+hop)*2]=x[best*2:(best+hop)*2]
with wave.open('Assets/Resources/Roar.wav','wb') as f:
 f.setparams(params);f.writeframes(y.tobytes())
print('duration',len(y)/96000)

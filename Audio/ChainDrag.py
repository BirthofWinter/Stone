"""Render four staggered steel chains on stone for the 3450 ms bind animation."""
from pathlib import Path
from math import exp,sin,tau,tanh
import random,wave,array,uuid
rate=44100
root=Path('Assets/Resources')
rng=random.Random(1610)
n=round(rate*3.45)
l=[0.]*n
r=[0.]*n
def put(i,x,p):
 if 0<=i<n:
  l[i]+=x*(1-p)
  r[i]+=x*(1+p)
def strike(t,amp,p,scale):
 # Each contact excites several inharmonic link resonances.
 start=round(t*rate)
 for hz,gain,decay in [(216,.43,45),(475,.34,28),(1061,.24,21),(1840,.17,17),(2950,.13,25),(4571,.055,38)]:
  a=tau*hz*scale*rng.uniform(.963,1.037)/rate
  for k in range(min(n-start,round(rate*5/decay))):
   put(start+k,amp*gain*min(1,k/27)*sin(a*k)*exp(-k*decay/rate),p)
 for k in range(800):
  put(start+k,amp*rng.uniform(-1,1)*.48*exp(-k/190)*min(1,k/9),p)
for j,pan in enumerate([-.34,.3,-.17,.21]):
 start=3.45*(.055+.038*j)
 pull=3.45*.78*.82
 lo=mid=slow=0
 for k in range(round(pull*rate)):
  u=k/(pull*rate)
  x=rng.uniform(-1,1)
  lo+=.027*(x-lo);mid+=.27*(x-mid);slow+=.003*(x-slow)
  rasp=sin(u*3.14159)**.68*(.78+.16*sin(110*u+sin(38*u)*3)+.11*sin(41*u))
  put(round(start*rate)+k,rasp*(.19*(mid-lo)+.38*lo+.68*slow),pan)
 strike(start,.32,pan,.64)
 for i in range(16):
  u=(i+rng.random()*.46)/16
  t=start+pull*(.5+(2*u-1)*(.39+.11*(2*u-1)**2))
  strike(t,rng.uniform(.11,.29),pan,rng.uniform(.79,1.18))
  strike(t+rng.uniform(.008,.033),.09,pan,.87)
 strike(start+2.31,.51,pan,.65)
 strike(start+2.35,.27,pan,.92)
for i in range(n-1,0,-1):
 l[i]+=.14*r[i-1583] if i>=1583 else 0
 r[i]+=.12*l[i-2159] if i>=2159 else 0
pcm=array.array('h',(round(29800*tanh(1.86*v)*min(1,(n-i)/2400)) for i in range(n) for v in (l[i],r[i])))
with wave.open(str(root/'ChainDrag.wav'),'wb') as w:
 w.setparams((2,2,rate,0,'NONE','none'));w.writeframes(pcm.tobytes())
meta=root/'ChainDrag.wav.meta'
if not meta.exists():
 text=(root/'Singularity.wav.meta').read_text()
 meta.write_text(text.replace(text.splitlines()[1],'guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'FateInHand/SFX/ChainDrag').hex))
print('chain peak',max(map(abs,pcm)), 'RMS',round((sum(i*i for i in pcm)/len(pcm))**.5))

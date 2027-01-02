"""Original non-musical combat Foley. Run from the project root."""
from pathlib import Path
import array,random,uuid,wave
from math import sin,exp,tanh,tau
root=Path('Assets/Resources')
sr=44100
def env(t,d):
 return max(0,min(1,t/.006,(d-t)/.042))
def make(name,d,seed):
 rng=random.Random(seed)
 buf=[0.0]*round(sr*d)
 def add(t,length,fn):
  start=int(sr*t)
  for i in range(min(int(sr*length),len(buf)-start)):
   buf[start+i]+=fn(i/sr)*env(i/sr,length)
 def pop(t,base,gain):
  add(t,.14,lambda x:gain*exp(-30*x)*sin(tau*base*x*(1+6*x)+.27*sin(tau*base*2*x)))
 def air(t,length,gain,rate):
  z=0
  def grain(x):
   nonlocal z
   z+=rate*(rng.uniform(-1,1)-z)
   return z*gain*sin(3.14159*x/length)**.66
  add(t,length,grain)
 if name=='GelLeap':
  pop(.044,224,.37);air(.06,.31,.51,.16);pop(.12,369,.26)
 elif name=='GelHit':
  add(0,.21,lambda x:.72*sin(tau*(142*x-271*x*x))*exp(-14*x))
  air(0,.175,.79,.52)
  for i in range(13):pop(rng.random()*.21,310+rng.random()*1130,.20)
 elif name=='Weave':
  air(0,1.24,.72,.11)
  for i in range(17):
   t=.028+i*.053
   add(t,.22,lambda x:.093*sin(tau*(x*(330+i*36)+x*x*1083)+1.8*sin(x*87))*sin(x*14))
  pop(.89,237,.46);pop(.96,445,.28);air(.82,.35,.54,.29)
 elif name=='Reform':
  air(.04,1.53,.67,.083)
  for i in range(27):pop(.21+rng.random()*1.07,rng.uniform(192,890),.23)
  pop(1.28,142,.58);pop(1.39,313,.48);air(1.27,.41,.55,.28)
 elif name=='Scalpel':
  air(.16,.275,.88,.5);air(.27,.15,.82,.19)
  add(.22,.195,lambda x:.12*sin(tau*(1930*x-2600*x*x))*sin(x*16))
 elif name=='BladeHit':
  air(0,.081,1.26,.96)
  for freq in [847,1781,3179,4810]:add(0,.32,lambda x:.155*sin(tau*freq*x)*exp(-16*x))
  add(0,.104,lambda x:.52*exp(-24*x)*sin(tau*144*x))
 elif name=='Phial':
  air(0,.282,1.23,.24);pop(.017,536,.22)
 elif name=='Shatter':
  air(0,.098,1.25,.92)
  for i in range(21):
   f=rng.uniform(1200,5570)
   add(rng.random()*.154,.21,lambda x:.146*exp(-24*x)*sin(tau*f*x))
 elif name=='VenomMist':
  air(0,.48,.48,.7)
  for i in range(14):pop(rng.random()*.31,rng.uniform(127,435),.22)
 pcm=array.array('h',(round(27600*tanh(v)) for v in buf))
 with wave.open(str(root/(name+'.wav')),'wb') as w:
  w.setparams((1,2,sr,0,'NONE','none'));w.writeframes(pcm.tobytes())
 meta=root/(name+'.wav.meta')
 if not meta.exists():
  text=(root/'Singularity.wav.meta').read_text()
  meta.write_text(text.replace(text.splitlines()[1],'guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'FateInHand/SFX/'+name).hex))
 print(name,len(pcm),max(map(abs,pcm)))
for i,(name,d) in enumerate(dict(GelLeap=.42,GelHit=.37,Weave=1.31,Reform=1.95,Scalpel=.44,BladeHit=.35,Phial=.29,Shatter=.37,VenomMist=.5).items()):make(name,d,i+881)

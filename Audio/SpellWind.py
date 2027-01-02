from pathlib import Path
import random, wave, array, uuid
from math import sin,cos,tau,exp,tanh,sqrt
d=Path('Assets/Resources')
sr=44100
def ease(x):
 x=max(0,min(1,x))
 return x*x*(3-2*x)
def render(name,duration,seed):
 rng=random.Random(seed)
 data=array.array('h')
 bass=body=air=hiss=sub=sweep=grain=0
 echo=[0.0]*4237
 hole=name=='Singularity'
 for i in range(round(sr*duration)):
  t=i/sr
  u=t/duration
  n=rng.uniform(-1,1)
  bass+=.009*(n-bass)
  body+=.047*(n-body)
  air+=.19*(n-air)
  hiss+=.5*(n-hiss)
  if hole:
   # Sweeping non-harmonic resonances and phase-modulated sub pressure.
   ramp=ease(t/1.68)
   fall=ease((t-1.53)/1.60)
   sub+=tau/sr*(74-34*ramp+18*fall+5*sin(7*t))
   sweep+=tau/sr*(390*exp(-6*t)+92+111*ramp-139*fall+12*sin(14*t))
   f=sin(17*t+4*sin(3.1*t))
   pressure=.42*sin(sub+.42*sin(2.39*sub))+.16*sin(1.53*sub+2*bass)
   rasp=sin(sweep+2.9*sin(.614*sweep)+.73*sin(1.21*sweep)+2*body)
   raw=pressure+(.22+.064*f)*rasp+1.05*bass+.64*(body-bass)+(.42+.25*f)*(air-body)
   pan=.27*sin(5*t+.5*sin(7*t))
   env=ease(t/.14)*ease((duration-t)/.59)*(.79+.21*sin(u*3.14159))
  else:
   # Wind follows the helix. Thin out to crackling sparks before the roar.
   phase=.46*u
   angle=tau*(5.45*phase-1.85*phase*phase)
   pan=.38*sin(angle)
   rise=ease((u-.04)/.46)
   fade=ease((1-u)/.32)
   grain=grain*.991+(rng.uniform(.3,1) if rng.random()<.00062 else 0)
   wind=(2.57*bass+1.22*(body-bass)+.38*(air-body))*(.86+.16*sin(3*angle+1.5*body)+.10*cos(9*t))
   raw=wind*(.41+.59*rise)*fade+.66*grain*(hiss-body)+.12*(air-body)
   env=ease(t/.15)*ease((duration-t)/.31)
  idx=i%len(echo)
  raw+=.21*echo[idx]
  echo[idx]=raw
  for sign in [-1,1]:
   side=echo[(idx+sign*421)%len(echo)]
   x=tanh((raw*(1+sign*pan)+.17*side)*(1.03 if hole else 1.45))
   data.append(round(29000*x*env))
 with wave.open(str(d/(name+'.wav')),'wb') as w:
  w.setparams((2,2,sr,0,'NONE','none'));w.writeframes(data.tobytes())
 meta=d/(name+'.wav.meta')
 if not meta.exists():
  txt=(d/'Singularity.wav.meta').read_text()
  meta.write_text(txt.replace(txt.splitlines()[1],'guid: '+uuid.uuid4().hex))
 print(name,duration,round(max(map(abs,data))/32768,3),[round(sqrt(sum(x*x for x in data[j:j+sr]) /len(data[j:j+sr]))/32768,3) for j in range(0,len(data),sr)])
render('Singularity',3.2,158)
for key,ms in [('Weak',3050),('Normal',3650),('Gold',4350)]:
 render('Vortex'+key,2.1+.00046*ms,ms)

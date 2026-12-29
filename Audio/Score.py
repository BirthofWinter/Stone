import wave,math,array,random
from math import pi,sin,exp
random.seed(27)
S=32000
def start(bars,step,tail):
 global a,b
 b=step
 a=[0.] * round((bars*6*b+tail)*S)
def play(t,n,d,v,k):
 start=round(t*b*S)
 length=d*b
 f=2*pi*440*2**((n-69)/12)/S
 phase=0
 noise=0
 for j in range(min(int(length*S),len(a)-start)):
  x=j/S
  u=length-x
  p=f*j
  if k=='w':
   phase+=f*(1-.009*exp(-70*x)+.0035*sin(32*x)*min(1,x*4))
   noise=.68*noise+.32*random.uniform(-1,1)
   y=(sin(phase)+.18*sin(2*phase)+.095*sin(3*phase)+noise*(.075+.36*exp(-40*x)))*min(1,x/.022,u/.035)*(.88+.12*sin(x*9))
  elif k=='h':
   y=(sin(p)+(.43*sin(p*2.002)+.21*sin(p*3.001)+.1*sin(4*p))*exp(-5*x))*exp(-3*x/length)*min(1,x/.005,u/.1)
  elif k=='s':
   q=p+.18*sin(30*x)
   y=(sin(q)+.58*sin(p*1.004)+.42*sin(q*2)+.21*sin(q*3)+.14*sin(q*4)+.07*sin(q*5))*min(1,x/.15,u/.21)
  elif k=='d':
   y=(sin(p+4*(1-exp(-52*x)))+.33*sin(1.58*p)+.36*random.uniform(-1,1)*exp(-62*x))*exp(-13*x)*min(1,x/.003,u/.04)
  else:
   y=(sin(p)+.28*sin(2.006*p)+.12*sin(4.1*p)*exp(-6*x))*exp(-3*x/length)*min(1,x/.004,u/.09)
  a[start+j]+=v*y
def finish():
 for delay,g in [(.049,.17),(.081,.14),(.137,.16),(.209,.11),(.331,.08)]:
  h=int(delay*S)
  for i in range(h,len(a)): a[i]+=g*a[i-h]
 peak=max(map(abs,a))
 return [int(28000*x/peak*min(1,(len(a)-i)/(.36*S))) for i,x in enumerate(a)]
chords={'D':[38,45,50,53,57],'G':[43,50,55,59,62],'C':[36,43,48,52,55],'F':[41,48,53,57,60],'A':[33,40,45,52,55]}
def bar(i,c,mel,power):
 t=i*6
 ch=chords[c]
 for j in [0,1,3]:play(t,ch[j],6.65,.092 if j<3 else .05,'s')
 for j,l in enumerate([0,2,4,1,3,4]):
  play(t+j,ch[l]+12,5,[.32,.17,.15,.24,.18,.14][j],'h')
 for off,n,v in [(0,38,.46),(2,49,.15),(3,43,.32),(4.65,51,.1),(5,46,.19)]:
  if power:play(t+off,n,1.8,v*power,'d')
 for n,d in mel:
  if n:
   if d>=2 and t>0 and n in [74,79,81]:
    play(t,n+2,.15,.26,'w')
    play(t+.13,n,d-.09,.43,'w')
   else:play(t,n,d+.04,.43,'w')
   if power>1:play(t,n-12,d+.26,.12,'s')
  t+=d
from pathlib import Path
out=Path(__file__).resolve().parents[1]/"Assets"/"Resources"
def write(name,peak=.73):
 data=finish() if name in ("Select","Defeat") else [int(x*28000/maxAmp) for maxAmp in [max(map(abs,a))] for x in a]
 pcm=array.array("h",(round(x*peak) for x in data))
 assert max(map(abs,pcm))<32000
 with wave.open(str(out/(name+".wav")),"wb") as w:
  w.setparams((1,2,S,0,"NONE","NONE"))
  w.writeframes(pcm.tobytes())
start(8,.31,.7)
for i,c in enumerate("DFCGDFCD"):
 t=6*i
 z=chords[c]
 for j in [0,1,3]:play(t,z[j],6.5,.083 if j!=1 else .047,"s")
 for j,k in [(0,0),(2,4),(3,2),(5,3)]:play(t+j,z[k]+12,4.8,.23 if j==0 else .12,"h")
 if i in (0,4,7):
  for j,n in enumerate([50,57,62]):play(t+j*.05,n,3,.09,"bell")
 if 1<=i<=6:
  play(t,38,1.6,.16,"d");play(t+3,45,1.6,.09,"d")
for t,n,d in [(1,74,2),(3,81,1),(4,77,3),(8,76,1),(9,72,2),(14,74,1),(15,76,1),(16,79,3),(21,74,2),(25,74,2),(27,81,1),(28,77,3),(32,79,1),(33,81,2),(35,79,1),(36,76,2),(38,72,1),(39,76,2),(41,74,4)]:
 play(t,n,d,.19,"w")
write("Select",.84)
start(3,.31,.1)
for t,n,d in [(0,77,2),(2,76,1),(3,69,3),(6,65,2),(8,64,1),(9,62,6)]:
 play(t,n,d+1,.3,"h");play(t,n-12,d+.55,.12,"s")
for t,n in [(0,41),(3,36),(6,33),(9,38)]:
 play(t,n,7,.2,"s");play(t,n+7,6,.065,"s")
play(0,38,2,.22,"d")
write("Defeat",.8)
def sweep(t,d,f,end,v,noise=0):
 phase=0;z=0
 for j in range(int(S*d)):
  u=j/(S*d);phase+=2*pi*(f+(end-f)*u)/S
  z=.79*z+.21*random.uniform(-1,1)
  a[int(S*t)+j]+=v*((1-noise)*sin(phase)+noise*3*z)*min(1,u*24)*(1-u)**2
for name,notes,length,peak in [
 ("Tick",[74],.16,.27),("Last",[81],.21,.32),("Critical",[50,45],.78,.48),
 ("Arcane",[62,69,77,81],.89,.53),("Heal",[69,74,81,86],1.15,.55),
 ("Veil",[70,65,62],.82,.48),("Venom",[65,66,58],.62,.47),
 ("Fire",[38,45],1.07,.64),("Strike",[43],.38,.7),("Fall",[50,45,38],1.21,.6),
 ("Fizzle",[62,57],.47,.38),("Chime",[74,81,77],.72,.44)]:
 start(0,1,length)
 for j,n in enumerate(notes):
  t=j*length*.53/len(notes)
  play(t,n,length-t,.5,"d" if name in ("Fire","Strike") else "h" if name in ("Critical","Fall","Veil") else "bell")
 if name=="Strike":sweep(0,.23,210,44,.65,.54)
 if name=="Fire":sweep(0,.99,114,35,.75,.88)
 if name=="Venom":
  for k in range(3):sweep(.11*k,.19,245,840,.46,.24)
 if name=="Fall":sweep(0,.86,170,46,.33,.44)
 if name=="Veil":sweep(0,.68,540,96,.22,.77)
 write(name,peak)

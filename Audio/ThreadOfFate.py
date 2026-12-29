"""Thread of Fate. Original instrumental score. 40 bars of 6/8 at dotted quarter = 60."""
from math import sin,cos,exp,pi,sqrt,tanh
from functools import lru_cache
from pathlib import Path
import random,array,wave
S=32000
N=S*80
out=Path(__file__).resolve().parents[1]/"Assets"/"Resources"
L=array.array('f',[0])*N
R=array.array('f',[0])*N
rng=random.Random(713)
@lru_cache(140)
def sample(kind,n,d):
    f=440*2**((n-69)/12)
    seed=random.Random(31*n)
    p=noise=0
    y=array.array('f')
    for j in range(int(S*d)):
        t=j/S; u=d-t; a=2*pi*f*t
        if kind=='flute':
            p+=2*pi*f/S*(1-.014*exp(-65*t)+.0027*sin(30*t+.4)*min(1,t*3))
            noise=noise*.78+.22*seed.uniform(-1,1)
            v=(sin(p)+.21*sin(2*p+.2)+.082*sin(3*p)+.027*sin(4*p)+noise*(.11+.45*exp(-43*t)))
            v*=min(1,t/.038,u/.084)*(.86+.08*sin(10*t)+.09*exp(-8*t))
        elif kind=='bow':
            p=a+.19*sin(30*t+.12*n)
            v=(sin(p)+.54*sin(a*1.003)+.36*sin(2*p)+.19*sin(3*p)+.12*sin(4*p)+.055*sin(6*p))
            v*=min(1,t/.27,u/.39)*(.8+.17*sin(3*t))
        elif kind=='wire':
            v=(sin(a)+sin(a*1.003)+.8*sin(2.001*a)*exp(-1.8*t)+.55*sin(3.003*a)*exp(-3*t)+.37*sin(4.009*a)*exp(-4*t)+.26*sin(6.02*a)*exp(-8*t))
            v=(v+.28*seed.uniform(-1,1)*exp(-64*t))*exp(-3.7*t)*min(1,t/.003,u/.12)
        elif kind=='drum':
            v=(sin(a+5*(1-exp(-45*t)))+.29*sin(1.49*a)+.64*seed.uniform(-1,1)*exp(-54*t))*exp(-9*t)*min(1,t/.005,u/.06)
        else:
            v=(sin(a)+.28*sin(2*a)+.09*sin(3*a))*min(1,t/.07,u/.13)*exp(-1.2*t)
        y.append(v)
    return y
def note(k,t,n,d,g,pan=0):
    i=round(t*S)
    l=g*sqrt(1-pan);r=g*sqrt(1+pan)
    for j,v in enumerate(sample(k,n,d)):
        h=(i+j)%N
        L[h]+=v*l;R[h]+=v*r
# Melody in eighths. A rising fourth and falling third recur throughout.
A=['69:1 74:2 77:1 76:1 74:1','72:3 69:2 0:1','67:1 72:2 76:1 79:2','77:3 76:1 74:1 72:1',
   '69:1 74:2 77:1 81:2','79:2 77:1 76:2 72:1','71:1 74:2 72:1 69:2','74:5 0:1']
B=['69:1 74:2 77:1 76:1 74:1','72:2 69:1 67:2 0:1','67:1 72:2 76:1 79:2','81:3 79:1 77:1 76:1',
   '74:2 69:1 74:2 77:1','79:3 76:2 72:1','74:1 76:2 72:1 69:2','69:4 0:2']
C=['77:3 81:2 79:1','76:2 72:1 74:3','71:1 74:2 79:1 77:1 76:1','74:4 0:1 69:1',
   '77:2 79:1 81:2 84:1','83:2 81:1 79:2 76:1','77:1 76:1 74:1 72:2 69:1','76:4 0:2']
D=A[:4]+['74:1 77:2 81:1 84:2','83:2 81:1 79:1 76:2','77:2 76:1 72:1 69:2','74:5 0:1']
E=A[:2]+['67:1 72:2 76:1 74:2','69:4 0:2','69:1 74:2 77:1 76:1 74:1','72:2 69:1 67:3','65:1 69:2 72:1 76:2','74:4 0:2']
ch={'d':(38,45,53,57),'f':(41,48,53,57),'c':(36,43,52,55),'g':(43,50,55,59),'a':(33,40,52,57),'b':(34,41,50,53)}
for section,(phrase,harmony) in enumerate(zip([A,B,C,D,E],['dfcfdcgd','dfcfdgca','fcgdfgba','dfcfdgbd','dfcadcbd'])):
    for i,(bar,c) in enumerate(zip(phrase,harmony)):
        t=section*16+i*2
        bass,fifth,mid,top=ch[c]
        for n,v,p in [(bass,.135,-.13),(fifth,.068,.25),(mid,.084,-.48),(top,.068,.46)]:
            note('bow',t-.12,n,2.49,v,p)
        power=[.25,.64,.8,1,.31][section]
        if i!=7:
            note('drum',t,37,.65,.27*power)
            note('drum',t+1.009,44,.55,.155*power,.12)
            if section in (2,3):note('drum',t+1.677,49,.31,.079,-.16)
        if section in (1,2,3):
            note('warm',t+.666,fifth+12,.92,.078,-.28)
            note('warm',t+1.33,mid+12,.88,.07,.33)
        if i in (3,7):
            for j,n in enumerate([bass+12,fifth+12,mid+12]):
                note('wire',t+1.38+j*(.042 if i==3 else .159),n,1.5,.082-.011*j,-.32+.26*j)
        if i==0 and section in (0,3):
            for j,n in enumerate([50,57,62]):note('wire',t+.031*j,n,1.5,.07,.24)
        beat=0
        for pair in bar.split():
            n,d=map(int,pair.split(':'))
            if n:
                x=t+beat/3+rng.uniform(-.008,.008)
                if section in (1,3) and d>=2 and n in (74,79) and i in (0,2,5):
                    note('flute',x-.041,n+2,.099,.15)
                if section==4 and i in (0,1,2,3):n-=12
                note('flute',x,n,d/3+.032,[.293,.305,.287,.32,.27][section],.055)
                if section==3 or section==2 and i>=4:note('bow',x-.05,n-12,d/3+.28,.1,-.26)
            beat+=d
        assert beat==6
# Wrap all releases and stereo room reflections across the loop boundary.
for k,delay,g in [(0,.047,.12),(1,.083,.13),(0,.148,.137),(1,.23,.096),(0,.387,.079),(1,.624,.055)]:
    src=L if k else R;dest=R if k else L;h=round(S*delay)
    buf=src[-h:]+src[:-h]
    for i,v in enumerate(buf):dest[i]+=g*v
peak=max(max(map(abs,X)) for X in (L,R))
def save(name,pcm,channels):
    with wave.open(str(out/(name+'.wav')),'wb') as w:
        w.setparams((channels,2,S,0,'NONE','NONE'));w.writeframes(pcm.tobytes())
pcm=array.array('h',(round(30000*tanh(1.4*x/peak)) for pair in zip(L,R) for x in pair))
save('Theme',pcm,2)

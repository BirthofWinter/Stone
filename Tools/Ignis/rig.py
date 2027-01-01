"""Bind the two mesh resolutions of each Ignis form and bake local-space skin matrices."""
from geometry import meshes,Path,struct
from math import sin,cos,pi,tau,radians,sqrt,isfinite

asset=Path('Assets/Resources/Ignis.bytes')
out=Path('LocalBuild/Ignis')
names=['Base','Chest','Neck','Head','Jaw','Wing.R','Wing.L','Sail.R','Sail.L','Tail','TailTip','Flame','Claw.R','Claw.L','Leg.R','Leg.L']
parents=[-1,0,1,2,3,1,1,5,6,0,9,10,1,1,0,0]
clips=[('Idle',121),('Travel',25),('Attack',37),('Hit',19),('Transform',43),('Defeat',49)]
def smooth(a,b,x):
 t=max(0,min(1,(x-a)/(b-a)))
 return t*t*(3-2*t)
def pulse(t,a,b,c):return smooth(a,b,t)*(1-smooth(b,c,t))
def bone(j):return (j,j,0)
def blend(i,j,v):
 q=round(255*v)
 return bone(i) if q<=0 else bone(j) if q>=255 else (i,j,q)
def weights(a,j,p):
 x,y,z=p;u=abs(x);side=int(x>0)
 k=a%4
 if k==1:
  if j<90:return bone(3)
  if j<=(179 if a==5 else 180):return bone(0)  # include the separate rim
  j+=int(a==5)
  if j>=293:return flame(k,y)
  if j==292:return tail(k,x,y,z)
  # Arm, wrist scales, finger plates and nails share the same wrist.
  if 235<=j<=248 or 264<=j<=291:
   return blend(1,12+side,smooth(.07,.42,z))
  if j==181:return blend(0,1,smooth(.55,.97,y))
  if j<220:return bone(3)
  return blend(1,3,smooth(.93,1.2,y))
 if k==3:
  if a==7:
   if j>=1817:j-=8
   elif j>=1524:j-=7
   elif j>=1443:j-=7
   elif j>=1243:j-=7
   elif j>=984:j-=5
   elif j>=903:j-=5
   elif j>=702:j-=4
   elif j>=443:j=max(441,j-4)
  if j>=1809:
   # Each row interleaves upper fangs and smaller upward-facing lower teeth.
   if j in (1899,1902,1905,1908,2011,2014,2017,2020):return bone(4)
   # Rotate the mandible, its inner lining and both rows of chin scales together.
   if j in (1810,1811) or 1861<=j<=1872 or 1973<=j<=1984 or 1909<=j<=1913 or 2021<=j<=2025:
    return bone(4)
   return bone(3)
  if j>=1791:return flame(k,y)
  if j>=1517:return tail(k,x,y,z)
  if 898<=j<979 or 1436<=j<1517:
   return wing(int(j>=1436),u,y,z,True)
  if j>=441:
   fore=j<698 or 979<=j<1236
   arm=12+int(j>=979) if fore else 14+int(j>=979)
   return blend(1 if fore else 0,arm,smooth(1.88 if fore else 1.53,1.18 if fore else .92,y))
  if y>2.15:return blend(1,2,smooth(2.15,3.04,y))
  return blend(0,1,smooth(.89,1.67,y))
 normal=k==2
 start=193 if normal else 155;other=278 if normal else 220
 if start<=j<=start+(26 if normal else 22) or other<=j<=other+(26 if normal else 22):
  return wing(int(j>=other),u,y,z,False)
 if j>=(317 if normal else 255):return flame(k,y)
 # Body and all twelve ventral plates use one longitudinal tail field.
 plates=101 if normal else 79
 if plates<=j<plates+12 or j>=(309 if normal else 247) or (j==0 and z<-.33 and y<1.25):
  return tail(k,x,y,z)
 # The raised paw overlaps the neck in height. Isolate its silhouette first.
 nails=(165,250) if normal else (143,208)
 if any(start<=j<start+3 for start in nails):return bone(12+side)
 if 1.08<y<1.84 and u>.33 and z>-.13:
  palm=smooth(.33,.54,u+.40*max(0,z-.18))*smooth(-.13,.18,z)
  arm=smooth(1.08,1.38,y)*palm
  if arm>0:return blend(1,12+side,arm)
 neck=2.18 if normal else 1.89
 if y>neck-.23:return blend(2,3,smooth(neck-.23,neck+.18,y))
 if y>neck-.48:return blend(1,2,smooth(neck-.48,neck-.23,y))
 if y<.87:return blend(14+side,0,smooth(.37,.86,y))
 return blend(0,1,smooth(.78,1.15,y))
def tail(k,x,y,z):
 d=(-z-.21*x) if k!=1 else (-x*.81-z*.6)
 base,mid,end=[(.54,1,1.51),(.58,.93,1.26),(.54,1.05,1.56),(.96,1.58,2.41)][k]
 return blend(0,9,smooth(base,mid,d)) if d<mid else blend(9,10,smooth(mid,end,d))
def flame(k,y):
 # Lock the ember to the tail and allow progressively more drift toward the tip.
 foot=(.84,1.16,.94,1.30)[k]
 return blend(10,11,smooth(.015,.87,(y-foot)/(.52,.28,.65,.89)[k]))
def wing(side,x,y,z,adult):
 d=(x+.27*(y-2)) if adult else x+.21*(y-1.5)
 if d<(.9 if adult else .63):return blend(1,5+side,smooth(.26,.9 if adult else .63,d))
 # Trailing web bends earlier than the leading spar. Apply the same field to the ribs.
 trailing=smooth(4.45,2.55,y) if adult else smooth(2.35,1.48,y)
 span=d+trailing*(.53 if adult else .21)
 return blend(5+side,7+side,smooth(1.26 if adult else .66,2.72 if adult else 1.43,span))
def pivots(k):
 c,n,h,t,e,fire,wingtip,hand=[
 ((0,.86,0),(0,1.55,.13),(0,1.97,.32),(0,.72,-.56),(-.24,.52,-1.12),(-.89,.84,-1.36),(.77,2.29,-.47),(.52,1.54,.18)),
 ((0,.62,0),(0,.85,.1),(0,1.09,.19),(-.32,.62,-.32),(-.74,.59,-.7),(-1.15,1.17,-.9),(.38,1,0),(.42,.89,.26)),
 ((0,.9,0),(0,1.6,.16),(0,2.21,.38),(0,.72,-.56),(-.26,.52,-1.19),(-1.03,.95,-1.44),(.86,2.72,-.5),(.61,1.43,.14)),
 ((0,1.03,.1),(0,2.12,.57),(0,2.9,1.1),(0,1,-.95),(.04,.88,-1.85),(-1.32,1.31,-2.34),(1.42,4.37,-.46),(.69,1.62,.72))][k]
 def pair(v):return [(-v[0],*v[1:]),v]
 return [(0,0,0),c,n,h,(.05,2.75,1.45) if k==3 else h,*pair((.4,1.94 if k==3 else 1.49,-.24)),*pair(wingtip),t,e,fire,*pair(hand),*pair((.6,.89,-.46 if k==3 else 0))]
def rotation(x=0,y=0,z=0):
 a,b,c=map(lambda v:radians(v)*.5,(x,y,z));u,v,w=sin(a),sin(b),sin(c);i,j,k=cos(a),cos(b),cos(c)
 return (u*j*k-i*v*w,i*v*k+u*j*w,i*j*w-u*v*k,i*j*k+u*v*w)
def mat(q,p,d=(0,0,0),s=(1,1,1)):
 x,y,z,w=q
 rows=[[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]
 return [v for i,r in enumerate(rows) for v in [*(a*b for a,b in zip(s,r)),p[i]+d[i]-sum(a*b*c for a,b,c in zip(p,r,s))]]
def mul(a,b):
 return [sum(a[4*i+m]*b[4*m+j] for m in range(3))+(a[4*i+3] if j==3 else 0) for i in range(3) for j in range(4)]
def frame(k,clip,t):
 weak=k==1;adult=k==3;normal=k==2
 idle=clip==0
 cycle=t*tau;osc=sin(cycle*2)
 w=1 if idle else sin(pi*t)**2
 breathe=osc*(1 if idle else .24*w)
 step=pulse(t,.09,.43,.89) if clip==1 else 0
 wind=pulse(t,0,.23,.44) if clip==2 else 0
 strike=pulse(t,.21,.52,.83) if clip==2 else 0
 follow=pulse(t,.46,.66,1) if clip==2 else 0
 breath=clip==2 and adult
 fire=smooth(.14,.31,t)*(1-smooth(.68,.89,t)) if breath else 0
 kick=pulse(t,.28,.365,.54) if breath else 0
 hit=pulse(t,0,.21,.69)-.23*pulse(t,.47,.71,1) if clip==3 else 0
 cast=pulse(t,.08,.56,.97) if clip==4 else 0
 fall=smooth(.08,.87,t) if clip==5 else 0
 flap=(sin(cycle*1.5-.9)*step if clip==1 else 0)
 roll=(sin(cycle)*2 if idle else 0)+hit*6
 lean=-6*wind+(9 if not adult else 5)*strike-9*hit-6*cast+16*fall
 rootroll=((-3*breathe+11*strike-13*follow+9*hit+10*step*sin(cycle)) if weak else 0)
 neck=4*breathe-7*wind+8*strike-9*hit-11*cast+9*fall
 head=(4 if weak else 2.4)*breathe+roll*.36+9*follow-4*wind+5*fall
 if adult:head+=-13*fire+6*strike
 yaw=sin(cycle)*6 if idle else -11*wind+12*follow+6*hit
 wingbeat=3.4*breathe+19*flap+11*wind-13*strike+15*cast-9*hit-13*fall
 if breath:
  # Gather, drive the neck, brace against the stream and settle.
  wind=pulse(t,0,.235,.37)
  strike=pulse(t,.225,.385,.86)
  follow=pulse(t,.64,.81,1)
  lean=-9*wind+7*strike-4*kick+2*follow
  neck=-12*wind+9*strike+6*kick-5*follow
  head=5*wind-10*strike-4*kick+2*follow
  yaw=-4*wind+2*follow
  wingbeat=16*wind-15*strike+7*follow
 if normal:
  wingbeat+=8*wind-7*strike
  lean+=5*strike-3*wind
  yaw+=6*strike
 if clip==4 and (normal or adult):
  roar=smooth(.025,.235,t)*(1-smooth(.69,.99,t))
  hum=sin(9*cycle)*roar
  lean=(-5 if adult else 8)*roar+.65*hum
  neck=(-22 if adult else 6)*roar
  head=(-32 if adult else -7)*roar+1.8*hum
  wingbeat=(16 if adult else 7)*roar+1.6*hum
  yaw=sin(cycle)*3*roar
  fire=roar+.05*hum
 tailSwing=(10*sin(cycle) if idle else 14*step-12*wind+16*strike-9*hit+11*cast)
 r=[(0,0,rootroll),(lean+1.5*breathe,0,0),(neck*.52,yaw*.35,0),(head,yaw*.65,roll),(26*fire+3*wind+1.25*breathe if adult else 0,0,0)]
 for sign in (-1,1):r.append((2*breathe+6*cast,sign*(-wingbeat*.94+7*follow),sign*wingbeat*.66))
 # Passive flex behind the wing roots, with a short recovery ripple.
 flex=sin(cycle*1.5-1.55)*step if clip==1 else 0
 drag=6*flap+10*flex+4*sin(cycle*2-.95)*w
 if clip==2:
  drag+=9*pulse(t,.12,.32,.51)-11*pulse(t,.34,.56,.78)+4*pulse(t,.62,.82,1)
 for sign in (-1,1):
  r.append((.32*drag,sign*(drag-5*strike),sign*(wingbeat*.32+.57*drag-4*follow)))
 # Use physical clip lengths to avoid high-frequency jitter on short actions.
 seconds=(4,.62,1.17 if adult else .84,.42,1.32,1.6)[clip]
 phase=seconds*cycle+.93*k
 flicker=w*(.65*sin(2*phase)+.24*sin(3.25*phase+1.7)+.11*sin(4.75*phase))
 drift=w*(7*sin(phase+.6)+3*sin(2.25*phase-.7))
 tilt=-.46*tailSwing+drift+9*step-7*hit+8*kick
 r.extend([(3*breathe,tailSwing*.55,0),(4*sin(cycle*2-.65)*w+7*wind,tailSwing*.72+6*sin(cycle-.6)*w,0),(tilt,3*flicker,drift+6*flicker-6*strike)])
 for sign in (-1,1):
  swing=(7*step+6*wind+6*hit if adult else 12*step+19*wind+29*strike-12*follow+7*cast)
  if normal:swing+=10*strike-5*follow
  if weak:swing=5*strike+4*step
  r.append((-swing*(1 if sign<0 else .58),sign*strike*8,sign*(3*step+4*cast+1.2*breathe)))
 for sign in (-1,1):r.append((step*14,0,sign*step*4))
 positions=pivots(k);mats=[];locals=[]
 for i,p in enumerate(positions):
  shift=(0,.012*breathe-.06*wind+.048*cast,0) if i==1 else (0,0,0)
  if i==0 and weak:shift=(0,.13*abs(sin(radians(rootroll))),0)
  scale=(1,1,1)
  if i==11:
   stretch=.18*flicker+.17*strike+.12*fire-.08*wind
   scale=(1-.24*stretch,1+stretch,1-.18*stretch)
  if i==2 and clip==4 and (adult or normal):shift=(0,.04*roar,.14*roar)
  if i==2 and breath:shift=(0,.065*wind,.18*strike-.12*kick-.06*wind)
  q=rotation(*r[i]);m=mat(q,p,shift,scale)
  if i:m=mul(mats[parents[i]],m)
  mats.append(m)
  locals.append((tuple(p[j]+shift[j]-(positions[parents[i]][j] if i else 0) for j in range(3)),q,scale))
 return mats,locals
def bind(a,pts,faces,ends):
 tags=bytearray(3*len(pts))
 for j,(u,v) in enumerate(zip(ends,ends[1:])):
  for ix in {i for f in faces[u:v] for i in f}:tags[ix*3:ix*3+3]=bytes(weights(a,j,pts[ix]))
 return tags
def bake():
 raw=asset.read_bytes();pos=4;buf=bytearray(b'DRG1')
 for a,p,f,e in meshes():
  pos+=8+24*len(p)+12*len(f)
  tags=bind(a,p,f,e)
  buf+=tags;print(a,len(p),len(f),sum(q>0 for q in tags[2::3]))
 assert len(raw)==pos or raw[pos:pos+4]==b'DRG1'
 for k in range(4):
  for c,(_,n) in enumerate(clips):
   buf+=struct.pack('<I',n)
   for j in range(n):
    frames,_=frame(k,c,j/(n-1))
    buf+=struct.pack('<192f',*(x for m in frames for x in m))
 tmp=asset.with_suffix('.baking');tmp.write_bytes(raw[:pos]+buf);tmp.replace(asset)
if __name__=='__main__':bake()




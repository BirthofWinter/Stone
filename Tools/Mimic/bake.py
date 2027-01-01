"""Rebake Mimic motion in place. Run with Python 3, no external packages."""
from pathlib import Path
from math import sin, cos, exp, sqrt, pi, tau, isfinite
import struct

ROOT=Path(__file__).resolve().parents[2]
ASSET=ROOT/'Assets/Resources/Mimic.bytes'
LENGTHS=(121,39,51,61,33,121,81)
def read(data):
    assert struct.unpack_from('<4sII',data)==(b'MIM2',25,7)
    i=12
    for _ in LENGTHS:
        i+=4+1200*struct.unpack_from('<I',data,i)[0]
    fixed=data[i:]
    n=struct.unpack_from('<I',fixed)[0]
    tags=fixed[4:4+n]
    assert struct.unpack_from('<4sI',fixed,4+n)==(b'MIM1',n)
    i=12+n
    drops={}
    for tag in tags:
        group,count,tris=struct.unpack_from('<III',fixed,i);i+=12
        if group==10:
            axes=list(zip(*struct.iter_unpack('<3f',fixed[i:i+12*count])))
            drops[tag]=tuple((min(a)+max(a))/2 for a in axes)+((max(axes[0])-min(axes[0]))/2,)
        i+=12*(count+tris)
    assert i==len(fixed) and sorted(drops)==list(range(7,25))
    return fixed,drops

def sat(x):return min(1,max(0,x))
def ease(t,a,b):
    x=sat((t-a)/(b-a))
    return x*x*(3-2*x)
def mix(a,b,t):return a+(b-a)*t
def keys(t,points):
    for (a,x),(b,y) in zip(points,points[1:]):
        if t<=b:return mix(x,y,ease(t,a,b))
    return points[-1][1]
def arc(t,a,b):
    x=sat((t-a)/(b-a))
    return 4*x*(1-x)

# Separation of launch, ballistic flight, contact and diminishing recoil.
HEIGHTS=[None,
 [(0,1),(.135,.665),(.222,1.285),(.456,.935),(.684,1.165),(.753,.645),(.852,1.132),(.932,.962),(1,1)],
 [(0,1),(.153,.665),(.237,1.155),(.379,.875),(.488,.965),(.544,1.185),(.611,.89),(.714,1.11),(.823,.733),(.895,1.091),(.959,.983),(1,1)],
 [(0,1),(.16,.84),(.382,1.185),(.528,.912),(.656,1.12),(.792,.93),(.91,1.029),(1,1)],
 [(0,1),(.135,.635),(.325,1.225),(.515,.886),(.706,1.052),(.874,.986),(1,1)],
 [(0,1),(.102,.715),(.196,1.21),(.334,.795),(.535,1),(.679,1.18),(.738,.673),(.814,1.141),(.888,.949),(.956,1.018),(1,1)],
 [(0,1),(.117,1.116),(.29,.51),(.395,.608),(.641,.153),(.97,.035),(1,.035)]]
def height(k,t):
    if k==0:return 1+.039*sin(2*tau*t)+.009*sin(tau*t)
    return keys(t,HEIGHTS[k])
def transform(x,y,z,sx,sy,sz,angle=0,pivot=(0,0,0)):
    c=cos(angle);s=sin(angle);u,v,w=pivot
    return (sx*c,-sy*s,0,x-u*sx*c+v*sy*s,
            sx*s,sy*c,0,y-u*sx*s-v*sy*c,0,0,sz,z-w*sz)
def point(m,p):
    a,b,c=p
    return tuple(m[i]*a+m[i+1]*b+m[i+2]*c+m[i+3] for i in (0,4,8))
def sample(k,t,drops):
    h=height(k,t)
    lag=(height(k,t-.061)-h)*(1-ease(t,.9,1) if k else 1)
    up=lean=0
    if k==0:lean=.013*sin(t*tau)
    if k==1:
        up=31*arc(t,.184,.697)
        lean=-.113*arc(t,.184,.697)+.025*arc(t,.71,.87)
    if k==2:
        up=20*arc(t,.186,.53)+11*arc(t,.565,.783)
        lean=-.225*arc(t,.186,.53)+.143*arc(t,.565,.783)
    if k==3:up=6*sin(t*pi)**2;lean=.04*sin(t*tau)*sin(pi*t)
    if k==4:up=5*arc(t,0,.48);lean=.154*arc(t,0,.48)-.03*arc(t,.48,.81)
    width=min(1.61,1/sqrt(h))
    # Compress along the direction of a collision, not just vertically.
    side=1-.26*arc(t,.479,.597)+.105*arc(t,.604,.719) if k==2 else 1
    swell=1+.14*sin(t*pi)**2 if k==3 else 1
    sx,sy,sz=width*side*swell,h*swell,width/side*swell
    big=1-ease(t,.148,.353) if k==5 else 0 if k==6 else 1
    small=0 if k==5 and t<=.305 else ease(t,.305,.685) if k==5 else 1-ease(t,.667,.989) if k==6 else 1
    if k==5:
        up=12*arc(t,.405,.695)
    blink=1
    if k==0:blink=1-.926*exp(-((t-.674)/.016)**2)
    if k==4:blink=1-.94*ease(t,0,.112)*exp(-((t-.135)/.105)**2)
    if k==6:blink=1-.985*ease(t,.114,.344)
    result=[]
    for mini,f in [(False,big),(True,small)]:
        y=up*(.66 if mini and k!=5 else 1)
        if k==5 and not mini:y=9*ease(t,.168,.345)
        z=0
        if k==5 and mini:
            y+=10*(1-ease(t,.31,.67))
            z=15*(1-ease(t,.31,.68))
        size=f
        if k==5 and mini:size=(.48+.52*ease(t,.41,.68))*ease(t,.297,.387)
        xscale,yscale,zscale=sx*size,sy*size,sz*size
        body=transform(0,y,z,xscale,yscale,zscale,lean)
        result.append(body)
        root=(-3,23,0) if mini else (-6,49,0)
        flick=lag*.81-lean*.49+(.061*sin(2*tau*t-.45) if k==0 else 0)
        result.append(transform(*point(body,root),xscale,yscale*(1+.31*lag),zscale,lean+flick,root))
        eyes=(0,15.8,12.12) if mini else (0,36,22.54)
        opened=(.15*ease(t,.377,.421)+.85*ease(t,.528,.643)) if k==5 and mini else 1-ease(t,.106,.173) if k==5 else blink
        result.append(transform(*point(body,eyes),xscale,yscale*opened,zscale,lean,eyes))
        if not mini:
            center=(0,14,26)
            a,b,c=point(body,center)
            if k==5:
                # Keep the sleeping spirit visible as the shell separates.
                s=ease(t,.115,.31);fade=1-ease(t,.356,.435)
                result.append(transform(mix(a,0,s),mix(b,15.6,s),mix(c,15,s),fade,fade,fade,0,center))
            else:
                result.append(transform(a,b+lag*2.4*f,c,xscale,yscale*(1+lag*.37),zscale,lean*.42,center))
            shell=body
    for j,(x,y,z,r) in drops.items():
        p=(x,y,z);theta=j*2.399963
        if k==5:
            # Begin in the shell, then return to the surface of the growing core.
            start=.114+.013*(j%6)
            end=.537+.022*((j*7)%11)
            q=sat((t-start)/(end-start))
            u=ease(q,0,1)
            dx,dy,dz=point(shell,p)
            root=point(result[4],(0,11,0))
            radius=(28+3.6*(j%7))*sin(pi*q)**1.34
            angle=theta+.89*q
            a=mix(dx,root[0],u)+radius*cos(angle)
            b=mix(dy,root[1],u)+(26+5*(j%8))*4*q*(1-q)
            c=mix(dz,root[2],u)+radius*sin(angle)
            weight=mix(r,2.12+.57*(j%5),ease(q,0,.34))*(1-ease(q,.761,1))/r
            stretch=1+.3*sin(tau*q)
            result.append(transform(a,b,c,weight/sqrt(stretch),weight*stretch,weight/sqrt(stretch),.39*sin(angle)*sin(pi*q),p))
        else:
            a,b,c=point(shell,p)
            drift=.31*sin(tau*t)*cos(theta) if k==0 else -.81*lean
            rise=(.54+.29*(j%5))*sin(tau*t*(1+j%2))*sin(theta) if k==0 else lag*(1.2+(j%4)*.67)
            result.append(transform(a+drift,b+rise,c,sx*big,sy*big,sz*big,lean,p))
    return result

def bake():
    fixed,drops=read(ASSET.read_bytes())
    data=bytearray(struct.pack('<4sII',b'MIM2',25,7))
    for k,n in enumerate(LENGTHS):
        data+=struct.pack('<I',n)
        for f in range(n):
            rows=sample(k,f/(n-1),drops)
            assert len(rows)==25 and all(isfinite(x) for m in rows for x in m)
            for m in rows:data+=struct.pack('<12f',*m)
    data+=fixed
    assert read(data)[0]==fixed
    tmp=ASSET.with_suffix('.baking')
    tmp.write_bytes(data);tmp.replace(ASSET)
    print('MIM2',sum(LENGTHS),'frames, mesh and bindings unchanged')
if __name__=='__main__':bake()


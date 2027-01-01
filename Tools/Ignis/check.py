from rig import *
import json,zipfile
raw=asset.read_bytes()
pos=4
sizes=[]
for a,p,f,e in meshes():
 pos+=8+24*len(p)+12*len(f)
 sizes.append(len(p))
assert raw[pos:pos+4]==b'DRG1'
pos+=4
# Inspect the serialized bindings of both mesh resolutions, not just the authoring curves.
for a,p,f,e in meshes():
 n=len(p)
 def check_group(j,expected):
  for v in {i for tri in f[e[j]:e[j+1]] for i in tri}:
   actual=tuple(raw[pos+3*v:pos+3*v+3])
   assert actual==expected(*p[v]),(a,j,v,actual)
 def rigid(j,b):
  check_group(j,lambda x,y,z:bone(b))
 k=a%4
 if k in (0,2):
  first=79 if k==0 else 101
  for j in range(first,first+12):check_group(j,lambda x,y,z:tail(k,x,y,z))
  for side,start in enumerate((143,208) if k==0 else (165,250)):
   for j in range(start,start+3):rigid(j,12+side)
 elif k==1:
  offset=int(a==5)
  for j in range(181-offset):rigid(j,3 if j<90 else 0)
  for side,start in enumerate((235,264)):
   for j in range(start,start+14):rigid(j-offset,12+side)
   for j in range(279+side*7,285+side*7):rigid(j-offset,12+side)
 else:
  offset=8 if a==7 else 0
  for start in (1898,2010):
   for j in range(11):rigid(start+j+offset,4 if j%3==1 else 3)
  for j in (1810,1811):rigid(j+offset,4)
 assert max(raw[pos:pos+n*3:3])<16 and max(raw[pos+1:pos+n*3:3])<16
 pos+=3*n
for k in range(4):
 for c,(name,n) in enumerate(clips):
  assert struct.unpack_from('<I',raw,pos)[0]==n
  pos+=4
  for j in range(n):
   values=struct.unpack_from('<192f',raw,pos)
   expected,_=frame(k,c,j/(n-1))
   assert struct.pack('<192f',*(v for m in expected for v in m))==raw[pos:pos+768]
   pos+=768
   if not j:start=values
   assert all(map(isfinite,values))
   for i in range(0,192,12):
    a,b,d,_,e,f,g,_,h,l,m,_=values[i:i+12]
    assert a*(f*m-g*l)-b*(e*m-g*h)+d*(e*l-f*h)>.6
  if c!=5:assert max(abs(x-y) for x,y in zip(start,values))<1e-5,(k,name)
assert pos==len(raw)
# Verify baked runtime samples match the source and the effect anchors move.
for form in range(4):
 samples=[frame(form,0,i/120)[1] for i in range(121)]
 heights=[pose[11][2][1] for pose in samples]
 assert min(heights)<.94 and max(heights)>1.06
 assert all(abs(pose[11][2][0]-1)<.06 for pose in samples)
 if form!=1:
  assert max(abs(pose[7][1][1]) for pose in samples)>.01
assert frame(3,2,.46)[1][4][1][0]>.20
models=sorted(out.glob('Ignis-*.glb'))
assert len(models)==4
for path in models:
 b=path.read_bytes()
 magic,v,total,length,kind=struct.unpack_from('<4s4I',b)
 assert magic==b'glTF' and v==2 and total==len(b)
 doc=json.loads(b[20:20+length])
 assert len(doc['skins'][0]['joints'])==16
 assert [a['name'] for a in doc['animations']]==[name for name,n in clips]
 assert all(len(a['channels'])==33 for a in doc['animations'])
 assert doc['buffers'][0]['byteLength']==len(b)-28-length
print('PASS 8 meshes, 1176 animation frames, 4 GLB files')
with zipfile.ZipFile(out.parent/'Ignis-Art.zip','w',zipfile.ZIP_DEFLATED) as z:
 for path in models:z.write(path,path.name)
 for path in Path('Tools/Ignis').iterdir():
  if path.suffix in ['.md','.py','.html']:z.write(path,str(path))



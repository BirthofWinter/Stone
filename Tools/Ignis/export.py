from rig import *
import base64,json,zlib,zipfile
def enc(data):return base64.b64encode(data).decode()
def atlas(name):
 data=(asset.parent/(name+'.bytes')).read_bytes()
 z=bytearray();i=8
 while i<len(data):
  n=int.from_bytes(data[i:i+4],'big')
  if data[i+4:i+8]==b'IDAT':z+=data[i+8:i+8+n]
  i+=n+12
 block=zlib.decompress(z)
 assert not any(block[::6145])
 return block
def pack(values,type='f'):
 vals=list(values)
 return struct.pack('<%d%s'%(len(vals),type),*vals)
def glb(k,pts,norm,colors,tags,indices):
 root={'asset':{'version':'2.0','generator':'Fate in Hand / Ignis'},'scenes':[{'nodes':[0,16]}],'scene':0,'bufferViews':[],'accessors':[],'nodes':[],'animations':[]}
 buf=bytearray()
 def add(blob,kind,fmt=5126,**kwargs):
  while len(buf)%4:buf.append(0)
  n=len(root['bufferViews'])
  root['bufferViews'].append(dict(buffer=0,byteOffset=len(buf),byteLength=len(blob)))
  stride={'VEC3':3,'VEC4':4,'SCALAR':1,'MAT4':16}[kind]*(1 if fmt==5121 else 4)
  root['accessors'].append(dict(bufferView=n,componentType=fmt,count=len(blob)//stride,type=kind,**kwargs))
  buf.extend(blob);return n
 positions=pivots(k)
 for j,p in enumerate(positions):
  local=list(p) if j==0 else [v-w for v,w in zip(p,positions[parents[j]])]
  node=dict(name=names[j],translation=local)
  children=[m for m in range(16) if parents[m]==j]
  if children:node['children']=children
  root['nodes'].append(node)
 root['nodes'].append(dict(name='Ignis',mesh=0,skin=0))
 bind=pack(v for x,y,z in positions for v in (1,0,0,0,0,1,0,0,0,0,1,0,-x,-y,-z,1))
 root['skins']=[dict(joints=list(range(16)),skeleton=0,inverseBindMatrices=add(bind,'MAT4'))]
 w=bytearray();joints=bytearray();rgb=bytearray()
 for j in range(len(pts)):
  a,b,t=tags[j*3:j*3+3]
  joints+=bytes((a,b if t else 0,0,0));w+=bytes((255-t,t,0,0))
  rgb+=bytes([round((v/255)**2.2*255) for v in [min(255,colors[6*j+c]+colors[6*j+3+c]) for c in range(3)]]+[255])
 attr=dict(POSITION=add(pack(v for p in pts for v in p),'VEC3',min=list(map(min,zip(*pts))),max=list(map(max,zip(*pts)))),
  NORMAL=add(norm,'VEC3'),COLOR_0=add(rgb,'VEC4',5121,normalized=True),JOINTS_0=add(joints,'VEC4',5121),WEIGHTS_0=add(w,'VEC4',5121,normalized=True))
 root['materials']=[dict(doubleSided=True,pbrMetallicRoughness={'metallicFactor':.14,'roughnessFactor':.55})]
 root['meshes']=[dict(primitives=[dict(attributes=attr,indices=add(indices,'SCALAR',5125),material=0)])]
 for c,(label,n) in enumerate(clips):
  duration=[4,.62,[.84,.84,.84,1.17][k],.42,1.32,1.6][c]
  times=add(pack(duration*f/(n-1) for f in range(n)),'SCALAR',min=[0],max=[duration])
  track=[frame(k,c,j/(n-1))[1] for j in range(n)]
  samplers=[];channels=[]
  for j in range(16):
   for ix,path in enumerate(['translation','rotation','scale']):
    if ix==2 and j!=11:continue
    data=pack(v for f in track for v in f[j][ix])
    channels.append(dict(sampler=len(samplers),target=dict(node=j,path=path)))
    samplers.append(dict(input=times,output=add(data,'VEC4' if ix==1 else 'VEC3')))
  root['animations'].append(dict(name=label,channels=channels,samplers=samplers))
 while len(buf)%4:buf.append(0)
 root['buffers']=[{'byteLength':len(buf)}]
 meta=json.dumps(root,separators=(',',':')).encode()
 meta+=b' '*(-len(meta)%4)
 path=out/('Ignis-'+['Initial','Weak','Normal','Complete'][k]+'.glb')
 path.write_bytes(struct.pack('<4s4I',b'glTF',2,28+len(meta)+len(buf),len(meta),0x4e4f534a)+meta+struct.pack('<II',len(buf),0x004e4942)+buf)
def build():
 out.mkdir(exist_ok=True,parents=True)
 data=asset.read_bytes();pos=4;assets=[]
 for a,p,faces,ends in meshes():
  offset=pos+8;pos=offset+24*len(p)+12*len(faces)
  if a<4:continue
  k=a-4
  tags=bind(a,p,faces,ends)
  colors=bytearray(6*len(p))
  albedo=atlas('Ignis'+str(a));light=atlas('Glow'+str(a))
  for f,(x,y,z) in enumerate(faces):
   base=(f//512)*24580+12*(f%512)+1
   for ix,at in [(x,base),(y,base+6),(z,base+12290)]:
    cell=6*ix
    colors[cell:cell+6]=albedo[at:at+3]+light[at:at+3]
  norm=bytearray();verts=bytearray()
  for j in range(len(p)):
   start=offset+j*24
   norm+=data[start+12:start+24]
   verts+=data[start:start+24]+colors[6*j:6*j+6]+tags[3*j:3*j+3]+bytes(3)
  indices=data[pos-12*len(faces):pos]
  glb(k,p,norm,colors,tags,indices)
  assets.append([enc(verts),enc(indices)])
 assert data[pos:pos+4]==b'DRG1'
 pos+=4+sum(3*len(p) for a,p,faces,ends in meshes())
 for item in assets:
  keys=[]
  for label,n in clips:
   assert struct.unpack_from('<I',data,pos)[0]==n
   pos+=4;keys.append(enc(data[pos:pos+n*768]));pos+=n*768
  item.append(keys)
 assert pos==len(data)
 (out/'Motion.html').write_text(Path('Tools/Ignis/view.html').read_text('utf-8-sig').replace('@DATA@',json.dumps(assets)),'utf8')
 print('Exported four armatures and six clips per form')
if __name__=='__main__':build()


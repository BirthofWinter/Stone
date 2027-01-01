from pathlib import Path
import struct,collections
def meshes():
 data=Path('Assets/Resources/Ignis.bytes').read_bytes()
 i=4
 for a in range(8):
  n,m=struct.unpack_from('<2I',data,i);i+=8
  pts=[r[:3] for r in struct.iter_unpack('<6f',data[i:i+24*n])];i+=24*n
  faces=list(struct.iter_unpack('<3I',data[i:i+12*m]));i+=12*m
  ends=[];last=-1
  for j,f in enumerate(faces):
   if min(f)>last:ends.append(j)
   last=max(last,*f)
  ends.append(m)
  yield a,pts,faces,ends
def report(p,fs):
 xyz=list(zip(*(p[v] for f in fs for v in f)))
 return ' '.join('%.2f:%.2f'%(min(g),max(g)) for g in xyz)
if __name__=='__main__':
 for a,p,fs,e in meshes():
  print(a,len(p),len(fs),len(e),report(p,fs))
  with open('LocalBuild/Ignis/mesh%d.txt'%a,'w') as o:
   for j,(u,v) in enumerate(zip(e,e[1:])):
    print(j,u,v-u,report(p,fs[u:v]),file=o)

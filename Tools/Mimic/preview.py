from bake import *
import zlib,base64,json
out=ROOT/'LocalBuild/Mimic'
def encode(b):return base64.b64encode(b).decode()
def clips(r):
    vals=[];i=12
    for j in range(7):
        n=struct.unpack_from('<I',r,i)[0];i+=4
        b=bytearray(r[i:i+n*1200]);i+=n*1200
        if j<5:
            for k in range(n):b[k*1200+192:k*1200+336]=bytes(144)
        vals.append(encode(b))
    return vals,r[i:]
data,fixed=clips(ASSET.read_bytes())
old,ref=clips((out/'Original.bytes').read_bytes())
assert fixed==ref
png=(ASSET.parent/'MimicGel.bytes').read_bytes()
i=8;z=bytearray()
while i<len(png):
    n=int.from_bytes(png[i:i+4],'big')
    if png[i+4:i+8]==b'IDAT':z+=png[i+8:i+8+n]
    i+=12+n
pixels=zlib.decompress(z)
assert not any(pixels[::6145])
count=struct.unpack_from('<I',fixed)[0]
tags=fixed[4:4+count];i=12+count
verts=bytearray();indices=bytearray();faces=0
for bone in tags:
    group,n,m=struct.unpack_from('<III',fixed,i);i+=12
    if group not in (0,1,2,3,10):
        faces+=m;i+=12*(n+m);continue
    base=len(verts)//16
    for k in range(n):
        verts+=fixed[i:i+12]+bytes([0,0,0,bone]);i+=12
    for k in range(m):
        a,b,c=struct.unpack_from('<III',fixed,i);i+=12
        indices+=struct.pack('<III',a+base,b+base,c+base)
        off=6145*(faces//512*4)+12*(faces%512)+1
        for idx,pix in ((a,off),(b,off+6),(c,off+12290)):
            at=(base+idx)*16+12;verts[at:at+3]=pixels[pix:pix+3]
        faces+=1
html=Path(__file__).with_name('motion.html').read_text('utf-8-sig')
(out/'Motion.html').write_text(html.replace('@V@',encode(verts)).replace('@I@',encode(indices)).replace('@DATA@',json.dumps([data,old])),'utf8')
print('preview',faces,len(verts)//16)

from bake import *
import zipfile
out=ROOT/'LocalBuild'
r=ASSET.read_bytes()
fixed,drops=read(r)
assert read((out/'Mimic/Original.bytes').read_bytes())[0]==fixed
for k,n in enumerate(LENGTHS):
    for j in range(n):
        m=sample(k,j/(n-1),drops)
        if k==5:
            assert max(abs(m[q][0]) for q in (0,3,4))>.14
        if k==6:assert abs(m[0][0])<.0001
        if k==0 or k==1 or k==2 or k==4:
            a=m[0]
            assert abs((a[0]*a[5]-a[1]*a[4])*a[10]-1)<.00001
    if k<5:
        start=sample(k,0,drops)
        end=sample(k,1,drops)
        assert max(abs(x-y) for a,b in zip(start,end) for x,y in zip(a,b))<.00001
assert sample(5,1,drops)[4]==sample(6,0,drops)[4]
assert not any(abs(m[0])>.00001 for m in sample(6,1,drops))
print('PASS loop closure, body volume, visible rebirth core and final dissolve')
with zipfile.ZipFile(out/'Fate-in-Hand-V0.9.12.1-Windows.zip') as z:
    assert z.testzip()==None and z.read('FateInHand/Mimic.bytes')==r
    assert z.read('FateInHand/FateInHand.exe')==(out/'Windows/FateInHand.exe').read_bytes()
print('PASS package integrity')

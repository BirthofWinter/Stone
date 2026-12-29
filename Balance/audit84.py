"""python audit84.py <simulation folder> <v44.csv> <output folder>"""
import csv,sys,json
from collections import defaultdict,Counter
from pathlib import Path
from itertools import zip_longest
src,base,out=map(Path,sys.argv[1:]);out.mkdir(exist_ok=True,parents=True)
data=defaultdict(Counter)
old=open(base,encoding='utf-8-sig')
keys=next(old).strip().split(',')
diff=0
for arm in ('review84','control84'):
 with open(src/(arm+'.csv'),encoding='utf-8-sig') as f:
  cols=next(f).strip().split(',')
  assert cols[:len(keys)]==keys
  count=0
  for line in f:
   if arm=='review84':diff+=not line.startswith(next(old).strip()+',')
   vals=line.strip().split(',')
   seed,code=vals[:2]; n=len(code);win=int(vals[2]);seat=int(vals[7]);h=code[seat-1]
   team=1 if seat<=n//2 else 2
   r=dict(zip(cols[2:],map(int,vals[2:])))
   mode='单挑' if n==2 else '团队'
   if seat==1:count+=1
   b=data[arm+mode]
   b['n']+=1;b['games']+=seat==1;b['rounds']+=r['rounds'] if seat==1 else 0
   b['dry']+=r['longest']>=5;b['gap6']+=r['gap']>=6;b['grants']+=r['grants'];b['converted']+=r['converted'];b['skipped']+=r['skipped']
   if arm!='review84':
    c=data['对照'+mode+h];c['wins']+=win==team;c['n']+=1
    continue
   def add(key):
    a=data[key];a['n']+=1;a['wins']+=win==team;a['draw']+=win==0
    return a
   a=add(mode+h)
   for k in ['acts','hits','weak','normal','complete','breathHits','silence','sil0','sil1','sil2','enemyFreeze','copy','copy2','revived','allyCopy','poison','landed','expired','grace','fatal','detox','grants','converted','frozen','skipped']:
    a[k]+=r[k]
   if n==2:add('对位'+h+code[2-seat])
   else:
    own=code[:2] if team==1 else code[2:]
    add('组合'+''.join(sorted(own)))
    if r['pair']&(1<<(seat-1)):add('残局'+h)
    if r['trio']&(1<<(seat-1)) and (r['trio']&(3 if team==1 else 12)) in (1,2,4,8):add('少打多'+h)
  assert count==142400
assert not old.readline()
print('changed seats',diff)
for key,b in data.items():
 if key.startswith(('review','control')):print(key,b)
 elif key.startswith(('单挑','团队','少打多','残局','组合')):print(key,b['n'],round(100*b['wins']/b['n'],2))
data['changed']=diff
(out/'summary.json').write_text(json.dumps(data,ensure_ascii=False,indent=1),'utf8')


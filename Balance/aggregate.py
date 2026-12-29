from collections import Counter, defaultdict
from pathlib import Path
import csv,sys,json,math
from statistics import mean,stdev
out=Path(sys.argv[1])
C='IAMP'
policies=dict(baseline='-',silence='A',noCopy='M',noTransform='I',noPoison='P')
modes={}
pairdata={}
ref={}
variants={}
for n in [2,4]:
 modes[n]=dict(games=0,heroes={h:Counter() for h in C},teams=defaultdict(Counter),vs=defaultdict(Counter),hist={k:Counter() for k in ['rounds','actions','hands','gap']},seats=Counter(),forms=defaultdict(Counter),all=Counter())
def add(r,won):
 r['n']+=1;r['w']+=won
def side(c):
 return ''.join(sorted(c,key=C.index))
def read(policy):
 data={}
 with (out/(policy+'.csv')).open() as f:
  header=next(f).strip().split(',')
  for row in f:
   x=row.rstrip().split(',')
   seed=int(x[0]);team=x[1];n=len(team);win=int(x[2]);i=int(x[7])-1;h=team[i]
   if policy=='baseline' and not i:ref[seed]=(team,win)
   if n==2 and not i:
    assert seed not in data
    data[seed]=(team,win)
   if policy!='baseline':continue
   info=modes[n]
   w=win==1+i//(n//2)
   if i==0:
    info['games']+=1
    rounds=int(x[3]);first=int(x[6])-1
    info['seats']['first']+=win==1+first//(n//2)
    info['seats']['team1']+=win==1
    info['seats']['draw']+=win==0
    info['hist']['rounds'][rounds]+=1
    info['hist']['hands'][int(x[4])+int(x[5])]+=1
    actions=0
    for j in [0,n//2]:
     a=side(team[j:j+n//2]);b=side(team[n//2:]) if j==0 else side(team[:n//2])
     won=win==1+j//(n//2)
     add(info['teams'][a],won);add(info['vs'][a+'-'+b],won)
   g=info['heroes'][h];add(g,w)
   values=dict(zip(header[8:],map(int,x[8:])))
   assert values['acts']==sum(values[k] for k in 'attack walk transform copy silence pull poison detox'.split())
   assert 0<=values['gap']<=values['alive'] and values['acts']<=values['alive']
   assert values['fatal']<=values['expired']<=values['landed']<=values['poison']
   assert values['landed']>=values['poison']-values['remote']
   if h=='I':add(info['forms'][x[15]],w)
   if values['revived']:g['rw']+=w
   if not values['acts']:g['none']+=1
   if values['gap']>=5:g['g5']+=1
   for k,v in values.items():
    if v:g[k]+=v; g['used'+k]+=1
   info['hist']['gap'][values['gap']]+=1
   actions+=values['acts']
   if i==n-1:info['hist']['actions'][actions]+=1
 return data
base=read('baseline')
for pol,h in list(policies.items())[1:]:
 d=read(pol)
 assert len(d)==40000 and d.keys()==base.keys()
 diffs=[]
 for key,(c,w) in d.items():
  assert c==base[key][0]
  if h not in c:assert w==base[key][1]
  else:diffs.append(sum(int(w==i+1)-int(base[key][1]==i+1) for i,v in enumerate(c) if v==h))
 assert len(diffs)==17500
 pairdata[pol]=dict(hero=h,delta=sum(diffs)/20000,half=1.96*stdev(diffs)*math.sqrt(len(diffs))/20000)
for pol,h in [('mimic35','M'),('weak3','I'),('mimic3','M'),('weakAtk','I')]:
 groups=defaultdict(list)
 weak=defaultdict(Counter)
 seen=set()
 for row in open(out/(pol+'.csv')):
  a=row.strip().split(',')
  if a[0]=='seed':continue
  seed=int(a[0]); c=a[1];w=int(a[2]);n=len(c);i=int(a[7])-1
  if i==0:
   assert seed not in seen and ref[seed][0]==c
   seen.add(seed)
   old=ref[seed][1]
   if h not in c and (pol=='mimic35' or 'M' not in c or 'I' not in c):assert old==w
   groups[n].append(sum(int(v==h)*(int(w==1+j//(n//2))-int(old==1+j//(n//2))) for j,v in enumerate(c)))
  if a[15]=='1' and c[i]=='I':add(weak[n],w==1+i//(n//2))
 assert len(seen)==len(ref)
 variants[pol]={}
 for n,g in groups.items():
  baseh=modes[n]['heroes'][h]
  variants[pol][n]=dict(delta=sum(g)/baseh['n'],half=1.96*stdev(g)*math.sqrt(len(g))/baseh['n'],win=(baseh['w']+sum(g))/baseh['n'],weak=weak[n])
print(variants)
for n,m in modes.items():
 assert m['games']==(40000 if n==2 else 102400)
 for h,g in m['heroes'].items():
  m['all'].update(g)
 for k,v in m['hist'].items():
  length=sum(v.values())
  m[k]=[sum(i*j for i,j in v.items())/length]+[next(i for i in sorted(v) if sum(v[j] for j in v if j<=i)>=length*q) for q in [.5,.9,1]]
 print(n,m['seats'], m['rounds'],m['hands'],m['actions'],m['gap'])
 for t,g in m['teams'].items():print(t,round(100*g['w']/g['n'],2),end=' | ')
 print()
 for h,g in m['heroes'].items():
  print(h,{k:g[k] for k in 'n w transform silence pull copy revived poison landed fatal expired grace g5 none'.split()})
 print('all',m['all']['g5'],m['all']['none'],m['all']['n'])
 for k,v in m['vs'].items():
  if n==2:print(k,round(100*v['w']/v['n'],1),end=' | ')
 print()
print(pairdata)
(out/'summary.json').write_text(json.dumps(dict(modes=modes,paired=pairdata,variants=variants),ensure_ascii=False,indent=1),encoding='utf8')
with (out/'matchups.csv').open('w',encoding='utf-8-sig',newline='') as f:
 writer=csv.writer(f);writer.writerow(['模式','本方','对方','对阵场数','本方胜率'])
 for n,m in modes.items():
  for k,v in sorted(m['vs'].items()):
   a,b=k.split('-')
   name=lambda s:'＋'.join(['伊格尼斯','奥瑞恩','米米克','莫尔特'][C.index(c)] for c in s)
   writer.writerow([str(n//2)+'v'+str(n//2),name(a),name(b),v['n']//(2 if a==b else 1),f"{v['w']/v['n']:.3%}"])

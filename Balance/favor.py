import sys, csv, json, math
from pathlib import Path
from collections import Counter,defaultdict
from statistics import mean,stdev
o=Path(sys.argv[1])
results={}
base={}
for threshold in [0,3,4,5]:
 groups={2:defaultdict(Counter),4:defaultdict(Counter)}
 pairs={2:[],4:[]}
 old=o.parent/'V0.4.0'/'baseline.csv'
 compare=old.open() if threshold==0 and old.exists() else None
 with (o/f'favor{threshold}.csv').open() as file:
  for line in file:
   if compare:assert line.rsplit(',',4)[0]==next(compare).rstrip()
   if line.startswith('seed'):continue
   x=line.strip().split(',')
   seed,team=int(x[0]),x[1];n=len(team);g=groups[n]
   win,r,dr,ju,first,i=map(int,x[2:8])
   h=team[i-1];a,acts,gap=map(int,x[8:11])
   grants,con,fr,pr=map(int,x[-4:])
   assert grants>=con and 0<=gap<=a<=r
   if i==1:
    total=g['g'];total['games']+=1;total['rounds']+=r;total['throws']+=dr+ju;total['first']+=int(win==1+(first-1)//(n//2));total['draw']+=int(not win)
    counts=[0,0,0,0]
    for j in [0,n//2]:
     side=''.join(sorted(team[j:j+n//2]))
     v=g['team'+side];v['n']+=1;v['wins']+=int(win==1+j//(n//2))
   counts[0]+=int(gap>=5);counts[1]+=int(gap>=6);counts[2]+=grants;counts[3]+=int(acts==0)
   total['seats']+=1;total['acts']+=acts;total['max']=max(total['max'],gap)
   total['converted']+=con;total['fr']+=fr;total['pr']+=pr
   total['grace']+=int(x[30]);total['toxic']+=int(x[32]);total['sil']+=int(x[16])
   total['g7']+=int(gap>=7);total['g8']+=int(gap>=8)
   g['hist'][gap]+=1
   z=g[h];z['n']+=1;z['wins']+=win==1+(i-1)//(n//2);z['grants']+=grants
   if i==n:
    total['g5']+=counts[0];total['g6']+=counts[1];total['grants']+=counts[2];total['none']+=counts[3];total['any']+=counts[2]>0
    if threshold==0:
     assert seed not in base
     base[seed]=(team,counts[1])
    else:
     assert base[seed][0]==team
     pairs[n].append((counts[1]-base[seed][1])/n)
 if compare:assert not compare.readline();compare.close()
 results[threshold]=groups
 for n,g in groups.items():
  t=g['g'];ss=t['seats'];nn=t['games']
  assert nn==(40000 if n==2 else 102400) and ss==nn*n
  if threshold:t['ci6']=1.96*stdev(pairs[n])/math.sqrt(nn)
  print(threshold,n, '5+,6+,7+,8+,zero,first,gamesWithGrant%,rounds,hands,totalGrants,converted,fr,pr,grace,max,sil,ci6',*[round(100*t[k]/ss,3) for k in ['g5','g6','g7','g8','none']],*[round(100*t[k]/nn,2) for k in ['first','any']],round(t['rounds']/nn,2),round(t['throws']/nn,2),*[t[k] for k in ['grants','converted','fr','pr','grace','max','sil']],round(t['ci6']*100,3), 'wr',*[round(g[h]['wins']*100/g[h]['n'],3) for h in 'IAMP'])
(o/'results.json').write_text(json.dumps(results,indent=1))

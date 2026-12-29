from pathlib import Path
from collections import Counter,defaultdict
from decimal import Decimal,ROUND_HALF_UP
import sys,csv,zipfile
o=Path(sys.argv[1])
tags=['base','mage','dragon_mage','dragon_mage_slime']
title=['仅 5 回合眷顾','再改电脑沉默优先级','再改弱化攻击为 1','再改米米克首条生命为 3']
def percent(a,b):
 return str((Decimal(a)*100/b).quantize(Decimal('0.01'),rounding=ROUND_HALF_UP))+'%'
heroes=dict(zip("IAMP","伊格尼斯 奥瑞恩 米米克 莫尔特".split()))
def win(x):return percent(x['w'],x['n'])
r={}
prior=o.parent/'V0.4.1'/'favor5.csv'
if prior.exists():assert prior.read_bytes()==(o/'v42_base.csv').read_bytes()
for tag in tags:
 r[tag]={2:defaultdict(Counter),4:defaultdict(Counter)}
 with (o/('v42_'+tag+'.csv')).open() as f:
  next(f)
  for line in f:
   x=line.rstrip().split(',')
   team=x[1];n=len(team);i=int(x[7])-1;h=team[i]
   g=r[tag][n];won=int(x[2])==1+i//(n//2)
   k=g[h];k['n']+=1;k['w']+=won
   if h=='A':k['sil']+=int(x[16])
   if h=='I' and x[15]=='1':g['weak']['w']+=won;g['weak']['n']+=1
   if i%(n//2)==0:
    v=g['team'+''.join(sorted(team[i:i+n//2]))];v['w']+=won;v['n']+=1
   s=g['all'];s['n']+=1;s['wait']+=int(x[10])>=6;s['zero']+=int(x[9])==0
   if i==0:
    s['games']+=1;s['rounds']+=int(x[3]);s['rps']+=int(x[4])+int(x[5])
 for n,g in r[tag].items():
  assert g['all']['games']==(40000 if n==2 else 102400)
  print(tag,n,*(win(g[h]) for h in heroes),win(g['weak']),g['A']['sil'],percent(g['all']['wait'],g['all']['n']))
def table(head,rows):
 return '<div><table><tr>'+''.join('<th>'+c+'</th>' for c in head.split())+'</tr>'+''.join('<tr>'+''.join('<td>'+str(c)+'</td>' for c in row)+'</tr>' for row in rows)+'</table></div>'
html='''<!doctype html><html lang="zh-CN"><meta charset=utf-8><meta name="viewport" content="width=device-width,initial-scale=1"><title>命运在手 V0.4.2</title>
<style>body{margin:4% auto;max-width:970px;padding:0 4%;font:16px/1.85 "Microsoft YaHei",sans-serif;color:#e6edf5;background:#101b2d}h1,h2,b{color:#f8d792;font-family:SimSun,serif}h2{margin-top:40px;border-top:1px solid #425272;padding-top:24px}div{overflow:auto}table{width:100%;border-collapse:collapse;white-space:nowrap;font-size:14px}th,td{text-align:right;padding:9px;border-bottom:1px solid #36475b}th{background:#24334d}td:first-child,th:first-child{text-align:left;position:sticky;left:0;background:#192942}tr:last-child,small{color:#91e2cd}article{background:#192942;padding:20px;border-radius:10px} @media print{body,b,h2,h1,small,tr:last-child{color:#142336;background:white}th,td:first-child,th:first-child,article{background:#eef4f9}}</style>
<small>FATE IN HAND · V0.4.2　/　联合试玩</small>
<h1>五回合眷顾下，四名角色表现如何？</h1>
<article>本版两种模式都固定五回合眷顾。单挑最高与最低胜率之差从 13.61 缩到 5.25 个百分点。米米克单挑接近 50%，在团队战中则落到四名角色的最后一位。首条生命 3 仍作为试玩参数。</article>
<p>每组 40,000 局单挑、102,400 局团队战。下表按行累加改动，每一行只与上一行相差一个变量。最后一行为本次试玩版。角色胜率按出场席位统计，含同角色对局。弱化胜率仅统计伊格尼斯变成弱化形态的对局，沉默次数只统计奥瑞恩本人。</p>'''
with (o/'comparison.csv').open('w',encoding='utf-8-sig',newline='') as f:
 w=csv.writer(f);w.writerow('模式 方案 伊格尼斯 奥瑞恩 米米克 莫尔特 弱化胜率 沉默次数 平均回合 平均猜拳 ≥6回合无行动 全局未行动'.split())
 for n,mode in [(2,'1v1'),(4,'2v2')]:
  rows=[];flow=[]
  for tag,label in zip(tags,title):
   g=r[tag][n];s=g['all']
   rows.append([label]+[win(g[k]) for k in 'IAMP']+[win(g['weak']),g['A']['sil']])
   flow.append([label,round(s['rounds']/s['games'],2),round(s['rps']/s['games'],2),percent(s['wait'],s['n']),percent(s['zero'],s['n'])])
   w.writerow([mode]+rows[-1]+flow[-1][1:])
  html+='<h2>'+mode+'　角色与节奏</h2>'+table('累计改动 伊格尼斯 奥瑞恩 米米克 莫尔特 弱化胜率 沉默次数',rows)+table('累计改动 平均回合 平均猜拳 连续≥6回合未行动 全局未行动',flow)
  html+=('<p>电脑奥瑞恩仅在单挑时调整：异地、无排毒选项且可以施放沉默时，优先沉默。牵引和沉默的数值未改。</p>' if n==2 else '<p>第二组只改单挑决策，团队战重复作为一致性检查。连续等待含静止、阵亡当回合及已获资格但未能执行的行动。眷顾优先分配已有名额，不保证先手。</p>')
rows=[]
for key in sorted((k for k in r[tags[-1]][4] if k.startswith('team')),key=lambda k:-r[tags[-1]][4][k]['w']/r[tags[-1]][4][k]['n']):
 rows.append(['＋'.join(heroes[h] for h in key[4:])]+[win(r[t][4][key]) for t in (tags[0],tags[2],tags[3])])
html+='<h2>2v2　十种组合</h2>'+table('组合 仅眷顾 弱化攻击1、米米克4 试玩版',rows)
html+='''<h2>试玩建议</h2><p>先用米米克对电脑奥瑞恩，再用米米克搭配奥瑞恩对伊格尼斯和莫尔特。记录第一条命能否撑到第二次复制，以及复生后是否仍有反击机会。若团队战持续偏弱，可直接用上一组的米米克 4 点生命对照。</p>
<p>四组共执行 569,600 局模拟。每组复用相同初始种子和席位，16 种单挑排列各 2,500 局，256 种团队排列各 400 局。模式内各席位等权。单挑电脑调整不影响团队，故团队有一组完全重复。未模拟真人超时、配合与心理战。结果用于选择试玩方向，不代表真人胜率。</p></html>'''
(o/'balance.html').write_text(html,encoding='utf8')
with zipfile.ZipFile(o/'Fate-in-Hand-v0.4.2.zip','w',zipfile.ZIP_DEFLATED) as z:
 for file in (o/'Play').iterdir():
  if file.is_file():z.write(file,'Fate-in-Hand/'+file.name)
 for file in ['balance.html','comparison.csv']:z.write(o/file,'Fate-in-Hand/'+file)
with zipfile.ZipFile(o/'Fate-in-Hand-v0.4.2.zip') as z:assert z.testzip()==None

from pathlib import Path
from collections import defaultdict,Counter
from decimal import Decimal, ROUND_HALF_UP
import csv,sys,zipfile
from itertools import zip_longest
p=Path(sys.argv[1])
files=[p/'v42_dragon_mage_slime.csv',p/'v43.csv']
ref=p.parent/'V0.4.2'/files[0].name
if ref.exists():assert ref.read_bytes()==files[0].read_bytes()
groups=[defaultdict(Counter),defaultdict(Counter)]
def add(c,win):
 c['n']+=1;c['w']+=win
names=dict(zip('IAMP',['伊格尼斯','奥瑞恩','米米克','莫尔特']))
with files[0].open() as f,files[1].open() as g:
 assert next(f)==next(g)
 for a,b in zip_longest(f,g):
  assert a and b
  aa=a.split(',');bb=b.split(',')
  assert aa[:2]==bb[:2] and aa[7]==bb[7]
  t=aa[1];n=len(t);i=int(aa[7])-1;h=t[i]
  if 'I' not in t:assert a==b
  for x,c in zip((aa,bb),groups):
   win=int(x[2])==1+i//(n//2)
   if i==0:add(c[n,'games'],win)
   add(c[n,h],win)
   if h=='I':
    add(c[n,'form'+x[15]],win)
    if n==2:
     vs=t[1-i];add(c[n,'vs'+vs],win)
     if x[15]=='1':
      add(c[n,'weak'+vs],win)
      if vs!='I':add(c[n,'other'],win)
    else:add(c[n,'pair'+t[i^1]],win)
for c in groups:
 assert c[2,'games']['n']==40000 and c[4,'games']['n']==102400
def rate(v):return Decimal(v['w'])*100/v['n']
def fmt(v):return str(v.quantize(Decimal('0.01'),rounding=ROUND_HALF_UP))
doc="""<!doctype html><html lang="zh-CN"><meta charset=utf-8><meta name="viewport" content="width=device-width,initial-scale=1"><title>伊格尼斯 · 攻击力对照测试</title>
<style>body{background:#101b2c;color:#e1ebfa;max-width:960px;margin:auto;padding:32px 5%;font:16px/1.85 'Microsoft YaHei',sans-serif}h1,h2,b{font-family:SimSun,serif;color:#f4d9a1}small{color:#8ae0cd}div{overflow:auto}table{border-collapse:collapse;width:100%;text-align:right;white-space:nowrap;font-size:14px}td,th{padding:8px;border-bottom:1px solid #374762}th{color:#b0c8e2}td:first-child,th:first-child{text-align:left}td:nth-child(5){color:#8ae0cd}article{background:#1a2b44;padding:16px;border-radius:10px}h2{margin-top:32px}@media print{body,h1,h2,b,td:nth-child(5),small,th{color:black;background:white}article{background:#eee}}</style>
<small>FATE IN HAND　·　V0.4.3　·　284,800 局</small><h1>弱化形态攻击力从 1 降至 0.5</h1>
<article>伊格尼斯总体胜率仍接近一半，但单挑弱化后只赢了 108 / 3,746 局。初始生命为 4 的敌人，满血时要挨 8 次弱化普攻才会倒下。弱化形态自身生命最多 2，扛不住两次基础攻击。</article>
<p>两组各 40,000 局单挑、102,400 局团队战。沿用 5 回合眷顾、米米克首条生命 3、奥瑞恩单挑电脑策略。唯一变动是弱化攻击力，同样作用于学到变身的米米克。对照组与 V0.4.2 的逐席数据一致。</p>"""
with (p/'comparison.csv').open('w',encoding='utf-8-sig',newline='') as f:
 w=csv.writer(f);w.writerow(['分类','项目','1 胜场/出场','1 胜率','0.5 胜场/出场','0.5 胜率','差值（百分点）'])
 def table(title,n,keys):
  global doc
  doc+='<h2>'+title+'</h2><div><table><tr>'+''.join('<th>'+v+'</th>' for v in ['本方或对手','胜场 / 出场','攻击 1','胜场 / 出场','攻击 0.5','变化（百分点）'])+'</tr>'
  for k,label in keys:
   u,v=[z[n,k] for z in groups]
   row=[label]
   for c in [u,v]:row.extend([f"{c['w']:,} / {c['n']:,}",fmt(rate(c))+'%'])
   row.append(fmt(rate(v)-rate(u)));w.writerow([title]+row)
   doc+='<tr>'+''.join('<td>'+y+'</td>' for y in row)+'</tr>'
  doc+='</table></div>'
 for n,mode in [(2,'1v1'),(4,'2v2')]:
  table(mode+' · 各角色综合胜率',n,list(names.items()))
  table(mode+' · 伊格尼斯按形态分组',n,[('form'+str(i),l) for i,l in enumerate(['未变身','弱化形态','普通形态','完全形态'])])
  if n==2:
   table('单挑 · 伊格尼斯对各角色',2,[('vs'+k,v) for k,v in names.items()])
   table('单挑 · 仅看伊格尼斯弱化后的对手',2,[('weak'+k,v) for k,v in names.items()]+[('other','非镜像合计')])
  else:table('团队 · 伊格尼斯搭档',4,[('pair'+k,v) for k,v in names.items()])
doc+='''<p>统计单位为角色出场，同队双龙计两席。胜率包含镜像对局，平局计入分母。形态按原生伊格尼斯终局状态分组，包含阵亡者。对手栏始终显示我方伊格尼斯的胜率。百分比差值根据未舍入数据计算。</p>
<p>16 种单挑排列各 2,500 局，256 种团队排列各 400 局。两组复用初始种子与阵容，但决策变化后后续出拳可能不同。电脑随机出拳，未模拟真人超时或队友约定出拳。形态分组是条件统计，不应当成主动选择变身的收益。</p></html>'''
(p/'balance.html').write_text(doc,encoding='utf8')
with zipfile.ZipFile(p/'Fate-in-Hand-v0.4.3.zip','w',zipfile.ZIP_DEFLATED) as z:
 for file in (p/'Play').iterdir():
  if file.is_file():z.write(file,'Fate-in-Hand/'+file.name)
 for file in ['balance.html','comparison.csv']:z.write(p/file,'Fate-in-Hand/'+file)
with zipfile.ZipFile(p/'Fate-in-Hand-v0.4.3.zip') as z:assert z.testzip() is None
